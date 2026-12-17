#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using QuantumVerse.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumVerse.EditorTools
{
    [InitializeOnLoad]
    public static class QuantumVerseMainSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/QuantumVerse_Main.unity";
        private const string MaterialsPath = "Assets/QuantumVerse/Materials";

        static QuantumVerseMainSceneBuilder()
        {
            EditorApplication.delayCall += BuildOnceWhenSafe;
        }

        [MenuItem("QuantumVerse/Rebuild Main Planet Scene")]
        public static void RebuildFromMenu()
        {
            BuildScene(true);
        }

        private static void BuildOnceWhenSafe()
        {
            if (File.Exists(ScenePath))
            {
                return;
            }

            var current = SceneManager.GetActiveScene();
            if (current.isDirty)
            {
                Debug.LogWarning("[QuantumVerse] Main scene was not generated because the current scene has unsaved changes. Save it, then use QuantumVerse > Rebuild Main Planet Scene.");
                return;
            }

            BuildScene(false);
        }

        private static void BuildScene(bool askBeforeReplacing)
        {
            if (askBeforeReplacing && File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Rebuild QuantumVerse Main Scene",
                    "This replaces the generated QuantumVerse_Main scene. Continue?", "Rebuild", "Cancel"))
            {
                return;
            }

            EnsureFolder("Assets/QuantumVerse", "Materials");

            var groundMaterial = MaterialAsset("Ground", new Color(0.13f, 0.24f, 0.16f));
            var landingMaterial = MaterialAsset("LandingZone", new Color(0.17f, 0.62f, 0.72f));
            var rockMaterial = MaterialAsset("Rock", new Color(0.26f, 0.28f, 0.31f));
            var trunkMaterial = MaterialAsset("Trunk", new Color(0.24f, 0.12f, 0.06f));
            var vegetationMaterial = MaterialAsset("Vegetation", new Color(0.12f, 0.52f, 0.24f));
            var waterMaterial = MaterialAsset("Water", new Color(0.04f, 0.30f, 0.62f));
            var foodMaterial = MaterialAsset("Food", new Color(0.94f, 0.34f, 0.16f));
            var energyMaterial = MaterialAsset("Energy", new Color(0.10f, 0.92f, 1.00f), true);
            var researchMaterial = MaterialAsset("Research", new Color(0.92f, 0.82f, 0.30f));
            var anomalyMaterial = MaterialAsset("Anomaly", new Color(0.72f, 0.12f, 0.92f), true);
            var dangerMaterial = MaterialAsset("Danger", new Color(0.70f, 0.08f, 0.05f));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "QuantumVerse_Main";

            var world = new GameObject("PLANET - Kepler-Superposition-Prime");
            var terrain = new GameObject("Terrain");
            terrain.transform.SetParent(world.transform);
            Primitive("Ground", PrimitiveType.Cube, terrain.transform, new Vector3(0f, -1f, 0f), new Vector3(100f, 2f, 100f), groundMaterial);

            var hills = new GameObject("Hills and Mountains");
            hills.transform.SetParent(terrain.transform);
            var hillData = new[]
            {
                (new Vector3(-34f, 2f, -25f), new Vector3(22f, 8f, 18f)),
                (new Vector3(34f, 3f, -28f), new Vector3(18f, 11f, 20f)),
                (new Vector3(38f, 1.5f, 30f), new Vector3(20f, 7f, 16f)),
                (new Vector3(-38f, 2.5f, 34f), new Vector3(24f, 9f, 18f))
            };
            for (var i = 0; i < hillData.Length; i++)
            {
                Primitive($"Hill {i + 1}", PrimitiveType.Sphere, hills.transform, hillData[i].Item1, hillData[i].Item2, groundMaterial);
            }

            var landing = new GameObject("Landing Zone (Safe Area)");
            landing.transform.SetParent(world.transform);
            Primitive("Landing Pad", PrimitiveType.Cylinder, landing.transform, new Vector3(0f, 0.1f, 0f), new Vector3(10f, 0.1f, 10f), landingMaterial);
            Primitive("Landing Beacon", PrimitiveType.Cylinder, landing.transform, new Vector3(4.8f, 1.0f, 4.8f), new Vector3(0.4f, 1.5f, 0.4f), energyMaterial);

            var environment = new GameObject("Environment");
            environment.transform.SetParent(world.transform);
            BuildRocks(environment.transform, rockMaterial);
            BuildVegetation(environment.transform, trunkMaterial, vegetationMaterial);
            Primitive("Water Source", PrimitiveType.Cube, environment.transform, new Vector3(-24f, -0.25f, 23f), new Vector3(18f, 0.5f, 12f), waterMaterial);
            Primitive("Energy Crystal", PrimitiveType.Cube, environment.transform, new Vector3(18f, 1.2f, -18f), new Vector3(1.2f, 2.4f, 1.2f), energyMaterial, new Vector3(0f, 45f, 25f));
            Primitive("Research Object", PrimitiveType.Capsule, environment.transform, new Vector3(-17f, 1.3f, -22f), new Vector3(1.2f, 1.3f, 1.2f), researchMaterial);
            Primitive("Unknown Signal Anomaly", PrimitiveType.Sphere, environment.transform, new Vector3(31f, 2f, 9f), new Vector3(3f, 3f, 3f), anomalyMaterial);
            Primitive("Dangerous Zone", PrimitiveType.Cylinder, environment.transform, new Vector3(25f, 0.08f, 26f), new Vector3(8f, 0.08f, 8f), dangerMaterial);

            var resources = new GameObject("Food Resources");
            resources.transform.SetParent(world.transform);
            var foodPositions = new[] { new Vector3(13f, 0.65f, 8f), new Vector3(-14f, 0.65f, 13f), new Vector3(8f, 0.65f, -16f) };
            for (var i = 0; i < foodPositions.Length; i++)
            {
                Primitive($"Alien Fruit {i + 1}", PrimitiveType.Sphere, resources.transform, foodPositions[i], Vector3.one * 1.2f, foodMaterial);
            }

            BuildPlayer();
            BuildLighting();
            SurvivalCheckpointInstaller.InstallIntoOpenScene();
            FirstMissionInstaller.InstallIntoOpenScene();
            MLCheckpointInstaller.InstallIntoOpenScene();
            QuantumProbabilityInstaller.InstallIntoOpenScene();
            PPOCheckpointInstaller.InstallIntoOpenScene();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = GameObject.Find("Player");
            Debug.Log("[QuantumVerse] Created Assets/Scenes/QuantumVerse_Main.unity. Press Play and use WASD + mouse; Shift runs, Space jumps, Esc releases the cursor.");
        }

        private static void BuildPlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 1.1f, 0f);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            var cameraObject = new GameObject("Player Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(player.transform);
            cameraObject.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();

            player.AddComponent<FirstPersonExplorer>();
        }

        private static void BuildLighting()
        {
            var lightObject = new GameObject("Sun");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            light.color = new Color(1f, 0.91f, 0.76f);
            lightObject.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.23f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.15f, 0.20f);
            RenderSettings.ambientGroundColor = new Color(0.05f, 0.08f, 0.07f);
        }

        private static void BuildRocks(Transform parent, Material material)
        {
            var root = new GameObject("Rocks");
            root.transform.SetParent(parent);
            var random = new System.Random(31415);
            for (var i = 0; i < 22; i++)
            {
                var position = RandomGroundPosition(random, 12f, 45f);
                var scale = new Vector3(RandomRange(random, 0.8f, 2.6f), RandomRange(random, 0.6f, 2f), RandomRange(random, 0.8f, 2.6f));
                Primitive($"Rock {i + 1:00}", PrimitiveType.Sphere, root.transform, position + Vector3.up * scale.y * 0.3f, scale, material,
                    new Vector3(RandomRange(random, 0f, 30f), RandomRange(random, 0f, 180f), RandomRange(random, 0f, 30f)));
            }
        }

        private static void BuildVegetation(Transform parent, Material trunkMaterial, Material leavesMaterial)
        {
            var root = new GameObject("Vegetation");
            root.transform.SetParent(parent);
            var random = new System.Random(27182);
            for (var i = 0; i < 18; i++)
            {
                var position = RandomGroundPosition(random, 13f, 43f);
                var plant = new GameObject($"Alien Plant {i + 1:00}");
                plant.transform.SetParent(root.transform);
                plant.transform.position = position;
                Primitive("Stem", PrimitiveType.Cylinder, plant.transform, new Vector3(0f, 1.1f, 0f), new Vector3(0.35f, 1.1f, 0.35f), trunkMaterial, Vector3.zero, true);
                Primitive("Crown", PrimitiveType.Sphere, plant.transform, new Vector3(0f, 2.7f, 0f), new Vector3(1.5f, 1.2f, 1.5f), leavesMaterial, Vector3.zero, true);
            }
        }

        private static Vector3 RandomGroundPosition(System.Random random, float minimumRadius, float maximumRadius)
        {
            var angle = RandomRange(random, 0f, Mathf.PI * 2f);
            var radius = RandomRange(random, minimumRadius, maximumRadius);
            return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        private static float RandomRange(System.Random random, float minimum, float maximum)
        {
            return minimum + (float)random.NextDouble() * (maximum - minimum);
        }

        private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale,
            Material material, Vector3 rotation = default, bool localPosition = false)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.SetParent(parent);
            if (localPosition)
            {
                item.transform.localPosition = position;
            }
            else
            {
                item.transform.position = position;
            }
            item.transform.localScale = scale;
            item.transform.localRotation = Quaternion.Euler(rotation);
            item.GetComponent<Renderer>().sharedMaterial = material;
            return item;
        }

        private static Material MaterialAsset(string name, Color color, bool emission = false)
        {
            var path = $"{MaterialsPath}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (emission)
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * 2.5f);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string parent, string child)
        {
            var fullPath = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static void AddSceneToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(item => item.path == ScenePath))
            {
                return;
            }
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
