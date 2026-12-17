using System.Collections.Generic;
using UnityEngine;

namespace QuantumVerse.Gameplay
{
    public sealed class MissionManager : MonoBehaviour
    {
        public enum MissionPhase
        {
            LocateAlienArea = 0,
            DefeatAliens = 1,
            ReturnToLandingZone = 2,
            Complete = 3,
            CollectFood = 0 // Backward-compatible alias for PPO Agent
        }

        [Header("Mission 01 Configuration")]
        [SerializeField] private Vector3 alienAreaCenter = new Vector3(24f, 1f, 22f);
        [SerializeField] private float alienAreaRadius = 18f;
        [SerializeField] private int totalAliens = 2;
        [SerializeField] private int aliensDefeatedCount;

        [Header("Survival References")]
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerSurvival survival;
        [SerializeField, Min(1)] private int requiredFood = 3;

        [Header("Audio")]
        [SerializeField] private AudioClip missionCompleteSound;

        private readonly HashSet<FoodPickup> nearbyPickups = new HashSet<FoodPickup>();
        private readonly HashSet<AlienEnemy> defeatedAliens = new HashSet<AlienEnemy>();
        private AudioSource audioSource;
        private bool hasPlayedCompleteSound;

        public string MissionTitle => "MISSION 01 — ALIEN ENCOUNTER";
        public int AliensDefeated => aliensDefeatedCount;
        public int TotalAliens => totalAliens;
        public int FoodCollected => inventory == null ? 0 : inventory.FoodCount;
        public int RequiredFood => requiredFood;
        public MissionPhase Phase { get; private set; } = MissionPhase.LocateAlienArea;

        public bool CanShowPickupPrompt => survival != null && !survival.IsDead && nearbyPickups.Count > 0;

        public string ObjectiveText
        {
            get
            {
                return Phase switch
                {
                    MissionPhase.LocateAlienArea => "LOCATE ALIEN ENCOUNTER AREA",
                    MissionPhase.DefeatAliens => $"ALIENS DEFEATED: {aliensDefeatedCount}/{totalAliens}",
                    MissionPhase.ReturnToLandingZone => "RETURN TO LANDING ZONE",
                    MissionPhase.Complete => "MISSION COMPLETE",
                    _ => "LOCATE ALIEN ENCOUNTER AREA"
                };
            }
        }

        public void Configure(PlayerInventory playerInventory, PlayerSurvival playerSurvival)
        {
            inventory = playerInventory;
            survival = playerSurvival;
        }

        private void Awake()
        {
            if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
            if (survival == null) survival = FindFirstObjectByType<PlayerSurvival>();

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
            }

            if (missionCompleteSound == null)
            {
                missionCompleteSound = LoadAudioByName("MissionSuccess");
            }
        }

        private static AudioClip LoadAudioByName(string name)
        {
#if UNITY_EDITOR
            var guids = UnityEditor.AssetDatabase.FindAssets($"{name} t:AudioClip");
            if (guids.Length > 0)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
#endif
            return null;
        }

        private void Update()
        {
            RefreshProgress();
        }

        public void RefreshProgress()
        {
            if (survival == null || survival.IsDead)
            {
                return;
            }

            // Phase 1: Locate Alien Area
            if (Phase == MissionPhase.LocateAlienArea)
            {
                var flatOffset = survival.transform.position - alienAreaCenter;
                flatOffset.y = 0f;
                if (flatOffset.magnitude <= alienAreaRadius || aliensDefeatedCount > 0)
                {
                    Phase = MissionPhase.DefeatAliens;
                    Debug.Log("[QuantumVerse Mission] Alien encounter area reached! Objectives updated to defeat hostiles.");
                }
            }

            // Phase 2: Defeat Aliens
            if (Phase == MissionPhase.DefeatAliens)
            {
                if (aliensDefeatedCount >= totalAliens)
                {
                    Phase = MissionPhase.ReturnToLandingZone;
                    Debug.Log("[QuantumVerse Mission] All hostile aliens defeated! Return to Landing Zone.");
                }
            }

            // Phase 3: Return to Landing Zone
            if (Phase == MissionPhase.ReturnToLandingZone && survival.IsInSafeZone)
            {
                Phase = MissionPhase.Complete;
                nearbyPickups.Clear();
                Debug.Log("[QuantumVerse Mission] MISSION 01 COMPLETE! Safely returned to Landing Zone.");

                if (!hasPlayedCompleteSound && missionCompleteSound != null && audioSource != null)
                {
                    hasPlayedCompleteSound = true;
                    audioSource.PlayOneShot(missionCompleteSound, 1.0f);
                }
            }
        }

        public void RecordAlienDefeated(AlienEnemy alien)
        {
            if (alien == null || defeatedAliens.Contains(alien))
            {
                return;
            }

            defeatedAliens.Add(alien);
            aliensDefeatedCount = defeatedAliens.Count;
            Debug.Log($"[QuantumVerse Mission] Alien defeated recorded: {aliensDefeatedCount}/{totalAliens}");

            if (Phase == MissionPhase.LocateAlienArea)
            {
                Phase = MissionPhase.DefeatAliens;
            }

            RefreshProgress();
        }

        public void ResetForTrainingEpisode()
        {
            Phase = MissionPhase.LocateAlienArea;
            aliensDefeatedCount = 0;
            defeatedAliens.Clear();
            hasPlayedCompleteSound = false;
            nearbyPickups.Clear();
        }

        public void SetPickupNearby(FoodPickup pickup, bool isNearby)
        {
            if (pickup == null)
            {
                return;
            }

            if (isNearby)
            {
                nearbyPickups.Add(pickup);
            }
            else
            {
                nearbyPickups.Remove(pickup);
            }
        }
    }
}
