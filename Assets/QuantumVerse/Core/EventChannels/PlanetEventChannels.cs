using System;
using UnityEngine;

namespace QuantumVerse.Core.EventChannels
{
    /// <summary>
    /// Decoupled ScriptableObject event channel for simple void notifications.
    /// </summary>
    [CreateAssetMenu(fileName = "NewVoidEventChannel", menuName = "QuantumVerse/Events/Void Channel")]
    public class VoidEventChannel : ScriptableObject
    {
        public event Action OnEventRaised;

        public void Raise()
        {
            OnEventRaised?.Invoke();
        }
    }

    /// <summary>
    /// Event data payload emitted when an unexplored or celestial planet is discovered.
    /// </summary>
    public struct PlanetDiscoveredPayload
    {
        public string PlanetID;
        public string PlanetName;
        public Vector3 WorldPosition;
        public float Radius;
    }

    /// <summary>
    /// Event data payload emitted as scanning progress updates or completes.
    /// </summary>
    public struct ScanProgressPayload
    {
        public string PlanetID;
        public float NormalizedProgress; // 0.0 to 1.0
        public string ScanType;
    }

    /// <summary>
    /// Event data payload emitted when a planet's quantum superposition collapses into a definite eigenstate.
    /// </summary>
    public struct StateCollapsedPayload
    {
        public string PlanetID;
        public string CollapsedStateID;
        public string CollapsedStateName;
        public Color ThemeColor;
        public int Seed;
    }
}
