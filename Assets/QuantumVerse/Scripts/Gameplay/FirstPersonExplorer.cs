using UnityEngine;
using UnityEngine.InputSystem;

namespace QuantumVerse.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonExplorer : MonoBehaviour
    {
        public enum CameraMode
        {
            ThirdPerson,
            FirstPerson
        }

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.5f;
        [SerializeField] private float runSpeed = 9f;
        [SerializeField] private float jumpHeight = 1.6f;
        [SerializeField] private float gravity = -24f;

        [Header("Camera Configuration")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private CameraMode cameraMode = CameraMode.ThirdPerson;
        [SerializeField] private float mouseSensitivity = 0.16f;
        [SerializeField] private float maximumLookAngle = 80f;
        [SerializeField] private float minimumLookAngle = -75f;

        [Header("Third Person Camera Settings")]
        [SerializeField] private Vector3 thirdPersonOffset = new Vector3(0.45f, 1.75f, -2.85f);
        [SerializeField] private Vector3 firstPersonOffset = new Vector3(0f, 1.65f, 0f);
        [SerializeField] private float cameraCollisionRadius = 0.25f;
        [SerializeField] private float cameraSmoothSpeed = 25f;
        [SerializeField] private LayerMask cameraObstacleMask = ~0;

        private CharacterController controller;
        private PlayerSurvival survival;
        private float verticalVelocity;
        private float cameraPitch;
        private float cameraYaw;
        private Vector3 currentCameraLocalPos;

        public bool IsMoving { get; private set; }
        public bool IsRunning { get; private set; }
        public Camera PlayerCamera => playerCamera;
        public CameraMode Mode => cameraMode;
        public float CameraPitch => cameraPitch;
        public float CameraYaw => cameraYaw;
        public bool InputBlocked { get; set; } = false;
        public bool IsCinematicActive { get; set; } = false;

        public void ResetCameraAfterCinematic()
        {
            IsCinematicActive = false;
            InputBlocked = false;
            if (playerCamera != null)
            {
                playerCamera.transform.SetParent(transform);
                currentCameraLocalPos = cameraMode == CameraMode.ThirdPerson ? thirdPersonOffset : firstPersonOffset;
                playerCamera.transform.localPosition = currentCameraLocalPos;
                playerCamera.transform.localRotation = Quaternion.identity;
            }
            cameraPitch = 0f;
            cameraYaw = transform.eulerAngles.y;
            LockCursor();
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            survival = GetComponent<PlayerSurvival>();
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }
            cameraYaw = transform.eulerAngles.y;
            currentCameraLocalPos = cameraMode == CameraMode.ThirdPerson ? thirdPersonOffset : firstPersonOffset;
        }

        private void Start()
        {
            LockCursor();
            if (playerCamera != null)
            {
                playerCamera.transform.localPosition = currentCameraLocalPos;
            }
        }

        private void Update()
        {
            if (IsCinematicActive || InputBlocked)
            {
                return;
            }

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null)
            {
                return;
            }

            var inMenu = QuantumVerse.UI.QuantumVerseMasterHUD.Instance != null &&
                         QuantumVerse.UI.QuantumVerseMasterHUD.Instance.State != QuantumVerse.UI.QuantumVerseMasterHUD.MenuState.Gameplay;

            if (inMenu)
            {
                // In menu: cursor unlocked, character movement paused
                UpdateCameraPosition();
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && !inMenu)
            {
                LockCursor();
            }

            // Optional toggle camera mode with V key
            if (keyboard.vKey.wasPressedThisFrame)
            {
                cameraMode = cameraMode == CameraMode.ThirdPerson ? CameraMode.FirstPerson : CameraMode.ThirdPerson;
            }

            Look(mouse);
            Move(keyboard);
            UpdateCameraPosition();
        }

        private void Look(Mouse mouse)
        {
            if (mouse == null || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            var look = mouse.delta.ReadValue() * mouseSensitivity;
            cameraYaw += look.x;
            transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);

            cameraPitch = Mathf.Clamp(cameraPitch - look.y, minimumLookAngle, maximumLookAngle);
            if (playerCamera != null)
            {
                playerCamera.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
            }
        }

        private void Move(Keyboard keyboard)
        {
            var input = Vector2.zero;
            if (keyboard.wKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed) input.y -= 1f;
            if (keyboard.dKey.isPressed) input.x += 1f;
            if (keyboard.aKey.isPressed) input.x -= 1f;
            input = Vector2.ClampMagnitude(input, 1f);

            IsMoving = input.sqrMagnitude > 0.01f;
            var runKeyHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            IsRunning = IsMoving && runKeyHeld && (survival == null || survival.Energy > 0.5f);
            var speed = IsRunning ? runSpeed : walkSpeed;
            var horizontal = (transform.right * input.x + transform.forward * input.y) * speed;

            if (controller.isGrounded)
            {
                verticalVelocity = -2f;
                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                }
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }

            horizontal.y = verticalVelocity;
            controller.Move(horizontal * Time.deltaTime);
        }

        private void UpdateCameraPosition()
        {
            if (playerCamera == null)
            {
                return;
            }

            Vector3 targetLocalPos;

            if (cameraMode == CameraMode.ThirdPerson)
            {
                // Orbit offset with pitch angle for cinematic third-person view
                var pitchRot = Quaternion.Euler(cameraPitch * 0.7f, 0f, 0f);
                var rotatedOffset = pitchRot * new Vector3(thirdPersonOffset.x, 0f, thirdPersonOffset.z);
                targetLocalPos = new Vector3(rotatedOffset.x, thirdPersonOffset.y + rotatedOffset.y, rotatedOffset.z);

                // Origin slightly behind player shoulder to prevent raycast from starting inside player's capsule
                var pivotWorld = transform.position + Vector3.up * thirdPersonOffset.y;
                var castOrigin = pivotWorld + transform.TransformDirection(new Vector3(thirdPersonOffset.x * 0.5f, 0f, -0.45f));
                var targetWorld = transform.TransformPoint(targetLocalPos);
                var dir = targetWorld - castOrigin;
                var dist = dir.magnitude;

                if (dist > 0.05f)
                {
                    var hits = Physics.SphereCastAll(castOrigin, cameraCollisionRadius, dir.normalized, dist, cameraObstacleMask, QueryTriggerInteraction.Ignore);
                    if (hits != null && hits.Length > 0)
                    {
                        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                        for (var i = 0; i < hits.Length; i++)
                        {
                            var h = hits[i];
                            if (h.collider.transform.root == transform.root) continue;
                            if (h.collider.GetComponentInParent<FirstPersonExplorer>() != null) continue;
                            if (h.collider.isTrigger) continue;

                            var hitDist = Mathf.Max(0.5f, h.distance - 0.15f);
                            targetWorld = castOrigin + dir.normalized * hitDist;
                            targetLocalPos = transform.InverseTransformPoint(targetWorld);
                            break;
                        }
                    }
                }
            }
            else
            {
                targetLocalPos = firstPersonOffset;
            }

            currentCameraLocalPos = Vector3.Lerp(currentCameraLocalPos, targetLocalPos, Time.deltaTime * cameraSmoothSpeed);
            playerCamera.transform.localPosition = currentCameraLocalPos;
        }

        public Ray GetAimRay()
        {
            if (playerCamera == null)
            {
                return new Ray(transform.position + Vector3.up * 1.6f, transform.forward);
            }

            return playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }

        public Vector3 GetAimTargetPoint(float maxDistance = 100f)
        {
            var ray = GetAimRay();
            var hits = Physics.RaycastAll(ray, maxDistance, ~0, QueryTriggerInteraction.Ignore);
            if (hits != null && hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                for (var i = 0; i < hits.Length; i++)
                {
                    var h = hits[i];
                    if (h.collider.transform.root == transform.root) continue;
                    if (h.collider.GetComponentInParent<FirstPersonExplorer>() != null) continue;
                    return h.point;
                }
            }
            return ray.origin + ray.direction * maxDistance;
        }

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
