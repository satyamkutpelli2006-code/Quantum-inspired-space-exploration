using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuantumVerse.Quantum
{
    /// <summary>
    /// Component attached to celestial bodies that holds and modulates their quantum superposition state.
    /// Manages observation responses, entropy tracking, and wave-function collapse.
    /// </summary>
    [DisallowMultipleComponent]
    public class QuantumStateController : MonoBehaviour, IQuantumObservable
    {
        [Header("Entity Identity")]
        [SerializeField] private string _entityId = "Planet_Alpha";

        [Header("State Definitions")]
        [SerializeField] private List<QuantumStateDefinition> _initialStates = new List<QuantumStateDefinition>();

        [Header("Runtime State")]
        [SerializeField] private SuperpositionState _state;
        [SerializeField] private QuantumStateDefinition _collapsedState;

        public string EntityId => _entityId;
        public SuperpositionState State => _state;
        public bool IsCollapsed => _state != null && _state.IsCollapsed;
        public QuantumStateDefinition CollapsedState => _collapsedState;
        public float CurrentEntropy => _state != null ? _state.CalculateEntropy() : 0f;

        public event Action<ObservationModifier> OnObservationProcessed;
        public event Action<QuantumStateDefinition> OnStateCollapsed;

        private void Awake()
        {
            InitializeState();
        }

        public void InitializeWithStates(string entityId, List<QuantumStateDefinition> states)
        {
            _entityId = entityId;
            _initialStates = states;
            InitializeState();
        }

        private void InitializeState()
        {
            if (_state != null && _state.Entries.Count > 0) return;

            if (_initialStates == null || _initialStates.Count == 0)
            {
                _initialStates = CreateDefaultStates();
            }

            _state = new SuperpositionState(_initialStates);
        }

        private List<QuantumStateDefinition> CreateDefaultStates()
        {
            var list = new List<QuantumStateDefinition>();

            var forest = ScriptableObject.CreateInstance<QuantumStateDefinition>();
            forest.Initialize("forest", "Verdant Forest", 0.35f,
                new Color(0.15f, 0.75f, 0.25f), new Color(0.2f, 0.8f, 0.4f, 0.3f),
                new Color(0.1f, 0.3f, 0.1f), new Color(0.4f, 0.8f, 0.2f),
                0.6f, 1.8f, false);
            list.Add(forest);

            var frozen = ScriptableObject.CreateInstance<QuantumStateDefinition>();
            frozen.Initialize("frozen", "Glacial Frozen", 0.25f,
                new Color(0.5f, 0.85f, 1f), new Color(0.7f, 0.9f, 1f, 0.4f),
                new Color(0.3f, 0.5f, 0.8f), new Color(0.9f, 0.95f, 1.0f),
                0.8f, 2.5f, false);
            list.Add(frozen);

            var ocean = ScriptableObject.CreateInstance<QuantumStateDefinition>();
            ocean.Initialize("ocean", "Pelagic Ocean", 0.20f,
                new Color(0.1f, 0.4f, 0.9f), new Color(0.3f, 0.6f, 1f, 0.5f),
                new Color(0.05f, 0.15f, 0.4f), new Color(0.2f, 0.6f, 0.8f),
                0.25f, 1.0f, true);
            list.Add(ocean);

            var volcanic = ScriptableObject.CreateInstance<QuantumStateDefinition>();
            volcanic.Initialize("volcanic", "Tectonic Volcanic", 0.20f,
                new Color(0.95f, 0.3f, 0.1f), new Color(1f, 0.4f, 0.1f, 0.5f),
                new Color(0.15f, 0.1f, 0.1f), new Color(0.9f, 0.35f, 0.05f),
                1.1f, 3.0f, false);
            list.Add(volcanic);

            return list;
        }

        public void ApplyObservation(ObservationModifier observation)
        {
            if (IsCollapsed || observation == null) return;

            _state.ApplyObservation(observation);
            OnObservationProcessed?.Invoke(observation);
        }

        public QuantumStateDefinition TriggerCollapse(int seed)
        {
            if (IsCollapsed) return _collapsedState;

            _collapsedState = _state.Collapse(seed);
            OnStateCollapsed?.Invoke(_collapsedState);
            return _collapsedState;
        }

        public void RestoreState(bool isCollapsed, string collapsedStateId, Dictionary<string, float> probabilities)
        {
            InitializeState();

            _state.ForceRestore(isCollapsed, collapsedStateId, probabilities);

            if (isCollapsed && !string.IsNullOrEmpty(collapsedStateId))
            {
                var entry = _state.GetEntryById(collapsedStateId);
                _collapsedState = entry != null ? entry.Definition : null;
                if (_collapsedState != null)
                {
                    OnStateCollapsed?.Invoke(_collapsedState);
                }
            }
            else
            {
                _collapsedState = null;
            }
        }
    }
}
