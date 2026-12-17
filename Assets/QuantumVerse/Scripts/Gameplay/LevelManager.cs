using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using QuantumVerse.ML;
using QuantumVerse.UI;

namespace QuantumVerse.Gameplay
{
    public sealed class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private PlayerSurvival playerSurvival;
        [SerializeField] private PlayerInventory playerInventory;
        [SerializeField] private PlanetScannerController scannerController;
        [SerializeField] private IsolationForestAnomalyDetector anomalyDetector;
        [SerializeField] private RandomForestBiomeClassifier rfClassifier;

        [Header("Current Level Status")]
        [SerializeField] private int activeLevel = 1;
        [SerializeField] private float levelProgressPercent = 0f;
        [SerializeField] private string currentObjectiveText = "";
        [SerializeField] private bool levelCompleted;

        // Level-specific runtime containers
        private GameObject levelEnvironmentRoot;
        private GameObject levelHostilesRoot;
        private AlienBoss activeBoss;

        // Level 1 trackers
        private int fruitsCollected;
        private bool scannedBiome;
        private bool returnedToLandingZone;

        // Level 2 trackers
        private int invasionEnemiesTotal = 5;
        private int invasionEnemiesDefeated = 0;

        // Level 3 trackers
        private int cryoResourcesCollected = 0;
        private int cryoResourcesRequired = 3;

        // Level 4 trackers
        private int anomaliesScannedCount = 0;
        private int anomaliesRequired = 3;

        // Level 5 trackers
        private bool bossDefeated;

        public int ActiveLevel => activeLevel;
        public float LevelProgressPercent => Mathf.Clamp01(levelProgressPercent);
        public string CurrentObjectiveText => currentObjectiveText;
        public bool IsLevelCompleted => levelCompleted;
        public AlienBoss ActiveBoss => activeBoss;
        public float AutoAdvanceCountdown { get; private set; } = -1f;
        public int NextAutoAdvanceLevel { get; private set; } = -1;

        public event Action<int> OnLevelStarted;
        public event Action<int, int, int> OnLevelCompleted; // level, xp, coins
        public event Action<float, string> OnObjectiveProgressChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureRuntimeBootstraps();

            if (playerSurvival == null) playerSurvival = FindFirstObjectByType<PlayerSurvival>();
            if (playerInventory == null) playerInventory = FindFirstObjectByType<PlayerInventory>();
            if (scannerController == null) scannerController = FindFirstObjectByType<PlanetScannerController>();
            if (anomalyDetector == null) anomalyDetector = FindFirstObjectByType<IsolationForestAnomalyDetector>();
            if (rfClassifier == null) rfClassifier = FindFirstObjectByType<RandomForestBiomeClassifier>();
        }

        private void EnsureRuntimeBootstraps()
        {
            if (GameProgressionManager.Instance == null)
            {
                var progObj = GameObject.Find("Game Progression");
                if (progObj == null) progObj = new GameObject("Game Progression");
                if (progObj.GetComponent<GameProgressionManager>() == null) progObj.AddComponent<GameProgressionManager>();
            }

            if (QuantumVerse.UI.QuantumVerseMasterHUD.Instance == null)
            {
                var hudObj = GameObject.Find("Master HUD");
                if (hudObj == null) hudObj = new GameObject("Master HUD");
                if (hudObj.GetComponent<QuantumVerse.UI.QuantumVerseMasterHUD>() == null) hudObj.AddComponent<QuantumVerse.UI.QuantumVerseMasterHUD>();
            }

            if (anomalyDetector == null)
            {
                var ifObj = GameObject.Find("Isolation Forest Classifier");
                if (ifObj == null) ifObj = new GameObject("Isolation Forest Classifier");
                anomalyDetector = ifObj.GetComponent<IsolationForestAnomalyDetector>() ?? ifObj.AddComponent<IsolationForestAnomalyDetector>();
            }

            var player = GameObject.Find("Player") ?? GameObject.FindWithTag("Player");
            if (player != null)
            {
                var avc = player.GetComponent<AstronautVisualController>() ?? player.AddComponent<AstronautVisualController>();
                avc.EnsureVisualSetup();

                var wep = player.GetComponent<PlayerWeapon>() ?? player.AddComponent<PlayerWeapon>();
                wep.EnsureWeaponModels();

                if (player.GetComponent<CrosshairOverlay>() == null) player.AddComponent<CrosshairOverlay>();
            }
        }

        private void Start()
        {
            // Always start sequential campaign playthrough from Level 1
            LoadLevel(1);
        }

        public void LoadLevel(int level)
        {
            if (level < 1 || level > 5) return;

            StopAllCoroutines();
            AutoAdvanceCountdown = -1f;
            NextAutoAdvanceLevel = -1;

            activeLevel = level;
            levelCompleted = false;
            levelProgressPercent = 0f;

            if (GameProgressionManager.Instance != null)
            {
                GameProgressionManager.Instance.SetCurrentLevel(level);
            }

            CleanUpPreviousLevelObjects();
            BuildLevelEnvironment(level);
            ApplyAtmosphereForLevel(level);

            OnLevelStarted?.Invoke(level);
            Debug.Log($"[QuantumVerse LevelManager] Initialized LEVEL {level} ({GetLevelTitle(level)}).");
        }

        private void ApplyAtmosphereForLevel(int level)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            var sun = GameObject.Find("Sun") ?? GameObject.Find("Directional Light");
            Light sunLight = sun != null ? sun.GetComponent<Light>() : null;
            if (sunLight != null)
            {
                sunLight.shadows = LightShadows.Soft;
                sunLight.shadowStrength = 0.85f;
            }

            switch (level)
            {
                case 1:
                    // Kepler Alien Exploration: rich atmospheric cyan-blue haze
                    RenderSettings.fogColor = new Color(0.12f, 0.18f, 0.28f);
                    RenderSettings.fogDensity = 0.009f;
                    RenderSettings.ambientSkyColor = new Color(0.20f, 0.32f, 0.45f);
                    if (sunLight != null)
                    {
                        sunLight.color = new Color(1.0f, 0.94f, 0.86f);
                        sunLight.intensity = 1.3f;
                    }
                    break;

                case 2:
                    // Alien Invasion: dusk storm
                    RenderSettings.fogColor = new Color(0.18f, 0.14f, 0.22f);
                    RenderSettings.fogDensity = 0.012f;
                    RenderSettings.ambientSkyColor = new Color(0.24f, 0.18f, 0.30f);
                    if (sunLight != null)
                    {
                        sunLight.color = new Color(0.98f, 0.80f, 0.65f);
                        sunLight.intensity = 1.15f;
                    }
                    break;

                case 3:
                    // Frozen Survival: cold blizzard
                    RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.94f);
                    RenderSettings.fogDensity = 0.024f;
                    RenderSettings.ambientSkyColor = new Color(0.55f, 0.70f, 0.90f);
                    if (sunLight != null)
                    {
                        sunLight.color = new Color(0.85f, 0.92f, 1.0f);
                        sunLight.intensity = 0.95f;
                    }
                    break;

                case 4:
                    // Anomaly Research: exotic deep violet twilight
                    RenderSettings.fogColor = new Color(0.22f, 0.10f, 0.32f);
                    RenderSettings.fogDensity = 0.014f;
                    RenderSettings.ambientSkyColor = new Color(0.35f, 0.15f, 0.45f);
                    if (sunLight != null)
                    {
                        sunLight.color = new Color(0.75f, 0.60f, 1.0f);
                        sunLight.intensity = 1.1f;
                    }
                    break;

                case 5:
                    // Final Boss: apocalyptic crimson and amber tempest
                    RenderSettings.fogColor = new Color(0.38f, 0.12f, 0.08f);
                    RenderSettings.fogDensity = 0.018f;
                    RenderSettings.ambientSkyColor = new Color(0.50f, 0.18f, 0.12f);
                    if (sunLight != null)
                    {
                        sunLight.color = new Color(1.0f, 0.45f, 0.20f);
                        sunLight.intensity = 1.45f;
                    }
                    break;
            }
        }

        public string GetLevelTitle(int level)
        {
            return level switch
            {
                1 => "LEVEL 1 — ALIEN PLANET EXPLORATION",
                2 => "LEVEL 2 — ALIEN INVASION",
                3 => "LEVEL 3 — FROZEN PLANET SURVIVAL",
                4 => "LEVEL 4 — ANOMALY RESEARCH",
                5 => "LEVEL 5 — FINAL BOSS BATTLE",
                _ => "PLANETARY MISSION"
            };
        }

        private void CleanUpPreviousLevelObjects()
        {
            if (levelEnvironmentRoot != null) Destroy(levelEnvironmentRoot);
            if (levelHostilesRoot != null) Destroy(levelHostilesRoot);

            if (playerInventory != null) playerInventory.ResetInventory();
            if (scannerController != null) scannerController.ResetScan();

            activeBoss = null;
            fruitsCollected = 0;
            scannedBiome = false;
            returnedToLandingZone = false;
            invasionEnemiesDefeated = 0;
            cryoResourcesCollected = 0;
            anomaliesScannedCount = 0;
            bossDefeated = false;
        }

        private void BuildLevelEnvironment(int level)
        {
            levelEnvironmentRoot = new GameObject($"Level_{level}_Environment");
            levelHostilesRoot = new GameObject($"Level_{level}_Hostiles");

            switch (level)
            {
                case 1:
                    SetupLevel1_Exploration();
                    break;
                case 2:
                    SetupLevel2_Invasion();
                    break;
                case 3:
                    SetupLevel3_FrozenSurvival();
                    break;
                case 4:
                    SetupLevel4_AnomalyResearch();
                    break;
                case 5:
                    SetupLevel5_BossBattle();
                    break;
            }
        }

        // =========================================================================
        // LEVEL 1 – ALIEN PLANET EXPLORATION
        // =========================================================================
        private void SetupLevel1_Exploration()
        {
            if (QuantumVerse.Exploration.OrbitalShuttleLauncher.IsDescentIntroActive)
            {
                currentObjectiveText = "SPACECRAFT DESCENT IN PROGRESS... [SPACE TO SKIP]";
            }
            else
            {
                currentObjectiveText = "COLLECT 3 ALIEN FRUITS & SCAN BIOME";
            }

            // Spawn Alien Fruits
            var fruitMat = LoadMaterialByName("Food");
            var fruitPositions = new[] { new Vector3(14f, 0.65f, 10f), new Vector3(-16f, 0.65f, 15f), new Vector3(10f, 0.65f, -18f) };

            for (var i = 0; i < fruitPositions.Length; i++)
            {
                var fruitObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fruitObj.name = $"AlienFruit_L1_{i + 1}";
                fruitObj.transform.SetParent(levelEnvironmentRoot.transform);
                fruitObj.transform.position = fruitPositions[i];
                fruitObj.transform.localScale = Vector3.one * 1.1f;
                if (fruitMat != null) fruitObj.GetComponent<Renderer>().sharedMaterial = fruitMat;

                var pickup = fruitObj.AddComponent<FoodPickup>();
            }

            // Stalker in distance
            SpawnAlienHostile(new Vector3(25f, 0.5f, 25f), AlienVisuals.AlienModelType.Stalker, 50f);
        }

        // =========================================================================
        // LEVEL 2 – ALIEN INVASION
        // =========================================================================
        private void SetupLevel2_Invasion()
        {
            currentObjectiveText = $"DEFEND LANDING ZONE — DEFEAT INVASION (0/{invasionEnemiesTotal})";
            invasionEnemiesTotal = 5;
            invasionEnemiesDefeated = 0;

            // Spawn aggressive alien wave surrounding the Landing Zone
            var invasionCoords = new[]
            {
                (new Vector3(18f, 0.5f, 16f), AlienVisuals.AlienModelType.Stalker),
                (new Vector3(-19f, 0.5f, 14f), AlienVisuals.AlienModelType.Stalker),
                (new Vector3(22f, 0.5f, -15f), AlienVisuals.AlienModelType.Ravager),
                (new Vector3(-18f, 0.5f, -18f), AlienVisuals.AlienModelType.Stalker),
                (new Vector3(0f, 0.5f, 28f), AlienVisuals.AlienModelType.Ravager)
            };

            foreach (var (pos, mType) in invasionCoords)
            {
                var hp = mType == AlienVisuals.AlienModelType.Ravager ? 95f : 60f;
                SpawnAlienHostile(pos, mType, hp);
            }
        }

        // =========================================================================
        // LEVEL 3 – FROZEN PLANET SURVIVAL
        // =========================================================================
        private void SetupLevel3_FrozenSurvival()
        {
            currentObjectiveText = $"COLLECT CRYO POWER CELLS (0/{cryoResourcesRequired}) & SURVIVE BLIZZARD";
            cryoResourcesCollected = 0;
            cryoResourcesRequired = 3;

            // Ice Spikes & Crystals
            var iceMat = LoadMaterialByName("IceCrystal") ?? LoadMaterialByName("Energy");
            var snowMat = LoadMaterialByName("SnowGround");

            var icePositions = new[]
            {
                new Vector3(12f, 2.5f, 14f),
                new Vector3(-15f, 3.0f, -12f),
                new Vector3(20f, 2.8f, -22f),
                new Vector3(-25f, 4.0f, 20f)
            };

            foreach (var p in icePositions)
            {
                var spike = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                spike.name = "CryoIceSpike";
                spike.transform.SetParent(levelEnvironmentRoot.transform);
                spike.transform.position = p;
                spike.transform.localScale = new Vector3(1.2f, 4.5f, 1.2f);
                spike.transform.rotation = Quaternion.Euler(RandomRange(-15f, 15f), RandomRange(0f, 360f), RandomRange(-15f, 15f));
                if (iceMat != null) spike.GetComponent<Renderer>().sharedMaterial = iceMat;
            }

            // Cryo Survival Resources
            var cryoCoords = new[]
            {
                new Vector3(16f, 1.0f, 18f),
                new Vector3(-18f, 1.0f, -16f),
                new Vector3(24f, 1.0f, -14f)
            };

            for (var i = 0; i < cryoCoords.Length; i++)
            {
                var cell = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cell.name = $"CryoCell_{i + 1}";
                cell.transform.SetParent(levelEnvironmentRoot.transform);
                cell.transform.position = cryoCoords[i];
                cell.transform.localScale = new Vector3(0.9f, 1.3f, 0.9f);
                
                var col = cell.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;

                // Glowing Cyan Cryo Material
                var glowShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var glowMat = new Material(glowShader)
                {
                    name = "CryoGlowMaterial",
                    color = new Color(0.2f, 0.85f, 1.0f)
                };
                glowMat.EnableKeyword("_EMISSION");
                glowMat.SetColor("_EmissionColor", new Color(0.15f, 0.85f, 1.0f) * 2.5f);
                cell.GetComponent<Renderer>().material = glowMat;

                // Add glowing light beacon
                var light = cell.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.25f, 0.9f, 1.0f);
                light.range = 22f;
                light.intensity = 3.0f;

                var pickup = cell.AddComponent<CryoResourcePickup>();
                pickup.OnCollected += OnCryoResourceCollected;
            }

            // Frost Stalkers
            SpawnAlienHostile(new Vector3(18f, 0.5f, 22f), AlienVisuals.AlienModelType.Stalker, 70f);
            SpawnAlienHostile(new Vector3(-20f, 0.5f, 20f), AlienVisuals.AlienModelType.Stalker, 70f);
        }

        // =========================================================================
        // LEVEL 4 – ANOMALY RESEARCH (ISOLATION FOREST ANOMALY DETECTION)
        // =========================================================================
        private void SetupLevel4_AnomalyResearch()
        {
            currentObjectiveText = $"SCAN UNKNOWN ENVIRONMENTAL ANOMALIES WITH ISOLATION FOREST (0/{anomaliesRequired})";
            anomaliesScannedCount = 0;
            anomaliesRequired = 3;

            var anomalyMat = LoadMaterialByName("Anomaly");
            var ruinsMat = LoadMaterialByName("RuinsMetal") ?? LoadMaterialByName("WeaponSteel");

            // Alien Research Station / Ancient Monolith Structure
            var station = GameObject.CreatePrimitive(PrimitiveType.Cube);
            station.name = "AbandonedResearchFacility";
            station.transform.SetParent(levelEnvironmentRoot.transform);
            station.transform.position = new Vector3(22f, 2.5f, 18f);
            station.transform.localScale = new Vector3(6f, 5f, 8f);
            if (ruinsMat != null) station.GetComponent<Renderer>().sharedMaterial = ruinsMat;

            // 3 Exotic Quantum Anomalies with abnormal multi-dimensional sensor signatures
            var anomalyDefs = new[]
            {
                (new Vector3(22f, 1.8f, 24f), "Quantum Singularity Rift", new[] { 0.10f, 0.02f, 0.98f, 0.95f, 0.04f, 0.05f }),
                (new Vector3(-20f, 1.8f, -20f), "Subspace Tachyon Vent", new[] { 0.05f, 0.10f, 0.99f, 0.99f, 0.92f, 0.95f }),
                (new Vector3(-18f, 1.8f, 22f), "Exotic Resonance Leak", new[] { 0.65f, 0.95f, 0.88f, 0.92f, 0.98f, 0.10f })
            };

            for (var i = 0; i < anomalyDefs.Length; i++)
            {
                var (pos, aName, sensorVec) = anomalyDefs[i];
                var anomObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                anomObj.name = $"AnomalyObject_{i + 1}";
                anomObj.transform.SetParent(levelEnvironmentRoot.transform);
                anomObj.transform.position = pos;
                anomObj.transform.localScale = Vector3.one * 2.4f;

                var col = anomObj.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;

                // Glowing Magenta Anomaly Material
                var glowShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var glowMat = new Material(glowShader)
                {
                    name = "AnomalyGlowMaterial",
                    color = new Color(0.85f, 0.2f, 1.0f)
                };
                glowMat.EnableKeyword("_EMISSION");
                glowMat.SetColor("_EmissionColor", new Color(0.85f, 0.2f, 1.0f) * 3.0f);
                anomObj.GetComponent<Renderer>().material = glowMat;

                // Light beacon visible from far away
                var light = anomObj.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.88f, 0.25f, 1.0f);
                light.range = 30f;
                light.intensity = 3.5f;

                var anomComp = anomObj.AddComponent<AnomalyScanTarget>();
                anomComp.Initialize(aName, sensorVec);
                anomComp.OnScanned += OnAnomalyScanned;
            }

            // Armored Guardians guarding research station
            SpawnAlienHostile(new Vector3(25f, 0.5f, 15f), AlienVisuals.AlienModelType.Ravager, 110f);
        }

        // =========================================================================
        // LEVEL 5 – FINAL BOSS BATTLE (KEPLER LEVIATHAN)
        // =========================================================================
        private void SetupLevel5_BossBattle()
        {
            currentObjectiveText = "DESTROY THE KEPLER LEVIATHAN (DREAD BEHEMOTH)";
            bossDefeated = false;

            // Spawn the giant Alien Leviathan Boss
            var bossObj = new GameObject("Alien_Boss_Kepler_Leviathan");
            bossObj.transform.SetParent(levelHostilesRoot.transform, false);
            bossObj.transform.position = new Vector3(24f, 0.5f, 24f);
            bossObj.transform.rotation = Quaternion.Euler(0f, 210f, 0f);

            activeBoss = bossObj.AddComponent<AlienBoss>();
            activeBoss.OnBossDefeated += OnLeviathanDefeated;
        }

        private void SpawnAlienHostile(Vector3 pos, AlienVisuals.AlienModelType modelType, float hp)
        {
            var alienObj = new GameObject($"Alien_{modelType}_{Guid.NewGuid().ToString().Substring(0, 4)}");
            alienObj.transform.SetParent(levelHostilesRoot.transform, false);
            alienObj.transform.position = pos;

            var alien = alienObj.AddComponent<AlienEnemy>();
            alien.ConfigureAlien(modelType == AlienVisuals.AlienModelType.Ravager ? "Kepler Ravager" : "Kepler Stalker",
                                 modelType, hp, modelType == AlienVisuals.AlienModelType.Ravager ? 5.5f : 7.5f, 18f);

            var vis = alienObj.GetComponentInChildren<AlienVisuals>();
            if (vis == null)
            {
                var visObj = new GameObject("AlienVisuals");
                visObj.transform.SetParent(alienObj.transform, false);
                vis = visObj.AddComponent<AlienVisuals>();
            }
            vis.Configure(modelType);
        }

        private void Update()
        {
            if (levelCompleted) return;

            UpdateCurrentLevelProgress();
        }

        private void UpdateCurrentLevelProgress()
        {
            switch (activeLevel)
            {
                case 1:
                    UpdateLevel1();
                    break;
                case 2:
                    UpdateLevel2();
                    break;
                case 3:
                    UpdateLevel3();
                    break;
                case 4:
                    UpdateLevel4();
                    break;
                case 5:
                    UpdateLevel5();
                    break;
            }
        }

        public void OnLandingTouchdownComplete()
        {
            if (activeLevel == 1)
            {
                var foodCount = playerInventory != null ? playerInventory.FoodCount : fruitsCollected;
                if (foodCount < 3)
                    currentObjectiveText = $"COLLECT ALIEN FRUITS ({foodCount}/3)";
                else if (!scannedBiome)
                    currentObjectiveText = "SCAN ENVIRONMENT TO PREDICT BIOME WITH RANDOM FOREST";
                else if (!returnedToLandingZone)
                    currentObjectiveText = "RETURN TO LANDING ZONE SAFE AREA";

                OnObjectiveProgressChanged?.Invoke(levelProgressPercent, currentObjectiveText);
            }
        }

        private void UpdateLevel1()
        {
            if (QuantumVerse.Exploration.OrbitalShuttleLauncher.IsDescentIntroActive)
            {
                currentObjectiveText = "SPACECRAFT DESCENT IN PROGRESS... [SPACE TO SKIP]";
                levelProgressPercent = 0f;
                return;
            }

            var foodCount = playerInventory != null ? playerInventory.FoodCount : fruitsCollected;
            var fruitDone = foodCount >= 3;

            // Scan check: check if RF classifier made prediction or scanner scanned
            if (scannerController != null && scannerController.HasScan)
            {
                scannedBiome = true;
            }

            // Return to landing zone check
            var isAtLanding = playerSurvival != null && playerSurvival.IsInSafeZone;
            if (fruitDone && scannedBiome && isAtLanding)
            {
                returnedToLandingZone = true;
            }

            var progress = (fruitDone ? 0.4f : (foodCount / 3f) * 0.4f)
                         + (scannedBiome ? 0.3f : 0f)
                         + (returnedToLandingZone ? 0.3f : 0f);

            levelProgressPercent = progress;

            if (!fruitDone)
                currentObjectiveText = $"COLLECT ALIEN FRUITS ({foodCount}/3)";
            else if (!scannedBiome)
                currentObjectiveText = "SCAN ENVIRONMENT TO PREDICT BIOME WITH RANDOM FOREST";
            else if (!returnedToLandingZone)
                currentObjectiveText = "RETURN TO LANDING ZONE SAFE AREA";
            else
            {
                TriggerLevelComplete(1, 100, 50);
            }

            OnObjectiveProgressChanged?.Invoke(levelProgressPercent, currentObjectiveText);
        }

        private void UpdateLevel2()
        {
            // Count defeated aliens in levelHostilesRoot
            var hostiles = levelHostilesRoot != null ? levelHostilesRoot.GetComponentsInChildren<AlienEnemy>() : Array.Empty<AlienEnemy>();
            var aliveCount = 0;
            foreach (var h in hostiles)
            {
                if (!h.IsDead) aliveCount++;
            }

            invasionEnemiesDefeated = Mathf.Clamp(invasionEnemiesTotal - aliveCount, 0, invasionEnemiesTotal);
            levelProgressPercent = (float)invasionEnemiesDefeated / invasionEnemiesTotal;
            currentObjectiveText = $"DEFEND LANDING ZONE — HOSTILES DEFEATED: {invasionEnemiesDefeated}/{invasionEnemiesTotal}";

            if (invasionEnemiesDefeated >= invasionEnemiesTotal)
            {
                TriggerLevelComplete(2, 200, 100);
            }

            OnObjectiveProgressChanged?.Invoke(levelProgressPercent, currentObjectiveText);
        }

        private void OnCryoResourceCollected()
        {
            cryoResourcesCollected++;
        }

        private void UpdateLevel3()
        {
            levelProgressPercent = (float)cryoResourcesCollected / cryoResourcesRequired;
            currentObjectiveText = $"CRYO RESOURCES COLLECTED: {cryoResourcesCollected}/{cryoResourcesRequired}";

            if (cryoResourcesCollected >= cryoResourcesRequired)
            {
                TriggerLevelComplete(3, 300, 150);
            }

            OnObjectiveProgressChanged?.Invoke(levelProgressPercent, currentObjectiveText);
        }

        public void NotifyAnomalyScanned(AnomalyDetectionResult res)
        {
            anomaliesScannedCount++;
            Debug.Log($"[QuantumVerse Level 4] Scanned Anomaly: Score={res?.anomalyScore:F3}, Dominant={res?.dominantFeature}");
        }

        private void OnAnomalyScanned(AnomalyDetectionResult res)
        {
            NotifyAnomalyScanned(res);
        }

        private void UpdateLevel4()
        {
            // Dynamically synchronize scanned count with all active AnomalyScanTarget components in scene
            var targets = FindObjectsByType<AnomalyScanTarget>(FindObjectsSortMode.None);
            int scannedInScene = 0;
            foreach (var t in targets)
            {
                if (t != null && t.IsScanned) scannedInScene++;
            }
            if (scannedInScene > anomaliesScannedCount)
            {
                anomaliesScannedCount = scannedInScene;
            }

            levelProgressPercent = (float)anomaliesScannedCount / anomaliesRequired;
            currentObjectiveText = $"ANOMALIES DIAGNOSED WITH ISOLATION FOREST: {anomaliesScannedCount}/{anomaliesRequired}";

            if (anomaliesScannedCount >= anomaliesRequired)
            {
                TriggerLevelComplete(4, 400, 200);
            }

            OnObjectiveProgressChanged?.Invoke(levelProgressPercent, currentObjectiveText);
        }

        private void OnLeviathanDefeated(AlienBoss boss)
        {
            bossDefeated = true;
        }

        private void UpdateLevel5()
        {
            if (activeBoss != null)
            {
                levelProgressPercent = 1f - activeBoss.HealthPercent;
                currentObjectiveText = $"LEVIATHAN HP: {Mathf.CeilToInt(activeBoss.CurrentHealth)}/{Mathf.CeilToInt(activeBoss.MaxHealth)} (PHASE {activeBoss.CurrentPhase})";
            }

            if (bossDefeated)
            {
                TriggerLevelComplete(5, 500, 300);
            }

            OnObjectiveProgressChanged?.Invoke(levelProgressPercent, currentObjectiveText);
        }

        private void TriggerLevelComplete(int level, int rewardXP, int rewardCoins)
        {
            if (levelCompleted) return;
            levelCompleted = true;
            levelProgressPercent = 1.0f;
            currentObjectiveText = "MISSION ACCOMPLISHED!";

            if (GameProgressionManager.Instance != null)
            {
                GameProgressionManager.Instance.CompleteLevel(level, rewardXP, rewardCoins);
            }

            OnLevelCompleted?.Invoke(level, rewardXP, rewardCoins);
            Debug.Log($"[QuantumVerse LevelManager] LEVEL {level} COMPLETED! Awarded {rewardXP} XP, {rewardCoins} Coins.");

            // Sequential Campaign Auto-Progression: Levels 1 -> 2 -> 3 -> 4 -> 5
            if (level < 5)
            {
                StartCoroutine(AutoAdvanceRoutine(level + 1));
            }
        }

        private IEnumerator AutoAdvanceRoutine(int nextLevel)
        {
            NextAutoAdvanceLevel = nextLevel;
            AutoAdvanceCountdown = 3.5f;

            // Replenish vitals and munitions for the upcoming mission
            if (playerSurvival != null)
            {
                playerSurvival.Heal(50f);
                playerSurvival.RestoreOxygen(100f);
                playerSurvival.RestoreFood(50f);
                playerSurvival.RestoreEnergy(100f);
            }
            var wep = FindFirstObjectByType<PlayerWeapon>();
            if (wep != null)
            {
                wep.RefillAllAmmo();
            }

            while (AutoAdvanceCountdown > 0f)
            {
                AutoAdvanceCountdown -= Time.deltaTime;
                yield return null;
            }

            AutoAdvanceCountdown = -1f;
            NextAutoAdvanceLevel = -1;

            LoadLevel(nextLevel);
        }

        public void SkipAutoAdvance()
        {
            if (AutoAdvanceCountdown > 0f)
            {
                AutoAdvanceCountdown = 0.05f;
            }
        }

        private static Material LoadMaterialByName(string name)
        {
            var res = Resources.Load<Material>($"Materials/{name}") ?? Resources.Load<Material>(name);
            if (res != null) return res;

#if UNITY_EDITOR
            var guids = UnityEditor.AssetDatabase.FindAssets($"{name} t:Material");
            if (guids.Length > 0)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                var loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
                if (loaded != null) return loaded;
            }
#endif
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return new Material(shader) { name = name };
        }

        private static float RandomRange(float min, float max)
        {
            return UnityEngine.Random.Range(min, max);
        }
    }

    public sealed class CryoResourcePickup : MonoBehaviour
    {
        public event Action OnCollected;
        private Transform playerTransform;
        private Vector3 startPos;
        private bool isCollected;

        private void Start()
        {
            startPos = transform.position;
            FindPlayer();
        }

        private void FindPlayer()
        {
            var p = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
            if (p != null) playerTransform = p.transform;
        }

        private void Update()
        {
            if (isCollected) return;

            // Idle floating & rotation animation
            transform.Rotate(0f, 50f * Time.deltaTime, 0f, Space.World);
            transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * 0.25f);

            if (playerTransform == null)
            {
                FindPlayer();
                if (playerTransform == null) return;
            }

            var dist = Vector3.Distance(transform.position, playerTransform.position);

            // Check if player pressed E
            var pressedE = false;
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame)
            {
                pressedE = true;
            }
#endif
            try
            {
                if (Input.GetKeyDown(KeyCode.E)) pressedE = true;
            }
            catch { }

            // Collect automatically if walked into (within 2.4m) or if E pressed within 4.5m
            if (dist <= 2.4f || (dist <= 4.5f && pressedE))
            {
                Collect();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isCollected) return;
            if (other.CompareTag("Player") || other.GetComponent<PlayerSurvival>() != null)
            {
                Collect();
            }
        }

        private void Collect()
        {
            if (isCollected) return;
            isCollected = true;
            Debug.Log($"[QuantumVerse Level 3] Collected Cryo Power Cell: {gameObject.name}");
            OnCollected?.Invoke();
            Destroy(gameObject);
        }

        private void OnGUI()
        {
            if (isCollected || playerTransform == null) return;
            var dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist <= 6.0f)
            {
                var cam = Camera.main;
                if (cam == null) return;
                var screenPos = cam.WorldToScreenPoint(transform.position + Vector3.up * 0.9f);
                if (screenPos.z > 0)
                {
                    var labelRect = new Rect(screenPos.x - 130f, Screen.height - screenPos.y - 22f, 260f, 30f);
                    var style = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 13,
                        fontStyle = FontStyle.Bold
                    };
                    GUI.Label(labelRect, "<color=#65E8FF>▲ <b>[E]</b> COLLECT CRYO CELL ▲</color>", style);
                }
            }
        }
    }

    public sealed class AnomalyScanTarget : MonoBehaviour
    {
        [SerializeField] private string anomalyName = "Quantum Anomaly";
        [SerializeField] private float[] sensorVector = new float[6];

        public event Action<AnomalyDetectionResult> OnScanned;
        private bool isScanned;
        public bool IsScanned => isScanned;
        private Vector3 initialPos;
        private float floatOffset;
        private Transform playerTransform;
        private IsolationForestAnomalyDetector detector;
        private Light beaconLight;
        private Renderer meshRenderer;
        private AnomalyDetectionResult lastResult;

        public void Initialize(string aName, float[] sensors)
        {
            anomalyName = aName;
            sensorVector = sensors;
        }

        private void Start()
        {
            initialPos = transform.position;
            floatOffset = UnityEngine.Random.Range(0f, 10f);
            beaconLight = GetComponent<Light>();
            meshRenderer = GetComponent<Renderer>();
            detector = FindFirstObjectByType<IsolationForestAnomalyDetector>();

            var p = FindFirstObjectByType<PlayerSurvival>();
            if (p != null) playerTransform = p.transform;
            else if (Camera.main != null) playerTransform = Camera.main.transform;
        }

        private void Update()
        {
            // Floating and spinning animation
            transform.Rotate(Vector3.up, 35f * Time.deltaTime, Space.World);
            transform.position = initialPos + Vector3.up * (Mathf.Sin((Time.time + floatOffset) * 2.2f) * 0.35f);

            if (isScanned) return;

            if (playerTransform == null)
            {
                var p = FindFirstObjectByType<PlayerSurvival>();
                if (p != null) playerTransform = p.transform;
                else if (Camera.main != null) playerTransform = Camera.main.transform;
                if (playerTransform == null) return;
            }

            float dist = Vector3.Distance(transform.position, playerTransform.position);

            // Proximity auto-scan if very close (< 4m)
            if (dist <= 4.0f)
            {
                PerformScan(detector ?? FindFirstObjectByType<IsolationForestAnomalyDetector>());
                return;
            }

            // [F] or [E] key trigger if within 28m
            if (dist <= 28f)
            {
                bool interactPressed = false;
                if (Keyboard.current != null && (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
                {
                    interactPressed = true;
                }
                try
                {
                    if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.E))
                        interactPressed = true;
                }
                catch { }

                if (interactPressed)
                {
                    PerformScan(detector ?? FindFirstObjectByType<IsolationForestAnomalyDetector>());
                }
            }
        }

        public void PerformScan(IsolationForestAnomalyDetector det)
        {
            if (isScanned) return;
            isScanned = true;

            lastResult = det != null
                ? det.DetectAnomaly(sensorVector)
                : new AnomalyDetectionResult { isAnomaly = true, anomalyScore = 0.88f, dominantFeature = "Radiation" };

            // Change visuals to diagnosed emerald green
            if (beaconLight != null)
            {
                beaconLight.color = new Color(0.2f, 1.0f, 0.4f);
                beaconLight.intensity = 4.5f;
            }

            if (meshRenderer != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var mat = new Material(shader)
                {
                    name = "DiagnosedAnomalyMat",
                    color = new Color(0.2f, 0.95f, 0.4f)
                };
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.2f, 1.0f, 0.4f) * 3.0f);
                meshRenderer.material = mat;
            }

            OnScanned?.Invoke(lastResult);
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.NotifyAnomalyScanned(lastResult);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isScanned) return;
            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerSurvival>() != null)
            {
                PerformScan(detector ?? FindFirstObjectByType<IsolationForestAnomalyDetector>());
            }
        }

        private void OnGUI()
        {
            if (playerTransform == null) return;
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist > 35f) return;

            var cam = Camera.main ?? FindFirstObjectByType<Camera>();
            if (cam == null) return;

            var screenPos = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.6f);
            if (screenPos.z > 0)
            {
                var labelRect = new Rect(screenPos.x - 170f, Screen.height - screenPos.y - 25f, 340f, 30f);
                var style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Bold
                };

                if (!isScanned)
                {
                    GUI.Label(labelRect, $"<color=#FF55FF>▲ <b>[F]</b> SCAN: {anomalyName} ({dist:F0}m) ▲</color>", style);
                }
                else
                {
                    GUI.Label(labelRect, $"<color=#55FF55>✓ {anomalyName} DIAGNOSED</color>", style);
                }
            }
        }
    }
}
