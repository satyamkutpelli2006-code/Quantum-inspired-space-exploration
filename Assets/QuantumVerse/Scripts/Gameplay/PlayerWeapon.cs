using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuantumVerse.Gameplay
{
    public sealed class PlayerWeapon : MonoBehaviour
    {
        public enum WeaponType
        {
            StandardEnergyGun = 0,
            AssaultRifle = 1,
            HeavyMachineGun = 2,
            RocketLauncher = 3,
            GrenadeLauncher = 4,
            HandGrenade = 5
        }

        [Serializable]
        public sealed class WeaponData
        {
            public WeaponType type;
            public string displayName;
            public string modelResourceName;
            public int maxClip;
            public int currentClip;
            public int reserveAmmo;
            public float fireRate;
            public float damage;
            public float range;
            public float reloadTime;
            public bool isAutomatic;
            public bool firesProjectile;
            public Projectile.ProjectileType projectileType;
            public float projectileSpeed;
            public float explosionRadius;
            public Vector3 socketLocalPos;
            public Vector3 socketLocalRot;
            public Vector3 modelScale = Vector3.one;
            [HideInInspector] public GameObject instantiatedModel;
            [HideInInspector] public Transform muzzlePoint;
        }

        [Header("Active Weapon Configuration")]
        [SerializeField] private WeaponType currentWeaponType = WeaponType.StandardEnergyGun;
        [SerializeField] private List<WeaponData> weapons = new List<WeaponData>();

        [Header("Audio")]
        [SerializeField] private AudioClip fireSound;
        [SerializeField] private AudioClip reloadSound;

        private FirstPersonExplorer explorer;
        private PlayerSurvival survival;
        private AstronautVisualController astronautVisual;
        private AudioSource audioSource;

        private float nextFireTime;
        private bool isReloading;
        private float reloadTimer;

        public WeaponType CurrentType => currentWeaponType;
        public WeaponData CurrentWeapon => GetWeaponData(currentWeaponType);
        public int CurrentAmmo => CurrentWeapon != null ? CurrentWeapon.currentClip : 0;
        public int MaxAmmo => CurrentWeapon != null ? CurrentWeapon.maxClip : 0;
        public int ReserveAmmo => CurrentWeapon != null ? CurrentWeapon.reserveAmmo : 0;
        public string WeaponName => CurrentWeapon != null ? CurrentWeapon.displayName : "ENERGY GUN";
        public bool IsReloading => isReloading;
        public float ReloadProgress => isReloading && CurrentWeapon != null && CurrentWeapon.reloadTime > 0f
            ? Mathf.Clamp01(1f - (reloadTimer / CurrentWeapon.reloadTime))
            : 1f;

        public event Action<WeaponType> OnWeaponSwitched;

        public void RefillAllAmmo()
        {
            foreach (var w in weapons)
            {
                if (w != null)
                {
                    w.currentClip = w.maxClip;
                    w.reserveAmmo = Mathf.Max(w.reserveAmmo, 500);
                }
            }
        }

        private void Awake()
        {
            explorer = GetComponentInParent<FirstPersonExplorer>() ?? GetComponent<FirstPersonExplorer>();
            survival = GetComponentInParent<PlayerSurvival>() ?? GetComponent<PlayerSurvival>();
            astronautVisual = GetComponentInParent<AstronautVisualController>() ?? GetComponent<AstronautVisualController>();

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.25f;
            }

            InitializeWeaponRoster();
            EnsureWeaponModels();
        }

        private void Start()
        {
            EquipWeapon(currentWeaponType);
        }

        private void InitializeWeaponRoster()
        {
            if (weapons.Count >= 6) return;
            weapons.Clear();

            // 1. Standard Energy Gun
            weapons.Add(new WeaponData
            {
                type = WeaponType.StandardEnergyGun,
                displayName = "STANDARD ENERGY GUN",
                modelResourceName = "StandardEnergyGun",
                maxClip = 20,
                currentClip = 20,
                reserveAmmo = 999, // Infinite reserve energy
                fireRate = 0.18f,
                damage = 22f,
                range = 55f,
                reloadTime = 1.0f,
                isAutomatic = false,
                firesProjectile = false,
                socketLocalPos = new Vector3(0.04f, -0.04f, 0.14f),
                socketLocalRot = new Vector3(0f, 0f, 0f),
                modelScale = Vector3.one
            });

            // 2. Assault Rifle
            weapons.Add(new WeaponData
            {
                type = WeaponType.AssaultRifle,
                displayName = "PULSE ASSAULT RIFLE",
                modelResourceName = "AssaultRifle",
                maxClip = 30,
                currentClip = 30,
                reserveAmmo = 180,
                fireRate = 0.11f,
                damage = 28f,
                range = 75f,
                reloadTime = 1.4f,
                isAutomatic = true,
                firesProjectile = false,
                socketLocalPos = new Vector3(0.05f, -0.06f, 0.18f),
                socketLocalRot = new Vector3(0f, 0f, 0f),
                modelScale = Vector3.one
            });

            // 3. Heavy Machine Gun
            weapons.Add(new WeaponData
            {
                type = WeaponType.HeavyMachineGun,
                displayName = "ROTARY MACHINE GUN",
                modelResourceName = "HeavyMachineGun",
                maxClip = 100,
                currentClip = 100,
                reserveAmmo = 300,
                fireRate = 0.075f,
                damage = 32f,
                range = 85f,
                reloadTime = 2.8f,
                isAutomatic = true,
                firesProjectile = false,
                socketLocalPos = new Vector3(0.06f, -0.08f, 0.16f),
                socketLocalRot = new Vector3(0f, 0f, 0f),
                modelScale = Vector3.one * 1.05f
            });

            // 4. Rocket Launcher
            weapons.Add(new WeaponData
            {
                type = WeaponType.RocketLauncher,
                displayName = "TITAN ROCKET LAUNCHER",
                modelResourceName = "RocketLauncher",
                maxClip = 4,
                currentClip = 4,
                reserveAmmo = 16,
                fireRate = 0.85f,
                damage = 180f,
                range = 120f,
                reloadTime = 2.5f,
                isAutomatic = false,
                firesProjectile = true,
                projectileType = Projectile.ProjectileType.Rocket,
                projectileSpeed = 38f,
                explosionRadius = 8.5f,
                socketLocalPos = new Vector3(0.08f, 0.08f, 0.10f),
                socketLocalRot = new Vector3(0f, 0f, 0f),
                modelScale = Vector3.one * 1.1f
            });

            // 5. Grenade Launcher
            weapons.Add(new WeaponData
            {
                type = WeaponType.GrenadeLauncher,
                displayName = "HAVOC GRENADE LAUNCHER",
                modelResourceName = "GrenadeLauncher",
                maxClip = 6,
                currentClip = 6,
                reserveAmmo = 24,
                fireRate = 0.45f,
                damage = 140f,
                range = 45f,
                reloadTime = 2.2f,
                isAutomatic = false,
                firesProjectile = true,
                projectileType = Projectile.ProjectileType.Grenade,
                projectileSpeed = 22f,
                explosionRadius = 7.0f,
                socketLocalPos = new Vector3(0.05f, -0.05f, 0.18f),
                socketLocalRot = new Vector3(0f, 0f, 0f),
                modelScale = Vector3.one
            });

            // 6. Hand Grenades
            weapons.Add(new WeaponData
            {
                type = WeaponType.HandGrenade,
                displayName = "PLASMA FRAG GRENADE",
                modelResourceName = "HandGrenade",
                maxClip = 5,
                currentClip = 5,
                reserveAmmo = 15,
                fireRate = 1.0f,
                damage = 150f,
                range = 30f,
                reloadTime = 0.8f,
                isAutomatic = false,
                firesProjectile = true,
                projectileType = Projectile.ProjectileType.Grenade,
                projectileSpeed = 16f,
                explosionRadius = 8.0f,
                socketLocalPos = new Vector3(0.03f, -0.02f, 0.10f),
                socketLocalRot = new Vector3(0f, 0f, 0f),
                modelScale = Vector3.one * 1.2f
            });
        }

        public void EnsureWeaponModel()
        {
            EnsureWeaponModels();
        }

        public void EnsureWeaponModels()
        {
            if (astronautVisual == null) astronautVisual = GetComponentInParent<AstronautVisualController>() ?? GetComponent<AstronautVisualController>();
            if (weapons.Count == 0) InitializeWeaponRoster();
            var parentSocket = astronautVisual != null ? astronautVisual.RightHandSocket : transform;

            foreach (var w in weapons)
            {
                if (w.instantiatedModel != null) continue;

                var existing = parentSocket.Find(w.modelResourceName + "_Model");
                if (existing != null)
                {
                    w.instantiatedModel = existing.gameObject;
                }
                else
                {
                    var modelObj = new GameObject(w.modelResourceName + "_Model");
                    modelObj.transform.SetParent(parentSocket, false);
                    modelObj.transform.localPosition = w.socketLocalPos;
                    modelObj.transform.localRotation = Quaternion.Euler(w.socketLocalRot);
                    modelObj.transform.localScale = w.modelScale;

                    // Load 3D OBJ model asset
                    var asset = Resources.Load<GameObject>($"Models/Weapon/{w.modelResourceName}");
                    if (asset == null)
                    {
#if UNITY_EDITOR
                        var guids = UnityEditor.AssetDatabase.FindAssets($"{w.modelResourceName} t:GameObject");
                        if (guids.Length > 0)
                        {
                            var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                            asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        }
#endif
                    }

                    if (asset != null)
                    {
                        var inst = Instantiate(asset, modelObj.transform);
                        inst.transform.localPosition = Vector3.zero;
                        inst.transform.localRotation = Quaternion.identity;
                        inst.transform.localScale = Vector3.one;
                        ApplyWeaponMaterials(inst);
                    }
                    else
                    {
                        BuildProceduralPlaceholder(modelObj.transform, w.type);
                    }

                    w.instantiatedModel = modelObj;
                }

                // Muzzle point setup
                var muzzle = w.instantiatedModel.transform.Find("MuzzlePoint");
                if (muzzle == null)
                {
                    var mObj = new GameObject("MuzzlePoint");
                    mObj.transform.SetParent(w.instantiatedModel.transform, false);
                    mObj.transform.localPosition = new Vector3(0f, 0.02f, 0.55f);
                    muzzle = mObj.transform;
                }
                w.muzzlePoint = muzzle;
            }
        }

        private void ApplyWeaponMaterials(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                var n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("plasma") || n.Contains("glow") || n.Contains("energy"))
                    r.sharedMaterial = LoadMaterialByName("WeaponCorePlasma");
                else if (n.Contains("steel") || n.Contains("barrel") || n.Contains("mag") || n.Contains("ring"))
                    r.sharedMaterial = LoadMaterialByName("WeaponSteel");
                else if (n.Contains("orange") || n.Contains("warhead") || n.Contains("drum"))
                    r.sharedMaterial = LoadMaterialByName("WeaponOrange");
                else if (n.Contains("rocket"))
                    r.sharedMaterial = LoadMaterialByName("WeaponRocket");
                else if (n.Contains("grenade"))
                    r.sharedMaterial = LoadMaterialByName("WeaponGrenade");
                else
                    r.sharedMaterial = LoadMaterialByName("WeaponChassis");
            }
        }

        private static Material LoadMaterialByName(string name)
        {
            var mat = Resources.Load<Material>($"Materials/{name}") ?? Resources.Load<Material>(name);
            if (mat != null) return mat;
#if UNITY_EDITOR
            var guids = UnityEditor.AssetDatabase.FindAssets($"{name} t:Material");
            if (guids.Length > 0)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) return mat;
            }
#endif
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return new Material(shader) { name = name };
        }

        private static void BuildProceduralPlaceholder(Transform parent, WeaponType type)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Placeholder_Mesh";
            box.transform.SetParent(parent, false);
            box.transform.localScale = new Vector3(0.08f, 0.12f, 0.45f);
            var col = box.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
        }

        public void EquipWeapon(WeaponType type)
        {
            currentWeaponType = type;
            EnsureWeaponModels();

            foreach (var w in weapons)
            {
                if (w.instantiatedModel != null)
                {
                    w.instantiatedModel.SetActive(w.type == currentWeaponType);
                }
            }

            isReloading = false;
            OnWeaponSwitched?.Invoke(currentWeaponType);
        }

        private WeaponData GetWeaponData(WeaponType type)
        {
            return weapons.Find(w => w.type == type);
        }

        private void Update()
        {
            if (survival != null && survival.IsDead) return;
            if (explorer != null && (explorer.InputBlocked || explorer.IsCinematicActive)) return;
            if (QuantumVerse.UI.QuantumVerseMasterHUD.Instance != null &&
                QuantumVerse.UI.QuantumVerseMasterHUD.Instance.State != QuantumVerse.UI.QuantumVerseMasterHUD.MenuState.Gameplay)
            {
                return;
            }

            if (astronautVisual == null)
            {
                astronautVisual = GetComponentInParent<AstronautVisualController>() ?? GetComponent<AstronautVisualController>();
            }

            HandleWeaponSwitchInput();
            HandleReload();
            HandleShootingInput();
        }

        private void HandleWeaponSwitchInput()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) EquipWeapon(WeaponType.StandardEnergyGun);
                else if (keyboard.digit2Key.wasPressedThisFrame) EquipWeapon(WeaponType.AssaultRifle);
                else if (keyboard.digit3Key.wasPressedThisFrame) EquipWeapon(WeaponType.HeavyMachineGun);
                else if (keyboard.digit4Key.wasPressedThisFrame) EquipWeapon(WeaponType.RocketLauncher);
                else if (keyboard.digit5Key.wasPressedThisFrame) EquipWeapon(WeaponType.GrenadeLauncher);
                else if (keyboard.digit6Key.wasPressedThisFrame || keyboard.gKey.wasPressedThisFrame) EquipWeapon(WeaponType.HandGrenade);
            }

            if (mouse != null)
            {
                var scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.05f)
                {
                    var nextIndex = ((int)currentWeaponType + (scroll > 0f ? -1 : 1) + 6) % 6;
                    EquipWeapon((WeaponType)nextIndex);
                }
            }
        }

        private void HandleShootingInput()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse == null) return;

            var cur = CurrentWeapon;
            if (cur == null || isReloading) return;

            var wantsFire = cur.isAutomatic
                ? mouse.leftButton.isPressed
                : mouse.leftButton.wasPressedThisFrame;

            if (wantsFire && Time.time >= nextFireTime)
            {
                if (cur.currentClip > 0)
                {
                    FireCurrentWeapon();
                }
                else
                {
                    TryStartReload();
                }
            }

            // Manual reload with R
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame && !isReloading)
            {
                TryStartReload();
            }
        }

        private void FireCurrentWeapon()
        {
            var cur = CurrentWeapon;
            if (cur == null) return;

            nextFireTime = Time.time + cur.fireRate;
            cur.currentClip--;

            // 1. Recoil on visual controller
            if (astronautVisual != null)
            {
                var recoilMultiplier = cur.type switch
                {
                    WeaponType.HeavyMachineGun => 1.4f,
                    WeaponType.RocketLauncher => 2.5f,
                    WeaponType.GrenadeLauncher => 1.8f,
                    _ => 1.0f
                };
                astronautVisual.TriggerFireRecoil(recoilMultiplier);
            }

            // 2. Audio Playback
            PlayFireAudio(cur.type);

            // 3. Muzzle Flash
            if (cur.muzzlePoint != null)
            {
                StartCoroutine(TriggerMuzzleFlash(cur.muzzlePoint.position, cur.type));
            }

            // 4. Projectile vs Raycast
            if (cur.firesProjectile)
            {
                FirePhysicalProjectile(cur);
            }
            else
            {
                FireRaycastHitscan(cur);
            }

            // Auto reload when empty
            if (cur.currentClip <= 0)
            {
                TryStartReload();
            }
        }

        private void FireRaycastHitscan(WeaponData cur)
        {
            var targetPoint = explorer != null ? explorer.GetAimTargetPoint(cur.range) : transform.position + transform.forward * cur.range;
            var muzzlePos = cur.muzzlePoint != null ? cur.muzzlePoint.position : transform.position + Vector3.up * 1.5f + transform.forward * 0.5f;
            var ray = new Ray(muzzlePos, (targetPoint - muzzlePos).normalized);

            var hits = Physics.RaycastAll(ray, cur.range, ~0, QueryTriggerInteraction.Ignore);
            var finalHitPos = targetPoint;
            var finalNormal = Vector3.up;

            if (hits != null && hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                for (var i = 0; i < hits.Length; i++)
                {
                    var h = hits[i];
                    if (h.collider.transform.root == transform.root) continue;
                    if (h.collider.GetComponentInParent<PlayerSurvival>() != null) continue;

                    finalHitPos = h.point;
                    finalNormal = h.normal;

                    // Check damage to Alien Enemy
                    var enemy = h.collider.GetComponentInParent<AlienEnemy>();
                    if (enemy != null)
                    {
                        enemy.TakeDamage(cur.damage);
                    }

                    // Check damage to Alien Boss
                    var boss = h.collider.GetComponentInParent<AlienBoss>();
                    if (boss != null)
                    {
                        boss.TakeDamage(cur.damage);
                    }

                    // Spawn impact spark
                    SpawnHitSpark(h.point, h.normal);
                    break;
                }
            }

            // Draw vivid laser/plasma tracer line
            StartCoroutine(DrawLaserTracer(muzzlePos, finalHitPos, cur.type));
        }

        private void FirePhysicalProjectile(WeaponData cur)
        {
            var targetPoint = explorer != null ? explorer.GetAimTargetPoint(80f) : transform.position + transform.forward * 80f;
            var firePos = cur.muzzlePoint != null ? cur.muzzlePoint.position : transform.position + Vector3.up * 1.5f + transform.forward * 0.5f;

            var fireDir = (targetPoint - firePos).normalized;

            var projObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projObj.name = $"{cur.type}_Projectile";
            projObj.transform.position = firePos + fireDir * 0.35f;
            projObj.transform.rotation = Quaternion.LookRotation(fireDir);
            projObj.transform.localScale = cur.type == WeaponType.RocketLauncher ? new Vector3(0.18f, 0.18f, 0.5f) : Vector3.one * 0.22f;

            var ren = projObj.GetComponent<Renderer>();
            var mat = LoadMaterialByName(cur.type == WeaponType.RocketLauncher ? "WeaponOrange" : "WeaponGrenade");
            if (mat != null) ren.sharedMaterial = mat;

            // Ignore collision with all player colliders
            var playerCols = GetComponentsInChildren<Collider>();
            var projCol = projObj.GetComponent<Collider>();
            if (projCol != null && playerCols != null)
            {
                foreach (var pc in playerCols)
                {
                    Physics.IgnoreCollision(projCol, pc, true);
                }
            }

            var proj = projObj.AddComponent<Projectile>();
            var isRocket = cur.type == WeaponType.RocketLauncher;
            proj.Initialize(cur.projectileType, cur.damage, cur.explosionRadius, cur.projectileSpeed, !isRocket);
        }

        private IEnumerator DrawLaserTracer(Vector3 start, Vector3 end, WeaponType type)
        {
            var tracerObj = new GameObject("LaserTracer");
            var lr = tracerObj.AddComponent<LineRenderer>();
            lr.startWidth = 0.04f;
            lr.endWidth = 0.02f;
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);

            var mat = LoadMaterialByName(type == WeaponType.StandardEnergyGun ? "WeaponCorePlasma" : "WeaponOrange");
            if (mat != null) lr.sharedMaterial = mat;

            yield return new WaitForSeconds(0.045f);
            Destroy(tracerObj);
        }

        private void TryStartReload()
        {
            var cur = CurrentWeapon;
            if (cur == null || isReloading) return;
            if (cur.currentClip >= cur.maxClip) return;
            if (cur.reserveAmmo <= 0) return;

            isReloading = true;
            reloadTimer = cur.reloadTime;

            PlayReloadAudio();
        }

        private void HandleReload()
        {
            if (!isReloading) return;

            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f)
            {
                isReloading = false;
                var cur = CurrentWeapon;
                if (cur != null)
                {
                    var needed = cur.maxClip - cur.currentClip;
                    var toLoad = Mathf.Min(needed, cur.reserveAmmo);
                    cur.currentClip += toLoad;
                    if (cur.reserveAmmo < 999) cur.reserveAmmo -= toLoad;
                }
            }
        }

        private void PlayFireAudio(WeaponType type)
        {
            if (audioSource == null) return;
            audioSource.pitch = type switch
            {
                WeaponType.StandardEnergyGun => 1.35f,
                WeaponType.AssaultRifle => 1.0f,
                WeaponType.HeavyMachineGun => 0.85f,
                WeaponType.RocketLauncher => 0.65f,
                WeaponType.GrenadeLauncher => 0.75f,
                _ => 1.1f
            };

            if (fireSound != null)
            {
                audioSource.PlayOneShot(fireSound, 0.8f);
            }
            else
            {
                // Fallback procedural click/beep
                audioSource.PlayOneShot(CreateProceduralLaserTone(audioSource.pitch), 0.5f);
            }
        }

        private void PlayReloadAudio()
        {
            if (audioSource == null) return;
            audioSource.pitch = 1.0f;
            if (reloadSound != null)
            {
                audioSource.PlayOneShot(reloadSound, 0.75f);
            }
        }

        private static AudioClip CreateProceduralLaserTone(float pitchFactor)
        {
            var sampleRate = 44100;
            var length = 0.12f;
            var numSamples = Mathf.FloorToInt(sampleRate * length);
            var samples = new float[numSamples];
            var startFreq = 880f * pitchFactor;

            for (var i = 0; i < numSamples; i++)
            {
                var t = (float)i / sampleRate;
                var freq = Mathf.Lerp(startFreq, 220f, t / length);
                var env = 1f - (t / length);
                samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.4f;
            }

            var clip = AudioClip.Create("LaserTone", numSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private IEnumerator TriggerMuzzleFlash(Vector3 pos, WeaponType type)
        {
            var flashObj = new GameObject("MuzzleFlashLight");
            flashObj.transform.position = pos;
            var light = flashObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = type == WeaponType.StandardEnergyGun ? new Color(0.1f, 0.9f, 1f) : new Color(1f, 0.85f, 0.4f);
            light.range = 7f;
            light.intensity = 4.5f;

            yield return new WaitForSeconds(0.045f);
            Destroy(flashObj);
        }

        private void SpawnHitSpark(Vector3 pos, Vector3 normal)
        {
            var sparkObj = new GameObject("HitSpark");
            sparkObj.transform.position = pos + normal * 0.05f;
            var light = sparkObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.8f, 0.3f);
            light.range = 3.5f;
            light.intensity = 3f;
            Destroy(sparkObj, 0.08f);
        }
    }
}
