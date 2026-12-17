#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using QuantumVerse.Bootstrap;
using QuantumVerse.Exploration;
using QuantumVerse.Gameplay;
using QuantumVerse.ML;
using QuantumVerse.Planets;
using QuantumVerse.Persistence;
using QuantumVerse.ProcGen;
using QuantumVerse.Quantum;
using QuantumVerse.UI;

namespace QuantumVerse.EditorTools
{
    /// <summary>
    /// Master Scene Builder for the unified final project.
    /// Combines Space Flight (Orbit mode with 6-DOF controls and planetary scanning)
    /// and Planetary Surface Survival (Ground mode with personalized astronaut, 6 weapons, alien hostiles, and 5 levels).
    /// </summary>
    public static class MasterProjectSceneBuilder
    {
        public const string MasterScenePath = "Assets/Scenes/QuantumVerse_Galaxy_Main.unity";

        [MenuItem("QuantumVerse/Build Master Final Project Scene (Orbit + Surface)")]
        public static void BuildMasterSceneFromMenu()
        {
            BuildMasterScene(false);
        }

        public static void BuildMasterScene(bool silent = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[QuantumVerse] Stop Play Mode before building the master scene.");
                return;
            }

            Debug.Log("[QuantumVerse] Constructing Unified Master Scene: Space Orbit + Planetary Ground Survival...");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "QuantumVerse_Galaxy_Main";

            // 1. Lighting & Ambient Environment
            var sunObj = new GameObject("Sun_DirectionalLight");
            var sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.88f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(38f, 42f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.25f, 0.38f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.15f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.06f, 0.08f);

            // 2. Orbital Planet Kepler-Superposition-Prime
            var planetObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            planetObj.name = "Planet_Kepler_Superposition";
            planetObj.transform.position = new Vector3(0f, 0f, 60f);
            planetObj.transform.localScale = Vector3.one;

            var planetFilter = planetObj.GetComponent<MeshFilter>();
            if (planetFilter != null)
            {
                planetFilter.mesh = CreateSphereMesh(24f, 48, 48);
            }

            var qController = planetObj.AddComponent<QuantumStateController>();
            var states = new List<QuantumStateDefinition>();

            var forest = ScriptableObject.CreateInstance<QuantumStateDefinition>();
            forest.Initialize("forest", "Forest", 0.35f,
                new Color(0.2f, 0.75f, 0.3f), new Color(0.25f, 0.8f, 0.35f, 0.4f),
                new Color(0.12f, 0.32f, 0.12f), new Color(0.35f, 0.82f, 0.25f),
                0.55f, 1.8f, false);
            states.Add(forest);

            var frozen = ScriptableObject.CreateInstance<QuantumStateDefinition>();
            frozen.Initialize("frozen", "Frozen", 0.25f,
                new Color(0.55f, 0.88f, 1f), new Color(0.7f, 0.92f, 1f, 0.45f),
                new Color(0.3f, 0.5f, 0.8f), new Color(0.9f, 0.95f, 1f),
                0.85f, 2.6f, false);
            states.Add(frozen);

            var ocean = ScriptableObject.CreateInstance<QuantumStateDefinition>();
            ocean.Initialize("ocean", "Ocean", 0.20f,
                new Color(0.1f, 0.45f, 0.95f), new Color(0.2f, 0.6f, 1f, 0.5f),
                new Color(0.06f, 0.18f, 0.45f), new Color(0.2f, 0.65f, 0.85f),
                0.22f, 1.2f, true);
            states.Add(ocean);

            var volcanic = ScriptableObject.CreateInstance<QuantumStateDefinition>();
            volcanic.Initialize("volcanic", "Volcanic", 0.20f,
                new Color(0.95f, 0.35f, 0.08f), new Color(1f, 0.4f, 0.1f, 0.5f),
                new Color(0.14f, 0.1f, 0.1f), new Color(0.92f, 0.38f, 0.06f),
                1.15f, 3.2f, false);
            states.Add(volcanic);

            qController.InitializeWithStates("PL-ALPHA-01", states);

            planetObj.AddComponent<ProceduralPlanetMeshGenerator>();
            planetObj.AddComponent<PlanetInstance>();
            planetObj.AddComponent<PlanetVisualizer>();
            planetObj.AddComponent<QuantumCollapseVFX>();
            planetObj.AddComponent<QuantumSurfacePulse>();

            // 3. Player Spacecraft (Orbit Flight & Scanning)
            var ship = new GameObject("PlayerSpacecraft");
            ship.transform.position = new Vector3(0f, 0f, -120f);
            ship.transform.rotation = Quaternion.identity;

            var shipCol = ship.AddComponent<BoxCollider>();
            shipCol.size = new Vector3(3.8f, 1.2f, 3.5f);

            var rb = ship.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.linearDamping = 0.96f;
            rb.angularDamping = 0.92f;

            ship.AddComponent<DesktopSpacecraftInput>();
            ship.AddComponent<SpacecraftController>();
            ship.AddComponent<PlanetScanner>();

            // Orbit Camera
            var camObj = new GameObject("Main Camera");
            var cam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
            camObj.AddComponent<AudioListener>();
            camObj.transform.SetParent(ship.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 2.8f, -9.5f);
            camObj.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 5000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.015f, 0.03f);

            // 4. QuantumVerse Services & Master Landing Coordinator
            var services = new GameObject("QuantumVerse_Services");
            services.AddComponent<JsonSaveService>();
            services.AddComponent<QuantumHUDController>();
            services.AddComponent<PlanetaryExpeditionController>();

            // Deep Space Presentation layer (starfield, nebulae, rings, clouds, ship hull & engines)
            var presObj = new GameObject("QuantumVerse_Presentation");
            var presentation = presObj.AddComponent<QuantumVersePresentation>();
            presentation.Build(ship.transform, planetObj.transform, 24f);

            // 5. Ground Survival & Level Management Foundation
            var progObj = new GameObject("Game Progression");
            progObj.AddComponent<GameProgressionManager>();

            var lvlObj = new GameObject("Level Management");
            lvlObj.AddComponent<LevelManager>();

            var ifObj = new GameObject("Isolation Forest Classifier");
            ifObj.AddComponent<IsolationForestAnomalyDetector>();

            var hudObj = new GameObject("Master HUD");
            hudObj.AddComponent<QuantumVerseMasterHUD>();

            // ML Sensor & Classifier
            var mlObj = new GameObject("ML Observation Suite");
            mlObj.AddComponent<PlanetSensorProfile>();
            mlObj.AddComponent<RandomForestBiomeClassifier>();

            // Save Scene
            EnsureDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, MasterScenePath);
            AddSceneToBuildSettings(MasterScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[QuantumVerse Master Scene] Successfully created and saved to {MasterScenePath}!");
        }

        private static Mesh CreateSphereMesh(float radius, int lat, int lon)
        {
            Mesh mesh = new Mesh { name = "QuantumVerse_InitialPlanetMesh" };
            Vector3[] vertices = new Vector3[(lat + 1) * (lon + 1)];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[lat * lon * 6];
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float theta = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon;
                    float phi = u * Mathf.PI * 2f;
                    Vector3 p = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    int index = y * (lon + 1) + x;
                    vertices[index] = p * radius;
                    uv[index] = new Vector2(u, v);
                }
            }
            int t = 0;
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x;
                    int b = a + lon + 1;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = a + 1;
                    triangles[t++] = b; triangles[t++] = b + 1; triangles[t++] = a + 1;
                }
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int existingIndex = scenes.FindIndex(s => s.path == scenePath);
            if (existingIndex >= 0)
            {
                scenes.RemoveAt(existingIndex);
            }
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
