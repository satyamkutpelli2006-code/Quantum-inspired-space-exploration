using UnityEngine;

namespace QuantumVerse.UI
{
    public sealed class CrosshairOverlay : MonoBehaviour
    {
        [SerializeField] private Color crosshairColor = new Color(0.35f, 0.85f, 1.0f, 0.75f);
        [SerializeField] private float size = 12f;
        [SerializeField] private float thickness = 2f;
        [SerializeField] private float gap = 5f;

        private Texture2D texture;
        private GUIStyle style;

        private void Awake()
        {
            texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();

            style = new GUIStyle();
        }

        private void OnGUI()
        {
            if (Cursor.lockState != CursorLockMode.Locked || QuantumVerse.Exploration.OrbitalShuttleLauncher.IsDescentIntroActive)
            {
                return;
            }

            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var prevColor = GUI.color;
            GUI.color = crosshairColor;

            // Top
            GUI.DrawTexture(new Rect(center.x - thickness * 0.5f, center.y - gap - size, thickness, size), texture);
            // Bottom
            GUI.DrawTexture(new Rect(center.x - thickness * 0.5f, center.y + gap, thickness, size), texture);
            // Left
            GUI.DrawTexture(new Rect(center.x - gap - size, center.y - thickness * 0.5f, size, thickness), texture);
            // Right
            GUI.DrawTexture(new Rect(center.x + gap, center.y - thickness * 0.5f, size, thickness), texture);

            // Center Dot
            GUI.DrawTexture(new Rect(center.x - 1.5f, center.y - 1.5f, 3f, 3f), texture);

            GUI.color = prevColor;
        }

        private void OnDestroy()
        {
            if (texture != null)
            {
                Destroy(texture);
            }
        }
    }
}
