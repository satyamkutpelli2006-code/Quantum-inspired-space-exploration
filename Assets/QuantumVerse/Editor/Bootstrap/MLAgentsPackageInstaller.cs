#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace QuantumVerse.EditorTools.Bootstrap
{
    public static class MLAgentsPackageInstaller
    {
        private const double TimeoutSeconds = 600;
        private static readonly string[] PackagesToAdd = { "com.unity.ml-agents@4.0.0" };
        private static AddAndRemoveRequest request;
        private static double deadline;

        public static void Install()
        {
            Debug.Log($"[QuantumVerse PPO Setup] Adding: {string.Join(", ", PackagesToAdd)}");
            request = Client.AddAndRemove(PackagesToAdd, new string[0]);
            deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (request == null)
            {
                return;
            }
            if (!request.IsCompleted)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    EditorApplication.update -= Poll;
                    Debug.LogError("[QuantumVerse PPO Setup] Timed out waiting for UPM.");
                    EditorApplication.Exit(2);
                }
                return;
            }

            EditorApplication.update -= Poll;
            if (request.Status == StatusCode.Success)
            {
                var resolved = request.Result.Select(package => $"{package.name}@{package.version}");
                Debug.Log($"[QuantumVerse PPO Setup] Resolved: {string.Join(", ", resolved)}");
                EditorApplication.Exit(0);
                return;
            }

            Debug.LogError($"[QuantumVerse PPO Setup] Package install failed: {request.Error?.message}");
            EditorApplication.Exit(1);
        }
    }
}
#endif
