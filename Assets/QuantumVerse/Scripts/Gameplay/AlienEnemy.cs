using UnityEngine;

namespace QuantumVerse.Gameplay
{
    public sealed class AlienEnemy : MonoBehaviour
    {
        public enum AIState
        {
            Idle,
            Detect,
            Chase,
            Attack,
            Dead
        }

        [Header("Alien Identity")]
        [SerializeField] private string alienName = "Alien Hostile";
        [SerializeField] private AlienVisuals.AlienModelType modelType = AlienVisuals.AlienModelType.Stalker;

        [Header("Attributes")]
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private float currentHealth = 60f;
        [SerializeField] private float chaseSpeed = 7.0f;
        [SerializeField] private float patrolSpeed = 2.5f;
        [SerializeField] private float detectionRadius = 22f;
        [SerializeField] private float attackRange = 2.4f;
        [SerializeField] private float attackDamage = 18f;
        [SerializeField] private float attackCooldown = 1.25f;

        [Header("Audio")]
        [SerializeField] private AudioClip roarSound;
        [SerializeField] private AudioClip hitSound;
        [SerializeField] private AudioClip deathSound;

        private CharacterController controller;
        private PlayerSurvival playerSurvival;
        private Transform playerTransform;
        private MissionManager missionManager;
        private AlienVisuals visuals;
        private AudioSource audioSource;

        private AIState currentState = AIState.Idle;
        private Vector3 spawnPosition;
        private float nextAttackTime;
        private float stateTimer;
        private bool isAttacking;
        private bool hasRoaredOnDetect;
        private float gravity = -20f;
        private float verticalVelocity;

        public string AlienName => alienName;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => currentState == AIState.Dead;
        public bool IsMoving { get; private set; }
        public bool IsAttacking => isAttacking;
        public AIState CurrentState => currentState;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (controller == null)
            {
                controller = gameObject.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.radius = 0.65f;
                controller.center = new Vector3(0f, 0.9f, 0f);
            }

            visuals = GetComponentInChildren<AlienVisuals>();
            if (visuals == null)
            {
                var visObj = new GameObject("AlienVisuals");
                visObj.transform.SetParent(transform, false);
                visuals = visObj.AddComponent<AlienVisuals>();
                visuals.Configure(modelType);
            }

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.85f;
                audioSource.minDistance = 2f;
                audioSource.maxDistance = 35f;
            }

            LoadSounds();
        }

        private void Start()
        {
            spawnPosition = transform.position;
            currentHealth = maxHealth;

            FindPlayerAndMission();
        }

        private void LoadSounds()
        {
            if (roarSound == null) roarSound = LoadAudioByName("AlienRoar");
            if (hitSound == null) hitSound = LoadAudioByName("AlienHit");
            if (deathSound == null) deathSound = LoadAudioByName("AlienDeath");
        }

        private static AudioClip LoadAudioByName(string name)
        {
#if UNITY_EDITOR
            var guids = UnityEditor.AssetDatabase.FindAssets($"{name} t:AudioClip");
            if (guids.Length > 0)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
#endif
            return null;
        }

        private void FindPlayerAndMission()
        {
            if (playerSurvival == null)
            {
                playerSurvival = FindFirstObjectByType<PlayerSurvival>();
                if (playerSurvival != null)
                {
                    playerTransform = playerSurvival.transform;
                }
            }
            if (missionManager == null)
            {
                missionManager = FindFirstObjectByType<MissionManager>();
            }
        }

        public void ConfigureAlien(string name, AlienVisuals.AlienModelType type, float hp, float speed, float dmg)
        {
            alienName = name;
            modelType = type;
            maxHealth = hp;
            currentHealth = hp;
            chaseSpeed = speed;
            attackDamage = dmg;

            if (visuals != null)
            {
                visuals.Configure(type);
            }
        }

        private void Update()
        {
            if (currentState == AIState.Dead)
            {
                return;
            }

            FindPlayerAndMission();

            if (playerSurvival != null && playerSurvival.IsDead)
            {
                // If player is dead, alien returns to idle/pacing
                currentState = AIState.Idle;
                IsMoving = false;
                return;
            }

            Vector3 desiredMove = Vector3.zero;

            switch (currentState)
            {
                case AIState.Idle:
                    desiredMove = UpdateIdle();
                    break;
                case AIState.Detect:
                    UpdateDetect();
                    break;
                case AIState.Chase:
                    desiredMove = UpdateChase();
                    break;
                case AIState.Attack:
                    UpdateAttack();
                    break;
            }

            ApplyCombinedMovement(desiredMove);
        }

        private Vector3 UpdateIdle()
        {
            if (playerTransform == null) return Vector3.zero;

            var distToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            if (distToPlayer <= detectionRadius)
            {
                currentState = AIState.Detect;
                stateTimer = 0.6f;
                if (!hasRoaredOnDetect && roarSound != null && audioSource != null)
                {
                    hasRoaredOnDetect = true;
                    audioSource.PlayOneShot(roarSound, 0.85f);
                }
                return Vector3.zero;
            }

            // Subtle wander pacing near spawn
            stateTimer += Time.deltaTime;
            var wanderOffset = new Vector3(Mathf.Sin(stateTimer * 0.4f) * 3f, 0f, Mathf.Cos(stateTimer * 0.3f) * 3f);
            var targetWander = spawnPosition + wanderOffset;
            var toWander = targetWander - transform.position;
            toWander.y = 0f;

            if (toWander.magnitude > 0.5f)
            {
                LookAtFlat(targetWander);
                IsMoving = true;
                return toWander.normalized * patrolSpeed;
            }
            else
            {
                IsMoving = false;
                return Vector3.zero;
            }
        }

        private void UpdateDetect()
        {
            IsMoving = false;
            // Face the player menacingly
            if (playerTransform != null)
            {
                LookAtFlat(playerTransform.position);
            }

            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                currentState = AIState.Chase;
            }
        }

        private Vector3 UpdateChase()
        {
            if (playerTransform == null) return Vector3.zero;

            var toPlayer = playerTransform.position - transform.position;
            var flatDist = new Vector2(toPlayer.x, toPlayer.z).magnitude;

            LookAtFlat(playerTransform.position);

            if (flatDist <= attackRange)
            {
                currentState = AIState.Attack;
                IsMoving = false;
                return Vector3.zero;
            }

            // Move towards player
            var moveDir = toPlayer.normalized;
            moveDir.y = 0f;

            IsMoving = true;
            return moveDir * chaseSpeed;
        }

        private void UpdateAttack()
        {
            if (playerTransform == null) return;

            var toPlayer = playerTransform.position - transform.position;
            var flatDist = new Vector2(toPlayer.x, toPlayer.z).magnitude;

            LookAtFlat(playerTransform.position);

            if (flatDist > attackRange * 1.35f)
            {
                currentState = AIState.Chase;
                isAttacking = false;
                return;
            }

            IsMoving = false;

            if (Time.time >= nextAttackTime)
            {
                PerformAttack();
            }
        }

        private void PerformAttack()
        {
            nextAttackTime = Time.time + attackCooldown;
            isAttacking = true;

            if (roarSound != null && audioSource != null)
            {
                audioSource.pitch = Random.Range(1.1f, 1.3f);
                audioSource.PlayOneShot(roarSound, 0.7f);
            }

            // Damage player
            if (playerSurvival != null && !playerSurvival.IsDead)
            {
                playerSurvival.ApplyDamage(attackDamage);
                Debug.Log($"[QuantumVerse Combat] {alienName} attacked player for {attackDamage:0} damage! Player health={playerSurvival.Health:0}");
            }

            // Reset attack posture shortly
            Invoke(nameof(ResetAttackAnimation), 0.45f);
        }

        private void ResetAttackAnimation()
        {
            isAttacking = false;
        }

        public void TakeDamage(float amount)
        {
            TakeDamage(amount, transform.position, Vector3.up);
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (currentState == AIState.Dead)
            {
                return;
            }

            currentHealth -= amount;
            Debug.Log($"[QuantumVerse Combat] {alienName} took {amount:0} damage! Health remaining: {currentHealth:0}/{maxHealth:0}");

            if (visuals != null)
            {
                visuals.TriggerHitFlash();
            }

            if (hitSound != null && audioSource != null)
            {
                audioSource.pitch = Random.Range(0.9f, 1.15f);
                audioSource.PlayOneShot(hitSound, 0.9f);
            }

            // If in idle, immediately detect and chase player
            if (currentState == AIState.Idle || currentState == AIState.Detect)
            {
                currentState = AIState.Chase;
            }

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            if (currentState == AIState.Dead) return;

            currentState = AIState.Dead;
            currentHealth = 0f;
            IsMoving = false;
            isAttacking = false;

            if (deathSound != null && audioSource != null)
            {
                audioSource.pitch = 0.95f;
                audioSource.PlayOneShot(deathSound, 1.0f);
            }

            if (visuals != null)
            {
                visuals.TriggerDeath();
            }

            if (controller != null)
            {
                controller.enabled = false;
            }

            // Notify Mission Manager
            if (missionManager != null)
            {
                missionManager.RecordAlienDefeated(this);
            }

            Debug.Log($"[QuantumVerse Mission] {alienName} was DEFEATED!");
        }

        private void LookAtFlat(Vector3 target)
        {
            var dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
            }
        }

        private void ApplyCombinedMovement(Vector3 horizontalMove)
        {
            if (controller != null && controller.enabled)
            {
                if (controller.isGrounded)
                {
                    verticalVelocity = -2f;
                }
                else
                {
                    verticalVelocity += gravity * Time.deltaTime;
                }

                var totalVelocity = horizontalMove + Vector3.up * verticalVelocity;
                controller.Move(totalVelocity * Time.deltaTime);
            }
        }

        private void OnGUI()
        {
            if (currentState == AIState.Dead) return;
            if (playerTransform == null)
            {
                var p = FindFirstObjectByType<PlayerSurvival>();
                if (p != null) playerTransform = p.transform;
                else if (Camera.main != null) playerTransform = Camera.main.transform;
                if (playerTransform == null) return;
            }

            float dist = Vector3.Distance(transform.position, playerTransform.position);
            bool inCombat = currentState == AIState.Chase || currentHealth < maxHealth;
            if (!inCombat && dist > 16f) return;
            if (dist > 30f) return;

            var cam = Camera.main ?? FindFirstObjectByType<Camera>();
            if (cam == null) return;

            Vector3 toEnemy = (transform.position - cam.transform.position).normalized;
            if (!inCombat && Vector3.Dot(cam.transform.forward, toEnemy) < 0.82f) return;

            var screenPos = cam.WorldToScreenPoint(transform.position + Vector3.up * 2.2f);
            if (screenPos.z > 0)
            {
                var labelRect = new Rect(screenPos.x - 90f, Screen.height - screenPos.y - 14f, 180f, 20f);
                var style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11,
                    fontStyle = FontStyle.Bold
                };
                string color = modelType == AlienVisuals.AlienModelType.Ravager ? "#FF5555" : "#FFAA33";
                GUI.Label(labelRect, $"<color={color}>▲ {alienName} [{Mathf.CeilToInt(currentHealth)} HP] ▲</color>", style);
            }
        }
    }
}
