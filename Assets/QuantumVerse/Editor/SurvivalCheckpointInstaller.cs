#if UNITY_EDITOR
using System.IO;
using QuantumVerse.Gameplay;
using QuantumVerse.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumVerse.EditorTools
{
    public static class SurvivalCheckpointInstaller
    {
        private const string ScenePath = "Assets/Scenes/QuantumVerse_Main.unity";

        [MenuItem("QuantumVerse/Install Survival Checkpoint")]
        public static void InstallFromMenu()
        {
            TryInstall();
        }

        private static void TryInstall()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[QuantumVerse] Stop Play Mode before installing the survival checkpoint from the menu.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                return;
            }

            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
            {
                if (activeScene.isDirty)
                {
                    Debug.LogWarning("[QuantumVerse] Save the current scene, then choose QuantumVerse > Install Survival Checkpoint.");
                    return;
                }
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            if (InstallIntoOpenScene())
            {
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
                AssetDatabase.SaveAssets();
                Debug.Log("[QuantumVerse] Survival checkpoint installed: Health, Oxygen, Food, Energy, Safe Zone, Hazard Zone, and HUD.");
            }
        }

        public static bool InstallIntoOpenScene()
        {
            var changed = false;
            var player = GameObject.Find("Player");
            if (player == null)
            {
                Debug.LogError("[QuantumVerse] Survival install failed: Player was not found in QuantumVerse_Main.");
                return false;
            }

            var survival = player.GetComponent<PlayerSurvival>();
            if (survival == null)
            {
                survival = player.AddComponent<PlayerSurvival>();
                changed = true;
            }

            var landingPad = GameObject.Find("Landing Pad");
            if (landingPad != null)
            {
                var collider = landingPad.GetComponent<Collider>();
                if (collider != null && !collider.isTrigger)
                {
                    collider.isTrigger = true;
                    changed = true;
                }
                if (landingPad.GetComponent<SafeZone>() == null)
                {
                    landingPad.AddComponent<SafeZone>();
                    changed = true;
                }
            }

            var dangerousZone = GameObject.Find("Dangerous Zone");
            if (dangerousZone != null)
            {
                var collider = dangerousZone.GetComponent<Collider>();
                if (collider != null && !collider.isTrigger)
                {
                    collider.isTrigger = true;
                    changed = true;
                }
                if (dangerousZone.GetComponent<HazardZone>() == null)
                {
                    dangerousZone.AddComponent<HazardZone>();
                    changed = true;
                }
            }

            var existingHud = Object.FindFirstObjectByType<SurvivalHUD>();
            if (existingHud == null)
            {
                BuildHud(survival);
                changed = true;
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            return changed;
        }

        private static void BuildHud(PlayerSurvival survival)
        {
            var canvasObject = new GameObject("Survival HUD", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            var scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var panelObject = new GameObject("Survival Panel", typeof(RectTransform));
            panelObject.transform.SetParent(canvasObject.transform, false);
            var panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(18f, -18f);
            panelRect.sizeDelta = new Vector2(240f, 280f);

            var background = panelObject.AddComponent<UnityEngine.UI.Image>();
            background.color = new Color(0.015f, 0.025f, 0.055f, 0.88f);
            background.raycastTarget = false;

            var accentObject = new GameObject("Accent", typeof(RectTransform));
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

            var textObject = new GameObject("Survival Stats", typeof(RectTransform));
            textObject.transform.SetParent(panelObject.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(14f, 10f);
            textRect.offsetMax = new Vector2(-10f, -10f);

            var text = textObject.AddComponent<UnityEngine.UI.Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 13;
            text.fontStyle = FontStyle.Normal;
            text.alignment = TextAnchor.UpperLeft;
            text.color = new Color(0.88f, 0.96f, 1f, 1f);
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var hud = canvasObject.AddComponent<SurvivalHUD>();
            hud.Configure(survival, text);
        }
    }
}
#endif
