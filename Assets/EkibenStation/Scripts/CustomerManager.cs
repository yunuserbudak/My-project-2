using System;
using System.Collections;
using UnityEngine;

namespace EkibenStation
{
    public class CustomerManager : MonoBehaviour
    {
        public static CustomerManager Instance { get; private set; }

        public TravelerCustomer CurrentCustomer { get; private set; }

        public Action<TravelerCustomer> OnCustomerArrived;
        public Action<TravelerCustomer, bool, int> OnCustomerServed;
        public Action<TravelerCustomer> OnCustomerMissedTrain;

        private GameObject customerModel;
        private TravelerAnimator currentAnimator;
        private TravelerRig currentRig;
        private GameObject heldBentoVisual;
        private bool isSpawning = false;
        private bool ensuredFirstStarter = false;

        private Material matCoat;
        private Material matSkin;
        private Material matBlush;
        private Material matHair;
        private Material matSilverHair;
        private Material matLuggage;
        private Material matGold;
        private Material matWhite;
        private Material matEyes;
        private Material matTrousers;

        private readonly Vector3 counterStandPos = new Vector3(-0.72f, 0f, -0.46f);

        private void Awake()
        {
            Instance = this;
            BuildMaterials();
        }

        private void Update()
        {
            var gm = EkibenGameManager.Instance;
            bool shiftActive = gm == null || gm.currentState == GameShiftState.Playing;

            if (CurrentCustomer != null && !isSpawning && shiftActive)
            {
                CurrentCustomer.remainingTime -= Time.deltaTime;

                if (currentAnimator != null && CurrentCustomer.timeLimitSeconds > 0f)
                {
                    currentAnimator.urgency = 1f - Mathf.Clamp01(CurrentCustomer.remainingTime / CurrentCustomer.timeLimitSeconds);
                }

                if (CurrentCustomer.remainingTime <= 0f)
                {
                    HandleTrainDepartedWithoutBento();
                }
            }
        }

        private Material CreateLitMaterial(Color color, float smoothness = 0.25f, float metallic = 0.0f, float outlinePixels = 1.15f)
        {
            return StationSetup.CreatePixelMaterial(color, null, outlinePixels, 20f);
        }

        private void BuildMaterials()
        {
            matSkin = CreateLitMaterial(new Color(0.98f, 0.84f, 0.73f), 0.25f, 0f, 1.05f);
            matBlush = CreateLitMaterial(new Color(0.96f, 0.62f, 0.58f), 0.2f, 0f, 0f);
            matHair = CreateLitMaterial(new Color(0.14f, 0.11f, 0.10f), 0.35f, 0f, 1.05f);
            matSilverHair = CreateLitMaterial(new Color(0.76f, 0.77f, 0.80f), 0.35f, 0f, 1.05f);
            matCoat = CreateLitMaterial(new Color(0.20f, 0.30f, 0.45f), 0.32f, 0f, 1.15f);
            matLuggage = CreateLitMaterial(new Color(0.42f, 0.24f, 0.12f), 0.52f, 0f, 1.1f);
            matGold = CreateLitMaterial(new Color(0.94f, 0.78f, 0.22f), 0.88f, 0.75f, 0.65f);
            matWhite = CreateLitMaterial(new Color(0.96f, 0.96f, 0.95f), 0.25f, 0f, 0.55f);
            matEyes = CreateLitMaterial(new Color(0.06f, 0.06f, 0.08f), 0.9f, 0f, 0.55f);
            matTrousers = CreateLitMaterial(new Color(0.16f, 0.17f, 0.20f), 0.22f, 0f, 1.1f);
        }

        public Vector3 GetCustomerHandWorldPosition()
        {
            if (currentRig != null && currentRig.carryBentoAnchor != null)
                return currentRig.carryBentoAnchor.position;
            return counterStandPos + new Vector3(0f, 1.05f, 0.32f);
        }

        public void NotifyIngredientAdded()
        {
            if (currentAnimator != null && !isSpawning && currentAnimator.state == TravelerAnimState.Idle)
            {
                currentAnimator.PlayIngredientNod();
            }
        }

        public void SpawnNewCustomer(EkibenRecipe forceRecipe = null)
        {
            if (isSpawning) return;
            StartCoroutine(SpawnCustomerRoutine(forceRecipe));
        }

        private IEnumerator SpawnCustomerRoutine(EkibenRecipe forceRecipe)
        {
            isSpawning = true;

            if (customerModel != null)
            {
                Destroy(customerModel);
                customerModel = null;
                currentAnimator = null;
                currentRig = null;
                heldBentoVisual = null;
            }

            yield return new WaitForSeconds(0.35f);

            EkibenRecipe recipe = forceRecipe;
            if (recipe == null)
            {
                int rIdx = UnityEngine.Random.Range(0, EkibenDatabase.Recipes.Count);
                recipe = EkibenDatabase.Recipes[rIdx];
            }

            int nameIdx = UnityEngine.Random.Range(0, EkibenDatabase.TravelerNames.Length);
            string cName = EkibenDatabase.TravelerNames[nameIdx];
            string cTitle = EkibenDatabase.TravelerTitles[nameIdx];
            string cEmoji = EkibenDatabase.TravelerEmojis[nameIdx];

            int quoteIdx = UnityEngine.Random.Range(0, EkibenDatabase.TravelerQuotes.Length);
            int platform = UnityEngine.Random.Range(1, 4);
            string quote = EkibenDatabase.TravelerQuotes[quoteIdx].Replace("{platform}", platform.ToString());

            int day = EkibenGameManager.Instance != null ? EkibenGameManager.Instance.currentDay : 1;
            float difficulty = Mathf.Max(0.55f, 1f - 0.1f * (day - 1));
            float timeLimit = UnityEngine.Random.Range(55f, 75f) * difficulty;

            Color coatCol = PickPersonaCoatColor(cName);
            matCoat.color = coatCol;
            if (matCoat.HasProperty("_BaseColor")) matCoat.SetColor("_BaseColor", coatCol);

            CurrentCustomer = new TravelerCustomer
            {
                customerName = cName,
                customerTitle = cTitle,
                customerEmoji = cEmoji,
                quote = quote,
                recipe = recipe,
                timeLimitSeconds = timeLimit,
                remainingTime = timeLimit,
                trainLine = recipe.associatedTrain,
                destination = recipe.region,
                platformNumber = platform,
                travelerColor = coatCol
            };

            if (!ensuredFirstStarter)
            {
                ensuredFirstStarter = true;
                EkibenKitchenManager.Instance?.EnsureStarterPortionsForRecipe(recipe);
            }

            BuildArticulatedCustomerModel();

            Vector3 spawnPos = new Vector3(UnityEngine.Random.Range(0.4f, 2.2f), 0f, -2.5f);
            customerModel.transform.position = spawnPos;

            Vector3 walkDir = (counterStandPos - spawnPos).normalized;
            float walkYaw = Mathf.Atan2(walkDir.x, walkDir.z) * Mathf.Rad2Deg;
            customerModel.transform.rotation = Quaternion.Euler(0f, walkYaw, 0f);

            currentAnimator.SetState(TravelerAnimState.WalkingIn);

            float walkDuration = 0.85f;
            float elapsed = 0f;
            while (elapsed < walkDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / walkDuration));
                customerModel.transform.position = Vector3.Lerp(spawnPos, counterStandPos, t);

                // Smoothly turn to face the vendor (+Z, yaw 0) during last third of walk
                float turnT = Mathf.Clamp01((t - 0.65f) / 0.35f);
                float yaw = Mathf.LerpAngle(walkYaw, 0f, turnT);
                customerModel.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                yield return null;
            }

            customerModel.transform.position = counterStandPos;
            customerModel.transform.rotation = Quaternion.identity;
            isSpawning = false;

            currentAnimator.PlayGreeting();
            ProceduralAudio.Instance?.PlayStationChime();
            OnCustomerArrived?.Invoke(CurrentCustomer);
        }

        private Color PickPersonaCoatColor(string cName)
        {
            if (cName.Contains("Sato")) return new Color(0.11f, 0.16f, 0.30f);
            if (cName.Contains("Yuki")) return new Color(0.76f, 0.34f, 0.20f);
            if (cName.Contains("Tanaka")) return new Color(0.22f, 0.24f, 0.28f);
            if (cName.Contains("Chiyo")) return new Color(0.56f, 0.36f, 0.44f);
            if (cName.Contains("Kenji")) return new Color(0.13f, 0.17f, 0.32f);
            if (cName.Contains("Aiko")) return new Color(0.86f, 0.78f, 0.64f);
            if (cName.Contains("Mori")) return new Color(0.38f, 0.30f, 0.24f);
            return new Color(0.28f, 0.42f, 0.36f);
        }

        private GameObject CreateMeshChild(string name, Mesh mesh, Material mat, Transform parent, Vector3 localPos, Vector3 localRot, Vector3 localScale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localRot);
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private void BuildArticulatedCustomerModel()
        {
            string cName = CurrentCustomer.customerName;
            customerModel = new GameObject("Traveler_" + cName);
            customerModel.transform.SetParent(transform, false);

            var rig = new TravelerRig();

            // Hips pivot at y = 0.56m (total height ~1.50m so head + hat stay cleanly below top UI bar!)
            GameObject hipsObj = new GameObject("Hips");
            hipsObj.transform.SetParent(customerModel.transform, false);
            hipsObj.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            rig.hips = hipsObj.transform;

            // 1. Sculpted Lathe Torso (flared coat hem up to rounded shoulders)
            GameObject torsoPivot = new GameObject("Torso_Pivot");
            torsoPivot.transform.SetParent(rig.hips, false);
            torsoPivot.transform.localPosition = Vector3.zero;
            rig.torso = torsoPivot.transform;

            Mesh torsoMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
            {
                new Vector2(0.20f, -0.04f),
                new Vector2(0.19f, 0.10f),
                new Vector2(0.17f, 0.26f),
                new Vector2(0.21f, 0.43f),
                new Vector2(0.15f, 0.50f),
                new Vector2(0.06f, 0.52f)
            }, 18, true);
            CreateMeshChild("Torso_Mesh", torsoMesh, matCoat, rig.torso, Vector3.zero, Vector3.zero, new Vector3(1.08f, 1f, 0.72f));

            // Smooth neck
            Mesh neckMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
            {
                new Vector2(0.058f, 0f),
                new Vector2(0.052f, 0.08f)
            }, 14, true);
            CreateMeshChild("Neck", neckMesh, matSkin, rig.torso, new Vector3(0f, 0.49f, 0f), Vector3.zero, Vector3.one);

            // Crisp shirt collar & tie for suited/uniform personas
            if (!cName.Contains("Yuki") && !cName.Contains("Chiyo") && !cName.Contains("Aiko"))
            {
                Mesh collarMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.11f, 0.036f, 0.05f), 0.010f, 1);
                CreateMeshChild("Collar", collarMesh, matWhite, rig.torso, new Vector3(0f, 0.485f, 0.06f), new Vector3(14f, 0f, 0f), Vector3.one);

                Material matTie = CreateLitMaterial(cName.Contains("Sato") ? new Color(0.12f, 0.20f, 0.48f) : new Color(0.75f, 0.18f, 0.16f), 0.35f);
                Mesh tieMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.042f, 0.21f, 0.022f), 0.007f, 1);
                CreateMeshChild("Necktie", tieMesh, matTie, rig.torso, new Vector3(0f, 0.35f, 0.135f), new Vector3(-5f, 0f, 0f), Vector3.one);
            }
            else if (cName.Contains("Aiko"))
            {
                // Soft cream turtleneck trim
                Mesh turtleMesh = EkibenMeshGenerator.CreateTorusMesh(0.058f, 0.018f, 14, 6);
                CreateMeshChild("Cardigan_Neck", turtleMesh, matWhite, rig.torso, new Vector3(0f, 0.49f, 0f), Vector3.zero, Vector3.one);
            }

            // Brass buttons on coat front
            for (int b = 0; b < 3; b++)
            {
                GameObject btn = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                btn.name = "Button_" + b;
                btn.transform.SetParent(rig.torso, false);
                btn.transform.localPosition = new Vector3(0f, 0.22f - b * 0.10f, 0.142f);
                btn.transform.localScale = Vector3.one * 0.022f;
                btn.GetComponent<Renderer>().sharedMaterial = matGold;
            }

            // Carry Bento Anchor right in front of traveler's chest
            GameObject carryAnchor = new GameObject("Carry_Bento_Anchor");
            carryAnchor.transform.SetParent(rig.torso, false);
            carryAnchor.transform.localPosition = new Vector3(0f, 0.24f, 0.31f);
            rig.carryBentoAnchor = carryAnchor.transform;

            // 2. Sculpted Head & Expressive Face
            GameObject headPivot = new GameObject("Head_Pivot");
            headPivot.transform.SetParent(rig.torso, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            rig.head = headPivot.transform;

            GameObject headMesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            headMesh.name = "Head_Mesh";
            headMesh.transform.SetParent(rig.head, false);
            headMesh.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            headMesh.transform.localScale = new Vector3(0.28f, 0.30f, 0.28f);
            headMesh.GetComponent<Renderer>().sharedMaterial = matSkin;

            // Subtle rosy cheeks
            for (int c = -1; c <= 1; c += 2)
            {
                GameObject cheek = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cheek.name = "Cheek_" + c;
                cheek.transform.SetParent(rig.head, false);
                cheek.transform.localPosition = new Vector3(c * 0.082f, 0.115f, 0.112f);
                cheek.transform.localScale = new Vector3(0.052f, 0.026f, 0.020f);
                cheek.GetComponent<Renderer>().sharedMaterial = matBlush;
            }

            // Glossy eyes with white catchlight highlight
            for (int e = -1; e <= 1; e += 2)
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = e < 0 ? "Left_Eye" : "Right_Eye";
                eye.transform.SetParent(rig.head, false);
                eye.transform.localPosition = new Vector3(e * 0.058f, 0.155f, 0.128f);
                eye.transform.localScale = new Vector3(0.032f, 0.040f, 0.022f);
                eye.GetComponent<Renderer>().sharedMaterial = matEyes;

                GameObject glint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                glint.name = "Catchlight";
                glint.transform.SetParent(eye.transform, false);
                glint.transform.localPosition = new Vector3(0.22f, 0.25f, 0.42f);
                glint.transform.localScale = Vector3.one * 0.34f;
                glint.GetComponent<Renderer>().sharedMaterial = matWhite;

                if (e < 0) rig.leftEye = eye.transform;
                else rig.rightEye = eye.transform;

                // Articulated eyebrows
                Mesh browMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.048f, 0.012f, 0.016f), 0.004f, 1);
                GameObject brow = CreateMeshChild(e < 0 ? "Left_Brow" : "Right_Brow", browMesh, cName.Contains("Chiyo") ? matSilverHair : matHair, rig.head,
                    new Vector3(e * 0.058f, 0.195f, 0.125f), Vector3.zero, Vector3.one);
                if (e < 0) rig.leftBrow = brow.transform;
                else rig.rightBrow = brow.transform;
            }

            // Reactive mouth
            Mesh mouthMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.042f, 0.012f, 0.014f), 0.004f, 1);
            rig.mouth = CreateMeshChild("Mouth", mouthMesh, matEyes, rig.head, new Vector3(0f, 0.088f, 0.132f), Vector3.zero, Vector3.one).transform;

            // 3. Persona Hair, Headgear & Accessories
            BuildPersonaDetails(cName, rig);

            // 4. Articulated Tapered Arms (shoulder pivots at y = 0.43 on torso)
            Mesh armMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
            {
                new Vector2(0.042f, -0.34f),
                new Vector2(0.048f, -0.18f),
                new Vector2(0.056f, -0.02f),
                new Vector2(0.045f, 0.02f)
            }, 14, true);

            for (int a = -1; a <= 1; a += 2)
            {
                GameObject armPivot = new GameObject(a < 0 ? "Left_Arm_Pivot" : "Right_Arm_Pivot");
                armPivot.transform.SetParent(rig.torso, false);
                armPivot.transform.localPosition = new Vector3(a * 0.195f, 0.43f, 0f);
                CreateMeshChild("Sleeve", armMesh, matCoat, armPivot.transform, Vector3.zero, Vector3.zero, Vector3.one);

                // Rounded hand
                GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hand.name = "Hand";
                hand.transform.SetParent(armPivot.transform, false);
                hand.transform.localPosition = new Vector3(0f, -0.36f, 0f);
                hand.transform.localScale = new Vector3(0.068f, 0.072f, 0.068f);
                hand.GetComponent<Renderer>().sharedMaterial = matSkin;

                if (a < 0) rig.leftArm = armPivot.transform;
                else rig.rightArm = armPivot.transform;
            }

            // Watch on left wrist (visible when checking time)
            Mesh watchMesh = EkibenMeshGenerator.CreateTorusMesh(0.045f, 0.008f, 12, 6);
            CreateMeshChild("Wristwatch", watchMesh, matGold, rig.leftArm, new Vector3(0f, -0.31f, 0f), Vector3.zero, Vector3.one);

            // 5. Articulated Trouser Legs & Rounded Shoes (pivoted at hips)
            Mesh legMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
            {
                new Vector2(0.052f, -0.50f),
                new Vector2(0.065f, -0.24f),
                new Vector2(0.075f, 0.0f)
            }, 14, true);
            Mesh shoeMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.115f, 0.075f, 0.19f), 0.025f, 2);

            for (int l = -1; l <= 1; l += 2)
            {
                GameObject legPivot = new GameObject(l < 0 ? "Left_Leg_Pivot" : "Right_Leg_Pivot");
                legPivot.transform.SetParent(rig.hips, false);
                legPivot.transform.localPosition = new Vector3(l * 0.095f, 0f, 0f);
                CreateMeshChild("Trouser", legMesh, matTrousers, legPivot.transform, Vector3.zero, Vector3.zero, Vector3.one);
                CreateMeshChild("Shoe", shoeMesh, matEyes, legPivot.transform, new Vector3(0f, -0.525f, 0.035f), Vector3.zero, Vector3.one);

                if (l < 0) rig.leftLeg = legPivot.transform;
                else rig.rightLeg = legPivot.transform;
            }

            // 6. Attach & Initialize TravelerAnimator
            currentRig = rig;
            currentAnimator = customerModel.AddComponent<TravelerAnimator>();
            currentAnimator.Initialize(rig);
        }

        private void BuildPersonaDetails(string cName, TravelerRig rig)
        {
            if (cName.Contains("Sato"))
            {
                // Conductor peaked cap + gold badge + glossy visor + shoulder epaulets
                Mesh capCrown = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
                {
                    new Vector2(0.145f, 0f),
                    new Vector2(0.150f, 0.03f),
                    new Vector2(0.168f, 0.09f),
                    new Vector2(0.12f, 0.11f),
                    new Vector2(0.0f, 0.115f)
                }, 20, false);
                GameObject cap = CreateMeshChild("Conductor_Cap", capCrown, matCoat, rig.head, new Vector3(0f, 0.22f, 0.01f), new Vector3(-8f, 0f, 0f), Vector3.one);

                Mesh bandMesh = EkibenMeshGenerator.CreateTorusMesh(0.148f, 0.012f, 20, 6);
                CreateMeshChild("Cap_Gold_Band", bandMesh, matGold, cap.transform, new Vector3(0f, 0.015f, 0f), Vector3.zero, Vector3.one);

                Mesh badgeMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.05f, 0.045f, 0.02f), 0.008f, 1);
                CreateMeshChild("Cap_Badge", badgeMesh, matGold, cap.transform, new Vector3(0f, 0.055f, 0.155f), Vector3.zero, Vector3.one);

                Mesh visorMesh = EkibenMeshGenerator.CreateHalfMoonSliceMesh(0.14f, 0.014f, 14);
                CreateMeshChild("Cap_Visor", visorMesh, matEyes, cap.transform, new Vector3(0f, 0.005f, 0.06f), new Vector3(14f, 0f, 0f), Vector3.one);

                // Shoulder gold epaulets
                Mesh epMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.08f, 0.018f, 0.045f), 0.006f, 1);
                CreateMeshChild("Epaulet_L", epMesh, matGold, rig.torso, new Vector3(-0.18f, 0.47f, 0f), new Vector3(0f, 0f, 12f), Vector3.one);
                CreateMeshChild("Epaulet_R", epMesh, matGold, rig.torso, new Vector3(0.18f, 0.47f, 0f), new Vector3(0f, 0f, -12f), Vector3.one);
            }
            else if (cName.Contains("Yuki"))
            {
                // Knit orange beanie with cream pompom + cozy scarf + hiking backpack
                Material matBeanie = CreateLitMaterial(new Color(0.88f, 0.44f, 0.14f), 0.22f);
                Material matScarf = CreateLitMaterial(new Color(0.86f, 0.78f, 0.56f), 0.2f);
                Mesh beanieMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
                {
                    new Vector2(0.148f, 0f),
                    new Vector2(0.152f, 0.04f),
                    new Vector2(0.135f, 0.10f),
                    new Vector2(0.08f, 0.145f),
                    new Vector2(0f, 0.16f)
                }, 20, false);
                GameObject beanie = CreateMeshChild("Beanie", beanieMesh, matBeanie, rig.head, new Vector3(0f, 0.19f, -0.01f), new Vector3(-12f, 0f, 0f), Vector3.one);

                GameObject pom = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pom.name = "Pompom";
                pom.transform.SetParent(beanie.transform, false);
                pom.transform.localPosition = new Vector3(0f, 0.17f, 0f);
                pom.transform.localScale = Vector3.one * 0.075f;
                pom.GetComponent<Renderer>().sharedMaterial = matWhite;

                // Knit scarf collar
                Mesh scarfMesh = EkibenMeshGenerator.CreateTorusMesh(0.115f, 0.036f, 18, 8);
                CreateMeshChild("Knit_Scarf", scarfMesh, matScarf, rig.torso, new Vector3(0f, 0.48f, 0.01f), Vector3.zero, Vector3.one);

                // Hiking backpack + sleeping mat
                Mesh packMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.28f, 0.34f, 0.14f), 0.035f, 2);
                CreateMeshChild("Backpack", packMesh, matLuggage, rig.torso, new Vector3(0f, 0.28f, -0.17f), Vector3.zero, Vector3.one);
                Mesh matMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[] { new Vector2(0.048f, -0.15f), new Vector2(0.048f, 0.15f) }, 14, true);
                CreateMeshChild("Bedroll", matMesh, matScarf, rig.torso, new Vector3(0f, 0.47f, -0.18f), new Vector3(0f, 0f, 90f), Vector3.one);
            }
            else if (cName.Contains("Chiyo"))
            {
                // Silver hair + back bun + crimson kanzashi hairpin + pearl necklace
                Mesh hairDome = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
                {
                    new Vector2(0.146f, 0f),
                    new Vector2(0.148f, 0.05f),
                    new Vector2(0.11f, 0.11f),
                    new Vector2(0f, 0.125f)
                }, 18, false);
                CreateMeshChild("Silver_Hair", hairDome, matSilverHair, rig.head, new Vector3(0f, 0.18f, -0.015f), new Vector3(-14f, 0f, 0f), Vector3.one);

                GameObject bun = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bun.name = "Hair_Bun";
                bun.transform.SetParent(rig.head, false);
                bun.transform.localPosition = new Vector3(0f, 0.16f, -0.15f);
                bun.transform.localScale = Vector3.one * 0.11f;
                bun.GetComponent<Renderer>().sharedMaterial = matSilverHair;

                // Pearl necklace
                for (int p = -3; p <= 3; p++)
                {
                    GameObject pearl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    pearl.name = "Pearl_" + p;
                    pearl.transform.SetParent(rig.torso, false);
                    float ang = p * 0.25f;
                    pearl.transform.localPosition = new Vector3(Mathf.Sin(ang) * 0.11f, 0.44f, Mathf.Cos(ang) * 0.12f);
                    pearl.transform.localScale = Vector3.one * 0.022f;
                    pearl.GetComponent<Renderer>().sharedMaterial = matWhite;
                }
            }
            else if (cName.Contains("Aiko"))
            {
                // Styled hair + artist beret + vintage camera on chest strap
                Mesh hairMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.28f, 0.18f, 0.26f), 0.06f, 2);
                CreateMeshChild("Hair_Bob", hairMesh, matHair, rig.head, new Vector3(0f, 0.18f, -0.03f), Vector3.zero, Vector3.one);

                Material matBeret = CreateLitMaterial(new Color(0.68f, 0.22f, 0.26f), 0.25f);
                Mesh beretMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
                {
                    new Vector2(0.135f, 0f),
                    new Vector2(0.175f, 0.035f),
                    new Vector2(0.155f, 0.075f),
                    new Vector2(0f, 0.085f)
                }, 20, false);
                CreateMeshChild("Beret", beretMesh, matBeret, rig.head, new Vector3(0.02f, 0.25f, -0.01f), new Vector3(-8f, 0f, -12f), Vector3.one);

                // Miniature vintage camera hanging on chest
                Mesh camBody = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.11f, 0.068f, 0.045f), 0.008f, 1);
                GameObject camObj = CreateMeshChild("Camera_Body", camBody, matEyes, rig.torso, new Vector3(0f, 0.28f, 0.16f), Vector3.zero, Vector3.one);
                Mesh lensMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[] { new Vector2(0.024f, 0f), new Vector2(0.024f, 0.03f) }, 14, true);
                CreateMeshChild("Camera_Lens", lensMesh, matGold, camObj.transform, new Vector3(0f, 0f, 0.02f), new Vector3(90f, 0f, 0f), Vector3.one);
            }
            else
            {
                // Sculpted side-parted hair
                Mesh hairTop = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.275f, 0.11f, 0.265f), 0.045f, 2);
                CreateMeshChild("Hair_Top", hairTop, matHair, rig.head, new Vector3(0f, 0.245f, -0.015f), new Vector3(-6f, 0f, 0f), Vector3.one);

                // Glasses for Tanaka / Mori
                if (cName.Contains("Tanaka") || cName.Contains("Mori"))
                {
                    Mesh rimMesh = EkibenMeshGenerator.CreateTorusMesh(0.032f, 0.0045f, 14, 6);
                    CreateMeshChild("Glass_L", rimMesh, matGold, rig.head, new Vector3(-0.056f, 0.155f, 0.145f), new Vector3(90f, 0f, 0f), Vector3.one);
                    CreateMeshChild("Glass_R", rimMesh, matGold, rig.head, new Vector3(0.056f, 0.155f, 0.145f), new Vector3(90f, 0f, 0f), Vector3.one);
                }

                // Leather briefcase in right hand
                Mesh caseMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.08f, 0.24f, 0.30f), 0.016f, 1);
                GameObject bag = CreateMeshChild("Briefcase", caseMesh, matLuggage, rig.rightArm, new Vector3(0.04f, -0.44f, 0.02f), Vector3.zero, Vector3.one);
                Mesh clasp = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.09f, 0.028f, 0.04f), 0.004f, 1);
                CreateMeshChild("Clasp", clasp, matGold, bag.transform, new Vector3(0f, 0.06f, 0f), Vector3.zero, Vector3.one);
            }
        }

        public void ServeCustomer(PackedBento bento, Action<bool, int> onResult)
        {
            if (CurrentCustomer == null || isSpawning) return;

            bool isMatch = CurrentCustomer.recipe.Matches(bento);
            float accuracy = CurrentCustomer.recipe.CalculateAccuracy(bento);

            int earnedYen = 0;
            if (isMatch)
            {
                earnedYen = CurrentCustomer.recipe.priceYen;
                float timeLeftRatio = CurrentCustomer.remainingTime / CurrentCustomer.timeLimitSeconds;
                if (timeLeftRatio > 0.4f)
                {
                    int tip = Mathf.RoundToInt(earnedYen * 0.25f);
                    earnedYen += tip;
                }
            }
            else if (accuracy >= 0.6f)
            {
                earnedYen = Mathf.RoundToInt(CurrentCustomer.recipe.priceYen * 0.5f);
            }

            StartCoroutine(DepartCustomerRoutine(true, earnedYen, isMatch || accuracy >= 0.6f, onResult));
        }

        private void HandleTrainDepartedWithoutBento()
        {
            if (CurrentCustomer == null || isSpawning) return;
            ProceduralAudio.Instance?.PlayTrainWhistle();
            ProceduralAudio.Instance?.PlayError();
            OnCustomerMissedTrain?.Invoke(CurrentCustomer);

            StartCoroutine(DepartCustomerRoutine(false, 0, false, null));
        }

        private void SpawnHeldBentoVisual(EkibenRecipe recipe)
        {
            if (currentRig == null || currentRig.carryBentoAnchor == null || heldBentoVisual != null) return;

            Color paperColor = recipe != null ? recipe.wrapPaperColor : new Color(0.92f, 0.88f, 0.78f);
            Texture2D washiTex = EkibenTextureGenerator.CreateWashiPaperTexture(paperColor, 64, 64);
            Material matWrap = StationSetup.CreatePixelMaterial(Color.white, washiTex, 0.9f, 24f);

            Mesh boxMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.28f, 0.08f, 0.20f), 0.015f, 1);
            heldBentoVisual = CreateMeshChild("Held_Ekiben", boxMesh, matWrap, currentRig.carryBentoAnchor, Vector3.zero, new Vector3(12f, 0f, 0f), Vector3.one);

            Mesh ribbonMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.29f, 0.086f, 0.018f), 0.003f, 1);
            CreateMeshChild("Twine", ribbonMesh, matGold, heldBentoVisual.transform, Vector3.zero, Vector3.zero, Vector3.one);
        }

        private IEnumerator DepartCustomerRoutine(bool served, int earnedYen, bool happy, Action<bool, int> onResult)
        {
            isSpawning = true;
            TravelerCustomer departing = CurrentCustomer;

            if (customerModel != null && currentAnimator != null)
            {
                if (served)
                {
                    if (happy)
                    {
                        SpawnHeldBentoVisual(departing?.recipe);
                        currentAnimator.PlayServedCelebration();
                        StationEnvironment.Instance?.OpenTrainDoors();
                    }
                    else
                    {
                        currentAnimator.PlayWrongOrderReaction();
                    }
                    yield return new WaitForSeconds(0.85f);
                }
                else
                {
                    currentAnimator.PlayMissedTrainShock();
                    StationEnvironment.Instance?.TriggerTrainDepartureAndArrival();
                    yield return new WaitForSeconds(0.32f);
                }

                // Sprint toward train platform door
                currentAnimator.SetState(TravelerAnimState.SprintingOut);
                Vector3 startPos = customerModel.transform.position;
                Vector3 sprintTarget = StationEnvironment.Instance != null
                    ? StationEnvironment.Instance.GetNearestTrainDoorPosition()
                    : new Vector3(1.5f, 0f, -4.6f);
                sprintTarget.y = 0f;

                Vector3 runDir = (sprintTarget - startPos).normalized;
                float targetYaw = Mathf.Atan2(runDir.x, runDir.z) * Mathf.Rad2Deg;
                float startYaw = customerModel.transform.eulerAngles.y;

                float duration = 0.85f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    if (customerModel != null)
                    {
                        customerModel.transform.position = Vector3.Lerp(startPos, sprintTarget, t * t * (3f - 2f * t));
                        float yaw = Mathf.LerpAngle(startYaw, targetYaw, Mathf.Clamp01(t * 4f));
                        customerModel.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    }
                    yield return null;
                }

                if (customerModel != null)
                {
                    Destroy(customerModel);
                    customerModel = null;
                    currentAnimator = null;
                    currentRig = null;
                    heldBentoVisual = null;
                }
            }

            CurrentCustomer = null;
            isSpawning = false;

            onResult?.Invoke(served, earnedYen);
            OnCustomerServed?.Invoke(departing, served, earnedYen);

            yield return new WaitForSeconds(1.1f);
            var gmNext = EkibenGameManager.Instance;
            if (gmNext == null || gmNext.currentState == GameShiftState.Playing)
                SpawnNewCustomer();
        }
    }
}
