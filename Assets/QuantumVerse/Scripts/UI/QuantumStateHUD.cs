using QuantumVerse.Quantum;
using UnityEngine;

namespace QuantumVerse.UI
{
    public sealed class QuantumStateHUD : MonoBehaviour
    {
        [SerializeField] private QuantumProbabilityState quantumState;
        [SerializeField] private UnityEngine.UI.Text stateText;

        public void Configure(QuantumProbabilityState targetState, UnityEngine.UI.Text targetText)
        {
            quantumState = targetState;
            stateText = targetText;
        }

        private void Awake()
        {
            if (quantumState == null) quantumState = FindFirstObjectByType<QuantumProbabilityState>();
            if (stateText == null) stateText = GetComponentInChildren<UnityEngine.UI.Text>();
        }

        private void Update()
        {
            if (FindFirstObjectByType<QuantumVerseMasterHUD>() != null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas != null) canvas.gameObject.SetActive(false);
                else gameObject.SetActive(false);
                return;
            }

            if (quantumState == null || stateText == null)
            {
                return;
            }

            var updateStatus = quantumState.IsCollapsed
                ? "<color=#7CFFB2>MEASUREMENT COMPLETE — STATE LOCKED</color>"
                : quantumState.ObservationsApplied == 0
                ? "INITIAL SUPERPOSITION — PRESS [F] TO OBSERVE"
                : $"<color=#FFD166>OBSERVATION EVIDENCE APPLIED ×{quantumState.ObservationsApplied}</color>";
            var entropyDelta = quantumState.ObservationsApplied == 0
                ? string.Empty
                : $"\nENTROPY CHANGE: {quantumState.EntropyChange:+0.000;-0.000;0.000} bits";

            var forest = quantumState.IsCollapsed ? quantumState.CollapseProbability(0) : quantumState.Probability(0);
            var frozen = quantumState.IsCollapsed ? quantumState.CollapseProbability(1) : quantumState.Probability(1);
            var ocean = quantumState.IsCollapsed ? quantumState.CollapseProbability(2) : quantumState.Probability(2);
            var volcanic = quantumState.IsCollapsed ? quantumState.CollapseProbability(3) : quantumState.Probability(3);
            var collapseStatus = quantumState.IsCollapsed
                ? $"<b><color=#7CFFB2>STATE: COLLAPSED</color></b>\n<b>RESULT: {quantumState.CollapsedBiome}</b>\nFINAL DISTRIBUTION LOCKED"
                : "STATE: UNCERTAIN — NOT COLLAPSED\n<b>[R] COLLAPSE CURRENT STATE</b>";

            stateText.text =
                "<b><color=#C77DFF>QUANTUM STATE</color></b>\n" +
                $"{updateStatus}\n\n" +
                $"FOREST:   {forest:P1}\n" +
                $"FROZEN:   {frozen:P1}\n" +
                $"OCEAN:    {ocean:P1}\n" +
                $"VOLCANIC: {volcanic:P1}\n\n" +
                $"<b>ENTROPY: {quantumState.EntropyBits:0.000} bits</b>" + entropyDelta + "\n\n" +
                collapseStatus;
        }
    }
}
