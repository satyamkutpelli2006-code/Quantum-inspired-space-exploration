using UnityEngine;

namespace QuantumVerse.ML
{
    public sealed class PlanetSensorProfile : MonoBehaviour
    {
        [Header("Normalized Planet Observations (0-1)")]
        [SerializeField] private BiomeFeatureVector observations = new BiomeFeatureVector
        {
            temperature = 0.58f,
            gravity = 0.48f,
            radiation = 0.20f,
            spectralSignature = 0.85f,
            biosignature = 0.92f,
            atmosphericDensity = 0.82f,
            waterLevel = 0.62f,
            vegetationDensity = 0.92f
        };

        public BiomeFeatureVector CaptureObservations()
        {
            return observations;
        }
    }
}
