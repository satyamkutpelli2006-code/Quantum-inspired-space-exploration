using UnityEngine;
using QuantumVerse.Quantum;

namespace QuantumVerse.Planets
{
    /// <summary>
    /// Visualizes the quantum superposition state around the planet prior to collapse,
    /// blending atmosphere colors proportionally to the superposition probabilities.
    /// </summary>
    [RequireComponent(typeof(PlanetInstance))]
    public class PlanetVisualizer : MonoBehaviour
    {
        [Header("Atmosphere Aura")]
        [SerializeField] private Transform _atmosphereTransform;
        [SerializeField] private MeshRenderer _atmosphereRenderer;
        [SerializeField] private float _pulseSpeed = 1.5f;

        private PlanetInstance _planet;
        private Material _atmosphereMaterial;

        private void Awake()
        {
            _planet = GetComponent<PlanetInstance>();
            SetupAtmosphere();
        }

        private void SetupAtmosphere()
        {
            if (_atmosphereTransform == null)
            {
                Transform existing = transform.Find("AtmosphereShield");
                if (existing != null)
                {
                    _atmosphereTransform = existing;
                }
                else
                {
                    GameObject atmosObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    atmosObj.name = "AtmosphereShield";
                    atmosObj.transform.SetParent(transform, false);
                    atmosObj.transform.localScale = Vector3.one * (_planet.Radius * 2.3f);

                    Collider c = atmosObj.GetComponent<Collider>();
                    if (c != null) Destroy(c);

                    _atmosphereTransform = atmosObj.transform;
                }
            }

            if (_atmosphereRenderer == null && _atmosphereTransform != null)
            {
                _atmosphereRenderer = _atmosphereTransform.GetComponent<MeshRenderer>();
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") 
                             ?? Shader.Find("Unlit/Color") 
                             ?? Shader.Find("Standard");

                _atmosphereMaterial = new Material(shader);
                if (_atmosphereMaterial.HasProperty("_Surface")) _atmosphereMaterial.SetFloat("_Surface", 1f);
                if (_atmosphereMaterial.HasProperty("_Blend")) _atmosphereMaterial.SetFloat("_Blend", 0f);
                if (_atmosphereMaterial.HasProperty("_SrcBlend")) _atmosphereMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (_atmosphereMaterial.HasProperty("_DstBlend")) _atmosphereMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (_atmosphereMaterial.HasProperty("_ZWrite")) _atmosphereMaterial.SetInt("_ZWrite", 0);
                _atmosphereMaterial.renderQueue = 3000;
                _atmosphereRenderer.sharedMaterial = _atmosphereMaterial;
            }
        }

        private void Update()
        {
            if (_planet == null || _planet.QuantumController == null) return;

            var controller = _planet.QuantumController;
            if (controller.IsCollapsed)
            {
                // Solid collapsed atmosphere color
                if (_atmosphereMaterial != null && controller.CollapsedState != null)
                {
                    _atmosphereMaterial.color = controller.CollapsedState.AtmosphereColor;
                }
                return;
            }

            // In superposition: compute blended quantum chromatic field
            Color blendedColor = Color.clear;
            var entries = controller.State.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                blendedColor += entry.Definition.ThemeColor * entry.Probability;
            }

            // Quantum wave pulse effect
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * _pulseSpeed);
            blendedColor.a = 0.35f * pulse;

            if (_atmosphereMaterial != null)
            {
                _atmosphereMaterial.color = blendedColor;
            }
        }
    }
}
