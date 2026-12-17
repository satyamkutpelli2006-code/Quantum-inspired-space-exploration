using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using QuantumVerse.Gameplay;

namespace QuantumVerse.Exploration
{
    /// <summary>
    /// Connects the Planetary Surface Campaign (QuantumVerse_Main) to Deep Space Flight (QuantumVerse_Galaxy_Main).
    /// Provides the parked Spaceship on the Landing Pad, celestial planet backdrop in the sky,
    /// seamless atmospheric descent & touchdown intro sequence, and atmospheric launch into orbit.
    /// </summary>
    public class OrbitalShuttleLauncher : MonoBehaviour
    {
        public static OrbitalShuttleLauncher Instance { get; private set; }
        public static bool IsDescentIntroActive { get; private set; } = false;
        public static bool HasLandedIntroPlayed { get; private set; } = false;

        [Header("Interaction Settings")]
        [SerializeField] private float _interactionRadius = 4.0f;
        [SerializeField] private string _orbitSceneName = "QuantumVerse_Galaxy_Main";

        [Header("Landing Cinematic Settings")]
        [SerializeField] private float _descentDuration = 5.2f;
        [SerializeField] private bool _playDescentOnStart = true;

        private Transform _playerTransform;
        private PlayerSurvival _playerSurvival;
        private FirstPersonExplorer _explorer;
        private Camera _cinematicCamera;

        private bool _isPlayerNear = false;
        private bool _isLaunching = false;
        private float _launchTimer = 0f;

        // Descent sequence state
        private bool _isDescending = false;
        private float _descentTimer = 0f;
        private Vector3 _descentStartPos;
        private Vector3 _descentTargetPos;
        private Quaternion _descentStartRot;
        private Quaternion _descentTargetRot;
        private float _touchdownBannerTimer = 0f;

        private Texture2D _whitePixel;
        private GameObject _parkedShipVisual;
        private GameObject _celestialSkyPlanet;
        private Light _engineLightLeft;
        private Light _engineLightRight;

        private AudioSource _audioSource;
        private AudioClip _thrusterRumbleClip;
        private AudioClip _touchdownChimeClip;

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
            // Move any landing beacon off the landing runway to the perimeter
            var beacon = GameObject.Find("Landing Beacon");
            if (beacon != null && Mathf.Abs(beacon.transform.position.x) < 2f)
            {
                beacon.transform.position = transform.position + new Vector3(4.8f, 1.0f, 4.8f);
            }

            FindPlayer();
            SpawnParkedSpaceshipVisual();
            SpawnCelestialSkyBackdrop();
            SetupAudio();

            if (_playDescentOnStart && !HasLandedIntroPlayed)
            {
                PlaySpaceshipLandingIntroSequence();
            }
        }

        private void SetupAudio()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0.2f;
            }

            _thrusterRumbleClip = CreateThrusterRumbleClip();
            _touchdownChimeClip = CreateTouchdownChimeClip();
        }

        private void FindPlayer()
        {
            var p = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
            if (p != null)
            {
                _playerTransform = p.transform;
                _playerSurvival = p.GetComponent<PlayerSurvival>();
                _explorer = p.GetComponent<FirstPersonExplorer>();
            }
        }

        public void PlaySpaceshipLandingIntroSequence()
        {
            if (_parkedShipVisual == null)
            {
                SpawnParkedSpaceshipVisual();
            }

            FindPlayer();

            _isDescending = true;
            IsDescentIntroActive = true;
            _descentTimer = 0f;

            _descentTargetPos = transform.position + new Vector3(0f, 1.4f, 0f);
            _descentTargetRot = transform.rotation;

            // Start high in the sky over the planet, angled forward down along glide-path
            _descentStartPos = _descentTargetPos + transform.forward * -45f + Vector3.up * 115f + transform.right * -20f;
            _descentStartRot = Quaternion.Euler(22f, transform.eulerAngles.y + 24f, -6f);

            if (_parkedShipVisual != null)
            {
                _parkedShipVisual.transform.position = _descentStartPos;
                _parkedShipVisual.transform.rotation = _descentStartRot;
            }

            // High intensity thruster flame lights
            if (_engineLightLeft != null)
            {
                _engineLightLeft.intensity = 8f;
                _engineLightLeft.range = 24f;
            }
            if (_engineLightRight != null)
            {
                _engineLightRight.intensity = 8f;
                _engineLightRight.range = 24f;
            }

            // Prepare astronaut and cinematic camera
            if (_playerTransform != null)
            {
                _playerTransform.position = _descentTargetPos + Vector3.up * 0.1f;
                if (_explorer != null)
                {
                    _explorer.IsCinematicActive = true;
                    _explorer.InputBlocked = true;
                    _cinematicCamera = _explorer.PlayerCamera ?? Camera.main;

                    if (_cinematicCamera != null)
                    {
                        _cinematicCamera.transform.SetParent(null);
                        _cinematicCamera.transform.position = _descentStartPos - _parkedShipVisual.transform.forward * 14f + Vector3.up * 4.2f;
                        _cinematicCamera.transform.LookAt(_descentStartPos + _parkedShipVisual.transform.forward * 2f);
                    }
                }
            }

            // Play thruster rumble loop
            if (_audioSource != null && _thrusterRumbleClip != null)
            {
                _audioSource.clip = _thrusterRumbleClip;
                _audioSource.loop = true;
                _audioSource.volume = 0.65f;
                _audioSource.Play();
            }

            Debug.Log("[QuantumVerse] Spaceship Atmospheric Descent Intro Sequence initiated!");
        }

        private void CompleteLandingTouchdown()
        {
            if (!_isDescending && HasLandedIntroPlayed) return;

            _isDescending = false;
            IsDescentIntroActive = false;
            HasLandedIntroPlayed = true;

            // Snap ship to landing pad
            if (_parkedShipVisual != null)
            {
                _parkedShipVisual.transform.position = _descentTargetPos;
                _parkedShipVisual.transform.rotation = _descentTargetRot;
            }

            // Settle thruster lights to parked standby
            if (_engineLightLeft != null)
            {
                _engineLightLeft.intensity = 1.0f;
                _engineLightLeft.range = 10f;
            }
            if (_engineLightRight != null)
            {
                _engineLightRight.intensity = 1.0f;
                _engineLightRight.range = 10f;
            }

            // Position player disembarking onto landing pad facing outward into the alien world
            if (_playerTransform != null)
            {
                Vector3 disembarkPos = _descentTargetPos + transform.forward * 8.2f + Vector3.up * 0.1f;
                _playerTransform.position = disembarkPos;
                _playerTransform.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
            }

            // Return camera control to astronaut
            if (_explorer != null)
            {
                _explorer.ResetCameraAfterCinematic();
            }

            // Audio touchdown chime
            if (_audioSource != null)
            {
                _audioSource.Stop();
                _audioSource.loop = false;
                if (_touchdownChimeClip != null)
                {
                    _audioSource.PlayOneShot(_touchdownChimeClip, 0.85f);
                }
            }

            _touchdownBannerTimer = 4.5f;

            // Notify LevelManager that astronaut has landed and Level 1 can start
            LevelManager.Instance?.OnLandingTouchdownComplete();

            Debug.Log("[QuantumVerse] Spaceship touchdown complete! Commencing Level 1: Alien Planet Exploration.");
        }

        private void Update()
        {
            if (_touchdownBannerTimer > 0f)
            {
                _touchdownBannerTimer -= Time.deltaTime;
            }

            // 1. DESCENT CINEMATIC UPDATE
            if (_isDescending)
            {
                // Check Skip Key ([Space], [Enter], or [Esc])
                bool skip = false;
#if ENABLE_INPUT_SYSTEM
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.spaceKey.wasPressedThisFrame ||
                        Keyboard.current.enterKey.wasPressedThisFrame ||
                        Keyboard.current.escapeKey.wasPressedThisFrame)
                    {
                        skip = true;
                    }
                }
#endif
                try
                {
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
                    {
                        skip = true;
                    }
                }
                catch { }

                if (skip)
                {
                    CompleteLandingTouchdown();
                    return;
                }

                _descentTimer += Time.deltaTime;
                float progress = Mathf.Clamp01(_descentTimer / _descentDuration);
                float smoothS = Mathf.SmoothStep(0f, 1f, progress);

                // Smooth glide descent
                if (_parkedShipVisual != null)
                {
                    _parkedShipVisual.transform.position = Vector3.Lerp(_descentStartPos, _descentTargetPos, smoothS);
                    _parkedShipVisual.transform.rotation = Quaternion.Slerp(_descentStartRot, _descentTargetRot, smoothS);
                }

                // Dynamic thruster flare flicker
                float flicker = 1f + 0.16f * Mathf.Sin(Time.time * 26f);
                float thrusterIntensity = Mathf.Lerp(8.0f, 2.5f, smoothS) * flicker;
                if (_engineLightLeft != null) _engineLightLeft.intensity = thrusterIntensity;
                if (_engineLightRight != null) _engineLightRight.intensity = thrusterIntensity;

                // Cinematic Camera choreography
                if (_cinematicCamera != null && _parkedShipVisual != null)
                {
                    if (progress < 0.68f)
                    {
                        // Chase camera behind and above descending ship
                        Vector3 chaseCamPos = _parkedShipVisual.transform.position - _parkedShipVisual.transform.forward * 13.5f + Vector3.up * 4.2f;
                        _cinematicCamera.transform.position = Vector3.Lerp(_cinematicCamera.transform.position, chaseCamPos, Time.deltaTime * 6f);
                        _cinematicCamera.transform.LookAt(_parkedShipVisual.transform.position + _parkedShipVisual.transform.forward * 2f);
                    }
                    else
                    {
                        // Ground pad camera: watching ship touch down
                        Vector3 padCamPos = _descentTargetPos + transform.forward * 8.5f + Vector3.up * 2.2f + transform.right * 4.2f;
                        _cinematicCamera.transform.position = Vector3.Lerp(_cinematicCamera.transform.position, padCamPos, Time.deltaTime * 4f);
                        _cinematicCamera.transform.LookAt(_parkedShipVisual.transform.position + Vector3.up * 0.8f);
                    }
                }

                if (_descentTimer >= _descentDuration)
                {
                    CompleteLandingTouchdown();
                }
                return;
            }

            // 2. NORMAL GROUND PLAY & LAUNCH TO ORBIT
            if (_playerTransform == null)
            {
                FindPlayer();
                if (_playerTransform == null) return;
            }

            if (_playerSurvival == null)
            {
                _playerSurvival = _playerTransform.GetComponent<PlayerSurvival>();
            }

            if (_playerSurvival != null && _playerSurvival.IsDead)
            {
                _isPlayerNear = false;
                return;
            }

            float dist = Vector3.Distance(transform.position, _playerTransform.position);
            _isPlayerNear = dist <= _interactionRadius;

            if (_isLaunching)
            {
                _launchTimer += Time.deltaTime;
                if (_parkedShipVisual != null)
                {
                    _parkedShipVisual.transform.position += Vector3.up * (Time.deltaTime * 24f * (_launchTimer / 1.5f));
                }
                if (_launchTimer >= 1.5f)
                {
                    ExecuteSceneLaunch();
                }
                return;
            }

            // Check Launch Keys (O or E when near)
            bool launchPressed = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.oKey.wasPressedThisFrame || (_isPlayerNear && Keyboard.current.eKey.wasPressedThisFrame))
                {
                    launchPressed = true;
                }
            }
#endif
            try
            {
                if (Input.GetKeyDown(KeyCode.O) || (_isPlayerNear && Input.GetKeyDown(KeyCode.E)))
                {
                    launchPressed = true;
                }
            }
            catch { }

            if (launchPressed && !_isLaunching)
            {
                TriggerLaunch();
            }
        }

        public void TriggerLaunch()
        {
            if (_isLaunching) return;
            if (_playerSurvival != null && _playerSurvival.IsDead) return;
            _isLaunching = true;
            _launchTimer = 0f;
            Debug.Log("[QuantumVerse] Orbital Shuttle Launch sequence initiated! Loading " + _orbitSceneName);
        }

        private void ExecuteSceneLaunch()
        {
            if (Application.CanStreamedLevelBeLoaded(_orbitSceneName))
            {
                SceneManager.LoadScene(_orbitSceneName);
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }

        private void SpawnParkedSpaceshipVisual()
        {
            if (transform.Find("ParkedSpaceship_Visual") != null)
            {
                _parkedShipVisual = transform.Find("ParkedSpaceship_Visual").gameObject;
                return;
            }

            _parkedShipVisual = new GameObject("ParkedSpaceship_Visual");
            _parkedShipVisual.transform.SetParent(transform, false);
            _parkedShipVisual.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            _parkedShipVisual.transform.localRotation = Quaternion.identity;

            Material hullComposite = MakeMaterial(new Color(0.14f, 0.17f, 0.24f), 0.70f, 0.65f);
            Material armorPlating = MakeMaterial(new Color(0.07f, 0.08f, 0.12f), 0.85f, 0.85f);
            Material canopyGlass = MakeMaterial(new Color(0.02f, 0.07f, 0.14f), 0.95f, 0.90f);
            Material trimCyan = MakeGlowMaterial(new Color(0.12f, 0.9f, 1.0f), 3.2f);
            Material engineCore = MakeGlowMaterial(new Color(1f, 0.46f, 0.12f), 4.2f);
            Material navPort = MakeGlowMaterial(new Color(1f, 0.15f, 0.15f), 3.0f);
            Material navStbd = MakeGlowMaterial(new Color(0.15f, 1.0f, 0.35f), 3.0f);

            // 1. Central Aerodynamic Fuselage
            CreatePart("Fuselage_Core", PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(2.8f, 1.3f, 7.6f), Quaternion.identity, hullComposite);
            CreatePart("Spine_Ridge", PrimitiveType.Cube, new Vector3(0f, 1.15f, -0.6f), new Vector3(1.2f, 0.4f, 5.2f), Quaternion.identity, armorPlating);

            // 2. Streamlined Cockpit Canopy (Slanted Low-Profile Visor)
            CreatePart("Cockpit_Base", PrimitiveType.Cube, new Vector3(0f, 0.85f, 2.1f), new Vector3(1.8f, 0.65f, 2.6f), Quaternion.Euler(14f, 0f, 0f), armorPlating);
            CreatePart("Cockpit_Canopy", PrimitiveType.Cube, new Vector3(0f, 1.1f, 2.0f), new Vector3(1.5f, 0.45f, 2.2f), Quaternion.Euler(14f, 0f, 0f), canopyGlass);

            // 3. Forward Aerodynamic Nose
            CreatePart("Nose_Wedge", PrimitiveType.Cube, new Vector3(0f, 0.2f, 4.4f), new Vector3(1.9f, 0.8f, 2.2f), Quaternion.Euler(12f, 0f, 0f), hullComposite);
            CreatePart("Nose_Tip", PrimitiveType.Cube, new Vector3(0f, 0.05f, 5.7f), new Vector3(1.2f, 0.5f, 1.2f), Quaternion.Euler(16f, 0f, 0f), armorPlating);

            // 4. Swept Delta Main Wings
            CreatePart("Wing_Left", PrimitiveType.Cube, new Vector3(-3.4f, 0.25f, -0.5f), new Vector3(4.6f, 0.16f, 3.4f), Quaternion.Euler(0f, -12f, 5f), hullComposite);
            CreatePart("Wing_Right", PrimitiveType.Cube, new Vector3(3.4f, 0.25f, -0.5f), new Vector3(4.6f, 0.16f, 3.4f), Quaternion.Euler(0f, 12f, -5f), hullComposite);

            // 5. Winglet Stabilizers & Navigation Lights
            CreatePart("Winglet_L", PrimitiveType.Cube, new Vector3(-5.7f, 0.7f, -0.7f), new Vector3(0.12f, 0.9f, 1.6f), Quaternion.Euler(0f, -12f, 18f), armorPlating);
            CreatePart("Nav_Port_Red", PrimitiveType.Sphere, new Vector3(-5.75f, 1.15f, -0.5f), Vector3.one * 0.24f, Quaternion.identity, navPort);
            CreatePart("Winglet_R", PrimitiveType.Cube, new Vector3(5.7f, 0.7f, -0.7f), new Vector3(0.12f, 0.9f, 1.6f), Quaternion.Euler(0f, 12f, -18f), armorPlating);
            CreatePart("Nav_Stbd_Grn", PrimitiveType.Sphere, new Vector3(5.75f, 1.15f, -0.5f), Vector3.one * 0.24f, Quaternion.identity, navStbd);

            // 6. Twin Canting Vertical Tail Fins
            CreatePart("Tail_Fin_L", PrimitiveType.Cube, new Vector3(-1.4f, 1.7f, -2.6f), new Vector3(0.18f, 1.6f, 1.8f), Quaternion.Euler(0f, -4f, -20f), armorPlating);
            CreatePart("Tail_Fin_R", PrimitiveType.Cube, new Vector3(1.4f, 1.7f, -2.6f), new Vector3(0.18f, 1.6f, 1.8f), Quaternion.Euler(0f, 4f, 20f), armorPlating);

            // 7. Dual Heavy Ion Thrusters with Plasma Glow
            CreatePart("Thruster_Bell_L", PrimitiveType.Cylinder, new Vector3(-1.15f, 0.35f, -3.9f), new Vector3(1.0f, 0.7f, 1.0f), Quaternion.Euler(90f, 0f, 0f), armorPlating);
            var glowL = CreatePart("Plasma_Core_L", PrimitiveType.Sphere, new Vector3(-1.15f, 0.35f, -4.3f), new Vector3(0.75f, 0.75f, 0.45f), Quaternion.identity, engineCore);
            _engineLightLeft = glowL.AddComponent<Light>();
            _engineLightLeft.type = LightType.Point;
            _engineLightLeft.color = new Color(1.0f, 0.48f, 0.15f);
            _engineLightLeft.range = 16f;
            _engineLightLeft.intensity = 2.5f;

            CreatePart("Thruster_Bell_R", PrimitiveType.Cylinder, new Vector3(1.15f, 0.35f, -3.9f), new Vector3(1.0f, 0.7f, 1.0f), Quaternion.Euler(90f, 0f, 0f), armorPlating);
            var glowR = CreatePart("Plasma_Core_R", PrimitiveType.Sphere, new Vector3(1.15f, 0.35f, -4.3f), new Vector3(0.75f, 0.75f, 0.45f), Quaternion.identity, engineCore);
            _engineLightRight = glowR.AddComponent<Light>();
            _engineLightRight.type = LightType.Point;
            _engineLightRight.color = new Color(1.0f, 0.48f, 0.15f);
            _engineLightRight.range = 16f;
            _engineLightRight.intensity = 2.5f;

            // 8. Rear Boarding Ramp (Lowered gangway leading to landing pad ground)
            CreatePart("Boarding_Ramp", PrimitiveType.Cube, new Vector3(0f, -0.4f, -4.2f), new Vector3(1.6f, 0.1f, 2.2f), Quaternion.Euler(-18f, 0f, 0f), armorPlating);

            // 9. Heavy Hydraulic Landing Gear Struts & Wide Magnetic Footpads
            Vector3[] struts = new[]
            {
                new Vector3(-1.8f, -0.5f, 1.8f),
                new Vector3(1.8f, -0.5f, 1.8f),
                new Vector3(-2.0f, -0.5f, -2.2f),
                new Vector3(2.0f, -0.5f, -2.2f)
            };
            foreach (var pos in struts)
            {
                CreatePart("Strut_Piston", PrimitiveType.Cylinder, pos, new Vector3(0.32f, 0.9f, 0.32f), Quaternion.identity, armorPlating);
                CreatePart("Magnetic_Foot", PrimitiveType.Cylinder, pos + Vector3.down * 0.75f, new Vector3(0.9f, 0.12f, 0.9f), Quaternion.identity, hullComposite);
            }

            // 10. Neon Cyan Accent Decal Stripes
            CreatePart("Decal_Strip_L", PrimitiveType.Cube, new Vector3(-1.42f, 0.5f, 0.4f), new Vector3(0.04f, 0.12f, 4.0f), Quaternion.identity, trimCyan);
            CreatePart("Decal_Strip_R", PrimitiveType.Cube, new Vector3(1.42f, 0.5f, 0.4f), new Vector3(0.04f, 0.12f, 4.0f), Quaternion.identity, trimCyan);
        }

        private void SpawnCelestialSkyBackdrop()
        {
            if (GameObject.Find("Celestial_Kepler_InSky") != null) return;

            _celestialSkyPlanet = new GameObject("Celestial_Kepler_InSky");
            _celestialSkyPlanet.transform.position = new Vector3(450f, 320f, 650f);
            _celestialSkyPlanet.transform.localScale = Vector3.one * 180f;

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Planet_Sphere";
            sphere.transform.SetParent(_celestialSkyPlanet.transform, false);
            sphere.transform.localPosition = Vector3.zero;
            sphere.transform.localScale = Vector3.one;

            var r = sphere.GetComponent<MeshRenderer>();
            if (r != null)
            {
                r.material = MakeGlowMaterial(new Color(0.2f, 0.65f, 0.95f), 1.2f);
            }

            // Orbiting Moon in Sky
            var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moon.name = "Moon_InSky";
            moon.transform.SetParent(_celestialSkyPlanet.transform, false);
            moon.transform.localPosition = new Vector3(1.6f, 0.6f, -0.8f);
            moon.transform.localScale = Vector3.one * 0.32f;
            var mr = moon.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.material = MakeGlowMaterial(new Color(0.85f, 0.78f, 0.65f), 1.0f);
            }

            // Slow celestial rotation
            _celestialSkyPlanet.AddComponent<CelestialOrbitRotator>();
        }

        private GameObject CreatePart(string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            var p = GameObject.CreatePrimitive(type);
            p.name = name;
            p.transform.SetParent(_parkedShipVisual.transform, false);
            p.transform.localPosition = localPos;
            p.transform.localScale = localScale;
            p.transform.localRotation = localRot;
            var col = p.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = p.GetComponent<MeshRenderer>();
            if (r != null) r.material = mat;
            return p;
        }

        private Material MakeMaterial(Color color, float smoothness, float metallic)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            return m;
        }

        private Material MakeGlowMaterial(Color color, float emissionIntensity)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * emissionIntensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        private void OnGUI()
        {
            InitPixel();

            // 1. DESCENT HUD
            if (_isDescending)
            {
                DrawDescentHUD();
                return;
            }

            // 2. TOUCHDOWN ALERT BANNER
            if (_touchdownBannerTimer > 0f)
            {
                float w = 620f;
                float h = 54f;
                float x = (Screen.width - w) * 0.5f;
                float y = 52f;

                DrawBox(new Rect(x, y, w, h), new Color(0.02f, 0.08f, 0.06f, 0.92f), new Color(0.2f, 1f, 0.45f));
                var styleTitle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold
                };
                var styleSub = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11
                };
                GUI.Label(new Rect(x, y + 6f, w, 22f), "<color=#50FA7B>✔ TOUCHDOWN CONFIRMED — PLANETARY EXPEDITION ONLINE</color>", styleTitle);
                GUI.Label(new Rect(x, y + 28f, w, 20f), "<color=#ECEFF4>ASTRONAUT SUIT DEPLOYED // COMMENCING <b>LEVEL 1: ALIEN PLANET EXPLORATION</b></color>", styleSub);
            }

            // 3. LAUNCHING ASCENT
            if (_isLaunching)
            {
                float w = 520f;
                float h = 64f;
                float x = (Screen.width - w) * 0.5f;
                float y = Screen.height * 0.42f;

                DrawBox(new Rect(x, y, w, h), new Color(0.01f, 0.04f, 0.08f, 0.95f), new Color(0.12f, 0.9f, 1f));
                var style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 16,
                    fontStyle = FontStyle.Bold
                };
                GUI.Label(new Rect(x, y + 8f, w, 26f), "<color=#65E8FF>▲ INITIATING ATMOSPHERIC ASCENT ▲</color>", style);
                GUI.Label(new Rect(x, y + 34f, w, 20f), "<color=#8BE9FD>IGNITING FUSION THRUSTERS // ENTERING ORBIT...</color>", style);
                return;
            }

            // 4. SUBTLE SLEEK BOARD SHIP TOOLTIP (Only when player walks directly up to ship ramp)
            if (_isPlayerNear && HasLandedIntroPlayed && !_isLaunching)
            {
                float w = 380f;
                float h = 40f;
                float x = (Screen.width - w) * 0.5f;
                float y = Screen.height - 76f;

                DrawBox(new Rect(x, y, w, h), new Color(0.02f, 0.06f, 0.10f, 0.88f), new Color(0.2f, 0.85f, 1f));

                var titleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 12,
                    fontStyle = FontStyle.Bold
                };

                GUI.Label(new Rect(x, y + 9f, w, 22f), "<color=#65E8FF>[E] BOARD SHUTTLE</color> // <color=#ECEFF4>ORBITAL LAUNCH</color>", titleStyle);
            }
        }

        private void DrawDescentHUD()
        {
            float screenW = Screen.width;
            float screenH = Screen.height;

            // Top entry header box
            float topW = 720f;
            float topH = 54f;
            float topX = (screenW - topW) * 0.5f;
            float topY = 40f;
            DrawBox(new Rect(topX, topY, topW, topH), new Color(0.01f, 0.04f, 0.08f, 0.94f), new Color(0.15f, 0.90f, 1f));

            var headerTitleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            var headerSubStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11
            };
            GUI.Label(new Rect(topX, topY + 6f, topW, 22f), "<color=#65E8FF>▼ QUANTUM EXPEDITION SHUTTLE // PLANETARY ENTRY & DESCENT ▼</color>", headerTitleStyle);
            GUI.Label(new Rect(topX, topY + 28f, topW, 20f), "<color=#ECEFF4>TARGET: <b>KEPLER-SUPERPOSITION-PRIME</b> // SECTOR: 01-ALPHA // DESCENT VECTOR: STABLE</color>", headerSubStyle);

            // Center-Bottom Telemetry Box
            float boxW = 660f;
            float boxH = 112f;
            float boxX = (screenW - boxW) * 0.5f;
            float boxY = screenH - 150f;

            DrawBox(new Rect(boxX, boxY, boxW, boxH), new Color(0.02f, 0.06f, 0.12f, 0.92f), new Color(0.35f, 0.85f, 1f));

            float curAltitude = 0f;
            if (_parkedShipVisual != null)
            {
                curAltitude = Mathf.Max(0f, _parkedShipVisual.transform.position.y - _descentTargetPos.y);
            }
            float progress = Mathf.Clamp01(_descentTimer / _descentDuration);
            float curVelocity = Mathf.Lerp(285f, 0f, progress);

            var rowStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };
            var telemetrySubStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12
            };
            var skipStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11
            };

            GUI.Label(new Rect(boxX, boxY + 10f, boxW, 22f),
                $"ALTITUDE: <color=#50FA7B>{curAltitude:F1} m</color>  |  VELOCITY: <color=#FFB86C>{curVelocity:F0} km/h</color>  |  RETRO-THRUSTERS: <color=#65E8FF>100%</color>", rowStyle);

            GUI.Label(new Rect(boxX, boxY + 36f, boxW, 20f),
                "<color=#8BE9FD>HEAT SHIELD: NOMINAL (TEMP: 1,420°C)</color>  |  <color=#BD93F9>ATMOSPHERE: 0.92 ATM (BREATHABLE O2)</color>", telemetrySubStyle);

            GUI.Label(new Rect(boxX, boxY + 62f, boxW, 20f),
                "<color=#45FF98>STATUS: RETRO-ROCKETS BRAKING // APPROACHING LANDING PAD</color>", telemetrySubStyle);

            GUI.Label(new Rect(boxX, boxY + 86f, boxW, 20f),
                "<color=#A0AAB8>PRESS </color><b><color=#50FA7B>[SPACE]</color></b><color=#A0AAB8> OR </color><b><color=#50FA7B>[ENTER]</color></b><color=#A0AAB8> TO TOUCHDOWN IMMEDIATELY (SKIP CINEMATIC)</color>", skipStyle);
        }

        private AudioClip CreateThrusterRumbleClip()
        {
            int sampleRate = 44100;
            int samples = sampleRate * 2;
            float[] data = new float[samples];
            System.Random rand = new System.Random(42);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float noise = (float)(rand.NextDouble() * 2.0 - 1.0);
                float lowHum = Mathf.Sin(2f * Mathf.PI * 65f * t);
                float midRumble = Mathf.Sin(2f * Mathf.PI * 130f * t);
                data[i] = (noise * 0.35f + lowHum * 0.45f + midRumble * 0.2f) * 0.45f;
            }
            var clip = AudioClip.Create("ThrusterRumble", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateTouchdownChimeClip()
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * 1.5f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-3.2f * t);
                float h1 = Mathf.Sin(2f * Mathf.PI * 523.25f * t); // C5
                float h2 = Mathf.Sin(2f * Mathf.PI * 659.25f * t); // E5
                float h3 = Mathf.Sin(2f * Mathf.PI * 783.99f * t); // G5
                float h4 = Mathf.Sin(2f * Mathf.PI * 1046.50f * t); // C6
                data[i] = (h1 * 0.3f + h2 * 0.25f + h3 * 0.25f + h4 * 0.2f) * env * 0.55f;
            }
            var clip = AudioClip.Create("TouchdownChime", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void InitPixel()
        {
            if (_whitePixel == null)
            {
                _whitePixel = new Texture2D(1, 1);
                _whitePixel.SetPixel(0, 0, Color.white);
                _whitePixel.Apply();
            }
        }

        private void DrawBox(Rect r, Color bg, Color border)
        {
            Color old = GUI.color;
            GUI.color = bg;
            GUI.DrawTexture(r, _whitePixel);
            GUI.color = border;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), _whitePixel);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), _whitePixel);
            GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), _whitePixel);
            GUI.DrawTexture(new Rect(r.xMax - 2f, r.y, 2f, r.height), _whitePixel);
            GUI.color = old;
        }

        private void OnDestroy()
        {
            if (_whitePixel != null) Destroy(_whitePixel);
        }
    }
}
