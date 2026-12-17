using UnityEngine;

namespace QuantumVerse.Gameplay
{
    public sealed class HazardZone : MonoBehaviour
    {
        [SerializeField] private float damagePerSecond = 18f;

        private void OnTriggerStay(Collider other)
        {
            var survival = other.GetComponent<PlayerSurvival>();
            if (survival != null)
            {
                survival.ApplyDamage(damagePerSecond * Time.deltaTime);
            }
        }
    }
}
