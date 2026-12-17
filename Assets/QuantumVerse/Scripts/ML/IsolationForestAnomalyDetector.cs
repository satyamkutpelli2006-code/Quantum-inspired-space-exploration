using System;
using UnityEngine;

namespace QuantumVerse.ML
{
    [Serializable]
    public sealed class AnomalyDetectionResult
    {
        public bool isAnomaly;
        public float anomalyScore;          // 0.0 to 1.0 (higher = more anomalous)
        public float threshold;
        public string dominantFeature;      // The feature deviating furthest from normal
        public float dominantDeviation;
        public string explanation;          // Human-readable diagnostic explanation
        public float[] sensorReadings;
    }

    public sealed class IsolationForestAnomalyDetector : MonoBehaviour
    {
        private const string ModelResourcePath = "ML/IsolationForestModel";

        [Serializable]
        private sealed class ForestModel
        {
            public string modelType;
            public int trainingSeed;
            public int nEstimators;
            public int maxSamples;
            public float cSubsample;
            public float anomalyThreshold;
            public float rocAuc;
            public string[] featureNames;
            public float[] normalMeans;
            public float[] normalStds;
            public IsolationTree[] trees;
        }

        [Serializable]
        private sealed class IsolationTree
        {
            public int[] features;
            public float[] thresholds;
            public int[] leftChildren;
            public int[] rightChildren;
            public int[] nodeSamples;
        }

        private ForestModel model;

        public bool IsReady => EnsureModelLoaded();
        public int TreeCount => model?.trees?.Length ?? 0;
        public float CalibratedThreshold => model?.anomalyThreshold ?? 0.54f;

        private void Awake()
        {
            EnsureModelLoaded();
        }

        public AnomalyDetectionResult DetectAnomaly(float temperature, float oxygen, float radiation, float energy, float atmosphericPressure, float humidity)
        {
            var vector = new[]
            {
                Mathf.Clamp01(temperature),
                Mathf.Clamp01(oxygen),
                Mathf.Clamp01(radiation),
                Mathf.Clamp01(energy),
                Mathf.Clamp01(atmosphericPressure),
                Mathf.Clamp01(humidity)
            };
            return DetectAnomaly(vector);
        }

        public AnomalyDetectionResult DetectAnomaly(float[] observations)
        {
            if (!EnsureModelLoaded() || observations == null || observations.Length < 6)
            {
                return new AnomalyDetectionResult
                {
                    isAnomaly = false,
                    anomalyScore = 0f,
                    threshold = 0.54f,
                    dominantFeature = "Unknown",
                    explanation = "Isolation Forest model not initialized.",
                    sensorReadings = observations ?? new float[6]
                };
            }

            var numTrees = model.trees.Length;
            var totalPathLength = 0f;

            // Traverse each isolation tree in the ensemble
            for (var t = 0; t < numTrees; t++)
            {
                var tree = model.trees[t];
                var node = 0;
                var depth = 0;

                // Traverse down internal nodes
                while (node >= 0 && tree.features[node] >= 0)
                {
                    var featIdx = tree.features[node];
                    var splitVal = tree.thresholds[node];

                    node = observations[featIdx] <= splitVal
                        ? tree.leftChildren[node]
                        : tree.rightChildren[node];
                    depth++;
                }

                // If leaf has multiple samples, add Euler adjustment c(n)
                var leafSamples = (node >= 0 && node < tree.nodeSamples.Length) ? tree.nodeSamples[node] : 1;
                var pathLength = depth + CalculateAveragePathLength(leafSamples);
                totalPathLength += pathLength;
            }

            var averagePathLength = totalPathLength / numTrees;
            var c = model.cSubsample > 0f ? model.cSubsample : CalculateAveragePathLength(model.maxSamples);

            // Anomaly score: s(x, n) = 2^(-E(h(x)) / c(n))
            var exponent = -averagePathLength / c;
            var score = Mathf.Pow(2f, exponent);

            var isAnomaly = score >= model.anomalyThreshold;

            // Determine dominant outlier feature by Z-score against trained normal baseline
            var dominantIdx = 0;
            var maxZScore = -1f;

            for (var i = 0; i < 6; i++)
            {
                var mean = model.normalMeans != null && i < model.normalMeans.Length ? model.normalMeans[i] : 0.5f;
                var std = model.normalStds != null && i < model.normalStds.Length ? Mathf.Max(0.01f, model.normalStds[i]) : 0.15f;
                var z = Mathf.Abs(observations[i] - mean) / std;

                if (z > maxZScore)
                {
                    maxZScore = z;
                    dominantIdx = i;
                }
            }

            var featureName = model.featureNames != null && dominantIdx < model.featureNames.Length
                ? model.featureNames[dominantIdx]
                : $"Sensor_{dominantIdx}";

            var explanation = GenerateDiagnosticExplanation(isAnomaly, featureName, observations[dominantIdx], maxZScore, score);

            return new AnomalyDetectionResult
            {
                isAnomaly = isAnomaly,
                anomalyScore = score,
                threshold = model.anomalyThreshold,
                dominantFeature = featureName,
                dominantDeviation = maxZScore,
                explanation = explanation,
                sensorReadings = observations
            };
        }

        private static float CalculateAveragePathLength(int n)
        {
            if (n > 2)
            {
                const float eulerGamma = 0.5772156649f;
                return 2f * (Mathf.Log(n - 1) + eulerGamma) - (2f * (n - 1) / n);
            }
            if (n == 2)
            {
                return 1f;
            }
            return 0f;
        }

        private static string GenerateDiagnosticExplanation(bool isAnomaly, string dominantFeature, float value, float zScore, float score)
        {
            if (!isAnomaly)
            {
                return $"NORMAL BIOSPHERE: Sensor vector matches standard planetary baseline (Score: {score:F3}).";
            }

            var deviationPct = Mathf.RoundToInt(zScore * 100f);
            return dominantFeature.ToLowerInvariant() switch
            {
                "radiation" => $"CRITICAL QUANTUM ANOMALY: Radiation flux is +{deviationPct}% above baseline (Score: {score:F3}). Subspace rift detected.",
                "energy" => $"HIGH ENERGY SINGULARITY: Exotic energy oscillation +{deviationPct}% above normal (Score: {score:F3}).",
                "temperature" => $"THERMAL INVERSION ANOMALY: Planetary thermodynamics violate standard atmospheric entropy (Score: {score:F3}).",
                "atmosphericpressure" => $"PRESSURE DECAY ANOMALY: Localized vacuum compression void detected (Score: {score:F3}).",
                "oxygen" => $"ATMOSPHERIC ANOMALY: Oxygen depletion / exotic gas synthesis detected (Score: {score:F3}).",
                _ => $"UNUSUAL SENSOR SIGNATURE: Outlier detected in {dominantFeature} (Score: {score:F3})."
            };
        }

        private bool EnsureModelLoaded()
        {
            if (model != null)
            {
                return true;
            }

            var textAsset = Resources.Load<TextAsset>(ModelResourcePath);
            if (textAsset == null)
            {
                Debug.LogWarning($"[QuantumVerse ML] Missing Isolation Forest model at Resources/{ModelResourcePath}.");
                return false;
            }

            try
            {
                model = JsonUtility.FromJson<ForestModel>(textAsset.text);
                Debug.Log($"[QuantumVerse ML] Loaded real sklearn Isolation Forest with {model.trees.Length} trees. ROC-AUC={model.rocAuc:F3}, Threshold={model.anomalyThreshold:F3}.");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[QuantumVerse ML] Failed to deserialize Isolation Forest model: {ex.Message}");
                return false;
            }
        }
    }
}
