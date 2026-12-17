using System;
using UnityEngine;
using QuantumVerse.Planets;
using QuantumVerse.Quantum;

namespace QuantumVerse.Exploration
{
    /// <summary>
    /// Player sensor suite for scanning celestial bodies, modulating their quantum superposition,
    /// and executing the wave-function collapse command.
    /// </summary>
    public class PlanetScanner : MonoBehaviour
    {
        [Header("Targeting & Range")]
        [SerializeField] private float _sensorRange = 300f;
        [SerializeField] private float _scanDuration = 2.0f;

        [Header("State")]
        [SerializeField] private PlanetInstance _currentTarget;
        [SerializeField] private float _scanProgress = 0f;
        [SerializeField] private int _scanTypeIndex = 0;

        private ISpacecraftInput _input;
        private readonly ObservationType[] _availableScans = new[]
        {
            ObservationType.SpectralSpectrometry,
            ObservationType.ThermalImaging,
            ObservationType.BiosignatureAnalysis,
            ObservationType.GravitationalDensity
        };

        public PlanetInstance CurrentTarget => _currentTarget;
        public float ScanProgress => _scanProgress;
        public bool HasTarget => _currentTarget != null;
        public ObservationType CurrentScanType => _availableScans[_scanTypeIndex % _availableScans.Length];

        public event Action<PlanetInstance> OnTargetAcquired;
        public event Action OnTargetLost;
        public event Action<ObservationModifier> OnObservationCompleted;
        public event Action<QuantumStateDefinition> OnStateCollapsed;

        private void Awake()
        {
            _input = GetComponent<ISpacecraftInput>() ?? GetComponentInParent<ISpacecraftInput>();
        }

        private void Update()
        {
            AcquireTarget();
            ProcessScanning();
            ProcessCollapseInput();
        }

        private void AcquireTarget()
        {
            PlanetInstance nearest = null;
            float closestDist = _sensorRange;

            PlanetInstance[] planets = FindObjectsByType<PlanetInstance>(FindObjectsSortMode.None);
            Vector3 origin = transform.position;

            for (int i = 0; i < planets.Length; i++)
            {
                var planet = planets[i];
                float dist = Vector3.Distance(origin, planet.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    nearest = planet;
                }
            }

            if (nearest != _currentTarget)
            {
                _currentTarget = nearest;
                _scanProgress = 0f;
                if (_currentTarget != null)
                {
                    OnTargetAcquired?.Invoke(_currentTarget);
                }
                else
                {
                    OnTargetLost?.Invoke();
                }
            }
        }

        private void ProcessScanning()
        {
            if (_currentTarget == null || _currentTarget.QuantumController.IsCollapsed)
            {
                _scanProgress = 0f;
                return;
            }

            bool isScanning = _input != null && _input.IsScanning;

            if (isScanning)
            {
                _scanProgress += Time.deltaTime / _scanDuration;
                if (_scanProgress >= 1.0f)
                {
                    ExecuteObservation();
                    _scanProgress = 0f;
                    _scanTypeIndex = (_scanTypeIndex + 1) % _availableScans.Length;
                }
            }
            else
            {
                _scanProgress = Mathf.MoveTowards(_scanProgress, 0f, Time.deltaTime * 1.5f);
            }
        }

        private void ExecuteObservation()
        {
            if (_currentTarget == null) return;

            ObservationType type = CurrentScanType;
            string msg = $"Sensor analysis: {type} completed. Wave-function amplitudes shifted.";
            ObservationModifier modifier = new ObservationModifier(type, 0.45f, msg);

            _currentTarget.QuantumController.ApplyObservation(modifier);
            OnObservationCompleted?.Invoke(modifier);
        }

        private void ProcessCollapseInput()
        {
            if (_input == null || !_input.TriggerCollapse || _currentTarget == null) return;

            if (!_currentTarget.QuantumController.IsCollapsed)
            {
                int seed = _currentTarget.Seed;
                QuantumStateDefinition collapsed = _currentTarget.QuantumController.TriggerCollapse(seed);
                OnStateCollapsed?.Invoke(collapsed);
            }
        }
    }
}
