using UnityEngine;

namespace QuantumVerse.Exploration
{
    /// <summary>
    /// Smoothly rotates celestial bodies, planetary atmospheres, orbiting moons, and asteroid belts.
    /// Adds dynamic cosmic movement to the space exploration scene.
    /// </summary>
    public class CelestialOrbitRotator : MonoBehaviour
    {
        [Header("Rotation Axis & Speed")]
        [SerializeField] private Vector3 _rotationAxis = Vector3.up;
        [SerializeField] private float _rotationSpeed = 1.5f;
        [SerializeField] private bool _useRandomSpeedVariation = false;

        private void Start()
        {
            if (_useRandomSpeedVariation)
            {
                _rotationSpeed *= Random.Range(0.85f, 1.25f);
            }
        }

        private void Update()
        {
            transform.Rotate(_rotationAxis, _rotationSpeed * Time.deltaTime, Space.Self);
        }
    }
}
