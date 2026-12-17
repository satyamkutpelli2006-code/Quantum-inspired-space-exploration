using System;
using UnityEngine;

namespace QuantumVerse.ML
{
    public sealed class RandomForestBiomeClassifier : MonoBehaviour
    {
        private const string ModelResourcePath = "ML/RandomForestBiomeModel";
        private const int ClassCount = 4;

        [Serializable]
        private sealed class ForestModel
        {
            public string modelType;
            public int trainingSeed;
            public string[] featureNames;
            public string[] classNames;
            public DecisionTree[] trees;
        }

        [Serializable]
        private sealed class DecisionTree
        {
            public int[] features;
            public float[] thresholds;
            public int[] leftChildren;
            public int[] rightChildren;
            public float[] classProbabilities;
        }

        private ForestModel model;

        public bool IsReady => EnsureModelLoaded();
        public int TreeCount => model?.trees?.Length ?? 0;

        private void Awake()
        {
            EnsureModelLoaded();
        }

        public BiomePrediction Predict(BiomeFeatureVector observations)
        {
            if (!EnsureModelLoaded())
            {
                return null;
            }

            var features = observations.ToArray();
            var probabilities = new float[ClassCount];

            // This is actual Random Forest inference: traverse every trained sklearn
            // decision tree, collect its leaf distribution, then average the ensemble.
            foreach (var tree in model.trees)
            {
                var node = 0;
                while (tree.features[node] >= 0)
                {
                    var featureIndex = tree.features[node];
                    node = features[featureIndex] <= tree.thresholds[node]
                        ? tree.leftChildren[node]
                        : tree.rightChildren[node];
                }

                var probabilityOffset = node * ClassCount;
                for (var classIndex = 0; classIndex < ClassCount; classIndex++)
                {
                    probabilities[classIndex] += tree.classProbabilities[probabilityOffset + classIndex];
                }
            }

            var sum = 0f;
            for (var classIndex = 0; classIndex < ClassCount; classIndex++)
            {
                probabilities[classIndex] /= model.trees.Length;
                sum += probabilities[classIndex];
            }

            var bestIndex = 0;
            for (var classIndex = 0; classIndex < ClassCount; classIndex++)
            {
                probabilities[classIndex] = sum > 0f ? probabilities[classIndex] / sum : 0f;
                if (probabilities[classIndex] > probabilities[bestIndex])
                {
                    bestIndex = classIndex;
                }
            }

            return new BiomePrediction
            {
                predictedBiome = model.classNames[bestIndex],
                confidence = probabilities[bestIndex],
                classProbabilities = probabilities
            };
        }

        private bool EnsureModelLoaded()
        {
            if (model != null)
            {
                return true;
            }

            var modelAsset = Resources.Load<TextAsset>(ModelResourcePath);
            if (modelAsset == null)
            {
                Debug.LogError($"[QuantumVerse ML] Random Forest model missing at Resources/{ModelResourcePath}.json.");
                return false;
            }

            model = JsonUtility.FromJson<ForestModel>(modelAsset.text);
            if (model?.trees == null || model.trees.Length == 0 ||
                model.classNames == null || model.classNames.Length != ClassCount)
            {
                Debug.LogError("[QuantumVerse ML] Random Forest model data is invalid.");
                model = null;
                return false;
            }

            Debug.Log($"[QuantumVerse ML] Loaded real {model.modelType} with {model.trees.Length} trained trees.");
            return true;
        }
    }
}
