using System;
using UnityEngine;
using UnityEngine.InputSystem;
using QuantumVerse.Gameplay;
using QuantumVerse.ML;
using QuantumVerse.Quantum;

namespace QuantumVerse.UI
{
    public sealed class QuantumVerseMasterHUD : MonoBehaviour
    {
        public static QuantumVerseMasterHUD Instance { get; private set; }

        public enum MenuState
        {
            Gameplay,
            PauseMenu,
            LevelSelectMenu,
            MissionCompleteModal,
            GameOverModal,
            VictoryModal
        }

        [Header("Menu State")]
        [SerializeField] private MenuState currentMenuState = MenuState.Gameplay;

        private PlayerSurvival survival;
        private PlayerWeapon weapon;
        private LevelManager levelManager;
        private GameProgressionManager progression;
        private PlanetScannerController scanner;
        private IsolationForestAnomalyDetector anomalyDetector;
        private AstronautVisualController visualController;
        private QuantumProbabilityState quantumState;

        // Cached UI textures
        private Texture2D bgBoxTex;
        private Texture2D barFillTex;
        private Texture2D goldTex;
        private Texture2D redTex;
        private Texture2D cyanTex;
        private Texture2D greenTex;
        private Texture2D purpleTex;

        // Audio
        private AudioSource audioSource;
        private int lastCompletedLevel;
        private int lastEarnedXP;
        private int lastEarnedCoins;

        // Scanner compact toggle state
        private bool _scannerExpanded = false;
        private float _scannerExpandedTimer = 0f;

        public MenuState State => currentMenuState;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializeTextures();
            FindDependencies();
            DisableLegacyCanvasHUDs();

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
            }
        }

        private void Start()
        {
            FindDependencies();
            DisableLegacyCanvasHUDs();

            if (levelManager != null)
            {
                levelManager.OnLevelCompleted += HandleLevelCompleted;
            }
        }

        private void DisableLegacyCanvasHUDs()
        {
            var legacyNames = new[] { "Survival HUD", "Survival Panel", "Scanner HUD", "Quantum State HUD", "Canvas - SurvivalHUD" };
            foreach (var n in legacyNames)
            {
                var go = GameObject.Find(n);
                if (go != null) go.SetActive(false);
            }

            var sHuds = FindObjectsByType<SurvivalHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var h in sHuds)
            {
                if (h != null)
                {
                    var c = h.GetComponentInParent<Canvas>();
                    if (c != null) c.gameObject.SetActive(false);
                    else h.gameObject.SetActive(false);
                }
            }

            var scHuds = FindObjectsByType<ScannerHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var h in scHuds)
            {
                if (h != null)
                {
                    var c = h.GetComponentInParent<Canvas>();
                    if (c != null) c.gameObject.SetActive(false);
                    else h.gameObject.SetActive(false);
                }
            }

            var qHuds = FindObjectsByType<QuantumStateHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var h in qHuds)
            {
                if (h != null)
                {
                    var c = h.GetComponentInParent<Canvas>();
                    if (c != null) c.gameObject.SetActive(false);
                    else h.gameObject.SetActive(false);
                }
            }
        }

        private void OnDestroy()
        {
            if (levelManager != null)
            {
                levelManager.OnLevelCompleted -= HandleLevelCompleted;
            }
        }

        private void FindDependencies()
        {
            if (survival == null) survival = FindFirstObjectByType<PlayerSurvival>();
            if (weapon == null) weapon = FindFirstObjectByType<PlayerWeapon>();
            if (levelManager == null) levelManager = FindFirstObjectByType<LevelManager>();
            if (progression == null) progression = FindFirstObjectByType<GameProgressionManager>();
            if (scanner == null) scanner = FindFirstObjectByType<PlanetScannerController>();
            if (anomalyDetector == null) anomalyDetector = FindFirstObjectByType<IsolationForestAnomalyDetector>();
            if (visualController == null) visualController = FindFirstObjectByType<AstronautVisualController>();
            if (quantumState == null) quantumState = FindFirstObjectByType<QuantumProbabilityState>();
        }

        private void InitializeTextures()
        {
            bgBoxTex = MakeSolidColorTexture(new Color(0.04f, 0.08f, 0.12f, 0.88f));
            barFillTex = MakeSolidColorTexture(new Color(0.12f, 0.75f, 0.95f, 1f));
            goldTex = MakeSolidColorTexture(new Color(0.98f, 0.78f, 0.15f, 1f));
            redTex = MakeSolidColorTexture(new Color(0.95f, 0.22f, 0.22f, 1f));
            cyanTex = MakeSolidColorTexture(new Color(0.15f, 0.90f, 1.0f, 1f));
            greenTex = MakeSolidColorTexture(new Color(0.20f, 0.92f, 0.45f, 1f));
            purpleTex = MakeSolidColorTexture(new Color(0.75f, 0.20f, 0.95f, 1f));
        }

        private static Texture2D MakeSolidColorTexture(Color col)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, col);
            t.Apply();
            return t;
        }

        private void Update()
        {
            FindDependencies();

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            // Check game over
            if (survival != null && survival.IsDead && currentMenuState == MenuState.Gameplay)
            {
                OpenMenu(MenuState.GameOverModal);
                return;
            }

            // Pause toggle with Escape or P
            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)
            {
                if (currentMenuState == MenuState.Gameplay)
                {
                    OpenMenu(MenuState.PauseMenu);
                }
                else if (currentMenuState == MenuState.PauseMenu || currentMenuState == MenuState.LevelSelectMenu)
                {
                    ResumeGameplay();
                }
            }

            // Level select shortcut with L
            if (keyboard.lKey.wasPressedThisFrame && currentMenuState == MenuState.Gameplay)
            {
                OpenMenu(MenuState.LevelSelectMenu);
            }

            // Skip auto advance countdown if player presses Space or Enter
            if (levelManager != null && levelManager.AutoAdvanceCountdown > 0f)
            {
                if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                {
                    levelManager.SkipAutoAdvance();
                }
            }

            // Scanner HUD toggle with F (scan) or T (telemetry details)
            if (keyboard.fKey.wasPressedThisFrame)
            {
                _scannerExpanded = true;
                _scannerExpandedTimer = 14f;
            }
            if (keyboard.tKey.wasPressedThisFrame)
            {
                _scannerExpanded = !_scannerExpanded;
                _scannerExpandedTimer = _scannerExpanded ? 14f : 0f;
            }
            if (_scannerExpandedTimer > 0f)
            {
                _scannerExpandedTimer -= Time.deltaTime;
                if (_scannerExpandedTimer <= 0f)
                {
                    _scannerExpanded = false;
                }
            }
        }

        public void OpenMenu(MenuState state)
        {
            currentMenuState = state;
            Cursor.lockState = (state == MenuState.Gameplay) ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = (state != MenuState.Gameplay);
        }

        public void ResumeGameplay()
        {
            OpenMenu(MenuState.Gameplay);
        }

        private void HandleLevelCompleted(int level, int xp, int coins)
        {
            lastCompletedLevel = level;
            lastEarnedXP = xp;
            lastEarnedCoins = coins;

            if (level == 5)
            {
                // Full restore vitals & munitions as grand campaign reward
                if (survival != null)
                {
                    survival.Heal(100f);
                    survival.RestoreOxygen(100f);
                    survival.RestoreFood(100f);
                    survival.RestoreEnergy(100f);
                }
                if (weapon != null)
                {
                    weapon.RefillAllAmmo();
                }
                if (visualController != null)
                {
                    visualController.EnableChampionGoldenAura();
                }

                OpenMenu(MenuState.VictoryModal);
            }
            else
            {
                // Seamless in-game auto advance: Remain in Gameplay mode and show celebratory warp banner
                OpenMenu(MenuState.Gameplay);
            }
        }

        private void OnGUI()
        {
            var screenW = Screen.width;
            var screenH = Screen.height;

            // 1. TOP LEVEL PROGRESSION BAR (Always visible during gameplay and active levels)
            DrawTopLevelProgressionBar(screenW);

            // 2. BOSS HEALTH BAR (If boss is active)
            if (levelManager != null && levelManager.ActiveBoss != null && !levelManager.ActiveBoss.IsDead)
            {
                DrawBossHealthBar(screenW, levelManager.ActiveBoss);
            }

            // 3. SURVIVAL & WEAPON HUD (Bottom left & bottom right)
            if (currentMenuState == MenuState.Gameplay)
            {
                if (!QuantumVerse.Exploration.OrbitalShuttleLauncher.IsDescentIntroActive)
                {
                    DrawSurvivalHUD(screenH);
                    DrawWeaponHUD(screenW, screenH);
                    DrawMissionObjectives(screenW);
                    DrawScannerDiagnosticHUD(screenW, screenH);
                }

                // Auto Advance Warp Banner
                if (levelManager != null && levelManager.AutoAdvanceCountdown > 0f)
                {
                    DrawAutoAdvanceBanner(screenW);
                }
            }

            // 4. MODALS & MENUS
            switch (currentMenuState)
            {
                case MenuState.PauseMenu:
                    DrawPauseMenuModal(screenW, screenH);
                    break;
                case MenuState.LevelSelectMenu:
                    DrawLevelSelectModal(screenW, screenH);
                    break;
                case MenuState.MissionCompleteModal:
                    DrawMissionCompleteModal(screenW, screenH);
                    break;
                case MenuState.GameOverModal:
                    DrawGameOverModal(screenW, screenH);
                    break;
                case MenuState.VictoryModal:
                    DrawVictoryModal(screenW, screenH);
                    break;
            }
        }

        // =========================================================================
        // REQUIREMENT 4: LEVEL PROGRESSION BAR AT TOP (Sleek AAA Navigation Ribbon)
        // =========================================================================
        private void DrawTopLevelProgressionBar(float screenW)
        {
            var barW = Mathf.Min(680f, screenW - 40f);
            var barH = 34f;
            var startX = (screenW - barW) * 0.5f;
            var startY = 10f;

            // Background panel
            GUI.DrawTexture(new Rect(startX, startY, barW, barH), bgBoxTex);
            DrawBorder(new Rect(startX, startY, barW, barH), new Color(0.12f, 0.75f, 1f, 0.45f), 1f);

            var curLvl = levelManager != null ? levelManager.ActiveLevel : 1;
            var isCurLvlCompleted = levelManager != null && levelManager.IsLevelCompleted;
            var lvlProgress = levelManager != null ? levelManager.LevelProgressPercent : 0f;

            var nodeW = barW / 5.0f;

            for (var i = 1; i <= 5; i++)
            {
                var nodeRect = new Rect(startX + (i - 1) * nodeW, startY + 2f, nodeW, 26f);

                var isCompleted = (i < curLvl) || (i == curLvl && isCurLvlCompleted);
                var isActive = (i == curLvl && !isCurLvlCompleted);
                var isNext = (i == curLvl + 1 && !isCurLvlCompleted);

                string stateLabel;
                string colorTag;

                if (isActive)
                {
                    stateLabel = (i == 5) ? "<color=#FF4444>[BOSS]</color>" : "<color=#FFD02D>[ACTIVE]</color>";
                    colorTag = "<color=#FFFFFF>";
                }
                else if (isCompleted)
                {
                    stateLabel = "<color=#2DFFA0>[✓]</color>";
                    colorTag = "<color=#2DFFA0>";
                }
                else if (isNext)
                {
                    stateLabel = "<color=#65E8FF>[NEXT]</color>";
                    colorTag = "<color=#88CCEE>";
                }
                else
                {
                    stateLabel = "<color=#778899>[🔒]</color>";
                    colorTag = "<color=#556677>";
                }

                var title = $"{colorTag}<b>LVL {i}</b></color> {stateLabel}";
                var style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11
                };
                GUI.Label(nodeRect, title, style);

                // Small arrow between nodes
                if (i < 5)
                {
                    var arrowRect = new Rect(startX + i * nodeW - 6f, startY + 6f, 12f, 18f);
                    var arrowColor = (i < curLvl) ? "<color=#2DFFA0>→</color>" : "<color=#335577>→</color>";
                    GUI.Label(arrowRect, arrowColor, style);
                }
            }

            // Continuous objective progress bar underneath the ribbon
            var fillTrackRect = new Rect(startX + 8f, startY + 28f, barW - 16f, 3f);
            GUI.DrawTexture(fillTrackRect, bgBoxTex);

            var activeFillW = (fillTrackRect.width) * lvlProgress;
            if (activeFillW > 0f)
            {
                GUI.DrawTexture(new Rect(fillTrackRect.x, fillTrackRect.y, activeFillW, fillTrackRect.height), cyanTex);
            }
        }

        // =========================================================================
        // REQUIREMENT 5: BOSS HEALTH BAR (DREAD LEVIATHAN)
        // =========================================================================
        private void DrawBossHealthBar(float screenW, AlienBoss boss)
        {
            var barW = Mathf.Min(640f, screenW - 60f);
            var barH = 34f;
            var startX = (screenW - barW) * 0.5f;
            var startY = 76f;

            GUI.DrawTexture(new Rect(startX, startY, barW, barH), bgBoxTex);
            DrawBorder(new Rect(startX, startY, barW, barH), new Color(1f, 0.2f, 0.2f, 0.8f), 2f);

            // Health fill
            var fillW = (barW - 6f) * boss.HealthPercent;
            GUI.DrawTexture(new Rect(startX + 3f, startY + 3f, fillW, barH - 6f), redTex);

            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };
            var phaseName = boss.CurrentPhase == 3 ? "PHASE 3: ENRAGED FRENZY" : $"PHASE {boss.CurrentPhase}";
            GUI.Label(new Rect(startX, startY - 20f, barW, 20f), $"<color=#FF4444>⚠ {boss.BossName} [{phaseName}] ⚠</color>", titleStyle);
            GUI.Label(new Rect(startX, startY + 6f, barW, 20f), $"<color=#FFFFFF>{Mathf.CeilToInt(boss.CurrentHealth)} / {Mathf.CeilToInt(boss.MaxHealth)} HP</color>", titleStyle);
        }

        // =========================================================================
        // SURVIVAL HUD (Bottom Left EVA Suit Telemetry)
        // =========================================================================
        private void DrawSurvivalHUD(float screenH)
        {
            var panelW = 250f;
            var panelH = 124f;
            var x = 20f;
            var y = screenH - panelH - 16f;

            GUI.DrawTexture(new Rect(x, y, panelW, panelH), bgBoxTex);
            DrawBorder(new Rect(x, y, panelW, panelH), new Color(0.15f, 0.6f, 0.9f, 0.4f), 1f);

            var style = new GUIStyle(GUI.skin.label) { fontSize = 10 };

            // Header with Pilot Rank & Coins
            var pLevel = progression != null ? progression.PlayerLevel : 1;
            var coins = progression != null ? progression.Coins : 0;
            GUI.Label(new Rect(x + 10f, y + 6f, panelW - 20f, 18f), $"<color=#65E8FF><b>PILOT RANK {pLevel}</b></color>  |  <color=#FFD02D>⬢ {coins} COINS</color>", style);

            // Survival Meters
            var hp = survival != null ? survival.Health : 100f;
            var ox = survival != null ? survival.Oxygen : 100f;
            var fd = survival != null ? survival.Food : 100f;
            var en = survival != null ? survival.Energy : 100f;

            DrawMeter(x + 10f, y + 26f, panelW - 20f, 12f, "HP", hp / 100f, redTex, $"{hp:0}%");
            DrawMeter(x + 10f, y + 44f, panelW - 20f, 12f, "O2", ox / 100f, cyanTex, $"{ox:0}%");
            DrawMeter(x + 10f, y + 62f, panelW - 20f, 12f, "FOOD", fd / 100f, goldTex, $"{fd:0}%");
            DrawMeter(x + 10f, y + 80f, panelW - 20f, 12f, "NRG", en / 100f, greenTex, $"{en:0}%");

            // Safe Zone & Helmet indicator
            var isSafe = survival != null && survival.IsInSafeZone;
            var helmetOn = visualController == null || visualController.IsHelmetEquipped;
            var safeText = isSafe ? "<color=#2DFFA0>ZONE: SAFE</color>" : "<color=#FFA02D>ZONE: EXPOSED</color>";
            var helmetText = helmetOn ? "<color=#65E8FF>[H] HELMET ON</color>" : "<color=#FFD02D>[H] HELMET OFF</color>";
            GUI.Label(new Rect(x + 10f, y + 100f, panelW - 20f, 18f), $"{safeText}  |  {helmetText}", style);
        }

        private void DrawMeter(float x, float y, float w, float h, string label, float fill01, Texture2D fillTex, string valStr)
        {
            var labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 9, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(x, y - 2f, 38f, h), label, labelStyle);

            var barX = x + 38f;
            var barW = w - 74f;
            GUI.DrawTexture(new Rect(barX, y, barW, h), bgBoxTex);
            DrawBorder(new Rect(barX, y, barW, h), new Color(0.2f, 0.4f, 0.6f, 0.5f), 1f);

            var fillW = barW * Mathf.Clamp01(fill01);
            if (fillW > 0f)
            {
                GUI.DrawTexture(new Rect(barX, y, fillW, h), fillTex);
            }

            var valStyle = new GUIStyle(GUI.skin.label) { fontSize = 9, alignment = TextAnchor.MiddleRight };
            GUI.Label(new Rect(barX + barW + 2f, y - 2f, 34f, h), valStr, valStyle);
        }

        // =========================================================================
        // REQUIREMENT 2: WEAPON HUD (Bottom Right Tactical Munitions)
        // =========================================================================
        private void DrawWeaponHUD(float screenW, float screenH)
        {
            var panelW = 220f;
            var panelH = 106f;
            var x = screenW - panelW - 20f;
            var y = screenH - panelH - 16f;

            GUI.DrawTexture(new Rect(x, y, panelW, panelH), bgBoxTex);
            DrawBorder(new Rect(x, y, panelW, panelH), new Color(0.15f, 0.6f, 0.9f, 0.4f), 1f);

            var style = new GUIStyle(GUI.skin.label) { fontSize = 10 };

            var curW = weapon != null ? weapon.CurrentWeapon : null;
            var wName = curW != null ? curW.displayName : "STANDARD ENERGY GUN";
            var slotNum = (int)(weapon != null ? weapon.CurrentType : PlayerWeapon.WeaponType.StandardEnergyGun) + 1;

            GUI.Label(new Rect(x + 10f, y + 6f, panelW - 20f, 18f), $"<color=#65E8FF><b>SLOT [{slotNum}]</b></color>  {wName}", style);

            // Ammo Counter
            var ammo = weapon != null ? weapon.CurrentAmmo : 0;
            var reserve = weapon != null ? weapon.ReserveAmmo : 0;
            var isReloading = weapon != null && weapon.IsReloading;

            var ammoStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };

            if (isReloading)
            {
                var relPct = Mathf.RoundToInt((weapon != null ? weapon.ReloadProgress : 0f) * 100f);
                GUI.Label(new Rect(x + 10f, y + 26f, panelW - 20f, 30f), $"<color=#FFD02D>RECHARGING... {relPct}%</color>", ammoStyle);
            }
            else
            {
                var reserveStr = reserve >= 999 ? "∞" : reserve.ToString();
                GUI.Label(new Rect(x + 10f, y + 26f, panelW - 20f, 30f), $"<color=#FFFFFF>{ammo}</color> <color=#778899>/</color> <color=#65E8FF>{reserveStr}</color>", ammoStyle);
            }

            // Weapon Selector Quick Icons
            var iconStyle = new GUIStyle(GUI.skin.label) { fontSize = 9 };
            GUI.Label(new Rect(x + 10f, y + 62f, panelW - 20f, 18f), "<b>WEAPONS:</b> [1] [2] [3] [4] [5]", iconStyle);
            GUI.Label(new Rect(x + 10f, y + 80f, panelW - 20f, 18f), "<color=#8899AA>LMB: Fire | R: Reload | G: Grenade</color>", iconStyle);
        }

        // =========================================================================
        // MISSION OBJECTIVES TRACKER (Top Left Tactical Directive)
        // =========================================================================
        private void DrawMissionObjectives(float screenW)
        {
            var panelW = 310f;
            var panelH = 56f;
            var x = 20f;
            var y = 50f;

            // Cyan vertical cyber accent stripe on left
            GUI.DrawTexture(new Rect(x, y, 4f, panelH), cyanTex);
            GUI.DrawTexture(new Rect(x + 4f, y, panelW - 4f, panelH), bgBoxTex);
            DrawBorder(new Rect(x, y, panelW, panelH), new Color(0.12f, 0.6f, 0.9f, 0.4f), 1f);

            var lvl = levelManager != null ? levelManager.ActiveLevel : 1;
            var title = levelManager != null ? levelManager.GetLevelTitle(lvl) : "MISSION DIRECTIVE";
            var objText = levelManager != null ? levelManager.CurrentObjectiveText : "EXPLORE PLANET";

            var style = new GUIStyle(GUI.skin.label) { fontSize = 10 };
            GUI.Label(new Rect(x + 10f, y + 4f, panelW - 16f, 18f), $"<color=#65E8FF><b>// DIRECTIVE: LVL {lvl} — {title.ToUpper()}</b></color>", style);

            var objStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(x + 10f, y + 24f, panelW - 16f, 26f), $"<color=#FFFFFF>◆ {objText}</color>", objStyle);
        }

        // =========================================================================
        // REQUIREMENT 6: ISOLATION FOREST & ML SCANNER HUD (Top Right Sleek Telemetry)
        // =========================================================================
        private void DrawScannerDiagnosticHUD(float screenW, float screenH)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = 10 };

            // 1. COMPACT STATUS BADGE WHEN IDLE (Preserves clean screen & immersion)
            if (!_scannerExpanded)
            {
                var badgeW = 210f;
                var badgeH = 36f;
                var bX = screenW - badgeW - 20f;
                var bY = 50f;

                GUI.DrawTexture(new Rect(bX, bY, badgeW, badgeH), bgBoxTex);
                DrawBorder(new Rect(bX, bY, badgeW, badgeH), new Color(0.12f, 0.75f, 1f, 0.4f), 1f);

                GUI.Label(new Rect(bX + 8f, bY + 2f, badgeW - 16f, 16f), "<b><color=#65E8FF>SENSOR SUITE: ONLINE</color></b>", style);
                GUI.Label(new Rect(bX + 8f, bY + 18f, badgeW - 16f, 16f), "<color=#8899AA>Press <b>[F]</b> Scan | <b>[T]</b> Telemetry</color>", style);
                return;
            }

            // 2. EXPANDED FULL HOLOGRAPHIC DIAGNOSTIC CARD
            var panelW = 310f;
            var panelH = 210f;
            var x = screenW - panelW - 20f;
            var y = 50f;

            GUI.DrawTexture(new Rect(x, y, panelW, panelH), bgBoxTex);
            DrawBorder(new Rect(x, y, panelW, panelH), new Color(0.12f, 0.85f, 1f, 0.65f), 1f);

            // Header with toggle hint
            GUI.Label(new Rect(x + 10f, y + 6f, panelW - 20f, 18f), "<b><color=#65E8FF>QUANTUM SENSORS & AI</color></b>  <color=#8899AA>[T: Hide]</color>", style);

            // SECTION 1: Random Forest Biome Classifier & 8-Feature Telemetry
            if (scanner != null && scanner.HasScan && scanner.LastPrediction != null)
            {
                var pred = scanner.LastPrediction;
                var obs = scanner.LastObservations;
                GUI.Label(new Rect(x + 10f, y + 24f, panelW - 20f, 16f),
                    $"<b>PREDICTED BIOME:</b> <color=#2DFFA0><b>{pred.predictedBiome}</b></color> ({pred.confidence:P0})", style);
                GUI.Label(new Rect(x + 10f, y + 40f, panelW - 20f, 16f),
                    $"<color=#8BE9FD>FOR:{pred.Probability(0):P0}</color> | <color=#BD93F9>FRO:{pred.Probability(1):P0}</color> | <color=#50FA7B>OCE:{pred.Probability(2):P0}</color> | <color=#FFB86C>VOL:{pred.Probability(3):P0}</color>", style);
                GUI.Label(new Rect(x + 10f, y + 56f, panelW - 20f, 16f),
                    $"<color=#E0E8F0>TEMP: {Mathf.Lerp(-120f, 350f, obs.temperature):0}°C | GRAV: {Mathf.Lerp(0.1f, 2.5f, obs.gravity):0.00}g | RAD: {obs.radiation * 10f:0.1} mSv</color>", style);
            }
            else
            {
                GUI.Label(new Rect(x + 10f, y + 24f, panelW - 20f, 16f),
                    $"<b>RANDOM FOREST:</b> <color=#FFE066>{(scanner != null ? scanner.StatusMessage : "STANDBY")}</color>", style);
                GUI.Label(new Rect(x + 10f, y + 42f, panelW - 20f, 30f),
                    "<color=#A0B0C0>8-Feature Sensors calibrated.\nPress <b>[F]</b> to sweep and observe environment.</color>", style);
            }

            // SECTION 2: Quantum Superposition & Shannon Entropy
            var qY = y + 74f;
            if (quantumState != null)
            {
                if (quantumState.IsCollapsed)
                {
                    GUI.Label(new Rect(x + 10f, qY, panelW - 20f, 16f),
                        $"<b>QUANTUM STATE:</b> <color=#7CFFB2>COLLAPSED → {quantumState.CollapsedBiome}</color>", style);
                    GUI.Label(new Rect(x + 10f, qY + 16f, panelW - 20f, 16f),
                        "<color=#A0B0C0>Wavefunction collapsed. Eigenstate locked into reality.</color>", style);
                }
                else
                {
                    var deltaText = quantumState.ObservationsApplied > 0
                        ? $" | ΔH: {quantumState.EntropyChange:+0.000;-0.000}b (×{quantumState.ObservationsApplied})"
                        : " (Superposition)";
                    GUI.Label(new Rect(x + 10f, qY, panelW - 20f, 16f),
                        $"<b>QUANTUM ENTROPY:</b> <color=#C77DFF>{quantumState.EntropyBits:0.000} bits</color>{deltaText}", style);
                    GUI.Label(new Rect(x + 10f, qY + 16f, panelW - 20f, 16f),
                        "<color=#FFE066>Press <b>[C]</b> to Collapse Superposition into Reality</color>", style);
                }
            }
            else
            {
                GUI.Label(new Rect(x + 10f, qY, panelW - 20f, 16f), "<b>QUANTUM ENTROPY:</b> Initializing probability engine...", style);
            }

            // SECTION 3: Isolation Forest Anomaly Detection
            var anomY = y + 112f;
            if (scanner != null && scanner.LastAnomalyResult != null)
            {
                var anom = scanner.LastAnomalyResult;
                var statusColor = anom.isAnomaly ? "#FF4444" : "#2DFFA0";
                var statusWord = anom.isAnomaly ? "CRITICAL ANOMALY" : "NORMAL BASELINE";
                GUI.Label(new Rect(x + 10f, anomY, panelW - 20f, 16f),
                    $"<b>ISOLATION FOREST:</b> <color={statusColor}>[{statusWord}]</color> Score: {anom.anomalyScore:F3}", style);
                GUI.Label(new Rect(x + 10f, anomY + 16f, panelW - 20f, 16f),
                    $"THRESH: {anom.threshold:F3} | OUTLIER: {anom.dominantFeature}", style);
                GUI.Label(new Rect(x + 10f, anomY + 32f, panelW - 20f, 32f),
                    $"<i><color=#FFE066>{anom.explanation}</color></i>", style);
            }
            else if (anomalyDetector != null && anomalyDetector.IsReady)
            {
                var curLvl = levelManager != null ? levelManager.ActiveLevel : 1;
                var temp = curLvl == 3 ? 0.15f : 0.50f;
                var oxy = survival != null ? survival.Oxygen / 100f : 0.70f;
                var rad = curLvl == 4 ? 0.96f : 0.12f;
                var nrg = curLvl == 4 ? 0.94f : 0.30f;
                var press = curLvl == 4 ? 0.05f : 0.52f;
                var hum = curLvl == 3 ? 0.20f : 0.65f;

                var result = anomalyDetector.DetectAnomaly(temp, oxy, rad, nrg, press, hum);
                var statusColor = result.isAnomaly ? "#FF4444" : "#2DFFA0";
                var statusWord = result.isAnomaly ? "CRITICAL ANOMALY" : "NORMAL BASELINE";

                GUI.Label(new Rect(x + 10f, anomY, panelW - 20f, 16f),
                    $"<b>ISOLATION FOREST:</b> <color={statusColor}>[{statusWord}]</color> Score: {result.anomalyScore:F3}", style);
                GUI.Label(new Rect(x + 10f, anomY + 16f, panelW - 20f, 16f),
                    $"THRESH: {anomalyDetector.CalibratedThreshold:F3} | OUTLIER: {result.dominantFeature}", style);
                GUI.Label(new Rect(x + 10f, anomY + 32f, panelW - 20f, 32f),
                    $"<i><color=#FFE066>{result.explanation}</color></i>", style);
            }
            else
            {
                GUI.Label(new Rect(x + 10f, anomY, panelW - 20f, 16f), "Sensors calibrating. Press [F] for Full Planet Scan.", style);
            }

            // Quick controls hint
            GUI.Label(new Rect(x + 10f, y + panelH - 20f, panelW - 20f, 16f),
                "<color=#8899AA>[F] Scan | [C] Collapse | [T] Hide | [Esc] Pause</color>", style);
        }

        // =========================================================================
        // REQUIREMENT 10: MENUS & MODALS
        // =========================================================================
        private void DrawPauseMenuModal(float screenW, float screenH)
        {
            var modalW = 380f;
            var modalH = 390f;
            var x = (screenW - modalW) * 0.5f;
            var y = (screenH - modalH) * 0.5f;

            GUI.DrawTexture(new Rect(x, y, modalW, modalH), bgBoxTex);
            DrawBorder(new Rect(x, y, modalW, modalH), new Color(0.2f, 0.7f, 1f, 0.8f), 2f);

            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            GUI.Label(new Rect(x, y + 18f, modalW, 28f), "<color=#65E8FF>QUANTUMVERSE — PAUSED</color>", titleStyle);

            var btnY = y + 70f;
            var btnH = 38f;
            var btnW = modalW - 60f;
            var btnX = x + 30f;

            if (GUI.Button(new Rect(btnX, btnY, btnW, btnH), "RESUME MISSION"))
            {
                ResumeGameplay();
            }
            btnY += 48f;

            if (GUI.Button(new Rect(btnX, btnY, btnW, btnH), "LEVEL SELECTION"))
            {
                OpenMenu(MenuState.LevelSelectMenu);
            }
            btnY += 48f;

            if (GUI.Button(new Rect(btnX, btnY, btnW, btnH), "FLY SPACESHIP (ORBIT & PLANETS)"))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("QuantumVerse_Galaxy_Main");
            }
            btnY += 48f;

            if (GUI.Button(new Rect(btnX, btnY, btnW, btnH), "RESTART CURRENT LEVEL"))
            {
                if (levelManager != null) levelManager.LoadLevel(levelManager.ActiveLevel);
                ResumeGameplay();
            }
            btnY += 48f;

            if (GUI.Button(new Rect(btnX, btnY, btnW, btnH), "RESET PROGRESS (NEW GAME)"))
            {
                if (progression != null) progression.ResetProgress();
                if (levelManager != null) levelManager.LoadLevel(1);
                ResumeGameplay();
            }
        }

        private void DrawLevelSelectModal(float screenW, float screenH)
        {
            var modalW = 620f;
            var modalH = 460f;
            var x = (screenW - modalW) * 0.5f;
            var y = (screenH - modalH) * 0.5f;

            GUI.DrawTexture(new Rect(x, y, modalW, modalH), bgBoxTex);
            DrawBorder(new Rect(x, y, modalW, modalH), new Color(0.2f, 0.7f, 1f, 0.8f), 2f);

            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            GUI.Label(new Rect(x, y + 16f, modalW, 28f), "<color=#65E8FF>SELECT MISSION LEVEL</color>", titleStyle);

            var highestUnlocked = progression != null ? progression.HighestUnlockedLevel : 1;
            var itemY = y + 60f;

            for (var i = 1; i <= 5; i++)
            {
                var isUnlocked = i <= highestUnlocked;
                var lvlTitle = levelManager != null ? levelManager.GetLevelTitle(i) : $"LEVEL {i}";
                var rewardXP = i * 100;

                var btnRect = new Rect(x + 30f, itemY, modalW - 60f, 54f);

                if (isUnlocked)
                {
                    if (GUI.Button(btnRect, $"<b>{lvlTitle}</b>\nReward: {rewardXP} XP | Status: UNLOCKED"))
                    {
                        if (levelManager != null) levelManager.LoadLevel(i);
                        ResumeGameplay();
                    }
                }
                else
                {
                    GUI.enabled = false;
                    GUI.Button(btnRect, $"<b>{lvlTitle}</b>\n[🔒 LOCKED — COMPLETE LEVEL {i - 1} TO UNLOCK]");
                    GUI.enabled = true;
                }

                itemY += 64f;
            }

            if (GUI.Button(new Rect(x + (modalW - 160f) * 0.5f, y + modalH - 46f, 160f, 32f), "BACK"))
            {
                ResumeGameplay();
            }
        }

        private void DrawMissionCompleteModal(float screenW, float screenH)
        {
            var modalW = 460f;
            var modalH = 340f;
            var x = (screenW - modalW) * 0.5f;
            var y = (screenH - modalH) * 0.5f;

            GUI.DrawTexture(new Rect(x, y, modalW, modalH), bgBoxTex);
            DrawBorder(new Rect(x, y, modalW, modalH), new Color(0.2f, 1f, 0.5f, 0.9f), 2f);

            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };

            style.fontSize = 20;
            style.fontStyle = FontStyle.Bold;
            GUI.Label(new Rect(x, y + 20f, modalW, 28f), "<color=#2DFFA0>★ MISSION ACCOMPLISHED ★</color>", style);

            style.fontSize = 14;
            style.fontStyle = FontStyle.Normal;
            GUI.Label(new Rect(x, y + 54f, modalW, 22f), $"<color=#FFFFFF>COMPLETED LEVEL {lastCompletedLevel}</color>", style);

            // Reward breakdown
            style.fontSize = 15;
            GUI.Label(new Rect(x, y + 90f, modalW, 24f), $"<color=#65E8FF>+ {lastEarnedXP} XP EARNED</color>", style);
            GUI.Label(new Rect(x, y + 116f, modalW, 24f), $"<color=#FFD02D>+ {lastEarnedCoins} COINS AWARDED</color>", style);

            var unlockMsg = lastCompletedLevel switch
            {
                1 => "UNLOCKED: HEAVY ROTARY MACHINE GUN!",
                2 => "UNLOCKED: HAVOC GRENADE LAUNCHER!",
                3 => "UNLOCKED: TITAN ROCKET LAUNCHER & CRYO SUIT!",
                4 => "UNLOCKED: PLASMA FRAG GRENADES & HAZARD SUIT!",
                _ => "REWARDS SECURED!"
            };
            style.fontSize = 12;
            GUI.Label(new Rect(x, y + 155f, modalW, 24f), $"<color=#FFE066><b>{unlockMsg}</b></color>", style);

            var nextLvl = lastCompletedLevel + 1;
            if (nextLvl <= 5)
            {
                if (GUI.Button(new Rect(x + 50f, y + 210f, modalW - 100f, 44f), $"<b>PROCEED TO LEVEL {nextLvl}</b>"))
                {
                    if (levelManager != null) levelManager.LoadLevel(nextLvl);
                    ResumeGameplay();
                }
            }

            if (GUI.Button(new Rect(x + 80f, y + 266f, modalW - 160f, 32f), "REPLAY LEVEL"))
            {
                if (levelManager != null) levelManager.LoadLevel(lastCompletedLevel);
                ResumeGameplay();
            }
        }

        private void DrawAutoAdvanceBanner(float screenW)
        {
            var bannerW = Mathf.Min(680f, screenW - 40f);
            var bannerH = 92f;
            var x = (screenW - bannerW) * 0.5f;
            var y = 110f;

            GUI.DrawTexture(new Rect(x, y, bannerW, bannerH), bgBoxTex);
            DrawBorder(new Rect(x, y, bannerW, bannerH), new Color(0.2f, 1.0f, 0.55f, 0.95f), 2f);

            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 16
            };
            GUI.Label(new Rect(x, y + 10f, bannerW, 26f),
                $"<color=#2DFFA0>★ LEVEL {lastCompletedLevel} ACCOMPLISHED! (+{lastEarnedXP} XP, +{lastEarnedCoins} COINS) ★</color>",
                titleStyle);

            var nextTitle = levelManager != null ? levelManager.GetLevelTitle(levelManager.NextAutoAdvanceLevel) : $"LEVEL {lastCompletedLevel + 1}";
            var subStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13
            };
            GUI.Label(new Rect(x, y + 36f, bannerW, 22f),
                $"<color=#65E8FF>🚀 WARPING TO <b>{nextTitle}</b> IN {levelManager.AutoAdvanceCountdown:F1}s... [SPACE TO SKIP]</color>",
                subStyle);

            // Progress bar ticking down
            var barW = bannerW - 60f;
            var barH = 6f;
            var barX = x + 30f;
            var barY = y + 66f;
            GUI.DrawTexture(new Rect(barX, barY, barW, barH), bgBoxTex);
            var pct = Mathf.Clamp01(levelManager.AutoAdvanceCountdown / 3.5f);
            GUI.DrawTexture(new Rect(barX, barY, barW * pct, barH), cyanTex);
        }

        private void DrawGameOverModal(float screenW, float screenH)
        {
            var modalW = 420f;
            var modalH = 300f;
            var x = (screenW - modalW) * 0.5f;
            var y = (screenH - modalH) * 0.5f;

            GUI.DrawTexture(new Rect(x, y, modalW, modalH), bgBoxTex);
            DrawBorder(new Rect(x, y, modalW, modalH), new Color(1f, 0.2f, 0.2f, 0.9f), 2f);

            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };

            style.fontSize = 22;
            style.fontStyle = FontStyle.Bold;
            GUI.Label(new Rect(x, y + 25f, modalW, 30f), "<color=#FF4444>LIFE SUPPORT FAILED</color>", style);

            style.fontSize = 14;
            style.fontStyle = FontStyle.Normal;
            GUI.Label(new Rect(x, y + 65f, modalW, 40f), "<color=#FFFFFF>Astronaut vitals ceased in the hostile alien biome.\nAll gear and mission telemetry archived.</color>", style);

            if (GUI.Button(new Rect(x + 50f, y + 140f, modalW - 100f, 44f), "<b>RESPAWN AT LANDING ZONE</b>"))
            {
                if (survival != null) survival.Revive(100f);
                if (levelManager != null) levelManager.LoadLevel(levelManager.ActiveLevel);
                ResumeGameplay();
            }

            if (GUI.Button(new Rect(x + 50f, y + 198f, modalW - 100f, 36f), "LEVEL SELECT"))
            {
                if (survival != null) survival.Revive(100f);
                OpenMenu(MenuState.LevelSelectMenu);
            }
        }

        private void DrawVictoryModal(float screenW, float screenH)
        {
            var modalW = Mathf.Min(740f, screenW - 40f);
            var modalH = Mathf.Min(560f, screenH - 40f);
            var x = (screenW - modalW) * 0.5f;
            var y = (screenH - modalH) * 0.5f;

            // Translucent dark cinematic backdrop
            GUI.color = new Color(0.01f, 0.03f, 0.07f, 0.88f);
            GUI.DrawTexture(new Rect(0, 0, screenW, screenH), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // Modal Background
            GUI.DrawTexture(new Rect(x, y, modalW, modalH), bgBoxTex);
            // Double Golden & Cyan Neon Borders
            DrawBorder(new Rect(x, y, modalW, modalH), new Color(1.0f, 0.84f, 0.0f, 0.95f), 3f);
            DrawBorder(new Rect(x + 4f, y + 4f, modalW - 8f, modalH - 8f), new Color(0.2f, 0.9f, 1.0f, 0.6f), 1f);

            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };

            // Main Banner
            titleStyle.fontSize = 23;
            GUI.Label(new Rect(x, y + 16f, modalW, 30f), "<color=#FFD700>🏆 ★ CONGRATULATIONS COMMANDER! ★ 🏆</color>", titleStyle);

            titleStyle.fontSize = 14;
            GUI.Label(new Rect(x, y + 48f, modalW, 22f), "<color=#65E8FF>🌌 QUANTUMVERSE EXPEDITION TRIUMPH — ALL 5 MISSIONS COMPLETE! 🌌</color>", titleStyle);

            var bodyStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                wordWrap = true
            };
            GUI.Label(new Rect(x + 24f, y + 74f, modalW - 48f, 42f),
                "<color=#E2E8F0>The ancient <b>Kepler Leviathan</b> has been destroyed! Through advanced ML diagnostics, quantum superposition collapses, and unyielding grit, you have conquered all 5 hostile biomes and secured the planet for human civilization.</color>",
                bodyStyle);

            // Grand Rewards Display Box
            var rewardBoxY = y + 120f;
            var rewardBoxH = 240f;
            var rewardBoxRect = new Rect(x + 24f, rewardBoxY, modalW - 48f, rewardBoxH);
            GUI.DrawTexture(rewardBoxRect, bgBoxTex);
            DrawBorder(rewardBoxRect, new Color(0.2f, 0.85f, 1.0f, 0.45f), 1f);

            var rwStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
            var rwY = rewardBoxY + 10f;
            var rwX = x + 40f;
            var rwW = modalW - 80f;

            var totalXP = progression != null ? progression.TotalXP : 1500;
            var coins = progression != null ? progression.Coins : 900;
            var pLvl = progression != null ? progression.PlayerLevel : 6;

            GUI.Label(new Rect(rwX, rwY, rwW, 20f), $"<color=#65E8FF>🎖️ <b>APEX EXPLORER RANK:</b></color> <color=#FFFFFF>LEVEL {pLvl} [MAX MASTER RANK ACHIEVED]</color>", rwStyle);
            rwY += 24f;
            GUI.Label(new Rect(rwX, rwY, rwW, 20f), $"<color=#FFD700>💎 <b>CAMPAIGN REWARDS:</b></color> <color=#FFFFFF>+500 BOSS XP  |  +300 QUANTUM CREDITS (Total: {totalXP} XP, {coins} ⬢)</color>", rwStyle);
            rwY += 24f;
            GUI.Label(new Rect(rwX, rwY, rwW, 20f), "<color=#2DFFA0>🛡️ <b>SUIT UPGRADE UNLOCKED:</b></color> <color=#FFFFFF>Golden Titan Spacesuit with Radiant Champion Aura</color>", rwStyle);
            rwY += 24f;
            GUI.Label(new Rect(rwX, rwY, rwW, 20f), "<color=#FFAA00>🔫 <b>ARSENAL UNLOCKED:</b></color> <color=#FFFFFF>All 6 Weapons Maxed + Infinite Munitions Refilled</color>", rwStyle);
            rwY += 24f;
            GUI.Label(new Rect(rwX, rwY, rwW, 20f), "<color=#D844FF>🧠 <b>ML MASTERY SECURED:</b></color> <color=#FFFFFF>Random Forest Biome Classifier + Isolation Forest Outlier Diagnostics</color>", rwStyle);
            rwY += 24f;
            GUI.Label(new Rect(rwX, rwY, rwW, 20f), "<color=#FFE066>🏅 <b>MEDALS EARNED:</b></color> <color=#FFFFFF>[LEVIATHAN SLAYER]  •  [QUANTUM NAVIGATOR]  •  [APEX SURVIVOR]</color>", rwStyle);
            rwY += 24f;
            GUI.Label(new Rect(rwX, rwY, rwW, 20f), "<color=#65E8FF>🌌 <b>GALAXY FREE-ROAM:</b></color> <color=#FFFFFF>Orbital Flight & Planetary Exploration Available</color>", rwStyle);

            // Action Buttons
            var btnY = y + modalH - 128f;
            var btnW = (modalW - 68f) * 0.5f;

            if (GUI.Button(new Rect(x + 24f, btnY, btnW, 44f), "<b>🚀 FLY STARSHIP\n(GALAXY & ORBIT FREE-ROAM)</b>"))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("QuantumVerse_Galaxy_Main");
            }

            if (GUI.Button(new Rect(x + 44f + btnW, btnY, btnW, 44f), "<b>↺ REPLAY BOSS BATTLE\n(LEVEL 5 LEVIATHAN)</b>"))
            {
                if (levelManager != null) levelManager.LoadLevel(5);
                ResumeGameplay();
            }

            btnY += 52f;
            if (GUI.Button(new Rect(x + 24f, btnY, btnW, 36f), "🗺️ SELECT ANY LEVEL (1 - 5)"))
            {
                OpenMenu(MenuState.LevelSelectMenu);
            }

            if (GUI.Button(new Rect(x + 44f + btnW, btnY, btnW, 36f), "⚔️ CONTINUE EXPLORING CALDERA"))
            {
                ResumeGameplay();
            }
        }

        private static void DrawBorder(Rect r, Color c, float thickness)
        {
            var oldCol = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y + r.height - thickness, r.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, thickness, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x + r.width - thickness, r.y, thickness, r.height), Texture2D.whiteTexture);
            GUI.color = oldCol;
        }
    }
}
