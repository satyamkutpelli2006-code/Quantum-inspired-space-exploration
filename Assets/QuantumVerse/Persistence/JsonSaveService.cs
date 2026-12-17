using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using QuantumVerse.Planets;
using QuantumVerse.Quantum;

namespace QuantumVerse.Persistence
{
    [Serializable]
    public class StateProbabilityRecord
    {
        public string StateId;
        public float Probability;

        public StateProbabilityRecord() { }

        public StateProbabilityRecord(string id, float prob)
        {
            StateId = id;
            Probability = prob;
        }
    }

    /// <summary>
    /// Serializable DTO for persisting planetary quantum states and discoveries.
    /// </summary>
    [Serializable]
    public class PlanetSaveData
    {
        public string PlanetId;
        public string PlanetName;
        public int Seed;
        public bool IsDiscovered;
        public bool IsCollapsed;
        public string CollapsedStateId;
        public string CollapsedStateName;
        public string Timestamp;
        public List<StateProbabilityRecord> FinalProbabilities = new List<StateProbabilityRecord>();
    }

    public interface ISaveService
    {
        bool SavePlanet(PlanetInstance planet);
        PlanetSaveData LoadPlanet(string planetId);
        bool HasSave(string planetId);
        bool LoadAndApplyPlanet(PlanetInstance planet);
    }

    /// <summary>
    /// Robust atomic JSON file persistence implementation for QuantumVerse.
    /// Writes files to Application.persistentDataPath/QuantumVerse/Saves/.
    /// </summary>
    public class JsonSaveService : MonoBehaviour, ISaveService
    {
        private string SaveDirectory => Path.Combine(Application.persistentDataPath, "QuantumVerse", "Saves");

        private void Awake()
        {
            EnsureDirectoryExists();
        }

        private void EnsureDirectoryExists()
        {
            if (!Directory.Exists(SaveDirectory))
            {
                Directory.CreateDirectory(SaveDirectory);
            }
        }

        public string GetFilePath(string planetId)
        {
            return Path.Combine(SaveDirectory, $"planet_{planetId}.json");
        }

        public bool SavePlanet(PlanetInstance planet)
        {
            if (planet == null)
            {
                Debug.LogError("[SaveSystem] Cannot save null planet reference.");
                return false;
            }

            try
            {
                EnsureDirectoryExists();

                PlanetSaveData data = new PlanetSaveData
                {
                    PlanetId = planet.PlanetId,
                    PlanetName = planet.PlanetName,
                    Seed = planet.Seed,
                    IsDiscovered = planet.IsDiscovered,
                    IsCollapsed = planet.QuantumController.IsCollapsed,
                    CollapsedStateId = planet.QuantumController.CollapsedState != null ? planet.QuantumController.CollapsedState.StateId : string.Empty,
                    CollapsedStateName = planet.QuantumController.CollapsedState != null ? planet.QuantumController.CollapsedState.DisplayName : string.Empty,
                    Timestamp = DateTime.UtcNow.ToString("o")
                };

                if (planet.QuantumController.State != null)
                {
                    foreach (var entry in planet.QuantumController.State.Entries)
                    {
                        data.FinalProbabilities.Add(new StateProbabilityRecord(entry.Definition.StateId, entry.Probability));
                    }
                }

                string json = JsonUtility.ToJson(data, true);
                string filePath = GetFilePath(planet.PlanetId);

                // Atomic write via temporary file
                string tempPath = filePath + ".tmp";
                File.WriteAllText(tempPath, json);
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
                File.Move(tempPath, filePath);

                Debug.Log($"[SaveSystem] Successfully saved planet {planet.PlanetId} to {filePath}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed saving planet {planet.PlanetId}: {ex.Message}");
                return false;
            }
        }

        public PlanetSaveData LoadPlanet(string planetId)
        {
            string filePath = GetFilePath(planetId);
            if (!File.Exists(filePath))
            {
                Debug.LogWarning($"[SaveSystem] No save file found for planet {planetId} at {filePath}");
                return null;
            }

            try
            {
                string json = File.ReadAllText(filePath);
                return JsonUtility.FromJson<PlanetSaveData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed loading planet {planetId}: {ex.Message}");
                return null;
            }
        }

        public bool HasSave(string planetId)
        {
            return File.Exists(GetFilePath(planetId));
        }

        public bool LoadAndApplyPlanet(PlanetInstance planet)
        {
            if (planet == null) return false;

            PlanetSaveData data = LoadPlanet(planet.PlanetId);
            if (data == null) return false;

            var probDict = new Dictionary<string, float>();
            if (data.FinalProbabilities != null)
            {
                foreach (var rec in data.FinalProbabilities)
                {
                    probDict[rec.StateId] = rec.Probability;
                }
            }

            planet.ApplySavedState(data.IsDiscovered, data.Seed, data.IsCollapsed, data.CollapsedStateId, probDict);
            Debug.Log($"[SaveSystem] Successfully reloaded and applied state for planet {planet.PlanetId} (Collapsed: {data.IsCollapsed}, State: {data.CollapsedStateId})");
            return true;
        }
    }
}
