using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace QuantumVerse
{
    /// <summary>
    /// Connects the Unity 3D Simulation with the Python ML Inference Server (Flask REST API).
    /// Queries trained PyTorch PPO/DQN models and Deep Biome Classifiers in real time.
    /// </summary>
    public sealed class PythonMLBridge : MonoBehaviour
    {
        [Header("API Configuration")]
        [SerializeField] private string serverUrl = "http://localhost:5000";
        [SerializeField] private bool autoConnect = true;

        public bool IsConnected { get; private set; }
        public string ServerStatus { get; private set; } = "Initializing...";

        private void Start()
        {
            if (autoConnect)
            {
                StartCoroutine(CheckHealthRoutine());
            }
        }

        public IEnumerator CheckHealthRoutine(Action<bool> callback = null)
        {
            using (var request = UnityWebRequest.Get($"{serverUrl}/health"))
            {
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    IsConnected = true;
                    ServerStatus = "Connected to Python ML Server";
                    callback?.Invoke(true);
                }
                else
                {
                    IsConnected = false;
                    ServerStatus = "Python ML Server offline (Using internal C# agent)";
                    callback?.Invoke(false);
                }
            }
        }

        public IEnumerator RequestRLAction(float[] stateVector, string agentType, Action<int, string> onActionReceived)
        {
            var payload = new RLRequestPayload { state = stateVector, agent_type = agentType };
            var json = JsonUtility.ToJson(payload);

            using (var request = new UnityWebRequest($"{serverUrl}/select_action", "POST"))
            {
                var bodyRaw = Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    var response = JsonUtility.FromJson<RLResponsePayload>(request.downloadHandler.text);
                    onActionReceived?.Invoke(response.action_index, response.action_name);
                }
                else
                {
                    Debug.LogWarning($"[PythonMLBridge] Error requesting action: {request.error}. Defaulting to Collapse.");
                    onActionReceived?.Invoke(4, "Collapse State");
                }
            }
        }

        [Serializable]
        private class RLRequestPayload
        {
            public float[] state;
            public string agent_type;
        }

        [Serializable]
        private class RLResponsePayload
        {
            public int action_index;
            public string action_name;
        }
    }
}
