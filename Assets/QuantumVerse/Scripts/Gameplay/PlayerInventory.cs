using UnityEngine;

namespace QuantumVerse.Gameplay
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField, Min(0)] private int foodCount;

        public int FoodCount => foodCount;

        public void AddFood(int amount)
        {
            foodCount = Mathf.Max(0, foodCount + Mathf.Max(0, amount));
        }

        public bool TryConsumeFood(int amount)
        {
            amount = Mathf.Max(1, amount);
            if (foodCount < amount)
            {
                return false;
            }
            foodCount -= amount;
            return true;
        }

        public void ResetForTrainingEpisode()
        {
            foodCount = 0;
        }

        public void ResetInventory()
        {
            foodCount = 0;
        }
    }
}
