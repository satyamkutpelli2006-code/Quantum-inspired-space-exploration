#if UNITY_EDITOR
using System.IO;
using QuantumVerse.Gameplay;
using QuantumVerse.ML;
using QuantumVerse.Quantum;
using QuantumVerse.RL;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumVerse.EditorTools
{
    [InitializeOnLoad]
    public static class PPOCheckpointInstaller
    {
        private const string ScenePath = "Assets/Scenes/QuantumVerse_Main.unity";

        static PPOCheckpointInstaller()
        {
            EditorApplication.delayCall += TryInstallIntoActiveScene;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("QuantumVerse/Install PPO Training Environment")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[QuantumVerse PPO] Stop Play Mode before installing the PPO environment.");
                return;
            }
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[QuantumVerse PPO] QuantumVerse_Main scene was not found.");
                return;
            }

            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
            {
                if (activeScene.isDirty)
                {
                    Debug.LogWarning("[QuantumVerse PPO] Save the current scene before installing the PPO environment.");
                    return;
                }
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            InstallAndSave();
        }

        // Dedicated command-line entry point used after a headless UPM install.
        // It targets only the existing Main scene and exits with a machine-readable status.
        public static void InstallHeadless()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[QuantumVerse PPO] Headless install failed: QuantumVerse_Main was not found.");
                EditorApplication.Exit(1);
                return;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var changed = InstallIntoOpenScene();
            var agentExists = Object.FindFirstObjectByType<QuantumVersePPOAgent>() != null;
            if (changed)
            {
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
            }
            AssetDatabase.SaveAssets();
            Debug.Log(agentExists
                ? "[QuantumVerse PPO] Headless scene installation and validation completed. NOT TRAINED."
                : "[QuantumVerse PPO] Headless scene installation failed.");
            EditorApplication.Exit(agentExists ? 0 : 1);
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += TryInstallIntoActiveScene;
            }
        }

        private static void TryInstallIntoActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(ScenePath))
            {
                return;
            }
            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
            {
                // Headless package installation can reopen Unity on a blank Untitled scene.
                // Recover only that clean blank case; never replace a user scene or dirty work.
                if (!string.IsNullOrEmpty(activeScene.path) || activeScene.isDirty)
                {
                    return;
                }
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            InstallAndSave();
        }

        private static void InstallAndSave()
        {
            if (!InstallIntoOpenScene())
            {
                return;
            }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[QuantumVerse PPO] ML-Agents PPO-compatible environment installed. " +
                      "It is prepared for training; no PPO model has been trained.");
        }

        public static bool InstallIntoOpenScene()
        {
            var player = GameObject.Find("Player");
            var survival = player == null ? null : player.GetComponent<PlayerSurvival>();
            var inventory = player == null ? null : player.GetComponent<PlayerInventory>();
            var mission = Object.FindFirstObjectByType<MissionManager>();
            var sensorProfile = Object.FindFirstObjectByType<PlanetSensorProfile>();
            var scanner = player == null ? null : player.GetComponent<PlanetScannerController>();
            var quantumState = Object.FindFirstObjectByType<QuantumProbabilityState>();
            var planet = GameObject.Find("PLANET - Kepler-Superposition-Prime");
            var anomaly = GameObject.Find("Unknown Signal Anomaly");
            var safeZone = GameObject.Find("Landing Pad");
            var dangerZone = GameObject.Find("Dangerous Zone");

            if (player == null || survival == null || inventory == null || mission == null ||
                sensorProfile == null || scanner == null || quantumState == null || planet == null ||
                anomaly == null || safeZone == null || dangerZone == null)
            {
                Debug.LogError("[QuantumVerse PPO] Install failed: one or more existing gameplay references are missing.");
                return false;
            }

            var changed = false;
            var agent = player.GetComponent<QuantumVersePPOAgent>();
            if (agent == null)
            {
                agent = player.AddComponent<QuantumVersePPOAgent>();
                changed = true;
            }
            agent.Configure(survival, inventory, mission, sensorProfile, scanner, quantumState,
                planet.transform, anomaly.transform, safeZone.transform, dangerZone.transform);
            // Human Play Mode must never be ended by an Academy step limit. The agent restores
            // its training-only limit when a Python trainer connection is present.
            if (agent.MaxStep != 0)
            {
                agent.MaxStep = 0;
                changed = true;
            }

            var behavior = player.GetComponent<BehaviorParameters>();
            if (behavior == null)
            {
                behavior = player.AddComponent<BehaviorParameters>();
                changed = true;
            }
            behavior.BehaviorName = "QuantumVerseExplorationPPO";
            behavior.BehaviorType = BehaviorType.Default;
            behavior.BrainParameters.VectorObservationSize = QuantumVersePPOAgent.ObservationSize;
            behavior.BrainParameters.NumStackedVectorObservations = 1;
            behavior.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(QuantumVersePPOAgent.ActionCount);
            behavior.BrainParameters.VectorActionDescriptions = new[]
            {
                "Spectral Scan", "Thermal Scan", "Gravity Scan", "Biosignature Scan",
                "Resource Scan", "Approach / Collect / Investigate", "Return to Safe Zone", "Eat Food"
            };

            if (!agent.ValidateEnvironment(out var problem))
            {
                Debug.LogError($"[QuantumVerse PPO] Environment validation failed: {problem}");
                return false;
            }
            var observations = agent.BuildObservationVector();
            for (var index = 0; index < observations.Length; index++)
            {
                if (float.IsNaN(observations[index]) || float.IsInfinity(observations[index]))
                {
                    Debug.LogError($"[QuantumVerse PPO] Observation {index} is not finite.");
                    return false;
                }
            }

            Debug.Log($"[QuantumVerse PPO] Validation passed: observations={observations.Length}, " +
                      $"discrete actions={behavior.BrainParameters.ActionSpec.BranchSizes[0]}, " +
                      $"human MaxStep={agent.MaxStep}, training MaxStep={agent.TrainingMaxStep}, " +
                      "trainer-gated episode resets and action/reward logging enabled. NOT TRAINED.");

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            return changed;
        }
    }
}
#endif
