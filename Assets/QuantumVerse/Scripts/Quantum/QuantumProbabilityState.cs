using System;
using QuantumVerse.Gameplay;
using QuantumVerse.ML;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuantumVerse.Quantum
{
    public sealed class QuantumProbabilityState : MonoBehaviour
    {
        private const int BiomeCount = 4;
        private static readonly float[] InitialDistribution = { 0.35f, 0.25f, 0.20f, 0.20f };
        private static readonly string[] BiomeNames = { "FOREST", "FROZEN", "OCEAN", "VOLCANIC" };

        [Header("Observation Source")]
        [SerializeField] private PlanetScannerController scanner;

        [Header("Evidence Update")]
        [Tooltip("Keeps non-leading possibilities alive until a later collapse checkpoint.")]
        [SerializeField, Range(0.001f, 0.25f)] private float minimumEvidenceLikelihood = 0.02f;

        [Header("Current Quantum-Inspired State")]
        [SerializeField] private float[] probabilities = new float[BiomeCount];
        [SerializeField] private float entropyBits;
        [SerializeField] private float previousEntropyBits;
        [SerializeField] private int observationsApplied;

        [Header("Collapse State")]
        [SerializeField] private bool isCollapsed;
        [SerializeField] private string collapsedBiome = string.Empty;
        [SerializeField] private float[] collapseProbabilities = new float[BiomeCount];
        [SerializeField] private float collapseRoll = -1f;

        public event Action StateChanged;

        public float EntropyBits => entropyBits;
        public float PreviousEntropyBits => previousEntropyBits;
        public float EntropyChange => entropyBits - previousEntropyBits;
        public int ObservationsApplied => observationsApplied;
        public bool IsCollapsed => isCollapsed;
        public string CollapsedBiome => collapsedBiome;
        public float Probability(int index) => index >= 0 && index < probabilities.Length ? probabilities[index] : 0f;
        public float CollapseProbability(int index) => index >= 0 && index < collapseProbabilities.Length
            ? collapseProbabilities[index]
            : 0f;

        public void Configure(PlanetScannerController targetScanner)
        {
            if (scanner != null)
            {
                scanner.ScanCompleted -= OnScanCompleted;
            }

            scanner = targetScanner;
            if (isActiveAndEnabled && scanner != null)
            {
                scanner.ScanCompleted -= OnScanCompleted;
                scanner.ScanCompleted += OnScanCompleted;
            }
        }

        private void Awake()
        {
            ResetToInitialState();
            if (scanner == null)
            {
                scanner = FindFirstObjectByType<PlanetScannerController>();
            }
        }

        private void OnEnable()
        {
            if (scanner == null)
            {
                scanner = FindFirstObjectByType<PlanetScannerController>();
            }
            if (scanner != null)
            {
                scanner.ScanCompleted -= OnScanCompleted;
                scanner.ScanCompleted += OnScanCompleted;
            }
        }

        private void OnDisable()
        {
            if (scanner != null)
            {
                scanner.ScanCompleted -= OnScanCompleted;
            }
        }

        private void Update()
        {
            bool wantsCollapse = false;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.cKey.wasPressedThisFrame)
                {
                    wantsCollapse = true;
                }
                else if (Keyboard.current.rKey.wasPressedThisFrame && FindFirstObjectByType<QuantumVerse.Gameplay.PlayerWeapon>() == null)
                {
                    wantsCollapse = true;
                }
            }
            try
            {
                if (Input.GetKeyDown(KeyCode.C)) wantsCollapse = true;
            }
            catch { }

            if (wantsCollapse)
            {
                TryCollapse();
            }
        }

        private void OnScanCompleted(BiomePrediction prediction)
        {
            ApplyObservationEvidence(prediction);
        }

        public void ResetToInitialState()
        {
            if (probabilities == null || probabilities.Length != BiomeCount)
            {
                probabilities = new float[BiomeCount];
            }

            Array.Copy(InitialDistribution, probabilities, BiomeCount);
            entropyBits = CalculateShannonEntropy(probabilities);
            previousEntropyBits = entropyBits;
            observationsApplied = 0;
            isCollapsed = false;
            collapsedBiome = string.Empty;
            collapseRoll = -1f;
            if (collapseProbabilities == null || collapseProbabilities.Length != BiomeCount)
            {
                collapseProbabilities = new float[BiomeCount];
            }
            Array.Clear(collapseProbabilities, 0, collapseProbabilities.Length);
            StateChanged?.Invoke();
        }

        public bool ApplyObservationEvidence(BiomePrediction prediction)
        {
            if (isCollapsed)
            {
                Debug.Log("[QuantumVerse Quantum] Observation ignored because this planet state is already collapsed.");
                return false;
            }

            if (prediction?.classProbabilities == null || prediction.classProbabilities.Length != BiomeCount)
            {
                Debug.LogError("[QuantumVerse Quantum] Cannot update state: Random Forest evidence is invalid.");
                return false;
            }

            previousEntropyBits = entropyBits;
            var normalizer = 0f;
            for (var index = 0; index < BiomeCount; index++)
            {
                // A bounded likelihood prevents a confident observation from becoming the
                // final collapse. The Random Forest remains the evidence source, while this
                // component owns and updates only the uncertainty distribution.
                var evidenceLikelihood = minimumEvidenceLikelihood +
                                         (1f - minimumEvidenceLikelihood) *
                                         Mathf.Clamp01(prediction.classProbabilities[index]);
                probabilities[index] *= evidenceLikelihood;
                normalizer += probabilities[index];
            }

            if (normalizer <= Mathf.Epsilon)
            {
                Debug.LogError("[QuantumVerse Quantum] Evidence normalization failed; restoring the initial state.");
                ResetToInitialState();
                return false;
            }

            for (var index = 0; index < BiomeCount; index++)
            {
                probabilities[index] /= normalizer;
            }

            // Correct the final element for floating-point accumulation so the stored total is 1.
            var firstThree = probabilities[0] + probabilities[1] + probabilities[2];
            probabilities[3] = Mathf.Max(0f, 1f - firstThree);
            entropyBits = CalculateShannonEntropy(probabilities);
            observationsApplied++;
            StateChanged?.Invoke();

            Debug.Log($"[QuantumVerse Quantum] Observation {observationsApplied} updated state. " +
                      $"Probability sum={ProbabilitySum():0.000000}, entropy={entropyBits:0.000} bits.");
            return true;
        }

        public bool TryCollapse()
        {
            if (isCollapsed)
            {
                Debug.Log("[QuantumVerse Quantum] Repeated collapse ignored; the collapsed biome is locked.");
                return false;
            }
            if (scanner != null && scanner.IsOffline)
            {
                Debug.Log("[QuantumVerse Quantum] Collapse unavailable after player death.");
                return false;
            }

            NormalizeCurrentDistribution();
            Array.Copy(probabilities, collapseProbabilities, BiomeCount);

            collapseRoll = UnityEngine.Random.value;
            var cumulativeProbability = 0f;
            var selectedIndex = BiomeCount - 1;
            for (var index = 0; index < BiomeCount; index++)
            {
                cumulativeProbability += collapseProbabilities[index];
                if (collapseRoll <= cumulativeProbability)
                {
                    selectedIndex = index;
                    break;
                }
            }

            collapsedBiome = BiomeNames[selectedIndex];
            isCollapsed = true;
            StateChanged?.Invoke();
            Debug.Log($"[QuantumVerse Quantum] Quantum-inspired collapse selected {collapsedBiome} " +
                      $"from roll {collapseRoll:0.000000} using the current normalized distribution.");
            return true;
        }

        public float ProbabilitySum()
        {
            var sum = 0f;
            for (var index = 0; index < BiomeCount; index++) sum += probabilities[index];
            return sum;
        }

        private void NormalizeCurrentDistribution()
        {
            var total = ProbabilitySum();
            if (total <= Mathf.Epsilon)
            {
                Array.Copy(InitialDistribution, probabilities, BiomeCount);
                total = 1f;
            }

            for (var index = 0; index < BiomeCount; index++)
            {
                probabilities[index] = Mathf.Max(0f, probabilities[index] / total);
            }
            probabilities[3] = Mathf.Max(0f, 1f - probabilities[0] - probabilities[1] - probabilities[2]);
            entropyBits = CalculateShannonEntropy(probabilities);
        }

        private static float CalculateShannonEntropy(float[] distribution)
        {
            var entropy = 0f;
            foreach (var probability in distribution)
            {
                if (probability > 0f)
                {
                    entropy -= probability * Mathf.Log(probability, 2f);
                }
            }
            return entropy;
        }
    }
}
