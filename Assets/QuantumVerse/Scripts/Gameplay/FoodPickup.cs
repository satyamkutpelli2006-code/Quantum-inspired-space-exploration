using UnityEngine;
using UnityEngine.InputSystem;

namespace QuantumVerse.Gameplay
{
    [RequireComponent(typeof(Collider))]
    public sealed class FoodPickup : MonoBehaviour
    {
        [SerializeField, Min(1)] private int foodAmount = 1;

        private PlayerInventory nearbyInventory;
        private MissionManager mission;
        private bool collected;

        private void Awake()
        {
            mission = FindFirstObjectByType<MissionManager>();
        }

        private void Update()
        {
            if (collected || nearbyInventory == null)
            {
                return;
            }

            var survival = nearbyInventory.GetComponent<PlayerSurvival>();
            if (survival != null && survival.IsDead)
            {
                return;
            }

            bool pressed = false;
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) pressed = true;
            try
            {
                if (Input.GetKeyDown(KeyCode.E)) pressed = true;
            }
            catch { }

            if (pressed)
            {
                Collect();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var inventory = other.GetComponent<PlayerInventory>();
            if (inventory == null || collected)
            {
                return;
            }

            nearbyInventory = inventory;
            mission?.SetPickupNearby(this, true);
        }

        private void OnTriggerExit(Collider other)
        {
            var inventory = other.GetComponent<PlayerInventory>();
            if (inventory == null || inventory != nearbyInventory)
            {
                return;
            }

            mission?.SetPickupNearby(this, false);
            nearbyInventory = null;
        }

        private void OnDisable()
        {
            mission?.SetPickupNearby(this, false);
        }

        private void Collect()
        {
            collected = true;
            mission?.SetPickupNearby(this, false);
            nearbyInventory.AddFood(foodAmount);
            var survival = nearbyInventory.GetComponent<PlayerSurvival>();
            if (survival != null)
            {
                survival.RestoreFood(foodAmount * 35f);
            }
            gameObject.SetActive(false);
        }

        public bool CollectForTrainingAgent(PlayerInventory inventory)
        {
            if (collected || inventory == null || !gameObject.activeInHierarchy)
            {
                return false;
            }

            nearbyInventory = inventory;
            Collect();
            return true;
        }

        public void ResetForTrainingEpisode()
        {
            collected = false;
            nearbyInventory = null;
            gameObject.SetActive(true);
        }
    }
}
