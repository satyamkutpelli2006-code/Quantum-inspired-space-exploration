using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuantumVerse.Quantum
{
    [Serializable]
    public class QuantumStateEntry
    {
        public QuantumStateDefinition Definition;
        [Range(0f, 1f)] public float Probability;

        public QuantumStateEntry(QuantumStateDefinition def, float probability)
        {
            Definition = def;
            Probability = probability;
        }
    }

    /// <summary>
    /// Represents the discrete quantum superposition state vector of an unobserved celestial body.
    /// Manages probability amplitudes, Bayesian observation updates, entropy, and stochastic wave-function collapse.
    /// </summary>
    [Serializable]
    public class SuperpositionState
    {
        [SerializeField] private List<QuantumStateEntry> _entries = new List<QuantumStateEntry>();
        [SerializeField] private bool _isCollapsed = false;
        [SerializeField] private string _collapsedStateId = null;

        public IReadOnlyList<QuantumStateEntry> Entries => _entries;
        public bool IsCollapsed => _isCollapsed;
        public string CollapsedStateId => _collapsedStateId;

        public SuperpositionState(IEnumerable<QuantumStateDefinition> definitions)
        {
            foreach (var def in definitions)
            {
                if (def == null) continue;
                _entries.Add(new QuantumStateEntry(def, Mathf.Max(0.0001f, def.BaseProbability)));
            }

            Normalize();
        }

        /// <summary>
        /// Normalizes probabilities so that their sum is strictly 1.0.
        /// </summary>
        public void Normalize()
        {
            if (_entries.Count == 0) return;

            float sum = 0f;
            for (int i = 0; i < _entries.Count; i++)
            {
                _entries[i].Probability = Mathf.Max(0.00001f, _entries[i].Probability);
                sum += _entries[i].Probability;
            }

            if (sum > 0.000001f)
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    _entries[i].Probability /= sum;
                }
            }
        }

        /// <summary>
        /// Calculates the Shannon / von Neumann information entropy:
        /// H = - Sum( P_i * log2(P_i) )
        /// Higher entropy = higher uncertainty/superposition dispersion.
        /// 0 entropy = fully collapsed eigenstate.
        /// </summary>
        public float CalculateEntropy()
        {
            if (_isCollapsed) return 0f;

            float entropy = 0f;
            for (int i = 0; i < _entries.Count; i++)
            {
                float p = _entries[i].Probability;
                if (p > 0.00001f)
                {
                    entropy -= p * Mathf.Log(p, 2f);
                }
            }
            return Mathf.Max(0f, entropy);
        }

        /// <summary>
        /// Applies an observational measurement operator, shifting state probabilities based on sensor affinities.
        /// </summary>
        public void ApplyObservation(ObservationModifier observation)
        {
            if (_isCollapsed || observation == null) return;

            float strength = observation.ObservationStrength;

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                float affinity = observation.GetAffinity(entry.Definition.StateId);

                // Exponential weighting: P'_i = P_i * (affinity ^ strength)
                float multiplier = Mathf.Pow(affinity, strength);
                entry.Probability *= multiplier;
            }

            Normalize();
        }

        /// <summary>
        /// Performs quantum state collapse using weighted probabilistic sampling (roulette wheel).
        /// Deterministically selects based on seed and state probabilities.
        /// </summary>
        public QuantumStateDefinition Collapse(int seed)
        {
            if (_isCollapsed && !string.IsNullOrEmpty(_collapsedStateId))
            {
                return GetEntryById(_collapsedStateId)?.Definition;
            }

            Normalize();

            System.Random prng = new System.Random(seed);
            float roll = (float)prng.NextDouble(); // [0.0, 1.0)
            float cumulative = 0f;
            QuantumStateDefinition chosen = _entries[0].Definition;

            for (int i = 0; i < _entries.Count; i++)
            {
                cumulative += _entries[i].Probability;
                if (roll <= cumulative || i == _entries.Count - 1)
                {
                    chosen = _entries[i].Definition;
                    break;
                }
            }

            // Lock wave-function: chosen state = 1.0, others = 0.0
            _isCollapsed = true;
            _collapsedStateId = chosen.StateId;

            for (int i = 0; i < _entries.Count; i++)
            {
                _entries[i].Probability = (_entries[i].Definition == chosen) ? 1.0f : 0.0f;
            }

            return chosen;
        }

        public void ForceRestore(bool isCollapsed, string collapsedId, Dictionary<string, float> probabilities)
        {
            _isCollapsed = isCollapsed;
            _collapsedStateId = isCollapsed ? collapsedId : null;

            if (probabilities != null)
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    var entry = _entries[i];
                    if (probabilities.TryGetValue(entry.Definition.StateId, out float p))
                    {
                        entry.Probability = p;
                    }
                }
            }

            if (!_isCollapsed)
            {
                Normalize();
            }
            else
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    _entries[i].Probability = string.Equals(_entries[i].Definition.StateId, collapsedId, StringComparison.OrdinalIgnoreCase) ? 1.0f : 0.0f;
                }
            }
        }

        public QuantumStateEntry GetEntryById(string stateId)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].Definition.StateId, stateId, StringComparison.OrdinalIgnoreCase))
                {
                    return _entries[i];
                }
            }
            return null;
        }

        public float GetProbability(string stateId)
        {
            var entry = GetEntryById(stateId);
            return entry != null ? entry.Probability : 0f;
        }
    }
}
