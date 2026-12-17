using UnityEngine;
using QuantumVerse.Quantum;

namespace QuantumVerse.Planets
{
    /// <summary>Gives the unresolved planet a living quantum surface before collapse.</summary>
    [RequireComponent(typeof(QuantumStateController))]
    public class QuantumSurfacePulse : MonoBehaviour
    {
        private QuantumStateController _controller;
        private MeshRenderer _renderer;
        private Material _material;
        private Color _base;

        private void Awake()
        {
            _controller = GetComponent<QuantumStateController>();
            _renderer = GetComponent<MeshRenderer>();
            if (_renderer == null) _renderer = gameObject.AddComponent<MeshRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _material = new Material(shader);
            _material.name = "QuantumSurface_Dynamic";
            _renderer.sharedMaterial = _material;
        }

        private void Update()
        {
            if (_controller == null || _material == null || _controller.State == null) return;

            if (_controller.IsCollapsed && _controller.CollapsedState != null)
            {
                _material.color = _controller.CollapsedState.ThemeColor;
                if (_material.HasProperty("_Smoothness")) _material.SetFloat("_Smoothness", _controller.CollapsedState.StateId == "ocean" ? .82f : .35f);
                return;
            }

            Color blend = Color.black;
            foreach (var entry in _controller.State.Entries) blend += entry.Definition.ThemeColor * entry.Probability;
            float pulse = .92f + Mathf.Sin(Time.time * 2.1f) * .08f;
            _base = blend * pulse;
            _material.color = _base;
            if (_material.HasProperty("_Smoothness")) _material.SetFloat("_Smoothness", .6f + Mathf.Sin(Time.time * 1.7f) * .1f);
            transform.Rotate(Vector3.up, Time.deltaTime * 2.5f, Space.Self);
        }
    }
}
