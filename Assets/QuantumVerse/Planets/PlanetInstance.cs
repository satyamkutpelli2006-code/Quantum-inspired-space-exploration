using System;
using System.Collections.Generic;
using UnityEngine;
using QuantumVerse.Core.EventChannels;
using QuantumVerse.Quantum;
using QuantumVerse.ProcGen;

namespace QuantumVerse.Planets
{
    /// <summary>
    /// Represents an explorable planetary body in space.
    /// Bridges the QuantumStateController with procedural generation and discovery triggers.
    /// </summary>
    [RequireComponent(typeof(QuantumStateController))]
    public class PlanetInstance : MonoBehaviour
    {
        [Header("Identity & Seed")]
        [SerializeField] private string _planetId = "PL-7701";
        [SerializeField] private string _planetName = "Kepler-Superposition-Prime";
        [SerializeField] private int _seed = 42069;
        [SerializeField] private float _radius = 25f;
        [SerializeField] private float _discoveryRadius = 150f;

        [Header("State Status")]
        [SerializeField] private bool _isDiscovered = false;

        private QuantumStateController _quantumController;
        private IPlanetEnvironmentGenerator _procGen;
        private PlanetVisualizer _visualizer;

        public string PlanetId => _planetId;
        public string PlanetName => _planetName;
        public int Seed => _seed;
        public float Radius => _radius;
        public float DiscoveryRadius => _discoveryRadius;
        public bool IsDiscovered => _isDiscovered;
        public QuantumStateController QuantumController => _quantumController;

        public event Action<PlanetInstance> OnPlanetDiscovered;
        public event Action<PlanetInstance, QuantumStateDefinition> OnEnvironmentGenerated;

        private void Awake()
        {
            _quantumController = GetComponent<QuantumStateController>();
            _procGen = GetComponent<IPlanetEnvironmentGenerator>() ?? gameObject.AddComponent<ProceduralPlanetMeshGenerator>();
            _visualizer = GetComponent<PlanetVisualizer>() ?? gameObject.AddComponent<PlanetVisualizer>();
        }

        private void Start()
        {
            if (_quantumController != null)
            {
                _quantumController.OnStateCollapsed += HandleStateCollapsed;
            }
        }

        private void OnDestroy()
        {
            if (_quantumController != null)
            {
                _quantumController.OnStateCollapsed -= HandleStateCollapsed;
            }
        }

        public void CheckDiscovery(Vector3 observerPosition)
        {
            if (_isDiscovered) return;

            float dist = Vector3.Distance(transform.position, observerPosition);
            if (dist <= _discoveryRadius)
            {
                MarkDiscovered();
            }
        }

        public void MarkDiscovered()
        {
            if (_isDiscovered) return;
            _isDiscovered = true;
            OnPlanetDiscovered?.Invoke(this);
        }

        private void HandleStateCollapsed(QuantumStateDefinition chosenState)
        {
            if (chosenState == null) return;
            _procGen.GenerateEnvironment(gameObject, chosenState, _seed, _radius);
            OnEnvironmentGenerated?.Invoke(this, chosenState);
        }

        public void ApplySavedState(bool isDiscovered, int seed, bool isCollapsed, string collapsedStateId, Dictionary<string, float> probabilities)
        {
            _isDiscovered = isDiscovered;
            _seed = seed;

            if (_quantumController != null)
            {
                _quantumController.RestoreState(isCollapsed, collapsedStateId, probabilities);
                if (isCollapsed && _quantumController.CollapsedState != null)
                {
                    HandleStateCollapsed(_quantumController.CollapsedState);
                }
            }

            if (_isDiscovered)
            {
                OnPlanetDiscovered?.Invoke(this);
            }
        }
    }
}
