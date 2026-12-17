using QuantumVerse.Gameplay;
using UnityEngine;

namespace QuantumVerse.UI
{
    public sealed class SurvivalHUD : MonoBehaviour
    {
        [SerializeField] private PlayerSurvival survival;
        [SerializeField] private MissionManager mission;
        [SerializeField] private PlayerWeapon weapon;
        [SerializeField] private UnityEngine.UI.Text statusText;

        public void Configure(PlayerSurvival target, UnityEngine.UI.Text label)
        {
            survival = target;
            statusText = label;
        }

        public void ConfigureMission(MissionManager target)
        {
            mission = target;
        }

        private void Awake()
        {
            if (survival == null)
            {
                survival = FindFirstObjectByType<PlayerSurvival>();
            }
            if (statusText == null)
            {
                statusText = GetComponentInChildren<UnityEngine.UI.Text>();
            }
            if (mission == null)
            {
                mission = FindFirstObjectByType<MissionManager>();
            }
            if (weapon == null)
            {
                weapon = FindFirstObjectByType<PlayerWeapon>();
            }
        }

        private void Update()
        {
            if (survival == null || statusText == null)
            {
                return;
            }

            // Yield to QuantumVerseMasterHUD to avoid double UI on screen
            if (FindFirstObjectByType<QuantumVerseMasterHUD>() != null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas != null) canvas.gameObject.SetActive(false);
                else gameObject.SetActive(false);
                return;
            }

            if (weapon == null)
            {
                weapon = FindFirstObjectByType<PlayerWeapon>();
            }

            if (survival.IsDead)
            {
                var aliens = mission == null ? 0 : mission.AliensDefeated;
                var totalAliens = mission == null ? 2 : mission.TotalAliens;
                statusText.text =
                    "<b><color=#FF5A5A>LIFE SUPPORT FAILURE</color></b>\n\n" +
                    "HEALTH:  0\n" +
                    $"OXYGEN:  {survival.Oxygen:0}\n" +
                    $"FOOD:    {survival.Food:0}\n" +
                    $"ENERGY:  {survival.Energy:0}\n\n" +
                    "<b><color=#FF5A5A>PLAYER DECEASED</color></b>\n" +
                    "<b>GAME OVER</b>\n\n" +
                    $"ALIENS DEFEATED: {aliens}/{totalAliens}\n" +
                    "MISSION PAUSED";
                return;
            }

            var zone = survival.IsInSafeZone ? "<color=#7CFFB2>SAFE</color>" : "<color=#FFD166>EXPOSED</color>";
            
            var weaponText = string.Empty;
            if (weapon != null)
            {
                var ammoStatus = weapon.IsReloading
                    ? "<color=#FFD166>RECHARGING...</color>"
                    : $"<color=#65E8FF>{weapon.CurrentAmmo}/{weapon.MaxAmmo}</color>";
                weaponText = $"\n\n<b>WEAPON:</b> {weapon.WeaponName}\nAMMO: {ammoStatus} | [1-6] SWITCH [R] RELOAD";
            }

            var missionText = string.Empty;
            if (mission != null)
            {
                var objColor = mission.Phase == MissionManager.MissionPhase.Complete ? "#7CFFB2" : "#FFE066";
                missionText =
                    "\n\n<b>MISSION:</b>\n" +
                    $"{mission.MissionTitle}\n" +
                    $"ALIENS DEFEATED: {mission.AliensDefeated}/{mission.TotalAliens}\n" +
                    $"<b><color={objColor}>{mission.ObjectiveText}</color></b>" +
                    (mission.CanShowPickupPrompt ? "\n\n<b><color=#7CFFB2>[E] PICK UP ALIEN FRUIT</color></b>" : string.Empty);
            }

            statusText.text =
                "<b>QUANTUMVERSE SURVIVAL</b>\n" +
                $"HEALTH:  {survival.Health:0} %\n" +
                $"OXYGEN:  {survival.Oxygen:0} %\n" +
                $"FOOD:    {survival.Food:0} %\n" +
                $"ENERGY:  {survival.Energy:0} %\n" +
                $"ZONE:    {zone}" +
                weaponText +
                missionText;
        }
    }
}
