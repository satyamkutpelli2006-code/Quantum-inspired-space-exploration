using System.Collections.Generic;
using UnityEngine;

namespace QuantumVerse.Bootstrap
{
    /// <summary>
    /// Runtime presentation layer for the QuantumVerse vertical slice.
    /// Uses only built-in Unity primitives/particle systems so the project remains portable.
    /// </summary>
    public class QuantumVersePresentation : MonoBehaviour
    {
        [SerializeField] private Transform _ship;
        [SerializeField] private Transform _planet;
        [SerializeField] private float _planetRadius = 24f;

        private readonly List<GameObject> _runtimeObjects = new List<GameObject>();

        public void Build(Transform ship, Transform planet, float planetRadius)
        {
            _ship = ship;
            _planet = planet;
            _planetRadius = planetRadius;

            BuildSky();
            BuildStarfield();
            BuildNebulae();
            BuildPlanetPresentation();
            BuildShipPresentation();
            BuildSpaceProps();
        }

        private void BuildSky()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material sky = new Material(skyShader);
                sky.SetFloat("_SunSize", 0.025f);
                sky.SetFloat("_SunSizeConvergence", 5f);
                sky.SetFloat("_AtmosphereThickness", 0.8f);
                sky.SetColor("_SkyTint", new Color(0.015f, 0.03f, 0.09f));
                sky.SetColor("_GroundColor", new Color(0.002f, 0.004f, 0.012f));
                sky.SetFloat("_Exposure", 0.25f);
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 0.35f;
            RenderSettings.fog = false;
        }

        private void BuildStarfield()
        {
            GameObject stars = new GameObject("DeepSpace_Starfield");
            _runtimeObjects.Add(stars);
            ParticleSystem ps = stars.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 1800;
            main.startLifetime = 999999f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.16f);
            main.startColor = new Color(0.75f, 0.88f, 1f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1600f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = MakeParticleMaterial(new Color(0.7f, 0.85f, 1f, 1f));

            ps.Emit(1800);
        }

        private void BuildNebulae()
        {
            // Soft, distant nebula clouds. Smaller particles + higher counts
            // prevent the large rectangular blocks seen in the original scene.
            CreateNebula("Nebula_Cyan", new Vector3(-350f, 180f, 700f), new Color(0.02f, 0.35f, 0.75f, 0.07f), 150, 150f);
            CreateNebula("Nebula_Violet", new Vector3(420f, -120f, 900f), new Color(0.45f, 0.05f, 0.65f, 0.055f), 130, 180f);
            CreateNebula("Nebula_Gold", new Vector3(-500f, -260f, 1100f), new Color(0.75f, 0.28f, 0.04f, 0.035f), 100, 140f);
        }

        private void CreateNebula(string name, Vector3 position, Color color, int count, float spread)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = position;
            _runtimeObjects.Add(obj);

            ParticleSystem ps = obj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = count;
            main.startLifetime = 60f;
            main.startSpeed = 0f;
            // Keep individual particles small so the nebula reads as a soft cloud.
            main.startSize = new ParticleSystem.MinMaxCurve(8f, 25f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = spread;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = MakeParticleMaterial(color);
            ps.Emit(count);
        }

        private void BuildPlanetPresentation()
        {
            if (_planet == null) return;

            // Quantum orbital rings.
            CreateRing(_planet, "QuantumOrbit_A", _planetRadius * 1.55f, 0f, 20f, new Color(0.1f, 0.85f, 1f, 0.65f), 0.10f);
            CreateRing(_planet, "QuantumOrbit_B", _planetRadius * 1.9f, 18f, -35f, new Color(0.65f, 0.25f, 1f, 0.42f), 0.07f);
            CreateRing(_planet, "QuantumOrbit_C", _planetRadius * 2.15f, 65f, 10f, new Color(0.15f, 1f, 0.55f, 0.25f), 0.05f);

            // Rotating cloud shell.
            GameObject clouds = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            clouds.name = "AtmosphereCloudLayer";
            clouds.transform.SetParent(_planet, false);
            clouds.transform.localScale = Vector3.one * (_planetRadius * 2.055f);
            RemoveCollider(clouds);
            MeshRenderer cr = clouds.GetComponent<MeshRenderer>();
            cr.sharedMaterial = MakeTransparentMaterial(new Color(0.35f, 0.75f, 1f, 0.07f));
            clouds.AddComponent<SlowOrbitalRotation>().Speed = new Vector3(0f, 3f, 0.7f);

            // Planetary beacon and target marker.
            GameObject beacon = new GameObject("PlanetTargetBeacon");
            beacon.transform.SetParent(_planet, false);
            beacon.transform.localPosition = Vector3.up * (_planetRadius * 1.65f);
            LineRenderer beam = beacon.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.useWorldSpace = false;
            beam.SetPosition(0, Vector3.zero);
            beam.SetPosition(1, Vector3.up * (_planetRadius * 0.9f));
            beam.startWidth = 0.08f;
            beam.endWidth = 0.02f;
            beam.material = MakeUnlitMaterial(new Color(0.1f, 0.9f, 1f, 0.8f));
            beacon.AddComponent<PulseScale>().Amplitude = 0.12f;

            // Small moons make the system read as a real celestial body.
            CreateMoon("Moon_I", _planetRadius * 3.5f, _planetRadius * 0.22f, new Color(0.5f, 0.58f, 0.72f));
            CreateMoon("Moon_II", _planetRadius * 4.5f, _planetRadius * 0.12f, new Color(0.75f, 0.55f, 0.4f));
            CreateAsteroidBelt();
        }

        private void CreateAsteroidBelt()
        {
            GameObject belt = new GameObject("AsteroidBelt");
            belt.transform.SetParent(_planet, false);
            Random.InitState(77301);
            Material rock = MakeLitMaterial(new Color(.18f, .2f, .24f), .25f, .05f);
            for (int i = 0; i < 70; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float radius = Random.Range(_planetRadius * 4.9f, _planetRadius * 6.3f);
                float y = Random.Range(-_planetRadius * .12f, _planetRadius * .12f);
                GameObject asteroid = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                asteroid.name = "Asteroid";
                asteroid.transform.SetParent(belt.transform, false);
                asteroid.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                float size = Random.Range(.35f, 1.5f);
                asteroid.transform.localScale = Vector3.one * size;
                asteroid.transform.localRotation = Random.rotation;
                RemoveCollider(asteroid);
                asteroid.GetComponent<MeshRenderer>().sharedMaterial = rock;
            }
            belt.AddComponent<SlowOrbitalRotation>().Speed = new Vector3(0f, 2f, 0f);
        }

        private void CreateMoon(string name, float distance, float radius, Color color)
        {
            GameObject moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moon.name = name;
            moon.transform.SetParent(_planet, false);
            moon.transform.localPosition = new Vector3(distance, distance * 0.15f, 0f);
            moon.transform.localScale = Vector3.one * radius * 2f;
            Material mat = MakeLitMaterial(color, 0.25f, 0.0f);
            moon.GetComponent<MeshRenderer>().sharedMaterial = mat;
            RemoveCollider(moon);

            GameObject pivot = new GameObject(name + "_Orbit");
            pivot.transform.SetParent(_planet, false);
            moon.transform.SetParent(pivot.transform, true);
            pivot.AddComponent<OrbitMotion>().Configure(4f + distance * 0.015f, distance > 100f ? 16f : 24f);
        }

        private void BuildShipPresentation()
        {
            if (_ship == null) return;

            // Remove the old primitive hull visuals while preserving gameplay components.
            for (int i = _ship.childCount - 1; i >= 0; i--)
            {
                Transform child = _ship.GetChild(i);
                if (child.name == "HullVisual" || child.name == "Wing_L" || child.name == "Wing_R")
                    Destroy(child.gameObject);
            }

            Material hullMat = MakeLitMaterial(new Color(0.24f, 0.29f, 0.38f), 0.7f, 0.35f);
            Material darkMat = MakeLitMaterial(new Color(0.035f, 0.045f, 0.07f), 0.8f, 0.65f);
            Material cyan = MakeEmissionMaterial(new Color(0.02f, 0.75f, 1f), 4f);
            Material orange = MakeEmissionMaterial(new Color(1f, 0.18f, 0.025f), 5f);

            CreateShipPart("MainHull", PrimitiveType.Capsule, new Vector3(0f, 0f, 0.2f), new Vector3(1.1f, 1.9f, 2.0f), Quaternion.Euler(90f, 0f, 0f), hullMat);
            CreateShipPart("Cockpit", PrimitiveType.Sphere, new Vector3(0f, 0.45f, 1.25f), new Vector3(0.72f, 0.34f, 0.9f), Quaternion.identity, darkMat);
            CreateShipPart("Nose", PrimitiveType.Cube, new Vector3(0f, -0.05f, 2.0f), new Vector3(0.65f, 0.42f, 1.2f), Quaternion.Euler(25f, 0f, 0f), hullMat);
            CreateShipPart("WingL", PrimitiveType.Cube, new Vector3(-1.65f, -0.05f, 0.1f), new Vector3(2.2f, 0.12f, 0.8f), Quaternion.Euler(0f, -8f, 10f), hullMat);
            CreateShipPart("WingR", PrimitiveType.Cube, new Vector3(1.65f, -0.05f, 0.1f), new Vector3(2.2f, 0.12f, 0.8f), Quaternion.Euler(0f, 8f, -10f), hullMat);
            CreateShipPart("FinL", PrimitiveType.Cube, new Vector3(-0.75f, 0.65f, -0.5f), new Vector3(0.18f, 0.75f, 0.65f), Quaternion.Euler(0f, 0f, -20f), darkMat);
            CreateShipPart("FinR", PrimitiveType.Cube, new Vector3(0.75f, 0.65f, -0.5f), new Vector3(0.18f, 0.75f, 0.65f), Quaternion.Euler(0f, 0f, 20f), darkMat);

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject engine = CreateShipPart("Engine_" + side, PrimitiveType.Cylinder, new Vector3(0.72f * side, 0f, -1.25f), new Vector3(0.32f, 0.25f, 0.32f), Quaternion.Euler(90f, 0f, 0f), darkMat);
                GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                glow.name = "EngineGlow" + side;
                glow.transform.SetParent(_ship, false);
                glow.transform.localPosition = new Vector3(0.72f * side, 0f, -1.55f);
                glow.transform.localScale = Vector3.one * 0.32f;
                RemoveCollider(glow);
                glow.GetComponent<MeshRenderer>().sharedMaterial = orange;
                ParticleSystem flame = glow.AddComponent<ParticleSystem>();
                var main = flame.main;
                main.startLifetime = 0.12f;
                main.startSpeed = 4f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
                main.startColor = new Color(1f, 0.25f, 0.03f, 0.75f);
                main.maxParticles = 80;
                var emission = flame.emission;
                emission.rateOverTime = 30f;
                var shape = flame.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 12f;
                shape.radius = 0.05f;
                flame.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                _ = engine;
            }

            GameObject noseLight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            noseLight.name = "QuantumNavLight";
            noseLight.transform.SetParent(_ship, false);
            noseLight.transform.localPosition = new Vector3(0f, 0.18f, 2.58f);
            noseLight.transform.localScale = Vector3.one * 0.12f;
            RemoveCollider(noseLight);
            noseLight.GetComponent<MeshRenderer>().sharedMaterial = cyan;
        }

        private GameObject CreateShipPart(string name, PrimitiveType type, Vector3 position, Vector3 scale, Quaternion rotation, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(_ship, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = rotation;
            RemoveCollider(part);
            MeshRenderer r = part.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = material;
            return part;
        }

        private void BuildSpaceProps()
        {
            // Distant beacons provide scale and navigation landmarks.
            CreateBeacon(new Vector3(130f, 55f, 260f), new Color(0.15f, 0.75f, 1f));
            CreateBeacon(new Vector3(-170f, -40f, 390f), new Color(0.7f, 0.25f, 1f));
            CreateBeacon(new Vector3(90f, -100f, 520f), new Color(1f, 0.25f, 0.08f));
        }

        private void CreateBeacon(Vector3 position, Color color)
        {
            GameObject obj = new GameObject("NavigationBeacon");
            obj.transform.position = position;
            _runtimeObjects.Add(obj);

            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.transform.SetParent(obj.transform, false);
            core.transform.localScale = Vector3.one * 2f;
            RemoveCollider(core);
            core.GetComponent<MeshRenderer>().sharedMaterial = MakeEmissionMaterial(color, 3f);

            LineRenderer beam = obj.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.SetPosition(0, Vector3.zero);
            beam.SetPosition(1, Vector3.up * 18f);
            beam.startWidth = 0.12f;
            beam.endWidth = 0.015f;
            beam.material = MakeUnlitMaterial(new Color(color.r, color.g, color.b, 0.5f));
        }

        private void CreateRing(Transform parent, string name, float radius, float xRot, float zRot, Color color, float width)
        {
            GameObject ring = new GameObject(name);
            ring.transform.SetParent(parent, false);
            ring.transform.localRotation = Quaternion.Euler(xRot, 0f, zRot);
            LineRenderer line = ring.AddComponent<LineRenderer>();
            line.positionCount = 129;
            line.loop = true;
            line.useWorldSpace = false;
            line.startWidth = width;
            line.endWidth = width;
            line.material = MakeUnlitMaterial(color);
            for (int i = 0; i < 129; i++)
            {
                float a = (i / 128f) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            ring.AddComponent<SlowOrbitalRotation>().Speed = new Vector3(0f, 7f, 0f);
        }

        private Material MakeLitMaterial(Color color, float smoothness, float metallic)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        private Material MakeEmissionMaterial(Color color, float intensity)
        {
            Material mat = MakeLitMaterial(color, 0.35f, 0f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * intensity);
            }
            return mat;
        }

        private Material MakeUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = color;
            return mat;
        }

        private Material MakeTransparentMaterial(Color color)
        {
            Material mat = MakeUnlitMaterial(color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            return mat;
        }

        private Material MakeParticleMaterial(Color color)
        {
            // Soft radial particle texture + alpha blending.
            // This removes the visible square billboard edges and makes the
            // nebula read as a soft space cloud.
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Unlit/Texture")
                            ?? Shader.Find("Unlit/Color")
                            ?? Shader.Find("Standard");

            Material mat = new Material(shader);

            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", CreateSoftParticleTexture());

            if (mat.HasProperty("_MainTex"))
                mat.SetTexture("_MainTex", CreateSoftParticleTexture());

            mat.color = color;

            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 1f);

            if (mat.HasProperty("_Blend"))
                mat.SetFloat("_Blend", 0f);

            if (mat.HasProperty("_SrcBlend"))
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);

            if (mat.HasProperty("_DstBlend"))
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

            if (mat.HasProperty("_ZWrite"))
                mat.SetInt("_ZWrite", 0);

            mat.renderQueue = 3000;
            return mat;
        }

        private Texture2D CreateSoftParticleTexture()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            tex.name = "QuantumVerse_SoftParticle";

            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float radius = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / radius;
                    float dy = (y - center) / radius;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    // Smooth falloff: opaque-ish center, feathered edge.
                    float alpha = Mathf.Clamp01(1f - d);
                    alpha = alpha * alpha * (3f - 2f * alpha);

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private void RemoveCollider(GameObject obj)
        {
            Collider c = obj.GetComponent<Collider>();
            if (c == null) return;
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
    }

    public class SlowOrbitalRotation : MonoBehaviour
    {
        public Vector3 Speed = new Vector3(0f, 5f, 0f);
        private void Update() => transform.Rotate(Speed * Time.deltaTime, Space.Self);
    }

    public class OrbitMotion : MonoBehaviour
    {
        private float _speed;
        private float _radius;
        public void Configure(float speed, float radius) { _speed = speed; _radius = radius; }
        private void Update()
        {
            transform.Rotate(Vector3.up, _speed * Time.deltaTime, Space.Self);
            // Keep an intentional orbital tilt while avoiding extra allocations.
            if (_radius > 0f) transform.localPosition = Vector3.zero;
        }
    }

    public class PulseScale : MonoBehaviour
    {
        public float Amplitude = 0.1f;
        private Vector3 _base;
        private void Start() => _base = transform.localScale;
        private void Update() => transform.localScale = _base * (1f + Mathf.Sin(Time.time * 2.2f) * Amplitude);
    }
}
