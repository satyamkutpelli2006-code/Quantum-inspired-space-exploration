using System;
using QuantumVerse.ML;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuantumVerse.Gameplay
{
    [RequireComponent(typeof(PlayerSurvival))]
    public sealed class PlanetScannerController : MonoBehaviour
    {
        public event Action<BiomePrediction> ScanCompleted;
        public event Action<AnomalyDetectionResult> AnomalyScanCompleted;

        [SerializeField] private PlayerSurvival survival;
        [SerializeField] private PlanetSensorProfile sensorProfile;
        [SerializeField] private RandomForestBiomeClassifier classifier;
        [SerializeField] private IsolationForestAnomalyDetector anomalyDetector;

        public bool HasScan { get; private set; }
        public BiomeFeatureVector LastObservations { get; private set; }
        public BiomePrediction LastPrediction { get; private set; }
        public AnomalyDetectionResult LastAnomalyResult { get; private set; }
        public string StatusMessage { get; private set; } = "WAITING FOR OBSERVATION";
        public bool IsOffline => survival != null && survival.IsDead;

        public void Configure(PlayerSurvival targetSurvival, PlanetSensorProfile targetProfile,
            RandomForestBiomeClassifier targetClassifier)
        {
            survival = targetSurvival;
            sensorProfile = targetProfile;
            classifier = targetClassifier;
        }

        public void ResetScan()
        {
            HasScan = false;
            LastObservations = default;
            LastPrediction = null;
            LastAnomalyResult = null;
            StatusMessage = "WAITING FOR OBSERVATION";
        }

        private void Awake()
        {
            if (survival == null) survival = GetComponent<PlayerSurvival>();
            if (sensorProfile == null) sensorProfile = FindFirstObjectByType<PlanetSensorProfile>();
            if (classifier == null) classifier = FindFirstObjectByType<RandomForestBiomeClassifier>();
            if (anomalyDetector == null) anomalyDetector = FindFirstObjectByType<IsolationForestAnomalyDetector>();
        }

        private void Update()
        {
            if (survival != null && survival.IsDead)
            {
                StatusMessage = "SCANNER OFFLINE — PLAYER DECEASED";
                return;
            }

            bool scanPressed = false;
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) scanPressed = true;
            try
            {
                if (Input.GetKeyDown(KeyCode.F)) scanPressed = true;
            }
            catch { }

            if (scanPressed)
            {
                RunFullPlanetScan();
            }
        }

        public bool RunFullPlanetScan()
        {
            if (survival != null && survival.IsDead)
            {
                StatusMessage = "SCANNER OFFLINE — PLAYER DECEASED";
                return false;
            }
            if (sensorProfile == null || classifier == null)
            {
                StatusMessage = "SCANNER ERROR — SENSOR OR MODEL MISSING";
                Debug.LogError("[QuantumVerse ML] Scanner cannot run because its sensor profile or classifier is missing.");
                return false;
            }

            LastObservations = sensorProfile.CaptureObservations();
            LastPrediction = classifier.Predict(LastObservations);
            HasScan = LastPrediction != null;
            StatusMessage = HasScan ? "OBSERVATION COMPLETE" : "SCANNER ERROR — MODEL NOT READY";

            // Run Isolation Forest Anomaly Detection
            if (anomalyDetector == null) anomalyDetector = FindFirstObjectByType<IsolationForestAnomalyDetector>();
            if (anomalyDetector != null && anomalyDetector.IsReady)
            {
                // Check if targeting an AnomalyScanTarget (forward camera raycast up to 40m, or 20m proximity)
                AnomalyScanTarget targetedAnomaly = null;
                var cam = GetComponentInChildren<Camera>() ?? Camera.main;
                if (cam != null)
                {
                    var ray = new Ray(cam.transform.position, cam.transform.forward);
                    if (Physics.Raycast(ray, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        targetedAnomaly = hit.collider.GetComponentInParent<AnomalyScanTarget>();
                    }
                }

                if (targetedAnomaly == null)
                {
                    var nearbyTargets = Physics.OverlapSphere(transform.position, 20f);
                    foreach (var col in nearbyTargets)
                    {
                        var aTarget = col.GetComponentInParent<AnomalyScanTarget>();
                        if (aTarget != null)
                        {
                            targetedAnomaly = aTarget;
                            break;
                        }
                    }
                }

                if (targetedAnomaly != null)
                {
                    targetedAnomaly.PerformScan(anomalyDetector);
                }

                // Run live sensor vector through Isolation Forest
                var temp = LastObservations.temperature;
                var oxy = survival != null ? survival.Oxygen / 100f : 0.70f;
                var rad = LastObservations.radiation;
                var nrg = targetedAnomaly != null ? 0.94f : 0.35f;
                var press = LastObservations.atmosphericDensity * 0.5f;
                var hum = LastObservations.waterLevel;

                LastAnomalyResult = anomalyDetector.DetectAnomaly(temp, oxy, rad, nrg, press, hum);
                AnomalyScanCompleted?.Invoke(LastAnomalyResult);
            }

            if (HasScan)
            {
                Debug.Log($"[QuantumVerse ML] Scan classified biome as {LastPrediction.predictedBiome} " +
                          $"with {LastPrediction.confidence:P0} confidence.");
                ScanCompleted?.Invoke(LastPrediction);
            }
            return HasScan;
        }
    }
}
