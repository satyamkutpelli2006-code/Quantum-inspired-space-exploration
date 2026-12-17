using System;
using UnityEngine;

namespace QuantumVerse.ML
{
    [Serializable]
    public struct BiomeFeatureVector
    {
        [Range(0f, 1f)] public float temperature;
        [Range(0f, 1f)] public float gravity;
        [Range(0f, 1f)] public float radiation;
        [Range(0f, 1f)] public float spectralSignature;
        [Range(0f, 1f)] public float biosignature;
        [Range(0f, 1f)] public float atmosphericDensity;
        [Range(0f, 1f)] public float waterLevel;
        [Range(0f, 1f)] public float vegetationDensity;

        public float[] ToArray()
        {
            return new[]
            {
                temperature, gravity, radiation, spectralSignature,
                biosignature, atmosphericDensity, waterLevel, vegetationDensity
            };
        }
    }

    [Serializable]
    public sealed class BiomePrediction
    {
        public string predictedBiome;
        public float confidence;
        public float[] classProbabilities;

        public float Probability(int index)
        {
            return classProbabilities != null && index >= 0 && index < classProbabilities.Length
                ? classProbabilities[index]
                : 0f;
        }
    }
}
