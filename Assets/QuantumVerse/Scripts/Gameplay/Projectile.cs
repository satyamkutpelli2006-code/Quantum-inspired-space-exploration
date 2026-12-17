using UnityEngine;

namespace QuantumVerse.Gameplay
{
    public sealed class Projectile : MonoBehaviour
    {
        public enum ProjectileType
        {
            Rocket,
            Grenade,
            PlasmaOrb
        }

        [Header("Projectile Properties")]
        [SerializeField] private ProjectileType type = ProjectileType.Rocket;
        [SerializeField] private float speed = 35f;
        [SerializeField] private float damage = 120f;
        [SerializeField] private float explosionRadius = 7.5f;
        [SerializeField] private float lifetime = 5f;
        [SerializeField] private bool useGravity = false;
        [SerializeField] private float fuseTime = 2.5f;

        private Rigidbody rb;
        private float spawnTime;
        private bool hasExploded;

        public void Initialize(ProjectileType projectileType, float projDamage, float projRadius, float projSpeed, bool gravity, float fuse = 2.5f)
        {
            type = projectileType;
            damage = projDamage;
            explosionRadius = projRadius;
            speed = projSpeed;
            useGravity = gravity;
            fuseTime = fuse;
            spawnTime = Time.time;

            EnsurePhysics();
        }

        private void Awake()
        {
            spawnTime = Time.time;
            EnsurePhysics();
        }

        private void EnsurePhysics()
        {
            rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody>();
            }

            rb.useGravity = useGravity;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            if (type == ProjectileType.Rocket)
            {
                rb.linearVelocity = transform.forward * speed;
            }
            else if (type == ProjectileType.Grenade)
            {
                rb.linearVelocity = (transform.forward * speed) + (Vector3.up * 4.5f);
                rb.angularVelocity = Random.insideUnitSphere * 8f;
            }
            else if (type == ProjectileType.PlasmaOrb)
            {
                rb.linearVelocity = transform.forward * speed;
            }
        }

        private void Update()
        {
            if (hasExploded) return;

            // Maintain rocket & plasma orb flight path
            if (type == ProjectileType.Rocket || type == ProjectileType.PlasmaOrb)
            {
                rb.linearVelocity = transform.forward * speed;
            }

            // Fuse detonation for grenade
            if (type == ProjectileType.Grenade && (Time.time - spawnTime) >= fuseTime)
            {
                Explode();
                return;
            }

            // Lifetime Expiry
            if ((Time.time - spawnTime) >= lifetime)
            {
                Explode();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (hasExploded) return;

            // Hostile projectile (Plasma Orb) collides with player or terrain
            if (type == ProjectileType.PlasmaOrb)
            {
                // Ignore other bosses or enemies
                if (collision.gameObject.GetComponentInParent<AlienBoss>() != null) return;
                Explode();
                return;
            }

            // Friendly projectiles: Ignore self-collision with player on launch
            if (collision.gameObject.CompareTag("Player") || collision.gameObject.GetComponentInParent<PlayerSurvival>() != null)
            {
                return;
            }

            if (type == ProjectileType.Rocket)
            {
                Explode();
            }
            else if (type == ProjectileType.Grenade)
            {
                var enemy = collision.gameObject.GetComponentInParent<AlienEnemy>();
                var boss = collision.gameObject.GetComponentInParent<AlienBoss>();
                if (enemy != null || boss != null)
                {
                    Explode();
                }
            }
        }

        public void Explode()
        {
            if (hasExploded) return;
            hasExploded = true;

            var hitPosition = transform.position;

            // Radial Damage to all entities in blast radius
            var colliders = Physics.OverlapSphere(hitPosition, explosionRadius, ~0, QueryTriggerInteraction.Ignore);
            var damagedTargets = new System.Collections.Generic.HashSet<GameObject>();

            foreach (var col in colliders)
            {
                if (col.gameObject == gameObject) continue;

                // 1. Damage Alien Enemies
                var enemy = col.GetComponentInParent<AlienEnemy>();
                if (enemy != null && !damagedTargets.Contains(enemy.gameObject))
                {
                    damagedTargets.Add(enemy.gameObject);
                    var dist = Vector3.Distance(hitPosition, enemy.transform.position);
                    var falloff = Mathf.Clamp01(1f - (dist / explosionRadius));
                    var finalDamage = damage * (0.4f + 0.6f * falloff);
                    enemy.TakeDamage(finalDamage);
                }

                // 2. Damage Alien Leviathan Boss
                var boss = col.GetComponentInParent<AlienBoss>();
                if (boss != null && !damagedTargets.Contains(boss.gameObject))
                {
                    damagedTargets.Add(boss.gameObject);
                    var dist = Vector3.Distance(hitPosition, boss.transform.position);
                    var falloff = Mathf.Clamp01(1f - (dist / explosionRadius));
                    var finalDamage = damage * (0.5f + 0.5f * falloff);
                    boss.TakeDamage(finalDamage);
                }

                // 3. Damage Player (Plasma Orb from Boss, or close self-damage from rocket/grenade)
                var player = col.GetComponentInParent<PlayerSurvival>();
                if (player != null && !damagedTargets.Contains(player.gameObject))
                {
                    damagedTargets.Add(player.gameObject);
                    var dist = Vector3.Distance(hitPosition, player.transform.position);
                    var falloff = Mathf.Clamp01(1f - (dist / explosionRadius));
                    var mult = (type == ProjectileType.PlasmaOrb) ? 1.0f : 0.45f;
                    player.ApplyDamage(damage * mult * (0.5f + 0.5f * falloff));
                }
            }

            // Spawn explosion VFX & Lighting
            SpawnExplosionFX(hitPosition);

            // Destroy projectile
            Destroy(gameObject);
        }

        private void SpawnExplosionFX(Vector3 pos)
        {
            var fxObj = new GameObject("ExplosionFX");
            fxObj.transform.position = pos;

            // Flash Light
            var light = fxObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = type == ProjectileType.PlasmaOrb ? new Color(0.2f, 0.9f, 1f) : new Color(1f, 0.65f, 0.2f);
            light.range = explosionRadius * 2.2f;
            light.intensity = 5.5f;

            // Outer Fireball Shell
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.SetParent(fxObj.transform, false);
            sphere.transform.localScale = Vector3.one * 0.4f;

            var col = sphere.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var ren = sphere.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            var glowColor = type == ProjectileType.PlasmaOrb ? new Color(0.1f, 0.9f, 1f) : new Color(1f, 0.45f, 0.05f);
            mat.color = glowColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glowColor);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", glowColor * 4f);
            ren.material = mat;

            // Auto-expanding and fading animation
            var animator = fxObj.AddComponent<ExplosionAnimator>();
            animator.Initialize(explosionRadius, light, sphere.transform, mat);
        }
    }

    public sealed class ExplosionAnimator : MonoBehaviour
    {
        private float maxRadius;
        private Light explLight;
        private Transform sphereTransform;
        private Material explMat;
        private float timer;
        private float duration = 0.65f;

        public void Initialize(float radius, Light l, Transform sphere, Material mat)
        {
            maxRadius = radius;
            explLight = l;
            sphereTransform = sphere;
            explMat = mat;
        }

        private void Update()
        {
            timer += Time.deltaTime;
            var t = timer / duration;

            if (sphereTransform != null)
            {
                var curRadius = Mathf.Lerp(0.4f, maxRadius * 1.6f, Mathf.Sqrt(t));
                sphereTransform.localScale = Vector3.one * curRadius;
            }

            if (explLight != null)
            {
                explLight.intensity = Mathf.Lerp(6f, 0f, t);
            }

            if (explMat != null)
            {
                var col = explMat.color;
                col.a = Mathf.Lerp(1f, 0f, t * t);
                explMat.color = col;
            }

            if (timer >= duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
