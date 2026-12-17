using UnityEngine;
using QuantumVerse.Core.Math;
using QuantumVerse.Quantum;

namespace QuantumVerse.ProcGen
{
    public interface IPlanetEnvironmentGenerator
    {
        void GenerateEnvironment(GameObject planetTarget, QuantumStateDefinition stateDef, int seed, float baseRadius);
    }

    /// <summary>
    /// Generates a procedural deformed spherical 3D mesh for the planet according to the collapsed quantum state.
    /// Employs deterministic fractal noise displacement, normal reconstruction, and biome vertex tinting.
    /// </summary>
    public class ProceduralPlanetMeshGenerator : MonoBehaviour, IPlanetEnvironmentGenerator
    {
        [Header("Mesh Detail")]
        [Range(16, 128)]
        [SerializeField] private int _latitudeSegments = 48;
        [Range(16, 128)]
        [SerializeField] private int _longitudeSegments = 48;

        public void GenerateEnvironment(GameObject planetTarget, QuantumStateDefinition stateDef, int seed, float baseRadius)
        {
            if (planetTarget == null || stateDef == null) return;

            MeshFilter filter = planetTarget.GetComponent<MeshFilter>();
            if (filter == null) filter = planetTarget.AddComponent<MeshFilter>();

            MeshRenderer renderer = planetTarget.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = planetTarget.AddComponent<MeshRenderer>();

            Mesh mesh = BuildDeformedSphereMesh(stateDef, seed, baseRadius);
            filter.sharedMesh = mesh;

            SphereCollider sphereCollider = planetTarget.GetComponent<SphereCollider>();
            if (sphereCollider != null)
            {
                sphereCollider.radius = baseRadius * 1.05f;
            }

            ApplyPlanetMaterial(renderer, stateDef);

            // Optional Liquid Ocean sphere for oceanic eigenstate
            Transform oceanChild = planetTarget.transform.Find("OceanSphere");
            if (stateDef.HasLiquidOcean)
            {
                if (oceanChild == null)
                {
                    GameObject oceanObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    oceanObj.name = "OceanSphere";
                    oceanObj.transform.SetParent(planetTarget.transform, false);
                    oceanObj.transform.localScale = Vector3.one * (baseRadius * 2.05f);

                    Collider c = oceanObj.GetComponent<Collider>();
                    if (c != null)
                    {
                        if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
                    }

                    oceanChild = oceanObj.transform;
                }

                MeshRenderer oceanRend = oceanChild.GetComponent<MeshRenderer>();
                if (oceanRend != null)
                {
                    Shader oceanShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Diffuse");
                    if (oceanShader != null)
                    {
                        Material oceanMat = new Material(oceanShader);
                        oceanMat.color = new Color(0.05f, 0.35f, 0.85f, 0.8f);
                        if (oceanMat.HasProperty("_Smoothness")) oceanMat.SetFloat("_Smoothness", 0.95f);
                        if (oceanMat.HasProperty("_Metallic")) oceanMat.SetFloat("_Metallic", 0.1f);
                        oceanRend.sharedMaterial = oceanMat;
                    }
                }
            }
            else if (oceanChild != null)
            {
                if (Application.isPlaying) Destroy(oceanChild.gameObject); else DestroyImmediate(oceanChild.gameObject);
            }
        }

        public Mesh BuildDeformedSphereMesh(QuantumStateDefinition stateDef, int seed, float radius)
        {
            Mesh mesh = new Mesh();
            mesh.name = $"PlanetMesh_{stateDef.StateId}_{seed}";

            int lat = _latitudeSegments;
            int lon = _longitudeSegments;

            Vector3[] vertices = new Vector3[(lat + 1) * (lon + 1)];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector2[] uvs = new Vector2[vertices.Length];
            Color[] colors = new Color[vertices.Length];
            int[] triangles = new int[lat * lon * 6];

            float seedOffset = (seed % 10000) * 0.1337f;
            float amp = stateDef.ElevationAmplitude * (radius * 0.12f);
            float freq = stateDef.NoiseFrequency;
            int octaves = stateDef.NoiseOctaves;

            for (int i = 0; i <= lat; i++)
            {
                float v = (float)i / lat;
                float theta = v * Mathf.PI;
                float sinTheta = Mathf.Sin(theta);
                float cosTheta = Mathf.Cos(theta);

                for (int j = 0; j <= lon; j++)
                {
                    float u = (float)j / lon;
                    float phi = u * Mathf.PI * 2f;
                    float sinPhi = Mathf.Sin(phi);
                    float cosPhi = Mathf.Cos(phi);

                    Vector3 unitDir = new Vector3(sinTheta * cosPhi, cosTheta, sinTheta * sinPhi);

                    Vector3 samplePos = (unitDir * freq) + new Vector3(seedOffset, seedOffset * 0.5f, -seedOffset);
                    float noise = FastNoise.FractalNoise3D(samplePos, octaves, 0.5f, 2.0f, 1.0f);

                    float elevation;
                    if (stateDef.StateId == "ocean")
                    {
                        elevation = Mathf.Pow(noise, 2.0f) * amp;
                    }
                    else if (stateDef.StateId == "volcanic")
                    {
                        elevation = Mathf.Abs(noise - 0.5f) * 2f * amp * 1.3f;
                    }
                    else if (stateDef.StateId == "frozen")
                    {
                        elevation = Mathf.Clamp01(noise * 1.2f) * amp;
                    }
                    else // forest / default
                    {
                        elevation = (noise - 0.2f) * amp;
                    }

                    int index = i * (lon + 1) + j;
                    vertices[index] = unitDir * (radius + elevation);
                    normals[index] = unitDir;
                    uvs[index] = new Vector2(u, v);

                    float t = Mathf.Clamp01(elevation / Mathf.Max(0.01f, amp));
                    colors[index] = Color.Lerp(stateDef.SurfaceLowColor, stateDef.SurfaceHighColor, t);
                }
            }

            int triIndex = 0;
            for (int i = 0; i < lat; i++)
            {
                for (int j = 0; j < lon; j++)
                {
                    int first = i * (lon + 1) + j;
                    int second = first + lon + 1;

                    triangles[triIndex++] = first;
                    triangles[triIndex++] = second;
                    triangles[triIndex++] = first + 1;

                    triangles[triIndex++] = second;
                    triangles[triIndex++] = second + 1;
                    triangles[triIndex++] = first + 1;
                }
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return mesh;
        }

        private void ApplyPlanetMaterial(MeshRenderer renderer, QuantumStateDefinition stateDef)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") 
                         ?? Shader.Find("Standard")
                         ?? Shader.Find("Diffuse");

            if (shader == null) return;

            Material mat = new Material(shader);
            mat.name = $"Mat_{stateDef.StateId}";
            mat.color = stateDef.ThemeColor;

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", stateDef.StateId == "ocean" ? 0.85f : 0.3f);
            }
            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", stateDef.StateId == "frozen" ? 0.2f : 0.05f);
            }

            renderer.sharedMaterial = mat;
        }
    }
}
