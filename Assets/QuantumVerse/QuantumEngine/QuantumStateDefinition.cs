using UnityEngine;

namespace QuantumVerse.Quantum
{
    /// <summary>
    /// ScriptableObject defining an environmental eigenstate in the quantum superposition.
    /// Contains visual attributes, baseline probability, and procedural mesh configuration.
    /// </summary>
    [CreateAssetMenu(fileName = "NewQuantumState", menuName = "QuantumVerse/Quantum/State Definition")]
    public class QuantumStateDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _stateId = "state_id";
        [SerializeField] private string _displayName = "State Name";
        [TextArea(2, 4)]
        [SerializeField] private string _description = "Description of planetary conditions.";

        [Header("Quantum Prior")]
        [Range(0f, 1f)]
        [SerializeField] private float _baseProbability = 0.25f;

        [Header("Aesthetics")]
        [SerializeField] private Color _themeColor = Color.cyan;
        [SerializeField] private Color _atmosphereColor = new Color(0.2f, 0.6f, 1f, 0.4f);
        [SerializeField] private Color _surfaceLowColor = new Color(0.1f, 0.2f, 0.4f);
        [SerializeField] private Color _surfaceHighColor = new Color(0.8f, 0.9f, 1.0f);

        [Header("Procedural Topography")]
        [Range(0.01f, 2f)]
        [SerializeField] private float _elevationAmplitude = 0.5f;
        [Range(0.1f, 10f)]
        [SerializeField] private float _noiseFrequency = 1.5f;
        [Range(1, 6)]
        [SerializeField] private int _noiseOctaves = 4;
        [Range(0f, 1f)]
        [SerializeField] private float _waterLevel = 0.3f;
        [SerializeField] private bool _hasLiquidOcean = false;

        public string StateId => _stateId;
        public string DisplayName => _displayName;
        public string Description => _description;
        public float BaseProbability => _baseProbability;
        public Color ThemeColor => _themeColor;
        public Color AtmosphereColor => _atmosphereColor;
        public Color SurfaceLowColor => _surfaceLowColor;
        public Color SurfaceHighColor => _surfaceHighColor;
        public float ElevationAmplitude => _elevationAmplitude;
        public float NoiseFrequency => _noiseFrequency;
        public int NoiseOctaves => _noiseOctaves;
        public float WaterLevel => _waterLevel;
        public bool HasLiquidOcean => _hasLiquidOcean;

        public void Initialize(string id, string displayName, float baseProb, Color theme, Color atmos, Color low, Color high, float elevation, float freq, bool liquidOcean)
        {
            _stateId = id;
            _displayName = displayName;
            _baseProbability = baseProb;
            _themeColor = theme;
            _atmosphereColor = atmos;
            _surfaceLowColor = low;
            _surfaceHighColor = high;
            _elevationAmplitude = elevation;
            _noiseFrequency = freq;
            _hasLiquidOcean = liquidOcean;
        }
    }
}
