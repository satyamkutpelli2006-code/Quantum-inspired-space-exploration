using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace QuantumVerse.Exploration
{
    public interface ISpacecraftInput
    {
        Vector3 TranslationInput { get; }
        Vector3 RotationInput { get; }
        bool IsBoosting { get; }
        bool IsScanning { get; }
        bool TriggerCollapse { get; }
        bool TriggerReload { get; }
    }

    /// <summary>
    /// Cross-platform spacecraft flight and sensor input provider.
    /// Defensively supports both modern Unity Input System and Legacy Input Manager.
    /// </summary>
    public class DesktopSpacecraftInput : MonoBehaviour, ISpacecraftInput
    {
        public Vector3 TranslationInput { get; private set; }
        public Vector3 RotationInput { get; private set; }
        public bool IsBoosting { get; private set; }
        public bool IsScanning { get; private set; }
        public bool TriggerCollapse { get; private set; }
        public bool TriggerReload { get; private set; }

        private void Update()
        {
            bool handledByNewSystem = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                handledByNewSystem = true;
                var kb = Keyboard.current;
                var mouse = Mouse.current;

                float forward = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                float strafe = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float elevate = (kb.spaceKey.isPressed ? 1f : 0f) - (kb.leftCtrlKey.isPressed ? 1f : 0f);

                TranslationInput = new Vector3(strafe, elevate, forward);

                float pitch = 0f;
                float yaw = 0f;
                if (mouse != null)
                {
                    Vector2 delta = mouse.delta.ReadValue() * 0.1f;
                    pitch = -delta.y;
                    yaw = delta.x;
                }

                if (kb.upArrowKey.isPressed) pitch = -1f;
                if (kb.downArrowKey.isPressed) pitch = 1f;
                if (kb.rightArrowKey.isPressed) yaw = 1f;
                if (kb.leftArrowKey.isPressed) yaw = -1f;

                float roll = (kb.qKey.isPressed ? 1f : 0f) - (kb.eKey.isPressed ? 1f : 0f);
                RotationInput = new Vector3(pitch, yaw, roll);

                IsBoosting = kb.leftShiftKey.isPressed;
                IsScanning = (mouse != null && mouse.leftButton.isPressed) || kb.fKey.isPressed;
                TriggerCollapse = kb.enterKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame;
                TriggerReload = kb.lKey.wasPressedThisFrame;
            }
#endif

            if (!handledByNewSystem)
            {
                try
                {
                    float forward = Input.GetKey(KeyCode.W) ? 1f : (Input.GetKey(KeyCode.S) ? -1f : 0f);
                    float strafe = Input.GetKey(KeyCode.D) ? 1f : (Input.GetKey(KeyCode.A) ? -1f : 0f);
                    float elevate = Input.GetKey(KeyCode.Space) ? 1f : (Input.GetKey(KeyCode.LeftControl) ? -1f : 0f);

                    TranslationInput = new Vector3(strafe, elevate, forward);

                    float pitch = -Input.GetAxis("Mouse Y");
                    float yaw = Input.GetAxis("Mouse X");
                    float roll = (Input.GetKey(KeyCode.Q) ? 1f : 0f) - (Input.GetKey(KeyCode.E) ? 1f : 0f);

                    if (Input.GetKey(KeyCode.UpArrow)) pitch = -1f;
                    if (Input.GetKey(KeyCode.DownArrow)) pitch = 1f;
                    if (Input.GetKey(KeyCode.RightArrow)) yaw = 1f;
                    if (Input.GetKey(KeyCode.LeftArrow)) yaw = -1f;

                    RotationInput = new Vector3(pitch, yaw, roll);

                    IsBoosting = Input.GetKey(KeyCode.LeftShift);
                    IsScanning = Input.GetMouseButton(0) || Input.GetKey(KeyCode.F);
                    TriggerCollapse = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R);
                    TriggerReload = Input.GetKeyDown(KeyCode.L);
                }
                catch
                {
                    // Catch potential legacy input exception if only New Input is active
                }
            }
        }
    }
}
