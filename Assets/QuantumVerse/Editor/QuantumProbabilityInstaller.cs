#if UNITY_EDITOR
using System.IO;
using QuantumVerse.Gameplay;
using QuantumVerse.Quantum;
using QuantumVerse.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumVerse.EditorTools
{
    [InitializeOnLoad]
    public static class QuantumProbabilityInstaller
    {
        private const string ScenePath = "Assets/Scenes/QuantumVerse_Main.unity";

        static QuantumProbabilityInstaller()
        {
            EditorApplication.delayCall += TryInstallIntoActiveScene;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("QuantumVerse/Install Quantum Probability Checkpoint")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[QuantumVerse Quantum] Stop Play Mode before installing this checkpoint.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[QuantumVerse Quantum] QuantumVerse_Main scene was not found.");
                return;
            }

            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
            {
                if (activeScene.isDirty)
                {
                    Debug.LogWarning("[QuantumVerse Quantum] Save the current scene before installing this checkpoint.");
                    return;
                }
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            InstallAndSave();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += TryInstallIntoActiveScene;
            }
        }

        private static void TryInstallIntoActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(ScenePath) ||
                SceneManager.GetActiveScene().path != ScenePath)
            {
                return;
            }
            InstallAndSave();
        }

        private static void InstallAndSave()
        {
            if (!InstallIntoOpenScene())
            {
                return;
            }

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[QuantumVerse Quantum] Random Forest evidence → quantum probabilities → entropy → HUD checkpoint installed.");
        }

        public static bool InstallIntoOpenScene()
        {
            var scanner = Object.FindFirstObjectByType<PlanetScannerController>();
            var survivalHud = Object.FindFirstObjectByType<SurvivalHUD>();
            if (scanner == null || survivalHud == null)
            {
                Debug.LogError("[QuantumVerse Quantum] Install failed: existing scanner or Survival HUD Canvas was not found.");
                return false;
            }

            var changed = false;
            var state = Object.FindFirstObjectByType<QuantumProbabilityState>();
            if (state == null)
            {
                state = new GameObject("Quantum Probability State").AddComponent<QuantumProbabilityState>();
                changed = true;
            }
            state.Configure(scanner);

            var hud = Object.FindFirstObjectByType<QuantumStateHUD>();
            if (hud == null)
            {
                BuildQuantumHud(survivalHud.transform.root, state);
                changed = true;
            }
            else
            {
                hud.Configure(state, hud.GetComponentInChildren<UnityEngine.UI.Text>());
            }

            var panel = GameObject.Find("Quantum State Panel");
            var panelRect = panel == null ? null : panel.GetComponent<RectTransform>();
            if (panelRect != null)
            {
                panelRect.sizeDelta = new Vector2(335f, 255f);
                panelRect.anchoredPosition = new Vector2(-18f, 18f);
                changed = true;
            }

            var stateTextObj = GameObject.Find("Quantum State Readout");
            var stateText = stateTextObj == null ? null : stateTextObj.GetComponent<UnityEngine.UI.Text>();
            if (stateText != null && stateText.fontSize != 12)
            {
                stateText.fontSize = 12;
                changed = true;
            }

            if (!ValidateProbabilityPipeline(scanner, state))
            {
                Debug.LogError("[QuantumVerse Quantum] Probability/entropy validation failed; scene was not saved.");
                return false;
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            return changed;
        }

        private static bool ValidateProbabilityPipeline(PlanetScannerController scanner, QuantumProbabilityState state)
        {
            state.ResetToInitialState();
            var initialEntropy = state.EntropyBits;

            // Run the real scanner path so this verifies the ScanCompleted event wiring,
            // not merely the probability-update method in isolation.
            if (!scanner.RunFullPlanetScan())
            {
                return false;
            }
            if (state.ObservationsApplied != 1)
            {
                return false;
            }

            var updatedEntropy = state.EntropyBits;
            var probabilitySum = state.ProbabilitySum();
            var distributionBeforeCollapse = new float[4];
            for (var index = 0; index < 4; index++) distributionBeforeCollapse[index] = state.Probability(index);

            var firstCollapseSucceeded = state.TryCollapse();
            var selectedBiome = state.CollapsedBiome;
            var secondCollapseRejected = !state.TryCollapse();
            var collapseDistributionUnchanged = true;
            for (var index = 0; index < 4; index++)
            {
                collapseDistributionUnchanged &=
                    Mathf.Abs(state.CollapseProbability(index) - distributionBeforeCollapse[index]) <= 0.000001f;
            }

            var valid = Mathf.Abs(probabilitySum - 1f) <= 0.00001f &&
                        Mathf.Abs(updatedEntropy - initialEntropy) > 0.00001f &&
                        firstCollapseSucceeded && state.IsCollapsed &&
                        !string.IsNullOrEmpty(selectedBiome) && secondCollapseRejected &&
                        state.CollapsedBiome == selectedBiome && collapseDistributionUnchanged;

            Debug.Log($"[QuantumVerse Quantum] Validation: initial entropy={initialEntropy:0.000} bits, " +
                      $"updated entropy={updatedEntropy:0.000} bits, probability sum={probabilitySum:0.000000}, " +
                      $"one-time collapse={selectedBiome}, repeated collapse rejected={secondCollapseRejected}.");

            // Keep the saved scene and every new Play session at the requested 35/25/20/20 prior.
            state.ResetToInitialState();
            return valid;
        }

        private static void BuildQuantumHud(Transform canvasRoot, QuantumProbabilityState state)
        {
            var panelObject = new GameObject("Quantum State Panel", typeof(RectTransform));
            panelObject.transform.SetParent(canvasRoot, false);
            var panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 0f);
            panelRect.anchorMax = new Vector2(1f, 0f);
            panelRect.pivot = new Vector2(1f, 0f);
            panelRect.anchoredPosition = new Vector2(-18f, 18f);
            panelRect.sizeDelta = new Vector2(335f, 255f);

            var background = panelObject.AddComponent<UnityEngine.UI.Image>();
            background.color = new Color(0.025f, 0.015f, 0.055f, 0.92f);
            background.raycastTarget = false;

            var accentObject = new GameObject("Quantum Accent", typeof(RectTransform));
            accentObject.transform.SetParent(panelObject.transform, false);
            var accentRect = accentObject.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(4f, 0f);
            var accent = accentObject.AddComponent<UnityEngine.UI.Image>();
            accent.color = new Color(0.72f, 0.30f, 1f, 1f);
            accent.raycastTarget = false;

            var textObject = new GameObject("Quantum State Readout", typeof(RectTransform));
            textObject.transform.SetParent(panelObject.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(14f, 10f);
            textRect.offsetMax = new Vector2(-10f, -10f);

            var text = textObject.AddComponent<UnityEngine.UI.Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 12;
            text.alignment = TextAnchor.UpperLeft;
            text.color = new Color(0.93f, 0.90f, 1f, 1f);
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var hud = panelObject.AddComponent<QuantumStateHUD>();
            hud.Configure(state, text);
        }
    }
}
#endif
