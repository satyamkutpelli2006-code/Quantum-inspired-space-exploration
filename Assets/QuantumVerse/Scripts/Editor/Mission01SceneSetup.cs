#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using QuantumVerse.Gameplay;
using QuantumVerse.UI;

namespace QuantumVerse.Editor
{
    public static class Mission01SceneSetup
    {
        [MenuItem("QuantumVerse/Setup Mission 01 Scene")]
        public static void SetupScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path != "Assets/Scenes/QuantumVerse_Main.unity")
            {
                activeScene = EditorSceneManager.OpenScene("Assets/Scenes/QuantumVerse_Main.unity");
            }

            Debug.Log("[QuantumVerse Setup] Configuring Mission 01: Alien Encounter and compact HUD in QuantumVerse_Main...");

            // 1. Configure Player
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var astronautVisual = player.GetComponent<AstronautVisualController>();
                if (astronautVisual == null)
                {
                    astronautVisual = player.AddComponent<AstronautVisualController>();
                }
                astronautVisual.EnsureVisualSetup();

                var weapon = player.GetComponent<PlayerWeapon>();
                if (weapon == null)
                {
                    weapon = player.AddComponent<PlayerWeapon>();
                }
                weapon.EnsureWeaponModel();

                var crosshair = player.GetComponent<CrosshairOverlay>();
                if (crosshair == null)
                {
                    player.AddComponent<CrosshairOverlay>();
                }

                EditorUtility.SetDirty(player);
            }

            // 2. Configure Hostile Alien Enemies in Kepler Superposition Prime
            var planet = GameObject.Find("PLANET - Kepler-Superposition-Prime");
            Transform envTransform = planet != null ? planet.transform.Find("Environment") : null;

            var hostilesRoot = GameObject.Find("Alien Hostiles");
            if (hostilesRoot == null)
            {
                hostilesRoot = new GameObject("Alien Hostiles");
                if (envTransform != null)
                {
                    hostilesRoot.transform.SetParent(envTransform, true);
                }
            }

            // Alien 1: Kepler Stalker
            var alien1Obj = GameObject.Find("Alien_01_Kepler_Stalker");
            if (alien1Obj == null)
            {
                alien1Obj = new GameObject("Alien_01_Kepler_Stalker");
                alien1Obj.transform.SetParent(hostilesRoot.transform, false);
                alien1Obj.transform.position = new Vector3(23f, 0.5f, 22f);
                alien1Obj.transform.rotation = Quaternion.Euler(0f, 220f, 0f);

                var alien1 = alien1Obj.AddComponent<AlienEnemy>();
                alien1.ConfigureAlien("Kepler Stalker", AlienVisuals.AlienModelType.Stalker, 55f, 7.5f, 15f);

                var vis1 = alien1Obj.GetComponentInChildren<AlienVisuals>();
                if (vis1 == null)
                {
                    var visObj = new GameObject("AlienVisuals");
                    visObj.transform.SetParent(alien1Obj.transform, false);
                    vis1 = visObj.AddComponent<AlienVisuals>();
                }
                vis1.Configure(AlienVisuals.AlienModelType.Stalker);
            }
            else
            {
                var alien1 = alien1Obj.GetComponent<AlienEnemy>();
                if (alien1 != null)
                {
                    alien1.ConfigureAlien("Kepler Stalker", AlienVisuals.AlienModelType.Stalker, 55f, 7.5f, 15f);
                }
                var vis1 = alien1Obj.GetComponentInChildren<AlienVisuals>();
                if (vis1 == null)
                {
                    var visObj = new GameObject("AlienVisuals");
                    visObj.transform.SetParent(alien1Obj.transform, false);
                    vis1 = visObj.AddComponent<AlienVisuals>();
                }
                vis1.Configure(AlienVisuals.AlienModelType.Stalker);
            }
            EditorUtility.SetDirty(alien1Obj);

            // Alien 2: Kepler Ravager
            var alien2Obj = GameObject.Find("Alien_02_Kepler_Ravager");
            if (alien2Obj == null)
            {
                alien2Obj = new GameObject("Alien_02_Kepler_Ravager");
                alien2Obj.transform.SetParent(hostilesRoot.transform, false);
                alien2Obj.transform.position = new Vector3(28f, 0.5f, 25f);
                alien2Obj.transform.rotation = Quaternion.Euler(0f, 200f, 0f);

                var alien2 = alien2Obj.AddComponent<AlienEnemy>();
                alien2.ConfigureAlien("Kepler Ravager", AlienVisuals.AlienModelType.Ravager, 80f, 6.5f, 22f);

                var vis2 = alien2Obj.GetComponentInChildren<AlienVisuals>();
                if (vis2 == null)
                {
                    var visObj = new GameObject("AlienVisuals");
                    visObj.transform.SetParent(alien2Obj.transform, false);
                    vis2 = visObj.AddComponent<AlienVisuals>();
                }
                vis2.Configure(AlienVisuals.AlienModelType.Ravager);
            }
            else
            {
                var alien2 = alien2Obj.GetComponent<AlienEnemy>();
                if (alien2 != null)
                {
                    alien2.ConfigureAlien("Kepler Ravager", AlienVisuals.AlienModelType.Ravager, 80f, 6.5f, 22f);
                }
                var vis2 = alien2Obj.GetComponentInChildren<AlienVisuals>();
                if (vis2 == null)
                {
                    var visObj = new GameObject("AlienVisuals");
                    visObj.transform.SetParent(alien2Obj.transform, false);
                    vis2 = visObj.AddComponent<AlienVisuals>();
                }
                vis2.Configure(AlienVisuals.AlienModelType.Ravager);
            }
            EditorUtility.SetDirty(alien2Obj);

            // 3. Configure Mission System
            var missionObj = GameObject.Find("Mission System");
            if (missionObj != null)
            {
                var mission = missionObj.GetComponent<MissionManager>();
                if (mission != null && player != null)
                {
                    mission.Configure(player.GetComponent<PlayerInventory>(), player.GetComponent<PlayerSurvival>());
                }
                EditorUtility.SetDirty(missionObj);
            }

            // 4. Configure Compact HUD Panels and Font Sizes
            // Top-Left: Survival Panel (~60% size: 245x305)
            var survivalPanel = GameObject.Find("Survival Panel");
            if (survivalPanel != null)
            {
                var rect = survivalPanel.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(16f, -16f);
                    rect.sizeDelta = new Vector2(245f, 305f);
                }

                var accent = survivalPanel.transform.Find("Accent");
                if (accent != null)
                {
                    var accentRect = accent.GetComponent<RectTransform>();
                    if (accentRect != null) accentRect.sizeDelta = new Vector2(4f, 0f);
                }

                var stats = survivalPanel.transform.Find("Survival Stats");
                if (stats != null)
                {
                    var statsRect = stats.GetComponent<RectTransform>();
                    if (statsRect != null)
                    {
                        statsRect.offsetMin = new Vector2(12f, 8f);
                        statsRect.offsetMax = new Vector2(-8f, -8f);
                    }

                    var statsText = stats.GetComponent<UnityEngine.UI.Text>();
                    if (statsText != null)
                    {
                        statsText.fontSize = 12;
                        statsText.lineSpacing = 1.0f;
                    }
                }
                EditorUtility.SetDirty(survivalPanel);
            }

            // Top-Right: ML Scanner Panel (~65% size: 330x365)
            var scannerPanel = GameObject.Find("ML Scanner Panel");
            if (scannerPanel != null)
            {
                var rect = scannerPanel.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(1f, 1f);
                    rect.anchorMax = new Vector2(1f, 1f);
                    rect.pivot = new Vector2(1f, 1f);
                    rect.anchoredPosition = new Vector2(-16f, -16f);
                    rect.sizeDelta = new Vector2(330f, 365f);
                }

                var accent = scannerPanel.transform.Find("ML Accent");
                if (accent != null)
                {
                    var accentRect = accent.GetComponent<RectTransform>();
                    if (accentRect != null) accentRect.sizeDelta = new Vector2(4f, 0f);
                }

                var readout = scannerPanel.transform.Find("ML Scanner Readout");
                if (readout != null)
                {
                    var readoutRect = readout.GetComponent<RectTransform>();
                    if (readoutRect != null)
                    {
                        readoutRect.offsetMin = new Vector2(12f, 8f);
                        readoutRect.offsetMax = new Vector2(-8f, -8f);
                    }

                    var readoutText = readout.GetComponent<UnityEngine.UI.Text>();
                    if (readoutText != null)
                    {
                        readoutText.fontSize = 11;
                        readoutText.lineSpacing = 1.0f;
                    }
                }
                EditorUtility.SetDirty(scannerPanel);
            }

            // Bottom-Right: Quantum State Panel (~65% size: 330x245)
            var quantumPanel = GameObject.Find("Quantum State Panel");
            if (quantumPanel != null)
            {
                var rect = quantumPanel.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(1f, 0f);
                    rect.anchorMax = new Vector2(1f, 0f);
                    rect.pivot = new Vector2(1f, 0f);
                    rect.anchoredPosition = new Vector2(-16f, 16f);
                    rect.sizeDelta = new Vector2(330f, 245f);
                }

                var accent = quantumPanel.transform.Find("Quantum Accent");
                if (accent != null)
                {
                    var accentRect = accent.GetComponent<RectTransform>();
                    if (accentRect != null) accentRect.sizeDelta = new Vector2(4f, 0f);
                }

                var readout = quantumPanel.transform.Find("Quantum State Readout");
                if (readout != null)
                {
                    var readoutRect = readout.GetComponent<RectTransform>();
                    if (readoutRect != null)
                    {
                        readoutRect.offsetMin = new Vector2(12f, 8f);
                        readoutRect.offsetMax = new Vector2(-8f, -8f);
                    }

                    var readoutText = readout.GetComponent<UnityEngine.UI.Text>();
                    if (readoutText != null)
                    {
                        readoutText.fontSize = 11;
                        readoutText.lineSpacing = 1.0f;
                    }
                }
                EditorUtility.SetDirty(quantumPanel);
            }

            var hudObj = GameObject.Find("Survival HUD");
            if (hudObj != null)
            {
                var hud = hudObj.GetComponent<SurvivalHUD>();
                if (hud != null && player != null && missionObj != null)
                {
                    hud.Configure(player.GetComponent<PlayerSurvival>(), hudObj.GetComponentInChildren<UnityEngine.UI.Text>());
                    hud.ConfigureMission(missionObj.GetComponent<MissionManager>());
                }
                EditorUtility.SetDirty(hudObj);
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log("[QuantumVerse Setup] Scene QuantumVerse_Main saved with compact HUD & Mission 01!");
        }
    }
}
#endif
