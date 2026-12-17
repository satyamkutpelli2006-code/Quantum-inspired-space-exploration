using System.Collections.Generic;
using UnityEngine;
using QuantumVerse.Exploration;
using QuantumVerse.Planets;
using QuantumVerse.Quantum;
using QuantumVerse.ProcGen;
using QuantumVerse.Persistence;
using QuantumVerse.UI;

namespace QuantumVerse.Bootstrap
{
    /// <summary>
    /// Self-contained vertical-slice bootstrap coordinator.
    /// Sets up the space scene, lighting, player spacecraft, target celestial body, HUD, and save system on start.
    /// Ensures instantaneous testability without requiring manual scene setup in Unity Editor.
    /// </summary>
    public class VerticalSliceBootstrap : MonoBehaviour
    {
        [Header("Setup Configuration")]
        [SerializeField] private bool _autoBuildOnAwake = true;
        [SerializeField] private Vector3 _shipStartPosition = new Vector3(0f, 0f, -120f);
        [SerializeField] private Vector3 _planetPosition = new Vector3(0f, 0f, 60f);
        [SerializeField] private float _planetRadius = 24f;

        private void Awake()
        {
            if (_autoBuildOnAwake)
            {
                BuildVerticalSlice();
            }
        }

        public void BuildVerticalSlice()
        {
            SetupLightingAndEnvironment();
            GameObject planet = CreatePlanetEntity();
            GameObject ship = CreateSpaceshipEntity();
            SetupCamera(ship);
            SetupHUDAndServices(ship, planet);

            QuantumVersePresentation presentation = gameObject.GetComponent<QuantumVersePresentation>();
            if (presentation == null) presentation = gameObject.AddComponent<QuantumVersePresentation>();
            presentation.Build(ship.transform, planet.transform, _planetRadius);

            GameObject manager = GameObject.Find("QuantumVerse_Services");
            if (manager != null && manager.GetComponent<PlanetaryExpeditionController>() == null)
                manager.AddComponent<PlanetaryExpeditionController>();

            Debug.Log("[QuantumVerse] Vertical slice bootstrap completed successfully. Fly toward Kepler-Superposition-Prime, scan, and trigger state collapse!");
        }

        private void SetupLightingAndEnvironment()
        {
            if (FindFirstObjectByType<Light>() == null)
            {
                GameObject sunObj = new GameObject("Sun_DirectionalLight");
                Light sun = sunObj.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.color = new Color(1f, 0.96f, 0.9f);
                sun.intensity = 1.2f;
                sunObj.transform.rotation = Quaternion.Euler(35f, 40f, 0f);
            }

            RenderSettings.ambientLight = new Color(0.025f, 0.04f, 0.08f);
            RenderSettings.reflectionIntensity = 0.35f;
        }

        private GameObject CreatePlanetEntity()
        {
            GameObject planetObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            planetObj.name = "Planet_Kepler_Superposition";
            planetObj.transform.position = _planetPosition;
            // Keep the planet transform at unit scale; procedural meshes and child VFX use real-world radius values.
            planetObj.transform.localScale = Vector3.one;
            MeshFilter planetFilter = planetObj.GetComponent<MeshFilter>();
            if (planetFilter != null) planetFilter.mesh = CreateSphereMesh(_planetRadius, 48, 48);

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

            return planetObj;
        }

        private Mesh CreateSphereMesh(float radius, int lat, int lon)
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
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x;
                    int b = a + lon + 1;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = a + 1;
                    triangles[t++] = b; triangles[t++] = b + 1; triangles[t++] = a + 1;
                }
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private GameObject CreateSpaceshipEntity()
        {
            GameObject ship = new GameObject("PlayerSpacecraft");
            ship.transform.position = _shipStartPosition;
            ship.transform.rotation = Quaternion.identity;

            // Visual hull primitive (sleek wedge shaped ship)
            GameObject hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hull.name = "HullVisual";
            hull.transform.SetParent(ship.transform, false);
            hull.transform.localScale = new Vector3(1.6f, 0.7f, 3.2f);

            // Wing left
            GameObject wingL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wingL.name = "Wing_L";
            wingL.transform.SetParent(ship.transform, false);
            wingL.transform.localPosition = new Vector3(-1.8f, 0f, -0.6f);
            wingL.transform.localScale = new Vector3(2.2f, 0.15f, 1.2f);
            wingL.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);

            // Wing right
            GameObject wingR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wingR.name = "Wing_R";
            wingR.transform.SetParent(ship.transform, false);
            wingR.transform.localPosition = new Vector3(1.8f, 0f, -0.6f);
            wingR.transform.localScale = new Vector3(2.2f, 0.15f, 1.2f);
            wingR.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);

            Material shipMat = null;
            Shader shipShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Diffuse");
            if (shipShader != null)
            {
                shipMat = new Material(shipShader);
                shipMat.color = new Color(0.85f, 0.88f, 0.92f);
                hull.GetComponent<MeshRenderer>().sharedMaterial = shipMat;
                wingL.GetComponent<MeshRenderer>().sharedMaterial = shipMat;
                wingR.GetComponent<MeshRenderer>().sharedMaterial = shipMat;
            }

            if (Application.isPlaying)
            {
                Destroy(hull.GetComponent<Collider>());
                Destroy(wingL.GetComponent<Collider>());
                Destroy(wingR.GetComponent<Collider>());
            }
            else
            {
                DestroyImmediate(hull.GetComponent<Collider>());
                DestroyImmediate(wingL.GetComponent<Collider>());
                DestroyImmediate(wingR.GetComponent<Collider>());
            }

            BoxCollider col = ship.AddComponent<BoxCollider>();
            col.size = new Vector3(3.8f, 1.2f, 3.5f);

            ship.AddComponent<Rigidbody>();
            ship.AddComponent<DesktopSpacecraftInput>();
            ship.AddComponent<SpacecraftController>();
            ship.AddComponent<PlanetScanner>();

            return ship;
        }

        private void SetupCamera(GameObject ship)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                cam = camObj.AddComponent<Camera>();
                camObj.tag = "MainCamera";
            }

            cam.transform.SetParent(ship.transform, false);
            cam.transform.localPosition = new Vector3(0f, 2.8f, -9.5f);
            cam.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 5000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.015f, 0.03f);
        }

        private void SetupHUDAndServices(GameObject ship, GameObject planet)
        {
            GameObject managerObj = new GameObject("QuantumVerse_Services");
            managerObj.AddComponent<JsonSaveService>();
            managerObj.AddComponent<QuantumHUDController>();
        }
    }
}
