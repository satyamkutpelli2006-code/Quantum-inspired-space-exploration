using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuantumVerse.Quantum
{
    public enum ObservationType
    {
        SpectralSpectrometry,   // Detects atmospheric gases & water vapor
        ThermalImaging,         // Detects geothermal / volcanic heat or cryosphere
        GravitationalDensity,   // Analyzes tectonic crustal density
        BiosignatureAnalysis    // Analyzes organic photosynthetic signatures
    }

    /// <summary>
    /// Represents a scanning sensor observation that applies quantum amplitude bias to environmental states.
    /// </summary>
    [Serializable]
    public class ObservationModifier
    {
        [SerializeField] private ObservationType _type;
        [SerializeField] private float _observationStrength = 0.25f;
        [SerializeField] private string _sensorTelemetryMessage;

        // Weights per state ID. Positive increases probability, negative decreases.
        private readonly Dictionary<string, float> _stateAffinity = new Dictionary<string, float>();

        public ObservationType Type => _type;
        public float ObservationStrength => _observationStrength;
        public string SensorTelemetryMessage => _sensorTelemetryMessage;

        public ObservationModifier(ObservationType type, float strength, string message)
        {
            _type = type;
            _observationStrength = Mathf.Clamp(strength, 0.05f, 1f);
            _sensorTelemetryMessage = message;
            BuildDefaultAffinities();
        }

        private void BuildDefaultAffinities()
        {
            switch (_type)
            {
                case ObservationType.SpectralSpectrometry:
                    // Strongly favors Ocean and Forest; strongly suppresses Volcanic/Frozen
                    _stateAffinity["ocean"] = 1.4f;
                    _stateAffinity["forest"] = 1.2f;
                    _stateAffinity["frozen"] = 0.8f;
                    _stateAffinity["volcanic"] = 0.6f;
                    break;
                case ObservationType.ThermalImaging:
                    // High thermal emission favors Volcanic; low thermal favors Frozen
                    _stateAffinity["volcanic"] = 1.6f;
                    _stateAffinity["ocean"] = 1.0f;
                    _stateAffinity["forest"] = 0.9f;
                    _stateAffinity["frozen"] = 0.5f;
                    break;
                case ObservationType.GravitationalDensity:
                    _stateAffinity["volcanic"] = 1.3f;
                    _stateAffinity["frozen"] = 1.1f;
                    _stateAffinity["forest"] = 1.0f;
                    _stateAffinity["ocean"] = 0.7f;
                    break;
                case ObservationType.BiosignatureAnalysis:
                    // Chlorophyll/hydrocarbon absorption strongly elevates Forest
                    _stateAffinity["forest"] = 1.8f;
                    _stateAffinity["ocean"] = 1.2f;
                    _stateAffinity["frozen"] = 0.4f;
                    _stateAffinity["volcanic"] = 0.3f;
                    break;
            }
        }

        public float GetAffinity(string stateId)
        {
            if (_stateAffinity.TryGetValue(stateId.ToLowerInvariant(), out float affinity))
            {
                return affinity;
            }
            return 1.0f; // Neutral
        }

        public void SetAffinity(string stateId, float factor)
        {
            _stateAffinity[stateId.ToLowerInvariant()] = factor;
        }
    }
}
