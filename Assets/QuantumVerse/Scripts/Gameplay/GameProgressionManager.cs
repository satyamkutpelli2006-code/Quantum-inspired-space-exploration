using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuantumVerse.Gameplay
{
    public sealed class GameProgressionManager : MonoBehaviour
    {
        private const string SaveKey = "QuantumVerse_Progression_SaveData";

        public static GameProgressionManager Instance { get; private set; }

        [Serializable]
        public sealed class SaveData
        {
            public int currentLevelIndex = 1;      // 1 to 5
            public int highestUnlockedLevel = 1;   // 1 to 5
            public int playerLevel = 1;
            public int totalXP = 0;
            public int coins = 0;
            public List<string> unlockedWeapons = new List<string> { "StandardEnergyGun", "AssaultRifle" };
            public List<string> unlockedSuits = new List<string> { "StandardEVA" };
            public List<string> unlockedAchievements = new List<string>();
        }

        [Header("Live State")]
        [SerializeField] private SaveData data = new SaveData();

        public int CurrentLevelIndex => data.currentLevelIndex;
        public int HighestUnlockedLevel => data.highestUnlockedLevel;
        public int PlayerLevel => data.playerLevel;
        public int TotalXP => data.totalXP;
        public int Coins => data.coins;
        public int XPForNextLevel => data.playerLevel * 250;
        public float LevelXPProgress => (float)(data.totalXP % 250) / 250f;

        public event Action<int, int> OnXPEarned;
        public event Action<int> OnPlayerLevelUp;
        public event Action<int> OnCoinsChanged;
        public event Action<string> OnAchievementUnlocked;
        public event Action<int> OnLevelUnlocked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadProgress();
        }

        public bool IsLevelUnlocked(int level)
        {
            return level <= data.highestUnlockedLevel;
        }

        public void SetCurrentLevel(int level)
        {
            if (level < 1 || level > 5) return;
            if (!IsLevelUnlocked(level))
            {
                Debug.LogWarning($"[QuantumVerse Progression] Level {level} is locked!");
                return;
            }

            data.currentLevelIndex = level;
            SaveProgress();
        }

        public void CompleteLevel(int completedLevel, int rewardXP, int rewardCoins)
        {
            AddXP(rewardXP);
            AddCoins(rewardCoins);

            // Unlock next level if this was the highest
            if (completedLevel >= data.highestUnlockedLevel && completedLevel < 5)
            {
                data.highestUnlockedLevel = completedLevel + 1;
                OnLevelUnlocked?.Invoke(data.highestUnlockedLevel);

                // Level-specific weapon & suit rewards
                if (completedLevel == 1)
                {
                    UnlockWeapon("HeavyMachineGun");
                    UnlockAchievement("FIRST_CONTACT");
                }
                else if (completedLevel == 2)
                {
                    UnlockWeapon("GrenadeLauncher");
                    UnlockAchievement("INVASION_DEFENDER");
                }
                else if (completedLevel == 3)
                {
                    UnlockWeapon("RocketLauncher");
                    UnlockSuit("CryoThermalSuit");
                    UnlockAchievement("FROST_SURVIVOR");
                }
                else if (completedLevel == 4)
                {
                    UnlockWeapon("HandGrenade");
                    UnlockSuit("QuantumHazardSuit");
                    UnlockAchievement("ANOMALY_SPECIALIST");
                }
            }
            else if (completedLevel == 5)
            {
                UnlockAchievement("LEVIATHAN_SLAYER");
            }

            SaveProgress();
        }

        public void AddXP(int amount)
        {
            if (amount <= 0) return;
            data.totalXP += amount;

            var oldLevel = data.playerLevel;
            data.playerLevel = 1 + (data.totalXP / 250);

            OnXPEarned?.Invoke(amount, data.totalXP);

            if (data.playerLevel > oldLevel)
            {
                OnPlayerLevelUp?.Invoke(data.playerLevel);
            }

            SaveProgress();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            data.coins += amount;
            OnCoinsChanged?.Invoke(data.coins);
            SaveProgress();
        }

        public void UnlockWeapon(string weaponId)
        {
            if (data.unlockedWeapons.Contains(weaponId)) return;
            data.unlockedWeapons.Add(weaponId);
            SaveProgress();
        }

        public void UnlockSuit(string suitId)
        {
            if (data.unlockedSuits.Contains(suitId)) return;
            data.unlockedSuits.Add(suitId);
            SaveProgress();
        }

        public void UnlockAchievement(string achievementId)
        {
            if (data.unlockedAchievements.Contains(achievementId)) return;
            data.unlockedAchievements.Add(achievementId);
            OnAchievementUnlocked?.Invoke(achievementId);
            SaveProgress();
        }

        public bool HasAchievement(string achievementId)
        {
            return data.unlockedAchievements.Contains(achievementId);
        }

        public void SaveProgress()
        {
            try
            {
                var json = JsonUtility.ToJson(data);
                PlayerPrefs.SetString(SaveKey, json);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[QuantumVerse Progression] Save error: {ex.Message}");
            }
        }

        public void LoadProgress()
        {
            try
            {
                if (PlayerPrefs.HasKey(SaveKey))
                {
                    var json = PlayerPrefs.GetString(SaveKey);
                    data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
                }
                else
                {
                    data = new SaveData();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[QuantumVerse Progression] Load error: {ex.Message}");
                data = new SaveData();
            }
        }

        public void ResetProgress()
        {
            data = new SaveData();
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("QuantumVerse/Reset Campaign Progress (Start at Level 1)")]
        public static void ResetCampaignMenu()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            if (Instance != null)
            {
                Instance.ResetProgress();
            }
            Debug.Log("[QuantumVerse Progression] Campaign progress reset to Level 1.");
        }
#endif
    }
}
