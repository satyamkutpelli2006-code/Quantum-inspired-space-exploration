using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuantumVerse.Gameplay
{
    [RequireComponent(typeof(FirstPersonExplorer), typeof(PlayerSurvival))]
    public sealed class AstronautVisualController : MonoBehaviour
    {
        [Header("Procedural Animation Tuning")]
        [SerializeField] private float walkFrequency = 9.2f;
        [SerializeField] private float runFrequency = 14.5f;
        [SerializeField] private float walkStrideAngle = 32f;
        [SerializeField] private float runStrideAngle = 48f;
        [SerializeField] private float spineAimWeight = 0.65f;

        [Header("Personalized Avatar Settings")]
        [SerializeField] private bool helmetEquipped = true;

        private FirstPersonExplorer explorer;
        private PlayerSurvival survival;
        private PlayerWeapon weapon;
        private CharacterController characterController;

        // Visual Hierarchy Root
        private Transform visualRoot;
        private Transform rightHandSocket;

        // Skeletal Articulated Joints
        private Transform spinePelvis;
        private Transform spineChest;
        private Transform neckJoint;
        private Transform headGroup;
        private Transform helmetGroup;
        private Transform visorGroup;

        private Transform hipL;
        private Transform kneeL;
        private Transform hipR;
        private Transform kneeR;

        private Transform shoulderL;
        private Transform elbowL;
        private Transform shoulderR;
        private Transform elbowR;
        private Transform gloveR;

        // Telemetry lights
        private Light helmetHeadlight;
        private Transform chestConsoleLED;

        private float walkCycle;
        private float recoilIntensity;
        private bool isDeadPoseApplied;

        public Transform RightHandSocket => rightHandSocket != null ? rightHandSocket : (visualRoot != null ? visualRoot : transform);
        public bool IsHelmetEquipped => helmetEquipped;

        public void EnableChampionGoldenAura()
        {
            if (visualRoot == null) return;
            var light = visualRoot.GetComponent<Light>();
            if (light == null) light = visualRoot.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.85f, 0.25f);
            light.range = 8.0f;
            light.intensity = 2.5f;
        }

        private void Awake()
        {
            explorer = GetComponent<FirstPersonExplorer>();
            survival = GetComponent<PlayerSurvival>();
            weapon = GetComponent<PlayerWeapon>();
            characterController = GetComponent<CharacterController>();

            EnsureVisualSetup();
        }

        public void EnsureVisualSetup()
        {
            if (visualRoot == null)
            {
                var existingRoot = transform.Find("AstronautVisual");
                if (existingRoot != null)
                {
                    visualRoot = existingRoot;
                }
                else
                {
                    var rootObj = new GameObject("AstronautVisual");
                    rootObj.transform.SetParent(transform, false);
                    rootObj.transform.localPosition = Vector3.zero;
                    rootObj.transform.localRotation = Quaternion.identity;
                    visualRoot = rootObj.transform;
                }
            }

            // Clean up any old static or unrigged meshes
            var oldMesh = visualRoot.Find("Astronaut_Mesh");
            if (oldMesh != null)
            {
                DestroyImmediate(oldMesh.gameObject);
            }

            var existingRig = visualRoot.Find("Astronaut_ArticulatedRig");
            if (existingRig != null)
            {
                DestroyImmediate(existingRig.gameObject);
            }

            BuildArticulatedHumanAstronaut();
            ApplyHelmetState();
        }

        private void BuildArticulatedHumanAstronaut()
        {
            var rigRoot = new GameObject("Astronaut_ArticulatedRig");
            rigRoot.transform.SetParent(visualRoot, false);
            rigRoot.transform.localPosition = Vector3.zero;
            rigRoot.transform.localRotation = Quaternion.identity;

            // Load materials with safe fallback
            var skinMat = GetOrCreateMaterial("AstronautSkin", new Color(0.83f, 0.61f, 0.48f), 0.05f, 0.35f);
            var hairMat = GetOrCreateMaterial("AstronautHair", new Color(0.12f, 0.09f, 0.07f), 0.1f, 0.25f);
            var eyesMat = GetOrCreateMaterial("AstronautEyes", new Color(0.15f, 0.18f, 0.22f), 0.3f, 0.9f);
            var suitMat = GetOrCreateMaterial("AstronautSuit", new Color(0.88f, 0.90f, 0.94f), 0.15f, 0.65f);
            var darkMat = GetOrCreateMaterial("AstronautDarkArmor", new Color(0.12f, 0.14f, 0.18f), 0.6f, 0.5f);
            var visorMat = GetOrCreateMaterial("AstronautVisor", new Color(0.95f, 0.75f, 0.15f), 0.95f, 0.92f, true, new Color(0.95f, 0.70f, 0.10f) * 0.4f);
            var glowMat = GetOrCreateMaterial("AstronautGlow", new Color(0.1f, 0.95f, 1.0f), 0.1f, 0.8f, true, new Color(0.1f, 0.9f, 1.0f) * 3f);
            var tankMat = GetOrCreateMaterial("AstronautTank", new Color(0.82f, 0.85f, 0.90f), 0.85f, 0.8f);

            // =========================================================================
            // 1. SPINE & PELVIS
            // =========================================================================
            var pelvisObj = new GameObject("Spine_Pelvis");
            pelvisObj.transform.SetParent(rigRoot.transform, false);
            pelvisObj.transform.localPosition = new Vector3(0f, 0.82f, 0f);
            spinePelvis = pelvisObj.transform;

            // Pelvis Armor / Belt
            var belt = CreateBox("Suit_Belt", pelvisObj.transform, Vector3.zero, new Vector3(0.48f, 0.12f, 0.30f), darkMat);
            var buckle = CreateBox("Suit_Buckle", pelvisObj.transform, new Vector3(0f, 0f, 0.16f), new Vector3(0.14f, 0.08f, 0.03f), tankMat);

            // =========================================================================
            // 2. LOWER BODY (LEGS & BOOTS) - WITH HIP & KNEE PIVOTS
            // =========================================================================
            // Left Leg
            var hipLObj = new GameObject("Hip_L");
            hipLObj.transform.SetParent(pelvisObj.transform, false);
            hipLObj.transform.localPosition = new Vector3(-0.16f, -0.04f, 0f);
            hipL = hipLObj.transform;

            var thighL = CreateCylinder("Thigh_L", hipL, new Vector3(0f, -0.19f, 0f), new Vector3(0.22f, 0.19f, 0.22f), suitMat);
            var thighArmorL = CreateBox("ThighPad_L", hipL, new Vector3(0f, -0.15f, 0.11f), new Vector3(0.16f, 0.18f, 0.05f), darkMat);

            var kneeLObj = new GameObject("Knee_L");
            kneeLObj.transform.SetParent(hipL, false);
            kneeLObj.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            kneeL = kneeLObj.transform;

            var kneeCapL = CreateBox("KneeCap_L", kneeL, new Vector3(0f, 0f, 0.11f), new Vector3(0.15f, 0.12f, 0.06f), darkMat);
            var calfL = CreateCylinder("Calf_L", kneeL, new Vector3(0f, -0.18f, 0f), new Vector3(0.21f, 0.18f, 0.21f), suitMat);
            var bootL = CreateBox("Boot_L", kneeL, new Vector3(0f, -0.36f, 0.04f), new Vector3(0.22f, 0.14f, 0.34f), darkMat);

            // Right Leg
            var hipRObj = new GameObject("Hip_R");
            hipRObj.transform.SetParent(pelvisObj.transform, false);
            hipRObj.transform.localPosition = new Vector3(0.16f, -0.04f, 0f);
            hipR = hipRObj.transform;

            var thighR = CreateCylinder("Thigh_R", hipR, new Vector3(0f, -0.19f, 0f), new Vector3(0.22f, 0.19f, 0.22f), suitMat);
            var thighArmorR = CreateBox("ThighPad_R", hipR, new Vector3(0f, -0.15f, 0.11f), new Vector3(0.16f, 0.18f, 0.05f), darkMat);

            var kneeRObj = new GameObject("Knee_R");
            kneeRObj.transform.SetParent(hipR, false);
            kneeRObj.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            kneeR = kneeRObj.transform;

            var kneeCapR = CreateBox("KneeCap_R", kneeR, new Vector3(0f, 0f, 0.11f), new Vector3(0.15f, 0.12f, 0.06f), darkMat);
            var calfR = CreateCylinder("Calf_R", kneeR, new Vector3(0f, -0.18f, 0f), new Vector3(0.21f, 0.18f, 0.21f), suitMat);
            var bootR = CreateBox("Boot_R", kneeR, new Vector3(0f, -0.36f, 0.04f), new Vector3(0.22f, 0.14f, 0.34f), darkMat);

            // =========================================================================
            // 3. UPPER BODY (CHEST, BACKPACK, PLSS, OXYGEN TANKS)
            // =========================================================================
            var chestObj = new GameObject("Spine_Chest");
            chestObj.transform.SetParent(pelvisObj.transform, false);
            chestObj.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            spineChest = chestObj.transform;

            // Torso Suit Plating
            var chestPlate = CreateBox("Suit_Chest", spineChest, new Vector3(0f, 0.16f, 0.02f), new Vector3(0.52f, 0.38f, 0.32f), suitMat);
            var ribArmorL = CreateBox("Armor_Rib_L", spineChest, new Vector3(-0.25f, 0.14f, 0.02f), new Vector3(0.06f, 0.28f, 0.26f), darkMat);
            var ribArmorR = CreateBox("Armor_Rib_R", spineChest, new Vector3(0.25f, 0.14f, 0.02f), new Vector3(0.06f, 0.28f, 0.26f), darkMat);

            // Glowing LED Telemetry Console
            var consoleObj = CreateBox("Chest_Console", spineChest, new Vector3(0f, 0.20f, 0.19f), new Vector3(0.24f, 0.18f, 0.04f), darkMat);
            var ledDisplay = CreateBox("LED_Display", consoleObj.transform, new Vector3(0f, 0.02f, 0.025f), new Vector3(0.18f, 0.10f, 0.02f), glowMat);
            chestConsoleLED = ledDisplay.transform;

            // PLSS Backpack (Portable Life Support System)
            var backpack = CreateBox("PLSS_Backpack", spineChest, new Vector3(0f, 0.22f, -0.26f), new Vector3(0.48f, 0.52f, 0.22f), darkMat);

            // Dual Oxygen Cylinders
            var tankL = CreateCylinder("OxygenTank_L", backpack.transform, new Vector3(-0.13f, 0f, -0.12f), new Vector3(0.14f, 0.22f, 0.14f), tankMat);
            var tankR = CreateCylinder("OxygenTank_R", backpack.transform, new Vector3(0.13f, 0f, -0.12f), new Vector3(0.14f, 0.22f, 0.14f), tankMat);

            // Life Support Hoses wrapping over shoulders
            CreateCylinder("Hose_L", spineChest, new Vector3(-0.16f, 0.36f, -0.06f), new Vector3(0.05f, 0.12f, 0.05f), darkMat);
            CreateCylinder("Hose_R", spineChest, new Vector3(0.16f, 0.36f, -0.06f), new Vector3(0.05f, 0.12f, 0.05f), darkMat);

            // =========================================================================
            // 4. NECK & HEAD (PERSONALIZED HUMAN AVATAR + TOGGLEABLE HELMET)
            // =========================================================================
            var neckObj = new GameObject("Neck");
            neckObj.transform.SetParent(spineChest, false);
            neckObj.transform.localPosition = new Vector3(0f, 0.38f, 0.02f);
            neckJoint = neckObj.transform;

            var neckMesh = CreateCylinder("Neck_Seal", neckJoint, Vector3.zero, new Vector3(0.20f, 0.08f, 0.20f), darkMat);

            // A. Human Head Group (Personalized Face matching reference photograph)
            var headObj = new GameObject("HumanHead_Personalized");
            headObj.transform.SetParent(neckJoint, false);
            headObj.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            headGroup = headObj.transform;

            // Cranium & Face
            var cranium = CreateSphere("Head_Cranium", headGroup, Vector3.zero, new Vector3(0.32f, 0.38f, 0.34f), skinMat);
            var jawline = CreateBox("Face_Jaw", headGroup, new Vector3(0f, -0.10f, 0.07f), new Vector3(0.22f, 0.12f, 0.20f), skinMat);
            var chin = CreateBox("Face_Chin", headGroup, new Vector3(0f, -0.15f, 0.12f), new Vector3(0.10f, 0.08f, 0.10f), skinMat);
            var nose = CreateBox("Face_Nose", headGroup, new Vector3(0f, -0.01f, 0.18f), new Vector3(0.045f, 0.09f, 0.06f), skinMat);
            var mouth = CreateBox("Face_Lips", headGroup, new Vector3(0f, -0.08f, 0.16f), new Vector3(0.085f, 0.025f, 0.02f), skinMat);

            // Realistic Human Eyes
            var eyeL = CreateSphere("Eye_L", headGroup, new Vector3(-0.065f, 0.035f, 0.155f), Vector3.one * 0.045f, eyesMat);
            var eyeR = CreateSphere("Eye_R", headGroup, new Vector3(0.065f, 0.035f, 0.155f), Vector3.one * 0.045f, eyesMat);
            var browL = CreateBox("Eyebrow_L", headGroup, new Vector3(-0.065f, 0.075f, 0.165f), new Vector3(0.07f, 0.02f, 0.02f), hairMat);
            var browR = CreateBox("Eyebrow_R", headGroup, new Vector3(0.065f, 0.075f, 0.165f), new Vector3(0.07f, 0.02f, 0.02f), hairMat);

            // Ears
            CreateBox("Ear_L", headGroup, new Vector3(-0.165f, 0.01f, 0.01f), new Vector3(0.025f, 0.07f, 0.045f), skinMat);
            CreateBox("Ear_R", headGroup, new Vector3(0.165f, 0.01f, 0.01f), new Vector3(0.025f, 0.07f, 0.045f), skinMat);

            // Styled Human Hair (Matching modern astronaut reference haircut)
            var hairCrown = CreateSphere("Hair_TopVolume", headGroup, new Vector3(0f, 0.12f, -0.02f), new Vector3(0.35f, 0.22f, 0.36f), hairMat);
            var hairQuiff = CreateBox("Hair_SweptQuiff", headGroup, new Vector3(0f, 0.16f, 0.08f), new Vector3(0.24f, 0.07f, 0.16f), hairMat);
            var hairBack = CreateBox("Hair_BackTaper", headGroup, new Vector3(0f, 0.04f, -0.15f), new Vector3(0.28f, 0.18f, 0.06f), hairMat);
            var hairSideL = CreateBox("Hair_Side_L", headGroup, new Vector3(-0.16f, 0.08f, 0.02f), new Vector3(0.03f, 0.12f, 0.22f), hairMat);
            var hairSideR = CreateBox("Hair_Side_R", headGroup, new Vector3(0.16f, 0.08f, 0.02f), new Vector3(0.03f, 0.12f, 0.22f), hairMat);

            // B. Toggleable Helmet & Visor Dome
            var helmetObj = new GameObject("Helmet_Group");
            helmetObj.transform.SetParent(neckJoint, false);
            helmetObj.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            helmetGroup = helmetObj.transform;

            var helmetDome = CreateSphere("Astronaut_HelmetSuit", helmetGroup, Vector3.zero, new Vector3(0.56f, 0.58f, 0.56f), suitMat);
            var helmetRing = CreateCylinder("Helmet_CollarRing", helmetGroup, new Vector3(0f, -0.22f, 0f), new Vector3(0.48f, 0.08f, 0.48f), darkMat);
            var commsPod = CreateBox("Helmet_CommsPod", helmetGroup, new Vector3(0.28f, 0.02f, 0.04f), new Vector3(0.07f, 0.12f, 0.12f), darkMat);

            // Helmet Headlight
            var hlObj = new GameObject("Helmet_Headlight");
            hlObj.transform.SetParent(helmetGroup, false);
            hlObj.transform.localPosition = new Vector3(0.26f, 0.18f, 0.24f);
            helmetHeadlight = hlObj.AddComponent<Light>();
            helmetHeadlight.type = LightType.Spot;
            helmetHeadlight.range = 28f;
            helmetHeadlight.spotAngle = 48f;
            helmetHeadlight.color = new Color(0.95f, 0.98f, 1.0f);
            helmetHeadlight.intensity = 2.5f;

            // Reflective Golden Visor Dome
            var visorObj = new GameObject("Astronaut_Visor");
            visorObj.transform.SetParent(helmetGroup, false);
            visorObj.transform.localPosition = new Vector3(0f, 0.02f, 0.14f);
            visorGroup = visorObj.transform;

            var visorSphere = CreateSphere("Visor_Glass", visorGroup, Vector3.zero, new Vector3(0.44f, 0.36f, 0.32f), visorMat);

            // =========================================================================
            // 5. ARMS & WEAPON SOCKET (SHOULDER, ELBOW, FOREARM, GLOVE)
            // =========================================================================
            // Left Arm
            var shoulderLObj = new GameObject("Shoulder_L");
            shoulderLObj.transform.SetParent(spineChest, false);
            shoulderLObj.transform.localPosition = new Vector3(-0.30f, 0.28f, 0.02f);
            shoulderL = shoulderLObj.transform;

            var pauldronL = CreateSphere("Pauldron_L", shoulderL, Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), darkMat);
            var upperArmL = CreateCylinder("UpperArm_L", shoulderL, new Vector3(-0.04f, -0.15f, 0f), new Vector3(0.18f, 0.16f, 0.18f), suitMat);

            var elbowLObj = new GameObject("Elbow_L");
            elbowLObj.transform.SetParent(shoulderL, false);
            elbowLObj.transform.localPosition = new Vector3(-0.04f, -0.30f, 0f);
            elbowL = elbowLObj.transform;

            var elbowPadL = CreateBox("ElbowPad_L", elbowL, new Vector3(0f, 0f, -0.08f), new Vector3(0.14f, 0.12f, 0.05f), darkMat);
            var forearmL = CreateCylinder("Forearm_L", elbowL, new Vector3(0f, -0.14f, 0.04f), new Vector3(0.17f, 0.16f, 0.17f), suitMat);
            var gloveL = CreateBox("Glove_L", elbowL, new Vector3(0f, -0.30f, 0.08f), new Vector3(0.14f, 0.12f, 0.18f), darkMat);

            // Right Arm (Armed Hand holding active weapon)
            var shoulderRObj = new GameObject("Shoulder_R");
            shoulderRObj.transform.SetParent(spineChest, false);
            shoulderRObj.transform.localPosition = new Vector3(0.30f, 0.28f, 0.02f);
            shoulderR = shoulderRObj.transform;

            var pauldronR = CreateSphere("Pauldron_R", shoulderR, Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), darkMat);
            var upperArmR = CreateCylinder("UpperArm_R", shoulderR, new Vector3(0.04f, -0.15f, 0f), new Vector3(0.18f, 0.16f, 0.18f), suitMat);

            var elbowRObj = new GameObject("Elbow_R");
            elbowRObj.transform.SetParent(shoulderR, false);
            elbowRObj.transform.localPosition = new Vector3(0.04f, -0.30f, 0f);
            elbowR = elbowRObj.transform;

            var elbowPadR = CreateBox("ElbowPad_R", elbowR, new Vector3(0f, 0f, -0.08f), new Vector3(0.14f, 0.12f, 0.05f), darkMat);
            var forearmR = CreateCylinder("Forearm_R", elbowR, new Vector3(0f, -0.14f, 0.04f), new Vector3(0.17f, 0.16f, 0.17f), suitMat);
            var gloveRMesh = CreateBox("Glove_R", elbowR, new Vector3(0f, -0.30f, 0.08f), new Vector3(0.14f, 0.12f, 0.18f), darkMat);
            gloveR = gloveRMesh.transform;

            // Weapon Socket in Right Hand!
            var socketObj = new GameObject("WeaponSocket_R");
            socketObj.transform.SetParent(elbowR, false);
            socketObj.transform.localPosition = new Vector3(0f, -0.28f, 0.18f);
            socketObj.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            rightHandSocket = socketObj.transform;

            Debug.Log("[QuantumVerse Avatar] Articulated humanoid astronaut rig generated with personalized facial structure.");
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            StripCollider(go);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            StripCollider(go);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateSphere(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            StripCollider(go);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void StripCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
        }

        private static Material GetOrCreateMaterial(string name, Color baseCol, float metallic, float smoothness, bool emission = false, Color? emissionCol = null)
        {
            var res = Resources.Load<Material>($"Materials/{name}") ?? Resources.Load<Material>(name);
            if (res != null) return res;

#if UNITY_EDITOR
            var guids = UnityEditor.AssetDatabase.FindAssets($"{name} t:Material");
            if (guids.Length > 0)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                var loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
                if (loaded != null) return loaded;
            }
#endif
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = name };
            mat.color = baseCol;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (emission && emissionCol.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionCol.Value);
            }
            return mat;
        }

        private void Update()
        {
            // Toggle helmet on/off with H key
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.hKey.wasPressedThisFrame)
            {
                ToggleHelmet();
            }
        }

        public void ToggleHelmet()
        {
            helmetEquipped = !helmetEquipped;
            ApplyHelmetState();
            Debug.Log($"[QuantumVerse Avatar] Helmet toggled: {(helmetEquipped ? "ON (Full EVA Suit & Gold Visor)" : "OFF (Human Face & Styled Hair Revealed)")}");
        }

        private void ApplyHelmetState()
        {
            if (helmetGroup != null)
            {
                helmetGroup.gameObject.SetActive(helmetEquipped);
            }
            if (headGroup != null)
            {
                headGroup.gameObject.SetActive(true); // Always active underneath so face appears immediately when helmet is off!
            }
        }

        private void LateUpdate()
        {
            if (visualRoot == null) return;

            if (survival != null && survival.IsDead)
            {
                ApplyDeathPose();
                return;
            }

            if (isDeadPoseApplied)
            {
                // Reset death pose upon revive
                isDeadPoseApplied = false;
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.identity;
            }

            AnimateHumanoidAvatar();
        }

        private void AnimateHumanoidAvatar()
        {
            var deltaTime = Time.deltaTime;
            var isMoving = explorer != null && explorer.IsMoving;
            var isRunning = explorer != null && explorer.IsRunning;
            var isGrounded = characterController == null || characterController.isGrounded;

            // Recoil decay
            recoilIntensity = Mathf.Max(0f, recoilIntensity - deltaTime * 6.5f);

            // Frequency
            var freq = isRunning ? runFrequency : walkFrequency;
            if (isMoving && isGrounded)
            {
                walkCycle += deltaTime * freq;
            }
            else
            {
                walkCycle += deltaTime * 2.2f; // Idle breathing
            }

            // Pelvis breathing & walk bounce
            var breathBob = Mathf.Sin(walkCycle * 0.8f) * 0.015f;
            var walkBob = (isMoving && isGrounded) ? Mathf.Abs(Mathf.Sin(walkCycle)) * (isRunning ? 0.055f : 0.035f) : 0f;
            visualRoot.localPosition = new Vector3(0f, breathBob - walkBob, -recoilIntensity * 0.06f);

            // Camera pitch aiming
            var pitch = explorer != null ? explorer.CameraPitch : 0f;
            var spinePitch = Mathf.Clamp(pitch * spineAimWeight, -40f, 40f);

            // Upper body spine aim
            if (spineChest != null)
            {
                spineChest.localRotation = Quaternion.Euler(spinePitch - recoilIntensity * 5f, 0f, 0f);
            }

            // Head aim
            if (neckJoint != null)
            {
                neckJoint.localRotation = Quaternion.Euler(pitch * 0.35f, 0f, 0f);
            }

            // Legs Locomotion
            if (!isGrounded)
            {
                // Airborne jumping tuck pose
                if (hipL != null) hipL.localRotation = Quaternion.Euler(-24f, 0f, 0f);
                if (kneeL != null) kneeL.localRotation = Quaternion.Euler(32f, 0f, 0f);

                if (hipR != null) hipR.localRotation = Quaternion.Euler(18f, 0f, 0f);
                if (kneeR != null) kneeR.localRotation = Quaternion.Euler(20f, 0f, 0f);

                // Arms spread for low-gravity balance
                if (shoulderL != null) shoulderL.localRotation = Quaternion.Euler(-30f, -15f, -12f);
                if (shoulderR != null) shoulderR.localRotation = Quaternion.Euler(-25f - recoilIntensity * 15f, 10f, 10f);
            }
            else if (isMoving)
            {
                var stride = isRunning ? runStrideAngle : walkStrideAngle;
                var swing = Mathf.Sin(walkCycle) * stride;

                // Left Leg: Thigh swings forward/backward, Knee flexes on backswing
                if (hipL != null)
                {
                    hipL.localRotation = Quaternion.Euler(swing, 0f, 0f);
                }
                if (kneeL != null)
                {
                    var kneeBend = swing < 0f ? Mathf.Abs(swing) * 0.85f : 5f;
                    kneeL.localRotation = Quaternion.Euler(kneeBend, 0f, 0f);
                }

                // Right Leg: Counter-phase
                if (hipR != null)
                {
                    hipR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                }
                if (kneeR != null)
                {
                    var kneeBend = swing > 0f ? Mathf.Abs(swing) * 0.85f : 5f;
                    kneeR.localRotation = Quaternion.Euler(kneeBend, 0f, 0f);
                }

                // Left Arm: Swings in counter-balance
                if (shoulderL != null)
                {
                    shoulderL.localRotation = Quaternion.Euler(-swing * 0.75f, 0f, -5f);
                }
                if (elbowL != null)
                {
                    elbowL.localRotation = Quaternion.Euler(20f + Mathf.Abs(swing) * 0.3f, 0f, 0f);
                }

                // Right Arm: Dynamic Weapon Grip & Aim
                AimArmedRightArm(isMoving, isRunning);
            }
            else
            {
                // Idle Stance
                if (hipL != null) hipL.localRotation = Quaternion.identity;
                if (kneeL != null) kneeL.localRotation = Quaternion.identity;
                if (hipR != null) hipR.localRotation = Quaternion.identity;
                if (kneeR != null) kneeR.localRotation = Quaternion.identity;

                if (shoulderL != null)
                {
                    shoulderL.localRotation = Quaternion.Euler(Mathf.Sin(walkCycle) * 3f, 0f, -5f);
                }
                if (elbowL != null)
                {
                    elbowL.localRotation = Quaternion.Euler(15f, 0f, 0f);
                }

                AimArmedRightArm(false, false);
            }
        }

        private void AimArmedRightArm(bool isMoving, bool isRunning)
        {
            if (shoulderR == null || elbowR == null) return;

            var curWeaponType = weapon != null ? weapon.CurrentType : PlayerWeapon.WeaponType.StandardEnergyGun;

            // Tailor posture to equipped weapon type!
            switch (curWeaponType)
            {
                case PlayerWeapon.WeaponType.StandardEnergyGun:
                    // One-handed pistol ready aim
                    shoulderR.localRotation = Quaternion.Euler(-65f - recoilIntensity * 22f, 5f, 0f);
                    elbowR.localRotation = Quaternion.Euler(18f - recoilIntensity * 12f, 0f, 0f);
                    break;

                case PlayerWeapon.WeaponType.AssaultRifle:
                    // Two-handed pulse rifle stance
                    shoulderR.localRotation = Quaternion.Euler(-75f - recoilIntensity * 18f, -12f, 5f);
                    elbowR.localRotation = Quaternion.Euler(45f - recoilIntensity * 8f, 0f, 0f);
                    if (shoulderL != null) shoulderL.localRotation = Quaternion.Euler(-55f, 25f, -15f);
                    if (elbowL != null) elbowL.localRotation = Quaternion.Euler(65f, 0f, 0f);
                    break;

                case PlayerWeapon.WeaponType.HeavyMachineGun:
                    // Low braced hip carry
                    shoulderR.localRotation = Quaternion.Euler(-35f - recoilIntensity * 15f, -8f, 0f);
                    elbowR.localRotation = Quaternion.Euler(55f - recoilIntensity * 10f, 0f, 0f);
                    if (shoulderL != null) shoulderL.localRotation = Quaternion.Euler(-28f, 22f, 0f);
                    if (elbowL != null) elbowL.localRotation = Quaternion.Euler(60f, 0f, 0f);
                    break;

                case PlayerWeapon.WeaponType.RocketLauncher:
                    // Shoulder-mounted launcher aim
                    shoulderR.localRotation = Quaternion.Euler(-85f - recoilIntensity * 30f, 0f, 0f);
                    elbowR.localRotation = Quaternion.Euler(30f - recoilIntensity * 15f, 0f, 0f);
                    if (shoulderL != null) shoulderL.localRotation = Quaternion.Euler(-60f, 20f, -10f);
                    if (elbowL != null) elbowL.localRotation = Quaternion.Euler(50f, 0f, 0f);
                    break;

                case PlayerWeapon.WeaponType.GrenadeLauncher:
                    // Cradled grenade launcher
                    shoulderR.localRotation = Quaternion.Euler(-55f - recoilIntensity * 20f, -10f, 0f);
                    elbowR.localRotation = Quaternion.Euler(45f - recoilIntensity * 10f, 0f, 0f);
                    if (shoulderL != null) shoulderL.localRotation = Quaternion.Euler(-42f, 18f, -10f);
                    if (elbowL != null) elbowL.localRotation = Quaternion.Euler(55f, 0f, 0f);
                    break;

                case PlayerWeapon.WeaponType.HandGrenade:
                    // Cocked throwing hand
                    shoulderR.localRotation = Quaternion.Euler(-40f + Mathf.Sin(walkCycle) * 8f, 15f, 15f);
                    elbowR.localRotation = Quaternion.Euler(75f, 0f, 0f);
                    break;
            }
        }

        public void TriggerFireRecoil(float strength = 1.0f)
        {
            recoilIntensity = Mathf.Clamp01(recoilIntensity + strength * 0.9f);
        }

        private void ApplyDeathPose()
        {
            if (isDeadPoseApplied) return;
            isDeadPoseApplied = true;

            visualRoot.localPosition = new Vector3(0f, -0.45f, -0.45f);
            visualRoot.localRotation = Quaternion.Euler(-80f, 20f, 35f);

            if (hipL != null) hipL.localRotation = Quaternion.Euler(25f, -15f, 0f);
            if (hipR != null) hipR.localRotation = Quaternion.Euler(-10f, 20f, 0f);
            if (shoulderL != null) shoulderL.localRotation = Quaternion.Euler(45f, -30f, 0f);
            if (shoulderR != null) shoulderR.localRotation = Quaternion.Euler(20f, 40f, 0f);
        }
    }
}
