using UnityEngine;

namespace QuantumVerse.Gameplay
{
    public sealed class SafeZone : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            var survival = other.GetComponent<PlayerSurvival>();
            if (survival != null)
            {
                survival.SetInsideSafeZone(true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var survival = other.GetComponent<PlayerSurvival>();
            if (survival != null)
            {
                survival.SetInsideSafeZone(false);
            }
        }
    }
}
