using UnityEngine;

namespace QuantumVerse.Gameplay
{
    [RequireComponent(typeof(FirstPersonExplorer))]
    public sealed class PlayerSurvival : MonoBehaviour
    {
        [Header("Current Survival State")]
        [SerializeField, Range(0f, 100f)] private float health = 100f;
        [SerializeField, Range(0f, 100f)] private float oxygen = 100f;
        [SerializeField, Range(0f, 100f)] private float food = 100f;
        [SerializeField, Range(0f, 100f)] private float energy = 100f;

        [Header("Drain and Recovery Per Second")]
        [SerializeField] private float oxygenDrain = 4f;
        [SerializeField] private float oxygenRecovery = 18f;
        [SerializeField] private float foodDrain = 0.5f;
        [SerializeField] private float runningEnergyDrain = 14f;
        [SerializeField] private float energyRecovery = 10f;
        [SerializeField] private float criticalHealthDamage = 7f;

        [Header("Landing Zone Fallback")]
        [SerializeField] private Vector3 safeZoneCenter = Vector3.zero;
        [SerializeField] private float safeZoneRadius = 10.5f;

        private FirstPersonExplorer explorer;
        private bool triggerSaysSafe;

        public float Health => health;
        public float Oxygen => oxygen;
        public float Food => food;
        public float Energy => energy;
        public bool IsInSafeZone { get; private set; }
        public bool IsDead { get; private set; }

        private void Awake()
        {
            explorer = GetComponent<FirstPersonExplorer>();
        }

        private void Update()
        {
            AdvanceSurvival(Time.deltaTime);
        }

        private void AdvanceSurvival(float deltaTime)
        {
            if (IsDead || QuantumVerse.Exploration.OrbitalShuttleLauncher.IsDescentIntroActive)
            {
                return;
            }

            var flatOffset = transform.position - safeZoneCenter;
            flatOffset.y = 0f;
            IsInSafeZone = triggerSaysSafe || flatOffset.sqrMagnitude <= safeZoneRadius * safeZoneRadius;

            oxygen += (IsInSafeZone ? oxygenRecovery : -oxygenDrain) * deltaTime;
            food -= foodDrain * deltaTime;

            if (explorer != null && explorer.IsRunning)
            {
                energy -= runningEnergyDrain * deltaTime;
            }
            else
            {
                energy += energyRecovery * deltaTime;
            }

            if (oxygen <= 0f)
            {
                health -= criticalHealthDamage * deltaTime;
            }
            if (food <= 0f)
            {
                health -= criticalHealthDamage * deltaTime;
            }

            ClampAllValues();

            if (health <= 0f)
            {
                Die();
            }
        }

        public void SetInsideSafeZone(bool inside)
        {
            triggerSaysSafe = inside;
        }

        public void ApplyDamage(float amount)
        {
            if (IsDead)
            {
                return;
            }

            health = Mathf.Clamp(health - Mathf.Max(0f, amount), 0f, 100f);
            if (health <= 0f)
            {
                Die();
            }
        }

        public void ConsumeEnergy(float amount)
        {
            if (!IsDead)
            {
                energy = Mathf.Clamp(energy - Mathf.Max(0f, amount), 0f, 100f);
            }
        }

        public void RestoreFood(float amount)
        {
            if (!IsDead)
            {
                food = Mathf.Clamp(food + Mathf.Max(0f, amount), 0f, 100f);
            }
        }

        public void Heal(float amount)
        {
            if (!IsDead)
            {
                health = Mathf.Clamp(health + Mathf.Max(0f, amount), 0f, 100f);
            }
        }

        public void RestoreOxygen(float amount)
        {
            if (!IsDead)
            {
                oxygen = Mathf.Clamp(oxygen + Mathf.Max(0f, amount), 0f, 100f);
            }
        }

        public void RestoreEnergy(float amount)
        {
            if (!IsDead)
            {
                energy = Mathf.Clamp(energy + Mathf.Max(0f, amount), 0f, 100f);
            }
        }

        public void ResetVitals()
        {
            Revive(100f);
        }

        public void Revive(float targetHealth = 100f)
        {
            health = Mathf.Clamp(targetHealth, 10f, 100f);
            oxygen = 100f;
            food = 100f;
            energy = 100f;
            IsDead = false;

            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = safeZoneCenter + Vector3.up * 1.2f;
            if (cc != null) cc.enabled = true;

            if (explorer == null) explorer = GetComponent<FirstPersonExplorer>();
            if (explorer != null) explorer.enabled = true;

            Debug.Log("[QuantumVerse] Player revived at Landing Zone with full life support.");
        }

        public void ResetForTrainingEpisode()
        {
            health = 100f;
            oxygen = 100f;
            food = 100f;
            energy = 100f;
            IsDead = false;
            IsInSafeZone = false;
            triggerSaysSafe = false;
            if (explorer == null) explorer = GetComponent<FirstPersonExplorer>();
            if (explorer != null) explorer.enabled = true;
        }

        private void Die()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            health = 0f;

            if (explorer != null)
            {
                explorer.enabled = false;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Debug.Log("[QuantumVerse] Player died. Normal movement and mission interaction are disabled.");
        }

        private void ClampAllValues()
        {
            health = Mathf.Clamp(health, 0f, 100f);
            oxygen = Mathf.Clamp(oxygen, 0f, 100f);
            food = Mathf.Clamp(food, 0f, 100f);
            energy = Mathf.Clamp(energy, 0f, 100f);
        }
    }
}
