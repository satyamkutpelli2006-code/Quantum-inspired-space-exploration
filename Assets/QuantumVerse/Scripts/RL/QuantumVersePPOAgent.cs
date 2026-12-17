using System;
using System.Collections.Generic;
using QuantumVerse.Gameplay;
using QuantumVerse.ML;
using QuantumVerse.Quantum;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuantumVerse.RL
{
    [RequireComponent(typeof(PlayerSurvival), typeof(PlayerInventory), typeof(CharacterController))]
    public sealed class QuantumVersePPOAgent : Agent
    {
        public const int ObservationSize = 17;
        public const int ActionCount = 8;

        public enum ExplorationAction
        {
            SpectralScan = 0,
            ThermalScan = 1,
            GravityScan = 2,
            BiosignatureScan = 3,
            ResourceScan = 4,
            ApproachCollectInvestigate = 5,
            ReturnToSafeZone = 6,
            EatFood = 7
        }

        [Header("Existing Game Systems")]
        [SerializeField] private PlayerSurvival survival;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private MissionManager mission;
        [SerializeField] private PlanetSensorProfile sensorProfile;
        [SerializeField] private PlanetScannerController scanner;
        [SerializeField] private QuantumProbabilityState quantumState;

        [Header("Real Scene References")]
        [SerializeField] private Transform planetOrigin;
        [SerializeField] private Transform anomaly;
        [SerializeField] private Transform safeZone;
        [SerializeField] private Transform dangerZone;
        [SerializeField] private float maximumPlanetDistance = 70f;
        [SerializeField] private float maximumAnomalyDistance = 100f;

        [Header("High-Level Action Execution")]
        [SerializeField] private float macroMovementDistance = 4f;
        [SerializeField] private float pickupDistance = 3.5f;
        [SerializeField] private float anomalyDiscoveryDistance = 4f;
        [SerializeField] private float dangerRadius = 8f;
        [SerializeField] private int decisionPeriod = 5;

        [Header("Training Episode Lifecycle")]
        [SerializeField, Min(1)] private int trainingMaxStep = 256;

        private readonly bool[] scansCompleted = new bool[5];
        private readonly float[] scanReadings = { -1f, -1f, -1f, -1f, -1f };
        private readonly List<FoodPickup> foodPickups = new List<FoodPickup>();
        private CharacterController characterController;
        private Vector3 episodeStartPosition;
        private int previousAction = -1;
        private int localDecisionClock;
        private int episodeNumber;
        private int episodeDecisionCount;
        private bool classifierEvidenceSubmitted;
        private bool anomalyDiscovered;
        private bool objectiveRewarded;
        private bool oxygenCriticalRewarded;
        private bool trainingSessionActive;

        public int PreviousAction => previousAction;
        public int EpisodeDecisionCount => episodeDecisionCount;
        public bool IsTrainingConnected => Academy.IsInitialized && Academy.Instance.IsCommunicatorOn;
        public int TrainingMaxStep => trainingMaxStep;
        public bool HumanGameplayMode => !IsTrainingConnected;

        public void Configure(PlayerSurvival targetSurvival, PlayerInventory targetInventory,
            MissionManager targetMission, PlanetSensorProfile targetProfile, PlanetScannerController targetScanner,
            QuantumProbabilityState targetQuantumState, Transform targetPlanetOrigin, Transform targetAnomaly,
            Transform targetSafeZone, Transform targetDangerZone)
        {
            survival = targetSurvival;
            inventory = targetInventory;
            mission = targetMission;
            sensorProfile = targetProfile;
            scanner = targetScanner;
            quantumState = targetQuantumState;
            planetOrigin = targetPlanetOrigin;
            anomaly = targetAnomaly;
            safeZone = targetSafeZone;
            dangerZone = targetDangerZone;
        }

        public override void Initialize()
        {
            ResolveReferences();
            characterController = GetComponent<CharacterController>();
            episodeStartPosition = transform.position;
            CacheFoodPickups();
            trainingSessionActive = IsTrainingConnected;
            MaxStep = trainingSessionActive ? trainingMaxStep : 0;
            Debug.Log($"[QuantumVerse PPO] Environment initialized: {ObservationSize} observations, " +
                      $"{ActionCount} discrete actions. PPO training has NOT been run.");
        }

        public override void OnEpisodeBegin()
        {
            ResolveReferences();
            if (characterController == null) characterController = GetComponent<CharacterController>();
            if (episodeStartPosition == default) episodeStartPosition = transform.position;
            CacheFoodPickups();

            // Agent.OnEpisodeBegin is also invoked by the ML-Agents Academy when no Python
            // trainer is connected. Human gameplay must not inherit training episode resets.
            if (!IsTrainingConnected)
            {
                trainingSessionActive = false;
                MaxStep = 0;
                Debug.Log("[QuantumVerse PPO] Human gameplay mode active: PPO episode and position " +
                          "resets are suspended until a Python trainer connects.");
                return;
            }

            trainingSessionActive = true;
            MaxStep = trainingMaxStep;

            if (characterController != null) characterController.enabled = false;
            transform.position = episodeStartPosition;
            transform.rotation = Quaternion.identity;
            if (characterController != null) characterController.enabled = true;

            survival?.ResetForTrainingEpisode();
            inventory?.ResetForTrainingEpisode();
            mission?.ResetForTrainingEpisode();
            quantumState?.ResetToInitialState();
            foreach (var pickup in foodPickups) pickup?.ResetForTrainingEpisode();

            for (var index = 0; index < scansCompleted.Length; index++)
            {
                scansCompleted[index] = false;
                scanReadings[index] = -1f;
            }
            previousAction = -1;
            episodeDecisionCount = 0;
            classifierEvidenceSubmitted = false;
            anomalyDiscovered = false;
            objectiveRewarded = false;
            oxygenCriticalRewarded = false;
            episodeNumber++;
            Debug.Log($"[QuantumVerse PPO] Episode {episodeNumber} started/reset.");
        }

        private void FixedUpdate()
        {
            if (!IsTrainingConnected)
            {
                trainingSessionActive = false;
                MaxStep = 0;
                return;
            }

            // A trainer normally connects before Play Mode starts. This transition also keeps
            // the environment correct if training becomes active after initialization.
            if (!trainingSessionActive)
            {
                trainingSessionActive = true;
                MaxStep = trainingMaxStep;
                localDecisionClock = 0;
                EndEpisode();
                return;
            }

            localDecisionClock++;
            if (localDecisionClock >= Mathf.Max(1, decisionPeriod))
            {
                localDecisionClock = 0;
                RequestDecision();
            }
        }

        private void Update()
        {
            if (IsTrainingConnected || Keyboard.current == null)
            {
                return;
            }

            for (var index = 0; index < ActionCount; index++)
            {
                var key = index switch
                {
                    0 => Keyboard.current.digit1Key,
                    1 => Keyboard.current.digit2Key,
                    2 => Keyboard.current.digit3Key,
                    3 => Keyboard.current.digit4Key,
                    4 => Keyboard.current.digit5Key,
                    5 => Keyboard.current.digit6Key,
                    6 => Keyboard.current.digit7Key,
                    _ => Keyboard.current.digit8Key
                };
                if (key.wasPressedThisFrame)
                {
                    ExecuteAction(index, true);
                    break;
                }
            }
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            var observations = BuildObservationVector();
            foreach (var observation in observations) sensor.AddObservation(observation);
        }

        public float[] BuildObservationVector()
        {
            ResolveReferences();
            var profile = sensorProfile == null ? default : sensorProfile.CaptureObservations();
            var planetDistance = planetOrigin == null ? 0f : FlatDistance(transform.position, planetOrigin.position);
            var anomalyDistance = anomaly == null ? maximumAnomalyDistance : FlatDistance(transform.position, anomaly.position);
            var missionProgress = mission == null || mission.RequiredFood <= 0
                ? 0f
                : Mathf.Clamp01((float)mission.FoodCollected / mission.RequiredFood);

            return new[]
            {
                Mathf.Clamp01(planetDistance / maximumPlanetDistance),
                profile.temperature,
                profile.atmosphericDensity,
                quantumState == null ? 0.35f : quantumState.Probability(0),
                quantumState == null ? 0.25f : quantumState.Probability(1),
                quantumState == null ? 0.20f : quantumState.Probability(2),
                quantumState == null ? 0.20f : quantumState.Probability(3),
                quantumState == null ? 1f : Mathf.Clamp01(quantumState.EntropyBits / 2f),
                scanReadings[1],
                scanReadings[0],
                scanReadings[2],
                scanReadings[3],
                Mathf.Clamp01(anomalyDistance / maximumAnomalyDistance),
                survival == null ? 1f : survival.Energy / 100f,
                survival == null ? 1f : survival.Health / 100f,
                missionProgress,
                previousAction < 0 ? -1f : previousAction / 7f
            };
        }

        public override void OnActionReceived(ActionBuffers actions)
        {
            if (!IsTrainingConnected)
            {
                return;
            }
            ExecuteAction(actions.DiscreteActions[0], false);
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            actionsOut.DiscreteActions.Array[actionsOut.DiscreteActions.Offset] = 0;
        }

        private void ExecuteAction(int actionIndex, bool manualDebugAction)
        {
            if (actionIndex < 0 || actionIndex >= ActionCount || survival == null || survival.IsDead)
            {
                if (survival != null && survival.IsDead) FinishEpisode(-30f, "death", manualDebugAction);
                return;
            }

            var action = (ExplorationAction)actionIndex;
            var reward = -0.01f;
            var useful = false;
            episodeDecisionCount++;

            switch (action)
            {
                case ExplorationAction.SpectralScan:
                case ExplorationAction.ThermalScan:
                case ExplorationAction.GravityScan:
                case ExplorationAction.BiosignatureScan:
                case ExplorationAction.ResourceScan:
                    useful = ExecuteScan((int)action, ref reward);
                    survival.ConsumeEnergy(2f);
                    break;
                case ExplorationAction.ApproachCollectInvestigate:
                    useful = ExecuteApproach(ref reward);
                    survival.ConsumeEnergy(3f);
                    break;
                case ExplorationAction.ReturnToSafeZone:
                    useful = MoveToward(safeZone, macroMovementDistance);
                    survival.ConsumeEnergy(3f);
                    break;
                case ExplorationAction.EatFood:
                    useful = inventory != null && inventory.TryConsumeFood(1);
                    if (useful) survival.RestoreFood(30f);
                    break;
            }

            if (!useful)
            {
                reward -= 2f;
            }

            previousAction = actionIndex;
            reward += EvaluateWorldRewards();
            if (!manualDebugAction) AddReward(reward);

            Debug.Log($"[QuantumVerse PPO] Episode={episodeNumber} Step={episodeDecisionCount} " +
                      $"Action={actionIndex}:{action} Reward={reward:+0.00;-0.00;0.00} " +
                      $"Total={(manualDebugAction ? 0f : GetCumulativeReward()):0.00}.");

            if (survival.IsDead)
            {
                FinishEpisode(-30f, "death", manualDebugAction);
                return;
            }

            mission?.RefreshProgress();
            if (mission != null && mission.Phase == MissionManager.MissionPhase.Complete)
            {
                FinishEpisode(30f, "mission complete", manualDebugAction);
            }
        }

        private bool ExecuteScan(int scanIndex, ref float reward)
        {
            if (scansCompleted[scanIndex])
            {
                reward -= 3f;
                return false;
            }

            var data = sensorProfile.CaptureObservations();
            scanReadings[scanIndex] = scanIndex switch
            {
                0 => data.spectralSignature,
                1 => data.temperature,
                2 => data.gravity,
                3 => data.biosignature,
                _ => (data.waterLevel + data.vegetationDensity) * 0.5f
            };
            scansCompleted[scanIndex] = true;
            reward += 5f;

            if (!classifierEvidenceSubmitted && scansCompleted[0] && scansCompleted[1] &&
                scansCompleted[2] && scansCompleted[3] && scanner != null)
            {
                var entropyBefore = quantumState == null ? 0f : quantumState.EntropyBits;
                classifierEvidenceSubmitted = scanner.RunFullPlanetScan();
                var entropyAfter = quantumState == null ? entropyBefore : quantumState.EntropyBits;
                if (classifierEvidenceSubmitted && entropyBefore - entropyAfter >= 0.05f)
                {
                    reward += 8f;
                }
            }
            return true;
        }

        private bool ExecuteApproach(ref float reward)
        {
            var targetPickup = scansCompleted[4] ? NearestActiveFood() : null;
            var target = targetPickup == null ? anomaly : targetPickup.transform;
            if (target == null)
            {
                return false;
            }

            var distanceBefore = FlatDistance(transform.position, target.position);
            if (targetPickup != null && distanceBefore <= pickupDistance &&
                targetPickup.CollectForTrainingAgent(inventory))
            {
                reward += 15f;
                return true;
            }

            return MoveToward(target, macroMovementDistance);
        }

        private float EvaluateWorldRewards()
        {
            var reward = 0f;
            if (!anomalyDiscovered && anomaly != null &&
                FlatDistance(transform.position, anomaly.position) <= anomalyDiscoveryDistance)
            {
                anomalyDiscovered = true;
                reward += 15f;
            }
            if (!objectiveRewarded && mission != null && mission.FoodCollected >= mission.RequiredFood)
            {
                objectiveRewarded = true;
                reward += 20f;
            }
            if (dangerZone != null && FlatDistance(transform.position, dangerZone.position) <= dangerRadius)
            {
                reward -= 5f;
            }
            if (!oxygenCriticalRewarded && survival != null && survival.Oxygen <= 15f)
            {
                oxygenCriticalRewarded = true;
                reward -= 10f;
            }
            return reward;
        }

        private bool MoveToward(Transform target, float distance)
        {
            if (target == null || characterController == null)
            {
                return false;
            }
            var direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.01f)
            {
                return false;
            }
            characterController.Move(direction.normalized * Mathf.Min(distance, direction.magnitude));
            return true;
        }

        private FoodPickup NearestActiveFood()
        {
            FoodPickup nearest = null;
            var nearestDistance = float.PositiveInfinity;
            foreach (var pickup in foodPickups)
            {
                if (pickup == null || !pickup.gameObject.activeInHierarchy) continue;
                var distance = FlatDistance(transform.position, pickup.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = pickup;
                }
            }
            return nearest;
        }

        private void FinishEpisode(float terminalReward, string reason, bool manualDebugAction = false)
        {
            if (!manualDebugAction && IsTrainingConnected)
            {
                AddReward(terminalReward);
                Debug.Log($"[QuantumVerse PPO] Episode {episodeNumber} ended: {reason}. " +
                          $"Final reward={GetCumulativeReward():0.00}.");
                EndEpisode();
            }
            else
            {
                Debug.Log($"[QuantumVerse PPO] Manual environment check reached terminal state: {reason}.");
            }
        }

        private void ResolveReferences()
        {
            if (survival == null) survival = GetComponent<PlayerSurvival>();
            if (inventory == null) inventory = GetComponent<PlayerInventory>();
            if (mission == null) mission = FindFirstObjectByType<MissionManager>();
            if (sensorProfile == null) sensorProfile = FindFirstObjectByType<PlanetSensorProfile>();
            if (scanner == null) scanner = GetComponent<PlanetScannerController>();
            if (quantumState == null) quantumState = FindFirstObjectByType<QuantumProbabilityState>();
        }

        private void CacheFoodPickups()
        {
            foodPickups.Clear();
            foodPickups.AddRange(FindObjectsByType<FoodPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        }

        public bool ValidateEnvironment(out string problem)
        {
            ResolveReferences();
            var observations = BuildObservationVector();
            if (observations.Length != ObservationSize)
            {
                problem = $"Expected {ObservationSize} observations, got {observations.Length}.";
                return false;
            }
            if (survival == null || inventory == null || mission == null || sensorProfile == null ||
                scanner == null || quantumState == null || anomaly == null || safeZone == null || dangerZone == null)
            {
                problem = "One or more real game-state references are missing.";
                return false;
            }
            problem = string.Empty;
            return true;
        }

        private static float FlatDistance(Vector3 first, Vector3 second)
        {
            first.y = 0f;
            second.y = 0f;
            return Vector3.Distance(first, second);
        }
    }
}
