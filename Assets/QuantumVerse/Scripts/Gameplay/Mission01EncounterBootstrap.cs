using UnityEngine;
using UnityEngine.SceneManagement;
using QuantumVerse.UI;

namespace QuantumVerse.Gameplay
{
    public static class Mission01EncounterBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.name != "QuantumVerse_Main")
            {
                return;
            }

            SetupPlayerAndMission();
        }

        public static void SetupPlayerAndMission()
        {
            // 1. Setup Player Astronaut Visuals and Weapon
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var astronautVisual = player.GetComponent<AstronautVisualController>();
                if (astronautVisual == null)
                {
                    astronautVisual = player.AddComponent<AstronautVisualController>();
                }
                astronautVisual.EnsureVisualSetup();

                var weapon = player.GetComponent<PlayerWeapon>();
                if (weapon == null)
                {
                    weapon = player.AddComponent<PlayerWeapon>();
                }
                weapon.EnsureWeaponModel();

                var crosshair = player.GetComponent<CrosshairOverlay>();
                if (crosshair == null)
                {
                    player.AddComponent<CrosshairOverlay>();
                }
            }

            // 2. Setup Hostile Alien Enemies in Kepler Superposition Prime
            var planet = GameObject.Find("PLANET - Kepler-Superposition-Prime");
            var environment = planet != null ? planet.transform.Find("Environment") : null;
            var hostilesRoot = GameObject.Find("Alien Hostiles");
            if (hostilesRoot == null)
            {
                hostilesRoot = new GameObject("Alien Hostiles");
                if (environment != null)
                {
                    hostilesRoot.transform.SetParent(environment, true);
                }
            }

            // Alien 1: Kepler Stalker
            var alien1Obj = GameObject.Find("Alien_01_Kepler_Stalker");
            if (alien1Obj == null)
            {
                alien1Obj = new GameObject("Alien_01_Kepler_Stalker");
                alien1Obj.transform.SetParent(hostilesRoot.transform, false);
                alien1Obj.transform.position = new Vector3(23f, 0.5f, 22f);
                alien1Obj.transform.rotation = Quaternion.Euler(0f, 220f, 0f);

                var alien1 = alien1Obj.AddComponent<AlienEnemy>();
                alien1.ConfigureAlien("Kepler Stalker", AlienVisuals.AlienModelType.Stalker, 55f, 7.5f, 15f);
            }

            // Alien 2: Kepler Ravager
            var alien2Obj = GameObject.Find("Alien_02_Kepler_Ravager");
            if (alien2Obj == null)
            {
                alien2Obj = new GameObject("Alien_02_Kepler_Ravager");
                alien2Obj.transform.SetParent(hostilesRoot.transform, false);
                alien2Obj.transform.position = new Vector3(28f, 0.5f, 25f);
                alien2Obj.transform.rotation = Quaternion.Euler(0f, 200f, 0f);

                var alien2 = alien2Obj.AddComponent<AlienEnemy>();
                alien2.ConfigureAlien("Kepler Ravager", AlienVisuals.AlienModelType.Ravager, 80f, 6.5f, 22f);
            }

            Debug.Log("[QuantumVerse Milestone] Mission 01 — Alien Encounter bootstrap completed successfully.");
        }
    }
}
