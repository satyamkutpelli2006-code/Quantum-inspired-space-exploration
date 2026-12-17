#if UNITY_EDITOR
using System.IO;
using QuantumVerse.Gameplay;
using QuantumVerse.ML;
using QuantumVerse.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumVerse.EditorTools
{
    [InitializeOnLoad]
    public static class MLCheckpointInstaller
    {
        private const string ScenePath = "Assets/Scenes/QuantumVerse_Main.unity";

        static MLCheckpointInstaller()
        {
            EditorApplication.delayCall += TryInstallIntoActiveScene;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("QuantumVerse/Install Scanner and Random Forest")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[QuantumVerse ML] Stop Play Mode before installing the scanner checkpoint.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[QuantumVerse ML] QuantumVerse_Main scene was not found.");
                return;
            }

            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
            {
                if (activeScene.isDirty)
                {
                    Debug.LogWarning("[QuantumVerse ML] Save the current scene before installing the scanner checkpoint.");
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
            Debug.Log("[QuantumVerse ML] Scanner → 8 sensor features → real Random Forest → HUD checkpoint installed.");
        }

        public static bool InstallIntoOpenScene()
        {
            var player = GameObject.Find("Player");
            var survival = player == null ? null : player.GetComponent<PlayerSurvival>();
            var survivalHud = Object.FindFirstObjectByType<SurvivalHUD>();
            if (player == null || survival == null || survivalHud == null)
            {
                Debug.LogError("[QuantumVerse ML] Install failed: existing Player, PlayerSurvival, or SurvivalHUD was not found.");
                return false;
            }

            var changed = false;
            var profile = Object.FindFirstObjectByType<PlanetSensorProfile>();
            if (profile == null)
            {
                profile = new GameObject("Planet Sensor Profile").AddComponent<PlanetSensorProfile>();
                changed = true;
            }

            var classifier = Object.FindFirstObjectByType<RandomForestBiomeClassifier>();
            if (classifier == null)
            {
                classifier = new GameObject("Random Forest Classifier").AddComponent<RandomForestBiomeClassifier>();
                changed = true;
            }

            var scanner = player.GetComponent<PlanetScannerController>();
            if (scanner == null)
            {
                scanner = player.AddComponent<PlanetScannerController>();
                changed = true;
            }
            scanner.Configure(survival, profile, classifier);

            var scannerHud = Object.FindFirstObjectByType<ScannerHUD>();
            if (scannerHud == null)
            {
                BuildScannerHud(survivalHud.transform.root, scanner);
                changed = true;
            }
            else
            {
                var label = scannerHud.GetComponentInChildren<UnityEngine.UI.Text>();
                scannerHud.Configure(scanner, label);
            }

            if (!ValidatePipeline(scanner, classifier))
            {
                Debug.LogError("[QuantumVerse ML] Random Forest validation failed; the scene was not saved.");
                return false;
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            return changed;
        }

        private static bool ValidatePipeline(PlanetScannerController scanner, RandomForestBiomeClassifier classifier)
        {
            if (!scanner.RunFullPlanetScan())
            {
                return false;
            }

            var prediction = scanner.LastPrediction;
            if (prediction == null || prediction.classProbabilities == null || prediction.classProbabilities.Length != 4)
            {
                return false;
            }

            var sum = 0f;
            foreach (var probability in prediction.classProbabilities) sum += probability;
            if (Mathf.Abs(sum - 1f) > 0.001f || string.IsNullOrEmpty(prediction.predictedBiome))
            {
                return false;
            }

            Debug.Log($"[QuantumVerse ML] C# inference validation passed: {classifier.TreeCount} trees, " +
                      $"probability sum {sum:0.000}, scene profile → {prediction.predictedBiome}.");
            return true;
        }

        private static void BuildScannerHud(Transform canvasRoot, PlanetScannerController scanner)
        {
            var panelObject = new GameObject("ML Scanner Panel", typeof(RectTransform));
            panelObject.transform.SetParent(canvasRoot, false);
            var panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 1f);
            panelRect.anchorMax = new Vector2(1f, 1f);
            panelRect.pivot = new Vector2(1f, 1f);
            panelRect.anchoredPosition = new Vector2(-18f, -18f);
            panelRect.sizeDelta = new Vector2(335f, 385f);

            var background = panelObject.AddComponent<UnityEngine.UI.Image>();
            background.color = new Color(0.015f, 0.025f, 0.055f, 0.90f);
            background.raycastTarget = false;

            var accentObject = new GameObject("ML Accent", typeof(RectTransform));
            accentObject.transform.SetParent(panelObject.transform, false);
            var accentRect = accentObject.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(4f, 0f);
            var accent = accentObject.AddComponent<UnityEngine.UI.Image>();
            accent.color = new Color(0.12f, 0.85f, 1f, 1f);
            accent.raycastTarget = false;

            var textObject = new GameObject("ML Scanner Readout", typeof(RectTransform));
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
            text.color = new Color(0.88f, 0.96f, 1f, 1f);
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var hud = panelObject.AddComponent<ScannerHUD>();
            hud.Configure(scanner, text);
        }
    }
}
#endif
