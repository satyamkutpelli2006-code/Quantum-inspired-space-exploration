using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using QuantumVerse.Planets;
using QuantumVerse.Quantum;
using QuantumVerse.Gameplay;
using QuantumVerse.UI;

namespace QuantumVerse.Exploration
{
    /// <summary>
    /// Master Planetary Landing & Ground Expedition Coordinator for QuantumVerse.
    /// Bridges the Space Flight (Orbit mode) and Planetary Surface Survival (Ground mode).
    /// After scanning the planet, the player lands on the planet and plays as the personalized astronaut avatar
    /// with full survival mechanics, 6 usable weapons, alien hostiles, and level objectives.
    /// </summary>
    public class PlanetaryExpeditionController : MonoBehaviour
    {
        public static PlanetaryExpeditionController Instance { get; private set; }

        [Header("Orbit Spacecraft")]
        [SerializeField] private SpacecraftController _ship;
        [SerializeField] private PlanetScanner _scanner;
        [SerializeField] private Camera _orbitCamera;

        [Header("Landing Configuration")]
        [SerializeField] private float _landingTriggerDistance = 160f;
        [SerializeField] private float _autoAtmosphereEntryDistance = 55f;

        [Header("State Tracking")]
        [SerializeField] private bool _isOnSurface = false;
        [SerializeField] private string _currentBiome = "forest";
        [SerializeField] private int _activeSurfaceLevel = 1;

        private Vector3 _orbitReturnPosition;
        private Quaternion _orbitReturnRotation;
        private PlanetInstance _surfacePlanet;
        private GameObject _deepSpaceRoot;
        private GameObject _landedShuttle;
        private GameObject _groundPlayer;
        private bool _isTransitioning = false;
        private float _landingNoticeTimer = 0f;
        private string _landingNoticeMessage = "";

        public bool IsOnSurface => _isOnSurface;
        public string CurrentBiome => _currentBiome;
        public int ActiveSurfaceLevel => _activeSurfaceLevel;

        public event Action<string, int> OnLandedOnPlanet;
        public event Action OnReturnedToOrbit;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            FindOrbitReferences();
        }

        private void FindOrbitReferences()
        {
            if (_ship == null) _ship = FindFirstObjectByType<SpacecraftController>();
            if (_scanner == null) _scanner = FindFirstObjectByType<PlanetScanner>();
            if (_orbitCamera == null)
            {
                var cams = Camera.allCameras;
                foreach (var c in cams)
                {
                    if (c.CompareTag("MainCamera") || c.name.Contains("Camera"))
                    {
                        _orbitCamera = c;
                        break;
                    }
                }
            }
        }

        private void Update()
        {
            if (_landingNoticeTimer > 0f) _landingNoticeTimer -= Time.deltaTime;

            if (_isTransitioning) return;

            if (!_isOnSurface)
            {
                UpdateOrbitLandingCheck();
            }
            else
            {
                UpdateSurfaceReturnCheck();
            }
        }

        private void UpdateOrbitLandingCheck()
        {
            if (_ship == null || _scanner == null)
            {
                FindOrbitReferences();
                if (_ship == null || _scanner == null) return;
            }

            if (!_scanner.HasTarget) return;

            PlanetInstance planet = _scanner.CurrentTarget;
            if (planet == null) return;

            float dist = Vector3.Distance(_ship.transform.position, planet.transform.position);

            // Can land if player has scanned the planet (or collapsed it) and is in distance
            bool hasScannedOrCollapsed = planet.QuantumController.IsCollapsed || _scanner.ScanProgress > 0.05f;

            if (hasScannedOrCollapsed && dist <= _landingTriggerDistance)
            {
                // Manual landing with E key
                if (Input.GetKeyDown(KeyCode.E))
                {
                    InitiateLandingSequence(planet);
                    return;
                }

                // Automatic atmospheric entry if flying straight into the upper atmosphere
                if (dist <= _autoAtmosphereEntryDistance)
                {
                    InitiateLandingSequence(planet);
                    return;
                }
            }
        }

        public bool CanLand()
        {
            if (_ship == null || _scanner == null || !_scanner.HasTarget) return false;
            PlanetInstance p = _scanner.CurrentTarget;
            if (p == null) return false;

            float dist = Vector3.Distance(_ship.transform.position, p.transform.position);
            return (p.QuantumController.IsCollapsed || _scanner.ScanProgress > 0.05f) && dist <= _landingTriggerDistance;
        }

        public void InitiateLandingSequence(PlanetInstance targetPlanet)
        {
            if (_isTransitioning || _isOnSurface) return;
            StartCoroutine(DoLandingTransition(targetPlanet));
        }

        private IEnumerator DoLandingTransition(PlanetInstance planet)
        {
            _isTransitioning = true;

            // 1. Resolve Wave-Function Collapse if not already collapsed
            if (planet != null && planet.QuantumController != null && !planet.QuantumController.IsCollapsed)
            {
                int seed = planet.Seed;
                planet.QuantumController.TriggerCollapse(seed);
            }

            string stateId = "forest";
            if (planet != null && planet.QuantumController != null && planet.QuantumController.CollapsedState != null)
            {
                stateId = planet.QuantumController.CollapsedState.StateId.ToLowerInvariant();
            }
            _currentBiome = stateId;

            // Planetary campaign ALWAYS starts at Level 1 (Alien Planet Exploration)
            _activeSurfaceLevel = 1;

            Debug.Log($"[QuantumVerse] Planetary landing initiated! Transitioning to Planetary Surface in QuantumVerse_Main...");

            _landingNoticeMessage = "ATMOSPHERIC ENTRY DETECTED // COMMENCING PLANETARY DESCENT...";
            _landingNoticeTimer = 4f;

            yield return new WaitForSeconds(0.8f);

            // 2. Load the rich Planetary Surface Campaign Scene (QuantumVerse_Main)
            string surfaceSceneName = "QuantumVerse_Main";
            if (Application.CanStreamedLevelBeLoaded(surfaceSceneName))
            {
                SceneManager.LoadScene(surfaceSceneName);
                yield break;
            }
            else if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(1);
                yield break;
            }

            // Fallback for single-scene testing in Galaxy without scene switching
            if (_ship != null)
            {
                _orbitReturnPosition = _ship.transform.position;
                _orbitReturnRotation = _ship.transform.rotation;
                _ship.gameObject.SetActive(false);
            }

            if (_orbitCamera != null) _orbitCamera.enabled = false;

            _surfacePlanet = planet;
            if (_surfacePlanet != null) _surfacePlanet.gameObject.SetActive(false);

            _deepSpaceRoot = GameObject.Find("DeepSpace_Starfield") ?? GameObject.Find("DeepSpace_Presentation");
            if (_deepSpaceRoot != null) _deepSpaceRoot.SetActive(false);

            EnsureSurfaceGroundAndLighting();
            SetupGroundPlayer();
            SpawnLandedShuttle();
            EnsureLevelManagerAndLoadLevel(1);

            _isOnSurface = true;
            _isTransitioning = false;
            _landingNoticeMessage = "TOUCHDOWN CONFIRMED // EXPEDITION SUIT ONLINE // COMMENCING LEVEL 1";
            _landingNoticeTimer = 4.5f;

            OnLandedOnPlanet?.Invoke(_currentBiome, 1);
            Debug.Log("[QuantumVerse] Landed on surface! Level 1 Active. Press Q near shuttle to return to orbit.");
        }

        private void EnsureSurfaceGroundAndLighting()
        {
            var ground = GameObject.Find("Surface_Fallback_Ground");
            if (ground == null)
            {
                ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.name = "Surface_Fallback_Ground";
                ground.transform.position = new Vector3(0f, -0.5f, 0f);
                ground.transform.localScale = new Vector3(140f, 1f, 140f);
                var mr = ground.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = MakeLitMaterial(new Color(0.14f, 0.22f, 0.16f), 0.2f);
            }

            var pad = GameObject.Find("Surface_Fallback_Pad");
            if (pad == null)
            {
                pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = "Surface_Fallback_Pad";
                pad.transform.position = new Vector3(0f, 0.05f, 0f);
                pad.transform.localScale = new Vector3(12f, 0.1f, 12f);
                var mr = pad.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = MakeLitMaterial(new Color(0.18f, 0.65f, 0.75f), 0.5f);
                pad.AddComponent<SafeZone>();
            }

            var sun = GameObject.Find("Surface_Sun");
            if (sun == null)
            {
                sun = new GameObject("Surface_Sun");
                var l = sun.AddComponent<Light>();
                l.type = LightType.Directional;
                l.color = new Color(1f, 0.94f, 0.86f);
                l.intensity = 1.35f;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            RenderSettings.ambientSkyColor = new Color(0.24f, 0.32f, 0.42f);
        }

        private void SetupGroundPlayer()
        {
            _groundPlayer = GameObject.Find("Player");
            if (_groundPlayer == null)
            {
                _groundPlayer = new GameObject("Player");
                _groundPlayer.transform.position = new Vector3(0f, 1.2f, 0f);

                var cc = _groundPlayer.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.radius = 0.35f;
                cc.center = new Vector3(0f, 0.9f, 0f);

                var camObj = new GameObject("Player Camera");
                camObj.tag = "MainCamera";
                camObj.transform.SetParent(_groundPlayer.transform, false);
                camObj.transform.localPosition = new Vector3(0f, 1.65f, 0f);
                var cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
                cam.fieldOfView = 70f;
                cam.nearClipPlane = 0.15f;
                cam.farClipPlane = 2000f;

                _groundPlayer.AddComponent<FirstPersonExplorer>();
            }

            _groundPlayer.SetActive(true);
            _groundPlayer.transform.position = new Vector3(0f, 1.2f, 0f);
            _groundPlayer.transform.rotation = Quaternion.identity;

            // Ensure Player Survival
            var survival = _groundPlayer.GetComponent<PlayerSurvival>() ?? _groundPlayer.AddComponent<PlayerSurvival>();
            survival.ResetVitals();

            // Ensure Player Inventory
            if (_groundPlayer.GetComponent<PlayerInventory>() == null)
                _groundPlayer.AddComponent<PlayerInventory>();

            // Ensure Astronaut Avatar Visual Controller
            var avc = _groundPlayer.GetComponent<AstronautVisualController>() ?? _groundPlayer.AddComponent<AstronautVisualController>();
            avc.EnsureVisualSetup();

            // Ensure Weapons System (6 Usable Weapons)
            var wep = _groundPlayer.GetComponent<PlayerWeapon>() ?? _groundPlayer.AddComponent<PlayerWeapon>();
            wep.EnsureWeaponModels();

            // Ensure Crosshair Overlay
            if (_groundPlayer.GetComponent<CrosshairOverlay>() == null)
                _groundPlayer.AddComponent<CrosshairOverlay>();

            // Ensure Planet Scanner Controller (ML Isolation Forest)
            if (_groundPlayer.GetComponent<PlanetScannerController>() == null)
                _groundPlayer.AddComponent<PlanetScannerController>();

            // Activate player camera
            var pCam = _groundPlayer.GetComponentInChildren<Camera>();
            if (pCam != null)
            {
                pCam.enabled = true;
                pCam.tag = "MainCamera";
            }
        }

        private void SpawnLandedShuttle()
        {
            if (_landedShuttle != null) Destroy(_landedShuttle);

            _landedShuttle = new GameObject("Landed_Expedition_Shuttle");
            _landedShuttle.transform.position = new Vector3(0f, 0.2f, -14f);
            _landedShuttle.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            Material hullMat = MakeLitMaterial(new Color(0.24f, 0.29f, 0.38f), 0.7f);
            Material darkMat = MakeLitMaterial(new Color(0.04f, 0.05f, 0.08f), 0.85f);
            Material cyan = MakeEmissionMaterial(new Color(0.05f, 0.85f, 1f), 3.5f);
            Material heatGlow = MakeEmissionMaterial(new Color(1f, 0.35f, 0.05f), 2.5f);

            // Fuselage
            CreateShuttlePart("Shuttle_Hull", PrimitiveType.Capsule, new Vector3(0f, 1.2f, 0f), new Vector3(2.2f, 3.8f, 2.2f), Quaternion.Euler(90f, 0f, 0f), hullMat);
            CreateShuttlePart("Shuttle_Cockpit", PrimitiveType.Sphere, new Vector3(0f, 1.8f, 1.8f), new Vector3(1.4f, 0.8f, 1.6f), Quaternion.identity, darkMat);
            CreateShuttlePart("Shuttle_Nose", PrimitiveType.Cube, new Vector3(0f, 0.9f, 3.2f), new Vector3(1.2f, 0.7f, 1.8f), Quaternion.Euler(20f, 0f, 0f), hullMat);

            // Wings
            CreateShuttlePart("Wing_Left", PrimitiveType.Cube, new Vector3(-2.8f, 0.9f, -0.6f), new Vector3(3.4f, 0.2f, 1.8f), Quaternion.Euler(0f, -8f, 8f), hullMat);
            CreateShuttlePart("Wing_Right", PrimitiveType.Cube, new Vector3(2.8f, 0.9f, -0.6f), new Vector3(3.4f, 0.2f, 1.8f), Quaternion.Euler(0f, 8f, -8f), hullMat);

            // Stabilizer Fins
            CreateShuttlePart("Fin_Left", PrimitiveType.Cube, new Vector3(-1.2f, 2.4f, -1.8f), new Vector3(0.25f, 1.4f, 1.2f), Quaternion.Euler(0f, 0f, -18f), darkMat);
            CreateShuttlePart("Fin_Right", PrimitiveType.Cube, new Vector3(1.2f, 2.4f, -1.8f), new Vector3(0.25f, 1.4f, 1.2f), Quaternion.Euler(0f, 0f, 18f), darkMat);

            // 4 Hydraulic Landing Gear Legs
            Vector3[] gearPositions = new[]
            {
                new Vector3(-1.8f, 0.4f, 1.6f),
                new Vector3(1.8f, 0.4f, 1.6f),
                new Vector3(-2.2f, 0.4f, -2.0f),
                new Vector3(2.2f, 0.4f, -2.0f)
            };
            for (int i = 0; i < gearPositions.Length; i++)
            {
                CreateShuttlePart($"LandingGear_{i + 1}", PrimitiveType.Cylinder, gearPositions[i], new Vector3(0.35f, 0.5f, 0.35f), Quaternion.identity, darkMat);
                CreateShuttlePart($"LandingFoot_{i + 1}", PrimitiveType.Cylinder, gearPositions[i] + Vector3.down * 0.4f, new Vector3(0.7f, 0.08f, 0.7f), Quaternion.identity, hullMat);
            }

            // Dual Thruster Heat Exits (with warm thermal cooling glow)
            CreateShuttlePart("Thruster_L", PrimitiveType.Cylinder, new Vector3(-1.1f, 1.1f, -2.8f), new Vector3(0.75f, 0.5f, 0.75f), Quaternion.Euler(90f, 0f, 0f), heatGlow);
            CreateShuttlePart("Thruster_R", PrimitiveType.Cylinder, new Vector3(1.1f, 1.1f, -2.8f), new Vector3(0.75f, 0.5f, 0.75f), Quaternion.Euler(90f, 0f, 0f), heatGlow);

            // Nav Beacon on Top
            var beacon = CreateShuttlePart("NavBeacon", PrimitiveType.Sphere, new Vector3(0f, 3.2f, -1.2f), Vector3.one * 0.45f, Quaternion.identity, cyan);
            var light = beacon.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.1f, 0.85f, 1f);
            light.range = 25f;
            light.intensity = 2.5f;

            // Safe Zone attached to shuttle area
            var safeZoneCol = _landedShuttle.AddComponent<SphereCollider>();
            safeZoneCol.isTrigger = true;
            safeZoneCol.radius = 16f;
            _landedShuttle.AddComponent<SafeZone>();
        }

        private GameObject CreateShuttlePart(string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(_landedShuttle.transform, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            part.transform.localRotation = localRot;
            var r = part.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = mat;
            return part;
        }

        private void EnsureLevelManagerAndLoadLevel(int level)
        {
            if (LevelManager.Instance == null)
            {
                var mgrObj = GameObject.Find("Level Manager") ?? new GameObject("Level Manager");
                mgrObj.AddComponent<LevelManager>();
            }

            LevelManager.Instance.LoadLevel(level);
            LevelManager.Instance.OnLandingTouchdownComplete();

            // Ensure Master HUD
            if (QuantumVerseMasterHUD.Instance == null)
            {
                var hudObj = GameObject.Find("Master HUD") ?? new GameObject("Master HUD");
                if (hudObj.GetComponent<QuantumVerseMasterHUD>() == null)
                    hudObj.AddComponent<QuantumVerseMasterHUD>();
            }
        }

        private void UpdateSurfaceReturnCheck()
        {
            if (_landedShuttle == null || _groundPlayer == null) return;

            float distToShuttle = Vector3.Distance(_groundPlayer.transform.position, _landedShuttle.transform.position);

            // Near shuttle and press Q to return to orbit
            if (distToShuttle <= 20f && Input.GetKeyDown(KeyCode.Q))
            {
                InitiateReturnToOrbit();
            }
        }

        public void InitiateReturnToOrbit()
        {
            if (_isTransitioning || !_isOnSurface) return;
            StartCoroutine(DoReturnToOrbitTransition());
        }

        private IEnumerator DoReturnToOrbitTransition()
        {
            _isTransitioning = true;
            _landingNoticeMessage = "LAUNCH SEQUENCE INITIATED // ASCENDING TO ORBIT...";
            _landingNoticeTimer = 3.5f;

            yield return new WaitForSeconds(0.6f);

            // Clean up landed shuttle
            if (_landedShuttle != null) Destroy(_landedShuttle);

            // Disable ground player
            if (_groundPlayer != null)
            {
                var pCam = _groundPlayer.GetComponentInChildren<Camera>();
                if (pCam != null) pCam.enabled = false;
                _groundPlayer.SetActive(false);
            }

            // Restore deep-space visuals
            if (_deepSpaceRoot != null) _deepSpaceRoot.SetActive(true);

            // Restore orbital planet
            if (_surfacePlanet != null)
            {
                _surfacePlanet.gameObject.SetActive(true);
            }

            // Restore orbit spacecraft
            if (_ship != null)
            {
                _ship.gameObject.SetActive(true);
                _ship.transform.position = _orbitReturnPosition;
                _ship.transform.rotation = _orbitReturnRotation;
            }

            // Restore orbit camera
            if (_orbitCamera != null)
            {
                _orbitCamera.enabled = true;
                _orbitCamera.tag = "MainCamera";
            }

            _isOnSurface = false;
            _isTransitioning = false;
            _landingNoticeMessage = "ORBITAL INSERTION COMPLETE // QUANTUM DRIVE ONLINE";
            _landingNoticeTimer = 4f;

            OnReturnedToOrbit?.Invoke();
            Debug.Log("[QuantumVerse] Ascended from surface to orbit. Ready for further deep-space traversal!");
        }

        private void OnGUI()
        {
            if (!string.IsNullOrEmpty(_landingNoticeMessage) && _landingNoticeTimer > 0f)
            {
                var style = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                style.normal.textColor = new Color(0.15f, 0.95f, 1f);

                float width = Mathf.Min(680f, Screen.width - 40f);
                float x = (Screen.width - width) * 0.5f;
                GUI.Box(new Rect(x, 56f, width, 44f), _landingNoticeMessage, style);
            }

            // If on surface and close to shuttle, draw shuttle boarding prompt
            if (_isOnSurface && _landedShuttle != null && _groundPlayer != null)
            {
                float dist = Vector3.Distance(_groundPlayer.transform.position, _landedShuttle.transform.position);
                if (dist <= 18f)
                {
                    var promptStyle = new GUIStyle(GUI.skin.box)
                    {
                        fontSize = 13,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter
                    };
                    promptStyle.normal.textColor = Color.yellow;
                    GUI.Box(new Rect((Screen.width - 380f) * 0.5f, Screen.height - 90f, 380f, 35f),
                        "[Q] BOARD EXPEDITION SHUTTLE & RETURN TO ORBIT", promptStyle);
                }
            }
        }

        private Material MakeLitMaterial(Color color, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader) { color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private Material MakeEmissionMaterial(Color color, float intensity)
        {
            Material mat = MakeLitMaterial(color, 0.4f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * intensity);
            }
            return mat;
        }
    }
}
