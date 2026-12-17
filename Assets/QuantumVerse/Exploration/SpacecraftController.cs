using UnityEngine;
using QuantumVerse.Planets;

namespace QuantumVerse.Exploration
{
    /// <summary>
    /// 6-DOF spacecraft flight controller supporting linear thrust, strafing, elevation, and 3-axis torque.
    /// Incorporates inertia, flight-assist damping, and boost mode.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class SpacecraftController : MonoBehaviour
    {
        [Header("Thrust & Speed")]
        [SerializeField] private float _forwardThrust = 40f;
        [SerializeField] private float _strafeThrust = 25f;
        [SerializeField] private float _verticalThrust = 25f;
        [SerializeField] private float _boostMultiplier = 2.5f;
        [SerializeField] private float _linearDamping = 0.96f;

        [Header("Rotation")]
        [SerializeField] private float _pitchTorque = 60f;
        [SerializeField] private float _yawTorque = 60f;
        [SerializeField] private float _rollTorque = 80f;
        [SerializeField] private float _angularDamping = 0.92f;

        private Rigidbody _rb;
        private ISpacecraftInput _input;
        private Vector3 _currentVelocity;
        private Vector3 _currentAngularVelocity;

        public float CurrentSpeed => _currentVelocity.magnitude;
        public float MaxSpeed => _forwardThrust * _boostMultiplier;
        public Vector3 Velocity => _currentVelocity;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.linearDamping = 0.0f;
            _rb.angularDamping = 0.0f;

            _input = GetComponent<ISpacecraftInput>() ?? gameObject.AddComponent<DesktopSpacecraftInput>();
        }

        private void FixedUpdate()
        {
            HandleFlightPhysics();
            NotifyNearbyPlanets();
        }

        private void HandleFlightPhysics()
        {
            Vector3 moveInput = _input.TranslationInput;
            Vector3 rotInput = _input.RotationInput;
            float boost = _input.IsBoosting ? _boostMultiplier : 1.0f;

            // Translation in local space
            Vector3 thrust = (transform.forward * moveInput.z * _forwardThrust * boost) +
                             (transform.right * moveInput.x * _strafeThrust) +
                             (transform.up * moveInput.y * _verticalThrust);

            _currentVelocity += thrust * Time.fixedDeltaTime;
            _currentVelocity *= _linearDamping;

            _rb.linearVelocity = _currentVelocity;

            // Rotation torque
            Vector3 torque = (transform.right * rotInput.x * _pitchTorque) +
                             (transform.up * rotInput.y * _yawTorque) +
                             (transform.forward * rotInput.z * _rollTorque);

            _currentAngularVelocity += torque * Time.fixedDeltaTime;
            _currentAngularVelocity *= _angularDamping;

            _rb.angularVelocity = _currentAngularVelocity * Mathf.Deg2Rad;
        }

        private void NotifyNearbyPlanets()
        {
            // Scan for nearby planets to trigger discovery
            PlanetInstance[] allPlanets = FindObjectsByType<PlanetInstance>(FindObjectsSortMode.None);
            for (int i = 0; i < allPlanets.Length; i++)
            {
                allPlanets[i].CheckDiscovery(transform.position);
            }
        }
    }
}
