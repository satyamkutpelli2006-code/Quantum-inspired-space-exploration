using System;
using UnityEngine;

namespace QuantumVerse.Gameplay
{
    public sealed class AlienBoss : MonoBehaviour
    {
        public enum BossState
        {
            Spawning,
            Idle,
            Chase,
            GroundSmash,
            EnergyBlast,
            EnragedCharge,
            Stunned,
            Dead
        }

        [Header("Boss Identity")]
        [SerializeField] private string bossName = "KEPLER LEVIATHAN — DREAD BEHEMOTH";
        [SerializeField] private float maxHealth = 1500f;
        [SerializeField] private float currentHealth = 1500f;

        [Header("Phase Progression")]
        [SerializeField] private int currentPhase = 1; // 1: >65%, 2: 30-65%, 3: <30% Enraged
        [SerializeField] private float baseSpeed = 4.2f;
        [SerializeField] private float enragedSpeed = 8.5f;

        [Header("Combat Radii")]
        [SerializeField] private float smashRadius = 7.5f;
        [SerializeField] private float smashDamage = 35f;
        [SerializeField] private float chargeDamage = 50f;
        [SerializeField] private float blastDamage = 40f;

        private CharacterController controller;
        private Transform playerTransform;
        private PlayerSurvival playerSurvival;
        private AudioSource audioSource;

        private BossState state = BossState.Spawning;
        private float stateTimer;
        private float nextActionTime;
        private Vector3 chargeTargetDirection;
        private float chargeTimer;
        private bool isEnraged;

        // Visual transforms for procedural boss animation
        private Transform bossModelRoot;
        private Transform leftScythe;
        private Transform rightScythe;
        private Transform headCrown;
        private Transform glowingCore;
        private Light bossAuraLight;

        private float walkCycle;
        private float roarShakeTimer;

        public string BossName => bossName;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float HealthPercent => Mathf.Clamp01(currentHealth / maxHealth);
        public int CurrentPhase => currentPhase;
        public BossState State => state;
        public bool IsDead => state == BossState.Dead;

        public event Action<AlienBoss> OnBossDefeated;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (controller == null)
            {
                controller = gameObject.AddComponent<CharacterController>();
                controller.height = 4.8f;
                controller.radius = 2.2f;
                controller.center = new Vector3(0f, 2.4f, 0f);
            }

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.9f;
                audioSource.minDistance = 5f;
                audioSource.maxDistance = 80f;
            }

            currentHealth = maxHealth;
            EnsureBossVisuals();
        }

        private void Start()
        {
            FindPlayer();
            SetState(BossState.Spawning, 2.5f);
        }

        private void FindPlayer()
        {
            var p = GameObject.Find("Player") ?? GameObject.FindWithTag("Player");
            if (p != null)
            {
                playerTransform = p.transform;
                playerSurvival = p.GetComponent<PlayerSurvival>();
            }
        }

        public void EnsureBossVisuals()
        {
            if (bossModelRoot != null) return;

            var existing = transform.Find("BossModel");
            if (existing != null)
            {
                bossModelRoot = existing;
            }
            else
            {
                var modelObj = new GameObject("BossModel");
                modelObj.transform.SetParent(transform, false);
                bossModelRoot = modelObj.transform;

                // Load OBJ or build procedural boss
                var objAsset = Resources.Load<GameObject>("Models/Aliens/AlienLeviathanBoss");
                if (objAsset == null)
                {
#if UNITY_EDITOR
                    var guids = UnityEditor.AssetDatabase.FindAssets("AlienLeviathanBoss t:GameObject");
                    if (guids.Length > 0)
                    {
                        var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                        objAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    }
#endif
                }

                if (objAsset != null)
                {
                    var instantiated = Instantiate(objAsset, bossModelRoot);
                    instantiated.transform.localPosition = Vector3.zero;
                    instantiated.transform.localRotation = Quaternion.identity;
                    instantiated.transform.localScale = Vector3.one;
                    ApplyBossMaterials(instantiated);
                }
                else
                {
                    BuildFallbackBossHierarchy(bossModelRoot);
                }
            }

            CacheVisualParts();

            // Intimidating Boss Aura Light
            if (bossAuraLight == null)
            {
                var lightObj = new GameObject("BossAuraLight");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = new Vector3(0f, 3.5f, 0f);
                bossAuraLight = lightObj.AddComponent<Light>();
                bossAuraLight.type = LightType.Point;
                bossAuraLight.color = new Color(1f, 0.15f, 0.1f);
                bossAuraLight.range = 22f;
                bossAuraLight.intensity = 4.0f;
            }
        }

        private void BuildFallbackBossHierarchy(Transform parent)
        {
            var carapaceMat = LoadMaterialByName("BossCarapace") ?? LoadMaterialByName("AlienChitin");
            var eyesMat = LoadMaterialByName("BossEyes") ?? LoadMaterialByName("AlienEyes");
            var coreMat = LoadMaterialByName("BossCoreGlow") ?? LoadMaterialByName("AlienVeins");

            // Huge Torso
            var torso = GameObject.CreatePrimitive(PrimitiveType.Cube);
            torso.name = "Boss_Carapace";
            torso.transform.SetParent(parent, false);
            torso.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            torso.transform.localScale = new Vector3(3.2f, 2.2f, 3.8f);
            SetMatAndStripCollider(torso, carapaceMat);

            // Horned Head
            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Boss_Head";
            head.transform.SetParent(torso.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.45f, 0.55f);
            head.transform.localScale = new Vector3(0.7f, 0.6f, 0.6f);
            SetMatAndStripCollider(head, carapaceMat);

            // Glowing Red Eyes
            var eyeL = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeL.name = "Boss_GlowingEyes";
            eyeL.transform.SetParent(head.transform, false);
            eyeL.transform.localPosition = new Vector3(0.28f, 0.2f, 0.52f);
            eyeL.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
            SetMatAndStripCollider(eyeL, eyesMat);

            var eyeR = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeR.name = "Boss_GlowingEyes";
            eyeR.transform.SetParent(head.transform, false);
            eyeR.transform.localPosition = new Vector3(-0.28f, 0.2f, 0.52f);
            eyeR.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
            SetMatAndStripCollider(eyeR, eyesMat);

            // Core Heart
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Boss_BioPlasmaCore";
            core.transform.SetParent(torso.transform, false);
            core.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            core.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            SetMatAndStripCollider(core, coreMat);

            // Left & Right Massive Scythes
            CreateBossArm(torso.transform, "Boss_Scythe_L", -1f, carapaceMat);
            CreateBossArm(torso.transform, "Boss_Scythe_R", 1f, carapaceMat);
        }

        private static void CreateBossArm(Transform parent, string name, float side, Material mat)
        {
            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.name = name;
            arm.transform.SetParent(parent, false);
            arm.transform.localPosition = new Vector3(side * 0.65f, 0.1f, 0.4f);
            arm.transform.localScale = new Vector3(0.25f, 0.8f, 0.4f);
            SetMatAndStripCollider(arm, mat);
        }

        private static void SetMatAndStripCollider(GameObject go, Material mat)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
            var ren = go.GetComponent<Renderer>();
            if (ren != null && mat != null) ren.sharedMaterial = mat;
        }

        private static Material LoadMaterialByName(string name)
        {
#if UNITY_EDITOR
            var guids = UnityEditor.AssetDatabase.FindAssets($"{name} t:Material");
            if (guids.Length > 0)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            }
#endif
            return null;
        }

        private void ApplyBossMaterials(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                var n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("eye")) r.sharedMaterial = LoadMaterialByName("BossEyes");
                else if (n.Contains("core") || n.Contains("bio")) r.sharedMaterial = LoadMaterialByName("BossCoreGlow");
                else if (n.Contains("claw") || n.Contains("scythe")) r.sharedMaterial = LoadMaterialByName("AlienClaws");
                else r.sharedMaterial = LoadMaterialByName("BossCarapace");
            }
        }

        private void CacheVisualParts()
        {
            if (bossModelRoot == null) return;
            leftScythe = FindChildPartial(bossModelRoot, "L");
            rightScythe = FindChildPartial(bossModelRoot, "R");
            headCrown = FindChildPartial(bossModelRoot, "Head") ?? FindChildPartial(bossModelRoot, "Crown");
            glowingCore = FindChildPartial(bossModelRoot, "Core");
        }

        private static Transform FindChildPartial(Transform parent, string namePart)
        {
            if (parent.name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0) return parent;
            foreach (Transform c in parent)
            {
                var found = FindChildPartial(c, namePart);
                if (found != null) return found;
            }
            return null;
        }

        private void Update()
        {
            if (state == BossState.Dead) return;

            if (playerTransform == null)
            {
                FindPlayer();
                return;
            }

            stateTimer -= Time.deltaTime;

            UpdatePhase();
            ExecuteFSM();
            AnimateBossVisuals();
        }

        private void UpdatePhase()
        {
            var pct = HealthPercent;
            var oldPhase = currentPhase;

            if (pct <= 0.30f)
            {
                currentPhase = 3;
                isEnraged = true;
            }
            else if (pct <= 0.65f)
            {
                currentPhase = 2;
            }
            else
            {
                currentPhase = 1;
            }

            if (currentPhase != oldPhase && currentPhase == 3)
            {
                // Enrage transition: roar, color change
                if (bossAuraLight != null)
                {
                    bossAuraLight.color = new Color(1f, 0.05f, 0.05f);
                    bossAuraLight.intensity = 8.0f;
                }
            }
        }

        private void ExecuteFSM()
        {
            var distToPlayer = Vector3.Distance(transform.position, playerTransform.position);

            switch (state)
            {
                case BossState.Spawning:
                    if (stateTimer <= 0f)
                    {
                        SetState(BossState.Chase);
                    }
                    break;

                case BossState.Idle:
                    if (stateTimer <= 0f)
                    {
                        SetState(BossState.Chase);
                    }
                    break;

                case BossState.Chase:
                    ChasePlayer(distToPlayer);
                    break;

                case BossState.GroundSmash:
                    // Wind up and smash
                    if (stateTimer <= 0f)
                    {
                        PerformGroundSmash();
                        SetState(BossState.Idle, isEnraged ? 0.6f : 1.2f);
                    }
                    break;

                case BossState.EnergyBlast:
                    if (stateTimer <= 0f)
                    {
                        FireEnergyBlast();
                        SetState(BossState.Idle, isEnraged ? 0.8f : 1.6f);
                    }
                    break;

                case BossState.EnragedCharge:
                    ExecuteCharge();
                    break;
            }
        }

        private void ChasePlayer(float dist)
        {
            // Rotate towards player
            var lookDir = playerTransform.position - transform.position;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.01f)
            {
                var targetRot = Quaternion.LookRotation(lookDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 3.5f);
            }

            // Decide combat action if cooldown elapsed
            if (Time.time >= nextActionTime)
            {
                // In close range -> Ground Smash
                if (dist <= smashRadius * 0.95f)
                {
                    SetState(BossState.GroundSmash, 0.75f);
                    nextActionTime = Time.time + (isEnraged ? 2.5f : 4.0f);
                    return;
                }
                // In Phase 3 or mid-range -> Enraged Charge
                else if (isEnraged && dist > 10f && UnityEngine.Random.value < 0.6f)
                {
                    StartCharge();
                    nextActionTime = Time.time + 5.0f;
                    return;
                }
                // In Phase 2/3 at distance -> Energy Blast
                else if (currentPhase >= 2 && dist > 8f && UnityEngine.Random.value < 0.5f)
                {
                    SetState(BossState.EnergyBlast, 0.9f);
                    nextActionTime = Time.time + (isEnraged ? 3.0f : 4.5f);
                    return;
                }
            }

            // Move towards player
            var curSpeed = isEnraged ? enragedSpeed : baseSpeed;
            var moveVec = transform.forward * curSpeed;
            moveVec.y = -9.81f; // Gravity
            controller.Move(moveVec * Time.deltaTime);

            walkCycle += Time.deltaTime * (isEnraged ? 8f : 5f);
        }

        private void PerformGroundSmash()
        {
            var smashPos = transform.position + transform.forward * 2.5f;

            // Shockwave particles & light
            var fxObj = new GameObject("SmashShockwave");
            fxObj.transform.position = smashPos;
            var light = fxObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.3f, 0.1f);
            light.range = smashRadius * 2f;
            light.intensity = 7f;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.transform.SetParent(fxObj.transform, false);
            ring.transform.localScale = new Vector3(smashRadius * 2f, 0.08f, smashRadius * 2f);
            var col = ring.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Destroy(fxObj, 0.75f);

            // Damage player if inside radius
            if (playerSurvival != null && !playerSurvival.IsDead)
            {
                var dist = Vector3.Distance(smashPos, playerTransform.position);
                if (dist <= smashRadius)
                {
                    var falloff = 1f - (dist / smashRadius);
                    playerSurvival.ApplyDamage(smashDamage * (0.5f + 0.5f * falloff));
                }
            }
        }

        private void FireEnergyBlast()
        {
            var muzzlePos = transform.position + (transform.forward * 2.8f) + (Vector3.up * 2.5f);
            var blastObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            blastObj.name = "LeviathanPlasmaBlast";
            blastObj.transform.position = muzzlePos;
            blastObj.transform.localScale = Vector3.one * 1.4f;

            var ren = blastObj.GetComponent<Renderer>();
            var mat = LoadMaterialByName("BossCoreGlow") ?? LoadMaterialByName("WeaponCorePlasma");
            if (mat != null) ren.sharedMaterial = mat;

            var targetPos = playerTransform != null ? playerTransform.position + Vector3.up * 1f : transform.position + transform.forward * 20f;
            blastObj.transform.rotation = Quaternion.LookRotation((targetPos - muzzlePos).normalized);

            var proj = blastObj.AddComponent<Projectile>();
            proj.Initialize(Projectile.ProjectileType.PlasmaOrb, blastDamage, 5.5f, 24f, false);
        }

        private void StartCharge()
        {
            chargeTargetDirection = (playerTransform.position - transform.position).normalized;
            chargeTargetDirection.y = 0f;
            chargeTimer = 2.0f;
            SetState(BossState.EnragedCharge);
        }

        private void ExecuteCharge()
        {
            chargeTimer -= Time.deltaTime;
            var moveVec = chargeTargetDirection * (enragedSpeed * 1.6f);
            moveVec.y = -9.81f;
            controller.Move(moveVec * Time.deltaTime);

            // Check collision with player
            if (playerSurvival != null && !playerSurvival.IsDead)
            {
                var dist = Vector3.Distance(transform.position, playerTransform.position);
                if (dist <= 3.2f)
                {
                    playerSurvival.ApplyDamage(chargeDamage);
                    chargeTimer = 0f; // End charge early on hit
                }
            }

            if (chargeTimer <= 0f)
            {
                SetState(BossState.Idle, 1.0f);
            }
        }

        public void TakeDamage(float amount)
        {
            if (state == BossState.Dead) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            // Flash aura light on damage
            if (bossAuraLight != null)
            {
                bossAuraLight.intensity = 10f;
            }

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            state = BossState.Dead;

            // Disable character controller
            if (controller != null) controller.enabled = false;

            // Aura light fades
            if (bossAuraLight != null)
            {
                bossAuraLight.color = new Color(0.2f, 0f, 0.5f);
                bossAuraLight.intensity = 2f;
            }

            // Death collapse animation
            if (bossModelRoot != null)
            {
                bossModelRoot.localPosition = new Vector3(0f, -0.8f, 0f);
                bossModelRoot.localRotation = Quaternion.Euler(-30f, 20f, 0f);
            }

            OnBossDefeated?.Invoke(this);
            Debug.Log("[QuantumVerse Boss] Leviathan Defeated! Victory achieved!");
        }

        private void SetState(BossState newState, float duration = 0f)
        {
            state = newState;
            stateTimer = duration;
        }

        private void AnimateBossVisuals()
        {
            if (bossModelRoot == null) return;

            var isCharging = state == BossState.EnragedCharge;
            var isSmashing = state == BossState.GroundSmash;

            // Breathing / stomping bob
            var bob = Mathf.Sin(walkCycle) * 0.15f;
            bossModelRoot.localPosition = new Vector3(0f, bob, 0f);

            // Claw swinging
            if (leftScythe != null && rightScythe != null)
            {
                if (isSmashing)
                {
                    // Raised high before smash
                    var raise = Mathf.Clamp01(1f - (stateTimer / 0.75f));
                    var angle = Mathf.Lerp(45f, -60f, raise * raise);
                    leftScythe.localRotation = Quaternion.Euler(angle, 0f, 0f);
                    rightScythe.localRotation = Quaternion.Euler(angle, 0f, 0f);
                }
                else
                {
                    var clawSwing = Mathf.Sin(walkCycle * 0.7f) * 22f;
                    leftScythe.localRotation = Quaternion.Euler(clawSwing, 0f, 0f);
                    rightScythe.localRotation = Quaternion.Euler(-clawSwing, 0f, 0f);
                }
            }

            // Core pulse
            if (glowingCore != null)
            {
                var pulse = 1f + Mathf.Sin(Time.time * (isEnraged ? 7f : 3.5f)) * 0.12f;
                glowingCore.localScale = Vector3.one * (0.95f * pulse);
            }
        }
    }
}
