using UnityEngine;
using QuantumVerse.Quantum;

namespace QuantumVerse.Planets
{
    /// <summary>
    /// Cinematic wave-function collapse feedback built from runtime particles and line rings.
    /// </summary>
    public class QuantumCollapseVFX : MonoBehaviour
    {
        private QuantumStateController _controller;
        private ParticleSystem _burst;
        private Transform _rings;
        private float _effectTimer;
        private Material _ringMaterial;

        private void Awake()
        {
            _controller = GetComponent<QuantumStateController>();
            BuildVFX();
        }

        private void OnEnable()
        {
            if (_controller != null) _controller.OnStateCollapsed += PlayCollapse;
        }

        private void OnDisable()
        {
            if (_controller != null) _controller.OnStateCollapsed -= PlayCollapse;
        }

        private void Update()
        {
            if (_rings != null)
            {
                float t = Mathf.Clamp01(_effectTimer / 2.5f);
                float pulse = 1f + Mathf.Sin(Time.time * 5f) * 0.05f;
                _rings.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, 1f - t) * pulse;
            }
            if (_effectTimer > 0f) _effectTimer -= Time.deltaTime;
        }

        private void BuildVFX()
        {
            _rings = new GameObject("QuantumCollapse_Rings").transform;
            _rings.SetParent(transform, false);
            _ringMaterial = MakeMaterial(new Color(0.1f, 0.9f, 1f, 0.75f));

            for (int ringIndex = 0; ringIndex < 3; ringIndex++)
            {
                GameObject ring = new GameObject("CollapseRing_" + ringIndex);
                ring.transform.SetParent(_rings, false);
                ring.transform.localRotation = Quaternion.Euler(ringIndex * 37f, ringIndex * 51f, ringIndex * 13f);
                LineRenderer lr = ring.AddComponent<LineRenderer>();
                lr.positionCount = 97;
                lr.loop = true;
                lr.useWorldSpace = false;
                lr.startWidth = 0.12f;
                lr.endWidth = 0.12f;
                lr.material = _ringMaterial;
                for (int i = 0; i < 97; i++)
                {
                    float a = (i / 96f) * Mathf.PI * 2f;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a) * (28f + ringIndex * 6f), 0f, Mathf.Sin(a) * (28f + ringIndex * 6f)));
                }
                ring.SetActive(false);
            }

            GameObject burstObj = new GameObject("QuantumCollapse_Burst");
            burstObj.transform.SetParent(transform, false);
            _burst = burstObj.AddComponent<ParticleSystem>();
            var main = _burst.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(10f, 28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.35f);
            main.startColor = new Color(0.15f, 0.9f, 1f, 0.9f);
            main.maxParticles = 500;
            var emission = _burst.emission;
            emission.enabled = false;
            var shape = _burst.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 3f;
            var renderer = _burst.GetComponent<ParticleSystemRenderer>();
            renderer.material = MakeMaterial(new Color(0.2f, 0.85f, 1f, 1f));
        }

        private void PlayCollapse(QuantumStateDefinition state)
        {
            _effectTimer = 2.5f;
            if (_rings != null)
            {
                foreach (Transform ring in _rings)
                {
                    ring.gameObject.SetActive(true);
                    ring.localScale = Vector3.one * 1.8f;
                }
            }

            if (_burst != null)
            {
                var main = _burst.main;
                Color c = state != null ? state.ThemeColor : new Color(0.1f, 0.9f, 1f);
                main.startColor = new Color(c.r, c.g, c.b, 0.9f);
                _burst.Clear();
                _burst.Emit(220);
            }

            if (state != null && _ringMaterial != null)
                _ringMaterial.color = new Color(state.ThemeColor.r, state.ThemeColor.g, state.ThemeColor.b, 0.75f);
        }

        private Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = color;
            return mat;
        }
    }
}
