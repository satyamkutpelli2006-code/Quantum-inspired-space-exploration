#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using QuantumVerse.Gameplay;
using QuantumVerse.ML;
using QuantumVerse.UI;

namespace QuantumVerse.Editor
{
    [InitializeOnLoad]
    public static class QuantumVerseExpansionSetup
    {
        static QuantumVerseExpansionSetup()
        {
            EditorApplication.delayCall += TryAutoSetup;
        }

        private static void TryAutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path == "Assets/Scenes/QuantumVerse_Main.unity")
            {
                // Run full setup if any core expansion component is missing
                if (GameObject.Find("Level Management") == null ||
                    GameObject.Find("Master HUD") == null ||
                    GameObject.Find("Game Progression") == null)
                {
                    SetupFullGameExpansion();
                }
            }
        }

        [MenuItem("QuantumVerse/Setup Full Game Expansion")]
        public static void SetupFullGameExpansion()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path != "Assets/Scenes/QuantumVerse_Main.unity")
            {
                activeScene = EditorSceneManager.OpenScene("Assets/Scenes/QuantumVerse_Main.unity");
            }

            Debug.Log("[QuantumVerse Setup] Installing complete 5-level expansion, 6 weapons, avatar, and ML anomaly detector...");

            // 1. Ensure GameProgressionManager
            var progObj = GameObject.Find("Game Progression");
            if (progObj == null)
            {
                progObj = new GameObject("Game Progression");
                progObj.AddComponent<GameProgressionManager>();
            }
            else if (progObj.GetComponent<GameProgressionManager>() == null)
            {
                progObj.AddComponent<GameProgressionManager>();
            }

            // 2. Ensure Isolation Forest Detector
            var ifObj = GameObject.Find("Isolation Forest Classifier");
            if (ifObj == null)
            {
                ifObj = new GameObject("Isolation Forest Classifier");
                ifObj.AddComponent<IsolationForestAnomalyDetector>();
            }
            else if (ifObj.GetComponent<IsolationForestAnomalyDetector>() == null)
            {
                ifObj.AddComponent<IsolationForestAnomalyDetector>();
            }

            // 3. Ensure LevelManager
            var lvlObj = GameObject.Find("Level Management");
            if (lvlObj == null)
            {
                lvlObj = new GameObject("Level Management");
                lvlObj.AddComponent<LevelManager>();
            }
            else if (lvlObj.GetComponent<LevelManager>() == null)
            {
                lvlObj.AddComponent<LevelManager>();
            }

            // 4. Ensure Master HUD
            var hudObj = GameObject.Find("Master HUD");
            if (hudObj == null)
            {
                hudObj = new GameObject("Master HUD");
                hudObj.AddComponent<QuantumVerseMasterHUD>();
            }
            else if (hudObj.GetComponent<QuantumVerseMasterHUD>() == null)
            {
                hudObj.AddComponent<QuantumVerseMasterHUD>();
            }

            // 4b. Ensure Quantum Probability State
            var qStateObj = GameObject.Find("Quantum Probability State");
            if (qStateObj == null)
            {
                qStateObj = new GameObject("Quantum Probability State");
                qStateObj.AddComponent<QuantumVerse.Quantum.QuantumProbabilityState>();
            }
            else if (qStateObj.GetComponent<QuantumVerse.Quantum.QuantumProbabilityState>() == null)
            {
                qStateObj.AddComponent<QuantumVerse.Quantum.QuantumProbabilityState>();
            }

            // 5. Configure Player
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
                weapon.EnsureWeaponModels();

                var scanner = player.GetComponent<PlanetScannerController>();
                if (scanner == null)
                {
                    scanner = player.AddComponent<PlanetScannerController>();
                }

                var crosshair = player.GetComponent<CrosshairOverlay>();
                if (crosshair == null)
                {
                    player.AddComponent<CrosshairOverlay>();
                }

                EditorUtility.SetDirty(player);
            }

            // 6. Atmospheric lighting and fog
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.009f;
            RenderSettings.fogColor = new Color(0.12f, 0.18f, 0.28f);

            var sun = GameObject.Find("Sun") ?? GameObject.Find("Directional Light");
            if (sun != null)
            {
                var sunLight = sun.GetComponent<Light>();
                if (sunLight != null)
                {
                    sunLight.shadows = LightShadows.Soft;
                    sunLight.shadowStrength = 0.85f;
                    sunLight.color = new Color(1.0f, 0.94f, 0.86f);
                    sunLight.intensity = 1.3f;
                    EditorUtility.SetDirty(sunLight);
                }
            }

            // 7. Add Rich Planet Environment Details
            BuildRichEnvironmentDetails();

            // 8. Ensure Orbital Shuttle Launcher on Landing Pad
            var landingPad = GameObject.Find("Landing Pad") ?? GameObject.Find("Landing Zone (Safe Area)");
            if (landingPad != null)
            {
                if (landingPad.GetComponent<QuantumVerse.Exploration.OrbitalShuttleLauncher>() == null)
                {
                    landingPad.AddComponent<QuantumVerse.Exploration.OrbitalShuttleLauncher>();
                }
            }

            // 9. Ensure Build Settings Scenes
            EnsureBuildSettingsScenes();

            // Save Scene
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            AssetDatabase.SaveAssets();

            Debug.Log("[QuantumVerse Setup] Full Game Expansion setup completed and saved to QuantumVerse_Main.unity successfully!");
        }

        public static void EnsureBuildSettingsScenes()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            string galaxyPath = "Assets/Scenes/QuantumVerse_Galaxy_Main.unity";
            string mainPath = "Assets/Scenes/QuantumVerse_Main.unity";

            if (System.IO.File.Exists(galaxyPath))
            {
                scenes.Add(new EditorBuildSettingsScene(galaxyPath, true));
            }
            if (System.IO.File.Exists(mainPath))
            {
                scenes.Add(new EditorBuildSettingsScene(mainPath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[QuantumVerse] Configured Build Settings with {scenes.Count} scenes: [0] Galaxy Spaceflight, [1] Planetary Surface Campaign.");
        }

        private static void BuildRichEnvironmentDetails()
        {
            var planet = GameObject.Find("PLANET - Kepler-Superposition-Prime");
            if (planet == null) return;

            var env = planet.transform.Find("Environment");
            if (env == null)
            {
                var envObj = new GameObject("Environment");
                envObj.transform.SetParent(planet.transform, false);
                env = envObj.transform;
            }

            var metalMat = LoadMaterialByName("RuinsMetal") ?? LoadMaterialByName("WeaponSteel");
            var crystalMat = LoadMaterialByName("IceCrystal") ?? LoadMaterialByName("Energy");
            var orangeMat = LoadMaterialByName("WeaponOrange") ?? LoadMaterialByName("LandingZone");

            // A. Abandoned Exploration Lander / Spaceship Wreckage
            var existingLander = env.Find("Abandoned Spaceship Wreckage");
            if (existingLander == null)
            {
                var lander = new GameObject("Abandoned Spaceship Wreckage");
                lander.transform.SetParent(env, false);
                lander.transform.position = new Vector3(-32f, 1.8f, 12f);
                lander.transform.rotation = Quaternion.Euler(15f, 40f, -8f);

                // Lander Hull Capsule
                CreatePrimitivePart("Hull", PrimitiveType.Capsule, lander.transform, Vector3.zero, new Vector3(3.5f, 2.8f, 3.5f), metalMat);
                // Engine Thruster Cones
                CreatePrimitivePart("Thruster_1", PrimitiveType.Cylinder, lander.transform, new Vector3(1.2f, -1.2f, -1.2f), new Vector3(0.9f, 0.6f, 0.9f), orangeMat);
                CreatePrimitivePart("Thruster_2", PrimitiveType.Cylinder, lander.transform, new Vector3(-1.2f, -1.2f, -1.2f), new Vector3(0.9f, 0.6f, 0.9f), orangeMat);
                // Solar Wing Panel
                CreatePrimitivePart("SolarWing", PrimitiveType.Cube, lander.transform, new Vector3(2.8f, 0.4f, 0f), new Vector3(2.6f, 0.08f, 1.4f), metalMat);
            }

            // B. Ancient Monolith Ruins
            var existingMonolith = env.Find("Ancient Monolith Ruins");
            if (existingMonolith == null)
            {
                var ruins = new GameObject("Ancient Monolith Ruins");
                ruins.transform.SetParent(env, false);
                ruins.transform.position = new Vector3(30f, 0f, -24f);

                // 3 Giant Standing Monolith Pillars
                CreatePrimitivePart("Pillar_1", PrimitiveType.Cube, ruins.transform, new Vector3(0f, 4f, 0f), new Vector3(1.4f, 8f, 1.4f), metalMat);
                CreatePrimitivePart("Pillar_2", PrimitiveType.Cube, ruins.transform, new Vector3(-3.5f, 3.2f, 2f), new Vector3(1.2f, 6.4f, 1.2f), metalMat, new Vector3(5f, 0f, 8f));
                CreatePrimitivePart("Pillar_3", PrimitiveType.Cube, ruins.transform, new Vector3(3.5f, 3.6f, -2f), new Vector3(1.2f, 7.2f, 1.2f), metalMat, new Vector3(-6f, 0f, -5f));
                // Central Glowing Altar
                CreatePrimitivePart("Altar", PrimitiveType.Cylinder, ruins.transform, new Vector3(0f, 0.6f, 0f), new Vector3(2.2f, 0.6f, 2.2f), crystalMat);
            }

            // C. Glowing Crystal Formations
            var existingCrystals = env.Find("Glowing Crystal Formations");
            if (existingCrystals == null)
            {
                var crystalGroup = new GameObject("Glowing Crystal Formations");
                crystalGroup.transform.SetParent(env, false);

                var crystalCoords = new[]
                {
                    (new Vector3(16f, 0f, -8f), new Vector3(0.8f, 2.4f, 0.8f), new Vector3(10f, 30f, 15f)),
                    (new Vector3(17f, 0f, -7f), new Vector3(0.6f, 1.8f, 0.6f), new Vector3(-12f, 70f, -10f)),
                    (new Vector3(-22f, 0f, -14f), new Vector3(1.1f, 3.2f, 1.1f), new Vector3(5f, 45f, 20f)),
                    (new Vector3(-24f, 0f, -12f), new Vector3(0.7f, 2.0f, 0.7f), new Vector3(-15f, 110f, -5f)),
                };

                for (var i = 0; i < crystalCoords.Length; i++)
                {
                    var (pos, scale, rot) = crystalCoords[i];
                    CreatePrimitivePart($"CrystalCluster_{i + 1}", PrimitiveType.Cube, crystalGroup.transform, pos, scale, crystalMat, rot);
                }
            }

            // D. Natural Rock Arch / Cave Entrance
            var existingArch = env.Find("Natural Rock Arch");
            if (existingArch == null)
            {
                var arch = new GameObject("Natural Rock Arch");
                arch.transform.SetParent(env, false);
                arch.transform.position = new Vector3(-18f, 0f, 32f);

                var rockMat = LoadMaterialByName("Rock");
                CreatePrimitivePart("Arch_Left", PrimitiveType.Cylinder, arch.transform, new Vector3(-3.5f, 3f, 0f), new Vector3(2.2f, 6f, 2.2f), rockMat);
                CreatePrimitivePart("Arch_Right", PrimitiveType.Cylinder, arch.transform, new Vector3(3.5f, 3f, 0f), new Vector3(2.2f, 6f, 2.2f), rockMat);
                CreatePrimitivePart("Arch_Top", PrimitiveType.Cube, arch.transform, new Vector3(0f, 6.2f, 0f), new Vector3(9f, 1.8f, 2.8f), rockMat);
            }
        }

        private static GameObject CreatePrimitivePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Vector3 localRot = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(localRot);

            if (mat != null)
            {
                var ren = go.GetComponent<Renderer>();
                if (ren != null) ren.sharedMaterial = mat;
            }
            return go;
        }

        private static Material LoadMaterialByName(string name)
        {
            var guids = AssetDatabase.FindAssets($"{name} t:Material");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            return null;
        }
    }
}
#endif
