using System.Collections;
using UnityEngine;

namespace QuantumVerse.Gameplay
{
    public sealed class AlienVisuals : MonoBehaviour
    {
        public enum AlienModelType
        {
            Stalker,
            Ravager
        }

        [SerializeField] private AlienModelType modelType = AlienModelType.Stalker;
        [SerializeField] private Transform visualRoot;

        private AlienEnemy alien;
        private Material chitinMat;
        private Material veinMat;
        private Material eyesMat;
        private Material clawsMat;

        private float animTime;
        private float hitFlashTimer;
        private bool isDead;

        private Transform headPart;
        private Transform leftScythePart;
        private Transform rightScythePart;
        private Transform tailPart;
        private Transform[] legParts;

        private Color originalVeinEmission;

        private void Awake()
        {
            alien = GetComponentInParent<AlienEnemy>() ?? GetComponent<AlienEnemy>();
            EnsureVisuals();
        }

        public void Configure(AlienModelType type)
        {
            modelType = type;
            EnsureVisuals();
        }

        public void EnsureVisuals()
        {
            if (visualRoot == null)
            {
                var existingRoot = transform.Find("AlienMeshRoot");
                if (existingRoot != null)
                {
                    visualRoot = existingRoot;
                }
                else
                {
                    var rootObj = new GameObject("AlienMeshRoot");
                    rootObj.transform.SetParent(transform, false);
                    rootObj.transform.localPosition = Vector3.zero;
                    rootObj.transform.localRotation = Quaternion.identity;
                    visualRoot = rootObj.transform;
                }
            }

            if (visualRoot.childCount == 0)
            {
                BuildProceduralAlien();
            }
        }

        private void BuildProceduralAlien()
        {
            chitinMat = LoadMaterialByName("AlienChitin");
            veinMat = LoadMaterialByName("AlienVeins");
            eyesMat = LoadMaterialByName("AlienEyes");
            clawsMat = LoadMaterialByName("AlienClaws");

            var alienObj = new GameObject(modelType == AlienModelType.Stalker ? "Stalker_Visual" : "Ravager_Visual");
            alienObj.transform.SetParent(visualRoot, false);

            if (modelType == AlienModelType.Stalker)
            {
                BuildStalkerHierarchy(alienObj.transform);
            }
            else
            {
                BuildRavagerHierarchy(alienObj.transform);
            }
        }

        private void BuildStalkerHierarchy(Transform parent)
        {
            // Hunched Carapace Torso
            var torso = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            torso.name = "Alien_Torso";
            torso.transform.SetParent(parent, false);
            torso.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            torso.transform.localScale = new Vector3(0.68f, 0.85f, 1.25f);
            SetMatAndStripCollider(torso, chitinMat);

            // Spined Dorsal Ridge
            for (var i = 0; i < 3; i++)
            {
                var spine = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spine.name = $"DorsalSpine_{i}";
                spine.transform.SetParent(torso.transform, false);
                spine.transform.localPosition = new Vector3(0f, 0.55f + i * 0.08f, -0.35f + i * 0.35f);
                spine.transform.localRotation = Quaternion.Euler(-25f - i * 10f, 0f, 0f);
                spine.transform.localScale = new Vector3(0.08f, 0.35f - i * 0.05f, 0.12f);
                SetMatAndStripCollider(spine, clawsMat);
            }

            // Bio-Luminescent Vein Strip
            var veinStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            veinStrip.name = "BioVein_Spine";
            veinStrip.transform.SetParent(torso.transform, false);
            veinStrip.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            veinStrip.transform.localScale = new Vector3(0.12f, 0.10f, 0.85f);
            SetMatAndStripCollider(veinStrip, veinMat);

            // Elongated Alien Head
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Alien_Head";
            head.transform.SetParent(parent, false);
            head.transform.localPosition = new Vector3(0f, 1.45f, 0.55f);
            head.transform.localScale = new Vector3(0.48f, 0.52f, 0.95f);
            SetMatAndStripCollider(head, chitinMat);
            headPart = head.transform;

            // Glowing Eyes Cluster
            var eyeL = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeL.name = "Eye_L";
            eyeL.transform.SetParent(head.transform, false);
            eyeL.transform.localPosition = new Vector3(0.35f, 0.20f, 0.35f);
            eyeL.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
            SetMatAndStripCollider(eyeL, eyesMat);

            var eyeR = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeR.name = "Eye_R";
            eyeR.transform.SetParent(head.transform, false);
            eyeR.transform.localPosition = new Vector3(-0.35f, 0.20f, 0.35f);
            eyeR.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
            SetMatAndStripCollider(eyeR, eyesMat);

            // Gaping Mandibles
            var mandL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mandL.name = "Mandible_L";
            mandL.transform.SetParent(head.transform, false);
            mandL.transform.localPosition = new Vector3(0.38f, -0.22f, 0.45f);
            mandL.transform.localRotation = Quaternion.Euler(15f, -20f, 0f);
            mandL.transform.localScale = new Vector3(0.14f, 0.18f, 0.42f);
            SetMatAndStripCollider(mandL, clawsMat);

            var mandR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mandR.name = "Mandible_R";
            mandR.transform.SetParent(head.transform, false);
            mandR.transform.localPosition = new Vector3(-0.38f, -0.22f, 0.45f);
            mandR.transform.localRotation = Quaternion.Euler(15f, 20f, 0f);
            mandR.transform.localScale = new Vector3(0.14f, 0.18f, 0.42f);
            SetMatAndStripCollider(mandR, clawsMat);

            // Raptor Scythe Arms
            var scytheL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            scytheL.name = "Scythe_L";
            scytheL.transform.SetParent(parent, false);
            scytheL.transform.localPosition = new Vector3(-0.48f, 1.35f, 0.45f);
            scytheL.transform.localRotation = Quaternion.Euler(35f, -15f, -25f);
            scytheL.transform.localScale = new Vector3(0.10f, 0.25f, 0.65f);
            SetMatAndStripCollider(scytheL, clawsMat);
            leftScythePart = scytheL.transform;

            var scytheR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            scytheR.name = "Scythe_R";
            scytheR.transform.SetParent(parent, false);
            scytheR.transform.localPosition = new Vector3(0.48f, 1.35f, 0.45f);
            scytheR.transform.localRotation = Quaternion.Euler(35f, 15f, 25f);
            scytheR.transform.localScale = new Vector3(0.10f, 0.25f, 0.65f);
            SetMatAndStripCollider(scytheR, clawsMat);
            rightScythePart = scytheR.transform;

            // 4 Segmented Walking Legs
            legParts = new Transform[4];
            var legPositions = new[]
            {
                new Vector3(-0.45f, 0.75f, 0.25f),
                new Vector3(0.45f, 0.75f, 0.25f),
                new Vector3(-0.48f, 0.65f, -0.35f),
                new Vector3(0.48f, 0.65f, -0.35f)
            };

            for (var i = 0; i < 4; i++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = $"Leg_{i}";
                leg.transform.SetParent(parent, false);
                leg.transform.localPosition = legPositions[i];
                leg.transform.localScale = new Vector3(0.16f, 0.85f, 0.16f);
                SetMatAndStripCollider(leg, chitinMat);
                legParts[i] = leg.transform;
            }

            // Tail
            var tail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tail.name = "Alien_Tail";
            tail.transform.SetParent(parent, false);
            tail.transform.localPosition = new Vector3(0f, 0.80f, -0.95f);
            tail.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            tail.transform.localScale = new Vector3(0.18f, 0.65f, 0.18f);
            SetMatAndStripCollider(tail, chitinMat);
            tailPart = tail.transform;
        }

        private void BuildRavagerHierarchy(Transform parent)
        {
            // Massive Armored Torso
            var torso = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            torso.name = "Ravager_Torso";
            torso.transform.SetParent(parent, false);
            torso.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            torso.transform.localScale = new Vector3(1.1f, 1.0f, 1.4f);
            SetMatAndStripCollider(torso, chitinMat);

            // Spiked Heavy Shoulders
            for (var sign = -1; sign <= 1; sign += 2)
            {
                var shoulder = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shoulder.name = sign < 0 ? "Shoulder_L" : "Shoulder_R";
                shoulder.transform.SetParent(torso.transform, false);
                shoulder.transform.localPosition = new Vector3(sign * 0.62f, 0.35f, 0.1f);
                shoulder.transform.localRotation = Quaternion.Euler(0f, 0f, sign * 25f);
                shoulder.transform.localScale = new Vector3(0.35f, 0.45f, 0.55f);
                SetMatAndStripCollider(shoulder, clawsMat);
            }

            // Massive Armored Shield Head
            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Ravager_HeadShield";
            head.transform.SetParent(parent, false);
            head.transform.localPosition = new Vector3(0f, 1.55f, 0.65f);
            head.transform.localScale = new Vector3(0.85f, 0.55f, 0.75f);
            SetMatAndStripCollider(head, chitinMat);
            headPart = head.transform;

            // Quad Glowing Eyes
            for (var i = 0; i < 4; i++)
            {
                var sign = (i % 2 == 0) ? -1 : 1;
                var row = i < 2 ? 0.15f : -0.1f;
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = $"Eye_{i}";
                eye.transform.SetParent(head.transform, false);
                eye.transform.localPosition = new Vector3(sign * 0.32f, row, 0.45f);
                eye.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
                SetMatAndStripCollider(eye, eyesMat);
            }

            // Heavy Crusher Pincer Arms
            var pincerL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pincerL.name = "Pincer_L";
            pincerL.transform.SetParent(parent, false);
            pincerL.transform.localPosition = new Vector3(-0.75f, 1.15f, 0.65f);
            pincerL.transform.localRotation = Quaternion.Euler(20f, -10f, -15f);
            pincerL.transform.localScale = new Vector3(0.26f, 0.35f, 0.70f);
            SetMatAndStripCollider(pincerL, clawsMat);
            leftScythePart = pincerL.transform;

            var pincerR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pincerR.name = "Pincer_R";
            pincerR.transform.SetParent(parent, false);
            pincerR.transform.localPosition = new Vector3(0.75f, 1.15f, 0.65f);
            pincerR.transform.localRotation = Quaternion.Euler(20f, 10f, 15f);
            pincerR.transform.localScale = new Vector3(0.26f, 0.35f, 0.70f);
            SetMatAndStripCollider(pincerR, clawsMat);
            rightScythePart = pincerR.transform;

            // 4 Thick Pillar Legs
            legParts = new Transform[4];
            var legPos = new[]
            {
                new Vector3(-0.55f, 0.65f, 0.35f),
                new Vector3(0.55f, 0.65f, 0.35f),
                new Vector3(-0.60f, 0.60f, -0.45f),
                new Vector3(0.60f, 0.60f, -0.45f)
            };
            for (var i = 0; i < 4; i++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leg.name = $"PillarLeg_{i}";
                leg.transform.SetParent(parent, false);
                leg.transform.localPosition = legPos[i];
                leg.transform.localScale = new Vector3(0.32f, 0.65f, 0.32f);
                SetMatAndStripCollider(leg, chitinMat);
                legParts[i] = leg.transform;
            }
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

        private void Update()
        {
            if (isDead) return;

            animTime += Time.deltaTime;
            AnimateLimbMotions();
            HandleHitFlash();
        }

        private void AnimateLimbMotions()
        {
            var isMoving = alien != null && alien.IsMoving;
            var isAttacking = alien != null && alien.IsAttacking;

            var strideFreq = isMoving ? 10f : 2.5f;
            var swingAngle = isMoving ? 35f : 6f;

            if (legParts != null)
            {
                for (var i = 0; i < legParts.Length; i++)
                {
                    if (legParts[i] == null) continue;
                    var phase = (i % 2 == 0) ? 0f : Mathf.PI;
                    var rot = Mathf.Sin(animTime * strideFreq + phase) * swingAngle;
                    legParts[i].localRotation = Quaternion.Euler(rot, 0f, 0f);
                }
            }

            // Head breathing / tracking
            if (headPart != null)
            {
                var headBob = Mathf.Sin(animTime * 3f) * 4f;
                headPart.localRotation = Quaternion.Euler(headBob, 0f, 0f);
            }

            // Scythe / Pincer striking animation
            if (leftScythePart != null && rightScythePart != null)
            {
                if (isAttacking)
                {
                    var strike = Mathf.Sin(animTime * 18f) * 45f;
                    leftScythePart.localRotation = Quaternion.Euler(strike + 20f, -15f, -15f);
                    rightScythePart.localRotation = Quaternion.Euler(strike + 20f, 15f, 15f);
                }
                else
                {
                    var readySway = Mathf.Sin(animTime * 4f) * 8f;
                    leftScythePart.localRotation = Quaternion.Euler(readySway + 25f, -15f, -15f);
                    rightScythePart.localRotation = Quaternion.Euler(-readySway + 25f, 15f, 15f);
                }
            }

            if (tailPart != null)
            {
                var tailSway = Mathf.Sin(animTime * 5f) * 15f;
                tailPart.localRotation = Quaternion.Euler(45f, tailSway, 0f);
            }
        }

        public void TriggerHitFlash()
        {
            hitFlashTimer = 0.18f;
        }

        private void HandleHitFlash()
        {
            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= Time.deltaTime;
                // Emits bright bio-damage reaction
                if (visualRoot != null)
                {
                    visualRoot.localPosition = new Vector3(Random.Range(-0.04f, 0.04f), 0f, Random.Range(-0.04f, 0.04f));
                }
            }
            else if (visualRoot != null)
            {
                visualRoot.localPosition = Vector3.zero;
            }
        }

        public void TriggerDeath()
        {
            if (isDead) return;
            isDead = true;

            if (visualRoot != null)
            {
                visualRoot.localPosition = new Vector3(0f, -0.4f, 0f);
                visualRoot.localRotation = Quaternion.Euler(75f, 20f, 0f);
            }
        }
    }
}
