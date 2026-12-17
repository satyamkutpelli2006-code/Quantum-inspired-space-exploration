#if UNITY_EDITOR
using System.Reflection;
using QuantumVerse.Gameplay;
using UnityEditor;
using UnityEngine;

namespace QuantumVerse.EditorTools
{
    public static class SurvivalDeathVerifier
    {
        [MenuItem("QuantumVerse/Tests/Verify Survival Death")]
        public static void VerifyFromMenu()
        {
            RunVerification();
        }

        private static void RunVerification()
        {
            var root = new GameObject("QuantumVerse Death Verification")
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            try
            {
                root.AddComponent<CharacterController>();
                var explorer = root.AddComponent<FirstPersonExplorer>();
                var survival = root.AddComponent<PlayerSurvival>();

                SetPrivateField(survival, "explorer", explorer);
                SetPrivateField(survival, "health", 1f);
                SetPrivateField(survival, "oxygen", 0f);
                SetPrivateField(survival, "food", 100f);
                SetPrivateField(survival, "safeZoneCenter", new Vector3(1000f, 0f, 1000f));

                var advance = typeof(PlayerSurvival).GetMethod("AdvanceSurvival", BindingFlags.Instance | BindingFlags.NonPublic);
                advance?.Invoke(survival, new object[] { 1f });

                if (!survival.IsDead || survival.Health != 0f || explorer.enabled)
                {
                    Debug.LogError("[QuantumVerse Test] FAIL: oxygen-zero damage did not produce death and disable movement.");
                    return;
                }

                Debug.Log("[QuantumVerse Test] PASS: oxygen at zero damaged health, health reached zero, death triggered, and movement was disabled.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void SetPrivateField<T>(PlayerSurvival survival, string fieldName, T value)
        {
            var field = typeof(PlayerSurvival).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field?.SetValue(survival, value);
        }
    }
}
#endif
