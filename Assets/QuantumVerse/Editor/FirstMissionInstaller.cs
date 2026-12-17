#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using QuantumVerse.Gameplay;
using QuantumVerse.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumVerse.EditorTools
{
    [InitializeOnLoad]
    public static class FirstMissionInstaller
    {
        private const string ScenePath = "Assets/Scenes/QuantumVerse_Main.unity";

        static FirstMissionInstaller()
        {
            EditorApplication.delayCall += TryInstallIntoActiveScene;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("QuantumVerse/Install First Food Mission")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[QuantumVerse] Stop Play Mode before installing the first food mission.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[QuantumVerse] QuantumVerse_Main scene was not found.");
                return;
            }

            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
            {
                if (activeScene.isDirty)
                {
                    Debug.LogWarning("[QuantumVerse] Save the current scene before installing the first food mission.");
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
            if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(ScenePath))
            {
                return;
            }

            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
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
            Debug.Log("[QuantumVerse] First mission installed on the 3 existing Alien Fruit objects: collect 3 food, then return to the Landing Zone.");
        }

        public static bool InstallIntoOpenScene()
        {
            var player = GameObject.Find("Player");
            var survival = player == null ? null : player.GetComponent<PlayerSurvival>();
            var hud = Object.FindFirstObjectByType<SurvivalHUD>();

            if (player == null || survival == null || hud == null)
            {
                Debug.LogError("[QuantumVerse] Mission install failed: the existing Player, PlayerSurvival, or SurvivalHUD was not found.");
                return false;
            }

            var fruits = new List<GameObject>();
            for (var number = 1; number <= 3; number++)
            {
                var fruit = GameObject.Find($"Alien Fruit {number}");
                if (fruit == null)
                {
                    Debug.LogError($"[QuantumVerse] Mission install failed: existing Alien Fruit {number} was not found.");
                    return false;
                }
                fruits.Add(fruit);
            }

            var changed = false;
            var inventory = player.GetComponent<PlayerInventory>();
            if (inventory == null)
            {
                inventory = player.AddComponent<PlayerInventory>();
                changed = true;
            }

            var mission = Object.FindFirstObjectByType<MissionManager>();
            if (mission == null)
            {
                var missionObject = new GameObject("Mission System");
                mission = missionObject.AddComponent<MissionManager>();
                changed = true;
            }
            mission.Configure(inventory, survival);

            foreach (var fruit in fruits)
            {
                var collider = fruit.GetComponent<Collider>();
                if (collider == null)
                {
                    collider = fruit.AddComponent<SphereCollider>();
                    changed = true;
                }
                if (!collider.isTrigger)
                {
                    collider.isTrigger = true;
                    changed = true;
                }

                if (collider is SphereCollider sphere && sphere.radius < 2.2f)
                {
                    sphere.radius = 2.2f;
                    changed = true;
                }

                if (fruit.GetComponent<FoodPickup>() == null)
                {
                    fruit.AddComponent<FoodPickup>();
                    changed = true;
                }
            }

            hud.ConfigureMission(mission);

            var panel = GameObject.Find("Survival Panel");
            var panelRect = panel == null ? null : panel.GetComponent<RectTransform>();
            if (panelRect != null)
            {
                panelRect.sizeDelta = new Vector2(240f, 280f);
                panelRect.anchoredPosition = new Vector2(18f, -18f);
                changed = true;
            }

            var stats = GameObject.Find("Survival Stats");
            var statsText = stats == null ? null : stats.GetComponent<UnityEngine.UI.Text>();
            if (statsText != null && statsText.fontSize != 13)
            {
                statsText.fontSize = 13;
                changed = true;
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            return changed;
        }
    }
}
#endif
