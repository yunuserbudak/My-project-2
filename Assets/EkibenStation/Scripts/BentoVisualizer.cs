using System;
using System.Collections;
using UnityEngine;

namespace EkibenStation
{
    public class BentoVisualizer : MonoBehaviour
    {
        public static BentoVisualizer Instance { get; private set; }

        [Header("Bento Box Transforms")]
        public Transform bentoRoot;
        public GameObject wrapObject;
        public GameObject boxBaseObject;

        // Placed neatly on the wooden cutting board at center front of counter
        private readonly Vector3 cuttingBoardWorldPos = new Vector3(0.06f, 0.96f, 1.36f);
        private readonly Vector3 bentoRestLocalPos = new Vector3(0.06f, 1.00f, 1.36f);

        private Material matCuttingBoard;
        private Material matHinokiWood;
        private Material matHinokiInner;
        private Material matWrapPaper;
        private Material matTwineGold;
        private Material matBaranGreen;
        private Material matPaperCup;
        private Material matParticlePixel;

        private Transform lidTransform;
        private Transform sleeveTransform;
        private Transform twineGroupTransform;
        private Transform stampSealTransform;

        private GameObject visualRice;
        private GameObject visualMain;
        private GameObject visualSide1;
        private GameObject visualSide2;
        private GameObject visualPickle;

        private string lastRiceId;
        private string lastMainId;
        private string lastSide1Id;
        private string lastSide2Id;
        private string lastPickleId;

        private Vector3[] slotPositions;
        private Vector3[] slotScales;

        private ParticleSystem steamRicePS;
        private ParticleSystem steamMainPS;
        private ParticleSystem placeBurstPS;
        private ParticleSystem wrapSparklePS;

        private Coroutine boxBounceRoutine;
        private Coroutine wrapAnimRoutine;

        private BoxCollider bentoDropCollider;
        private BoxCollider cuttingBoardCollider;
        private GameObject dropHighlightRoot;
        private Material matDropHighlight;
        private bool isDropHighlighted = false;

        private void Awake()
        {
            Instance = this;
            BuildMaterials();
            BuildCuttingBoardAndBentoBox();
            BuildParticles();
        }

        private void Update()
        {
            if (isDropHighlighted && dropHighlightRoot != null)
            {
                float s = 1.0f + 0.03f * Mathf.Sin(Time.time * 10f);
                dropHighlightRoot.transform.localScale = new Vector3(s, 1f, s);
            }
        }

        public void SetDropHighlight(bool active)
        {
            isDropHighlighted = active;
            if (dropHighlightRoot != null)
            {
                dropHighlightRoot.SetActive(active);
                if (!active) dropHighlightRoot.transform.localScale = Vector3.one;
            }
        }

        public bool IsScreenPointOverBento(Vector2 screenPos)
        {
            if (bentoRoot == null) return false;
            if (EkibenGameManager.Instance != null && EkibenGameManager.Instance.currentBento.isWrapped)
                return false;

            Camera cam = StationSetup.Instance != null ? StationSetup.Instance.SceneCamera : Camera.main;
            if (cam == null || Screen.width <= 0 || Screen.height <= 0) return false;

            Vector3 vp = new Vector3(screenPos.x / Screen.width, screenPos.y / Screen.height, 0f);
            if (vp.y < 0.22f) return false;

            Ray ray = cam.ViewportPointToRay(vp);
            RaycastHit[] hits = Physics.RaycastAll(ray, 12f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == bentoDropCollider || hits[i].collider == cuttingBoardCollider)
                    return true;
            }

            Vector3 centerVp = cam.WorldToViewportPoint(bentoRoot.position + new Vector3(0f, 0.06f, 0f));
            if (centerVp.z > 0f && Mathf.Abs(vp.x - centerVp.x) <= 0.14f && Mathf.Abs(vp.y - centerVp.y) <= 0.13f)
                return true;

            return false;
        }

        public Material CreatePixelMat(Color color, Texture2D tex = null, float outlinePixels = 1.0f, float quantizeSteps = 22f)
        {
            return StationSetup.CreatePixelMaterial(color, tex, outlinePixels, quantizeSteps);
        }

        private Material CreateParticleMaterial(Color baseTint, Texture2D softTex)
        {
            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (pShader == null) pShader = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = new Material(pShader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseTint);
            mat.color = baseTint;
            if (softTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", softTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", softTex);
            }
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            return mat;
        }

        private void BuildMaterials()
        {
            Texture2D boardTex = EkibenTextureGenerator.CreateWoodTexture(new Color(0.80f, 0.54f, 0.27f), new Color(0.62f, 0.39f, 0.17f), 128, 128);
            Texture2D hinokiTex = EkibenTextureGenerator.CreateWoodTexture(new Color(0.84f, 0.59f, 0.31f), new Color(0.68f, 0.44f, 0.20f), 128, 128);
            Texture2D innerWoodTex = EkibenTextureGenerator.CreateWoodTexture(new Color(0.66f, 0.42f, 0.19f), new Color(0.52f, 0.31f, 0.12f), 128, 128);
            Texture2D pixelSteamTex = EkibenTextureGenerator.CreatePixelSteamTexture(16);

            matCuttingBoard = CreatePixelMat(Color.white, boardTex, 1.25f, 20f);
            matHinokiWood = CreatePixelMat(Color.white, hinokiTex, 1.15f, 20f);
            matHinokiInner = CreatePixelMat(Color.white, innerWoodTex, 0.85f, 18f);
            matWrapPaper = CreatePixelMat(Color.white, null, 1.0f, 22f);
            matTwineGold = CreatePixelMat(new Color(0.92f, 0.74f, 0.20f), null, 0.85f, 20f);
            matBaranGreen = CreatePixelMat(new Color(0.22f, 0.62f, 0.24f), null, 0.75f, 18f);
            matPaperCup = CreatePixelMat(new Color(0.95f, 0.92f, 0.84f), null, 0.7f, 18f);
            matParticlePixel = CreateParticleMaterial(Color.white, pixelSteamTex);
        }

        private GameObject CreateMeshPart(string name, Mesh mesh, Material mat, Transform parent, Vector3 localPos, Vector3 localRot, Vector3 localScale)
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

        public GameObject CreateRoundedPart(string name, Vector3 localPos, Vector3 localScale, float bevelRadius, Material mat, Transform parent)
        {
            Mesh mesh = EkibenMeshGenerator.CreateRoundedBoxMesh(localScale, bevelRadius, 2);
            return CreateMeshPart(name, mesh, mat, parent, localPos, Vector3.zero, Vector3.one);
        }

        private void BuildCuttingBoardAndBentoBox()
        {
            // Warm beveled wooden cutting board resting on the counter
            GameObject boardObj = CreateMeshPart("Prep_Cutting_Board",
                EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.86f, 0.044f, 0.58f), 0.012f, 2),
                matCuttingBoard, transform, cuttingBoardWorldPos + new Vector3(0f, 0.022f, 0f), new Vector3(0f, 180f, 0f), Vector3.one);
            cuttingBoardCollider = boardObj.AddComponent<BoxCollider>();

            // Natural Hinoki Wooden Bento Box centered on the cutting board
            GameObject root = new GameObject("3D_Bento_Box");
            root.transform.SetParent(transform);
            bentoRoot = root.transform;
            bentoRoot.localPosition = bentoRestLocalPos;
            bentoRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);

            bentoDropCollider = root.AddComponent<BoxCollider>();
            bentoDropCollider.center = new Vector3(0f, 0.08f, 0f);
            bentoDropCollider.size = new Vector3(0.84f, 0.24f, 0.60f);

            matDropHighlight = StationSetup.CreatePixelMaterial(new Color(1f, 0.90f, 0.28f), null, 0.6f, 20f, new Color(0.95f, 0.78f, 0.18f));
            dropHighlightRoot = new GameObject("Drop_Highlight_Border");
            dropHighlightRoot.transform.SetParent(bentoRoot, false);
            dropHighlightRoot.transform.localPosition = new Vector3(0f, 0.135f, 0f);
            CreateRoundedPart("HL_Front", new Vector3(0f, 0f, -0.235f), new Vector3(0.66f, 0.014f, 0.020f), 0.003f, matDropHighlight, dropHighlightRoot.transform);
            CreateRoundedPart("HL_Back", new Vector3(0f, 0f, 0.235f), new Vector3(0.66f, 0.014f, 0.020f), 0.003f, matDropHighlight, dropHighlightRoot.transform);
            CreateRoundedPart("HL_Left", new Vector3(-0.315f, 0f, 0f), new Vector3(0.020f, 0.014f, 0.49f), 0.003f, matDropHighlight, dropHighlightRoot.transform);
            CreateRoundedPart("HL_Right", new Vector3(0.315f, 0f, 0f), new Vector3(0.020f, 0.014f, 0.49f), 0.003f, matDropHighlight, dropHighlightRoot.transform);
            dropHighlightRoot.SetActive(false);

            boxBaseObject = new GameObject("Box_Base");
            boxBaseObject.transform.SetParent(bentoRoot, false);

            // Hinoki Bento Outer Dimensions: 0.60 x 0.13 x 0.44
            CreateRoundedPart("Outer_Bottom", new Vector3(0f, 0.018f, 0f), new Vector3(0.60f, 0.036f, 0.44f), 0.008f, matHinokiWood, boxBaseObject.transform);
            CreateRoundedPart("Wall_Front", new Vector3(0f, 0.072f, -0.207f), new Vector3(0.60f, 0.106f, 0.026f), 0.006f, matHinokiWood, boxBaseObject.transform);
            CreateRoundedPart("Wall_Back", new Vector3(0f, 0.072f, 0.207f), new Vector3(0.60f, 0.106f, 0.026f), 0.006f, matHinokiWood, boxBaseObject.transform);
            CreateRoundedPart("Wall_Left", new Vector3(-0.287f, 0.072f, 0f), new Vector3(0.026f, 0.106f, 0.43f), 0.006f, matHinokiWood, boxBaseObject.transform);
            CreateRoundedPart("Wall_Right", new Vector3(0.287f, 0.072f, 0f), new Vector3(0.026f, 0.106f, 0.43f), 0.006f, matHinokiWood, boxBaseObject.transform);

            // Warm Hinoki interior floor & crisp low wooden compartment dividers
            CreateRoundedPart("Inner_Floor", new Vector3(0f, 0.038f, 0f), new Vector3(0.55f, 0.008f, 0.39f), 0.002f, matHinokiInner, boxBaseObject.transform);
            CreateRoundedPart("Divider_Main", new Vector3(-0.020f, 0.064f, 0f), new Vector3(0.018f, 0.058f, 0.388f), 0.004f, matHinokiWood, boxBaseObject.transform);
            CreateRoundedPart("Divider_Right_H1", new Vector3(0.132f, 0.064f, 0.060f), new Vector3(0.285f, 0.058f, 0.018f), 0.004f, matHinokiWood, boxBaseObject.transform);
            CreateRoundedPart("Divider_Right_H2", new Vector3(0.132f, 0.064f, -0.070f), new Vector3(0.285f, 0.058f, 0.018f), 0.004f, matHinokiWood, boxBaseObject.transform);
            CreateRoundedPart("Divider_Right_V1", new Vector3(0.180f, 0.064f, -0.134f), new Vector3(0.018f, 0.058f, 0.120f), 0.004f, matHinokiWood, boxBaseObject.transform);

            // Classic green pixel Baran leaf strip
            Mesh baranMesh = EkibenMeshGenerator.CreateCurvedRibbonMesh(0.34f, 0.005f, 0.010f, 10);
            CreateMeshPart("Baran_Leaf", baranMesh, matBaranGreen, boxBaseObject.transform, new Vector3(-0.008f, 0.084f, 0f), new Vector3(0f, 90f, 0f), Vector3.one);

            // Strict inner bounds inside 0.60 x 0.44 Hinoki box
            slotPositions = new Vector3[5];
            slotScales = new Vector3[5];

            slotPositions[0] = new Vector3(-0.152f, 0.044f, 0f);
            slotScales[0] = new Vector3(0.215f, 0.056f, 0.345f);

            slotPositions[1] = new Vector3(0.132f, 0.046f, 0.132f);
            slotScales[1] = new Vector3(0.240f, 0.054f, 0.105f);

            slotPositions[2] = new Vector3(0.132f, 0.046f, -0.005f);
            slotScales[2] = new Vector3(0.240f, 0.052f, 0.092f);

            slotPositions[3] = new Vector3(0.080f, 0.046f, -0.137f);
            slotScales[3] = new Vector3(0.145f, 0.048f, 0.092f);

            slotPositions[4] = new Vector3(0.232f, 0.046f, -0.137f);
            slotScales[4] = new Vector3(0.070f, 0.046f, 0.092f);

            Mesh cupMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
            {
                new Vector2(0.032f, 0f),
                new Vector2(0.038f, 0.022f)
            }, 14, true);
            CreateMeshPart("Cup_Side2", cupMesh, matPaperCup, boxBaseObject.transform, slotPositions[3], Vector3.zero, new Vector3(1.3f, 1f, 1.0f));
            CreateMeshPart("Cup_Pickle", cupMesh, matPaperCup, boxBaseObject.transform, slotPositions[4], Vector3.zero, new Vector3(0.75f, 1f, 0.90f));

            BuildWrapPaper();
        }

        private void BuildWrapPaper()
        {
            wrapObject = new GameObject("Bento_Wrap_Paper");
            wrapObject.transform.SetParent(bentoRoot, false);
            wrapObject.transform.localPosition = new Vector3(0f, 0.128f, 0f);

            // Stage 1: Natural Hinoki Wooden Lid
            GameObject lid = CreateRoundedPart("Hinoki_Lid", Vector3.zero, new Vector3(0.61f, 0.020f, 0.45f), 0.007f, matHinokiWood, wrapObject.transform);
            lidTransform = lid.transform;

            // Stage 2: Regional Washi Paper Sleeve
            GameObject sleeve = CreateRoundedPart("Washi_Sleeve", new Vector3(0f, 0.014f, 0f), new Vector3(0.42f, 0.024f, 0.46f), 0.004f, matWrapPaper, wrapObject.transform);
            sleeveTransform = sleeve.transform;

            // Stage 3: Gold Mizuhiki Twine Cord & Bow Loops (resting cleanly over Washi sleeve)
            GameObject twineGroup = new GameObject("Mizuhiki_Twine");
            twineGroup.transform.SetParent(wrapObject.transform, false);
            twineGroupTransform = twineGroup.transform;

            CreateRoundedPart("Twine_Horiz", new Vector3(0f, 0.025f, 0f), new Vector3(0.63f, 0.009f, 0.018f), 0.002f, matTwineGold, twineGroupTransform);
            CreateRoundedPart("Twine_Vert", new Vector3(0f, 0.025f, 0f), new Vector3(0.018f, 0.009f, 0.47f), 0.002f, matTwineGold, twineGroupTransform);

            Mesh bowLoopMesh = EkibenMeshGenerator.CreateTorusMesh(0.030f, 0.007f, 12, 6);
            CreateMeshPart("Knot_Loop_L", bowLoopMesh, matTwineGold, twineGroupTransform, new Vector3(-0.030f, 0.035f, 0f), new Vector3(20f, 18f, 0f), Vector3.one);
            CreateMeshPart("Knot_Loop_R", bowLoopMesh, matTwineGold, twineGroupTransform, new Vector3(0.030f, 0.035f, 0f), new Vector3(-20f, -18f, 0f), Vector3.one);

            // Stage 4: Crimson Hanko Station Seal Stamp
            Material matStamp = CreatePixelMat(new Color(0.84f, 0.16f, 0.12f), null, 0.9f, 18f);
            GameObject seal = CreateRoundedPart("Station_Seal", new Vector3(0.11f, 0.030f, -0.08f), new Vector3(0.10f, 0.008f, 0.10f), 0.002f, matStamp, wrapObject.transform);
            stampSealTransform = seal.transform;

            wrapObject.SetActive(false);
        }

        private void BuildParticles()
        {
            steamRicePS = CreateSteamEmitter("Steam_Rice", slotPositions[0] + new Vector3(0f, 0.06f, 0f), new Color(1f, 0.98f, 0.94f, 0.34f), 3.5f);
            steamMainPS = CreateSteamEmitter("Steam_Main", slotPositions[1] + new Vector3(0f, 0.06f, 0f), new Color(1f, 0.96f, 0.90f, 0.30f), 3.0f);

            GameObject burstObj = new GameObject("Place_Burst_PS");
            burstObj.transform.SetParent(bentoRoot, false);
            placeBurstPS = burstObj.AddComponent<ParticleSystem>();
            placeBurstPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = placeBurstPS.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.16f, 0.40f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.026f, 0.050f);
            main.gravityModifier = -0.1f;

            var em = placeBurstPS.emission;
            em.enabled = false;
            var shape = placeBurstPS.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;

            var col = placeBurstPS.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;
            placeBurstPS.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticlePixel;

            GameObject wrapPsObj = new GameObject("Wrap_Sparkle_PS");
            wrapPsObj.transform.SetParent(bentoRoot, false);
            wrapPsObj.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            wrapSparklePS = wrapPsObj.AddComponent<ParticleSystem>();
            wrapSparklePS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var wMain = wrapSparklePS.main;
            wMain.playOnAwake = false;
            wMain.loop = false;
            wMain.duration = 0.6f;
            wMain.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            wMain.startSpeed = new ParticleSystem.MinMaxCurve(0.30f, 0.68f);
            wMain.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            wMain.startColor = new Color(1.0f, 0.85f, 0.25f, 1f);
            wMain.gravityModifier = 0.25f;

            var wEm = wrapSparklePS.emission;
            wEm.enabled = false;
            var wShape = wrapSparklePS.shape;
            wShape.shapeType = ParticleSystemShapeType.Box;
            wShape.scale = new Vector3(0.48f, 0.05f, 0.34f);
            var wCol = wrapSparklePS.colorOverLifetime;
            wCol.enabled = true;
            wCol.color = g;
            wrapSparklePS.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticlePixel;
        }

        private ParticleSystem CreateSteamEmitter(string name, Vector3 localPos, Color tint, float rate)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(bentoRoot, false);
            go.transform.localPosition = localPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.11f);
            main.startColor = tint;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.06f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.025f, 0.025f);
            vel.y = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.45f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticlePixel;
            ps.Stop();
            return ps;
        }

        public void UpdateBento(PackedBento bento, EkibenRecipe recipe, FoodCategory? justAdded = null, bool isRecipeMatch = false)
        {
            if (bento == null) return;

            UpdateSlotVisual(FoodCategory.Rice, bento.riceId, ref visualRice, ref lastRiceId, 0, justAdded == FoodCategory.Rice, isRecipeMatch);
            UpdateSlotVisual(FoodCategory.Main, bento.mainId, ref visualMain, ref lastMainId, 1, justAdded == FoodCategory.Main, isRecipeMatch);
            UpdateSlotVisual(FoodCategory.Side1, bento.side1Id, ref visualSide1, ref lastSide1Id, 2, justAdded == FoodCategory.Side1, isRecipeMatch);
            UpdateSlotVisual(FoodCategory.Side2, bento.side2Id, ref visualSide2, ref lastSide2Id, 3, justAdded == FoodCategory.Side2, isRecipeMatch);
            UpdateSlotVisual(FoodCategory.Pickle, bento.pickleId, ref visualPickle, ref lastPickleId, 4, justAdded == FoodCategory.Pickle, isRecipeMatch);

            if (!bento.isWrapped)
            {
                if (wrapAnimRoutine != null) { StopCoroutine(wrapAnimRoutine); wrapAnimRoutine = null; }
                wrapObject.SetActive(false);
            }

            UpdateSteamState(steamRicePS, !string.IsNullOrEmpty(bento.riceId) && !bento.isWrapped);
            UpdateSteamState(steamMainPS, !string.IsNullOrEmpty(bento.mainId) && !bento.isWrapped);
        }

        private void UpdateSteamState(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            if (active && !ps.isPlaying) ps.Play();
            else if (!active && ps.isPlaying) ps.Stop();
        }

        private void UpdateSlotVisual(FoodCategory category, string foodId, ref GameObject visualObj, ref string lastId, int slotIdx, bool forceAnimate, bool isMatch)
        {
            if (string.IsNullOrEmpty(foodId))
            {
                if (visualObj != null) { Destroy(visualObj); visualObj = null; }
                lastId = null;
                return;
            }

            if (foodId == lastId && visualObj != null && !forceAnimate)
                return;

            if (!EkibenDatabase.Foods.TryGetValue(foodId, out FoodItem food))
                return;

            if (visualObj != null) { Destroy(visualObj); visualObj = null; }
            lastId = foodId;

            visualObj = CreateDetailedFoodMesh(food, slotPositions[slotIdx], slotScales[slotIdx]);
            StartCoroutine(AnimateDropIn(visualObj.transform, slotPositions[slotIdx], isMatch));
        }

        public void AnimateWrap(EkibenRecipe recipe)
        {
            if (wrapAnimRoutine != null) StopCoroutine(wrapAnimRoutine);
            wrapAnimRoutine = StartCoroutine(WrapRoutine(recipe));
        }

        private IEnumerator WrapRoutine(EkibenRecipe recipe)
        {
            UpdateSteamState(steamRicePS, false);
            UpdateSteamState(steamMainPS, false);

            Color paperColor = recipe != null ? recipe.wrapPaperColor : new Color(0.92f, 0.88f, 0.78f);
            Texture2D washiTex = EkibenTextureGenerator.CreateWashiPaperTexture(paperColor, 128, 128);
            if (matWrapPaper.HasProperty("_BaseMap")) matWrapPaper.SetTexture("_BaseMap", washiTex);
            if (matWrapPaper.HasProperty("_MainTex")) matWrapPaper.SetTexture("_MainTex", washiTex);
            if (matWrapPaper.HasProperty("_BaseColor")) matWrapPaper.SetColor("_BaseColor", Color.white);

            wrapObject.SetActive(true);
            lidTransform.gameObject.SetActive(true);
            sleeveTransform.gameObject.SetActive(false);
            twineGroupTransform.gameObject.SetActive(false);
            stampSealTransform.gameObject.SetActive(false);

            Vector3 lidTarget = Vector3.zero;
            Vector3 lidStart = new Vector3(0f, 0.14f, 0f);
            float t = 0f;
            while (t < 0.14f)
            {
                t += Time.deltaTime;
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.14f));
                lidTransform.localPosition = Vector3.Lerp(lidStart, lidTarget, p);
                yield return null;
            }
            lidTransform.localPosition = lidTarget;
            TriggerBoxJolt(0.010f);

            sleeveTransform.gameObject.SetActive(true);
            Vector3 sleeveRest = new Vector3(0f, 0.014f, 0f);
            t = 0f;
            while (t < 0.16f)
            {
                t += Time.deltaTime;
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.16f));
                sleeveTransform.localScale = new Vector3(Mathf.Lerp(0.05f, 1f, p), 1f, 1f);
                sleeveTransform.localPosition = Vector3.Lerp(sleeveRest + new Vector3(-0.14f, 0.025f, 0f), sleeveRest, p);
                yield return null;
            }
            sleeveTransform.localScale = Vector3.one;
            sleeveTransform.localPosition = sleeveRest;

            twineGroupTransform.gameObject.SetActive(true);
            t = 0f;
            while (t < 0.13f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.13f);
                float overshoot = Mathf.Sin(p * Mathf.PI) * 0.15f + p;
                twineGroupTransform.localScale = Vector3.one * Mathf.Lerp(1.22f, 1f, Mathf.Clamp01(overshoot));
                yield return null;
            }
            twineGroupTransform.localScale = Vector3.one;

            stampSealTransform.gameObject.SetActive(true);
            Vector3 stampRest = new Vector3(0.11f, 0.030f, -0.08f);
            Vector3 stampStart = stampRest + new Vector3(0f, 0.12f, 0f);
            t = 0f;
            while (t < 0.10f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.10f);
                stampSealTransform.localPosition = Vector3.Lerp(stampStart, stampRest, p * p);
                yield return null;
            }
            stampSealTransform.localPosition = stampRest;

            TriggerBoxJolt(0.015f);
            StationCameraController.Instance?.TriggerPunch(0.010f);
            if (wrapSparklePS != null) wrapSparklePS.Emit(20);
            wrapAnimRoutine = null;
        }

        public void AnimateResetBox(Action onComplete)
        {
            StartCoroutine(ResetBoxRoutine(onComplete));
        }

        private IEnumerator ResetBoxRoutine(Action onComplete)
        {
            UpdateSteamState(steamRicePS, false);
            UpdateSteamState(steamMainPS, false);

            float t = 0f;
            while (t < 0.20f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.20f);
                bentoRoot.localPosition = Vector3.Lerp(bentoRestLocalPos, bentoRestLocalPos + new Vector3(0.95f, 0.04f, 0f), p * p);
                yield return null;
            }

            onComplete?.Invoke();

            Vector3 enterStart = bentoRestLocalPos + new Vector3(-0.95f, 0.03f, 0f);
            t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                float p = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.25f), 3f);
                bentoRoot.localPosition = Vector3.Lerp(enterStart, bentoRestLocalPos, p);
                yield return null;
            }
            bentoRoot.localPosition = bentoRestLocalPos;
        }

        public void AnimateServeDeparture(Vector3 targetWorldPos, Action onComplete)
        {
            StartCoroutine(ServeRoutine(targetWorldPos, onComplete));
        }

        private IEnumerator ServeRoutine(Vector3 targetWorldPos, Action onComplete)
        {
            UpdateSteamState(steamRicePS, false);
            UpdateSteamState(steamMainPS, false);

            Vector3 startWorldPos = bentoRoot.position;
            Quaternion startRot = bentoRoot.rotation;
            Quaternion targetRot = Quaternion.Euler(14f, 165f, 0f);

            float duration = 0.42f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smooth = t * t * (3f - 2f * t);
                Vector3 pos = Vector3.Lerp(startWorldPos, targetWorldPos, smooth);
                pos.y += Mathf.Sin(t * Mathf.PI) * 0.24f;

                bentoRoot.position = pos;
                bentoRoot.rotation = Quaternion.Slerp(startRot, targetRot, smooth);
                bentoRoot.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.52f, smooth);
                yield return null;
            }

            onComplete?.Invoke();

            bentoRoot.localScale = Vector3.one;
            bentoRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Vector3 slideStart = bentoRestLocalPos + new Vector3(-0.90f, 0.02f, 0f);
            float tSlide = 0f;
            while (tSlide < 0.28f)
            {
                tSlide += Time.deltaTime;
                float p = 1f - Mathf.Pow(1f - Mathf.Clamp01(tSlide / 0.28f), 3f);
                bentoRoot.localPosition = Vector3.Lerp(slideStart, bentoRestLocalPos, p);
                yield return null;
            }
            bentoRoot.localPosition = bentoRestLocalPos;
        }

        private void TriggerBoxJolt(float depth)
        {
            if (boxBounceRoutine != null) StopCoroutine(boxBounceRoutine);
            boxBounceRoutine = StartCoroutine(BoxJoltRoutine(depth));
        }

        private IEnumerator BoxJoltRoutine(float depth)
        {
            float t = 0f;
            while (t < 0.14f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.14f);
                float y = -Mathf.Sin(p * Mathf.PI) * depth;
                boxBaseObject.transform.localPosition = new Vector3(0f, y, 0f);
                yield return null;
            }
            boxBaseObject.transform.localPosition = Vector3.zero;
            boxBounceRoutine = null;
        }

        private IEnumerator AnimateDropIn(Transform target, Vector3 targetLocalPos, bool isMatch)
        {
            if (target == null) yield break;
            Vector3 startPos = targetLocalPos + new Vector3(0.02f, 0.20f, -0.02f);
            Quaternion startTilt = Quaternion.Euler(14f, 0f, -10f);
            float dropDur = 0.18f;
            float elapsed = 0f;

            while (elapsed < dropDur)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / dropDur);
                float fall = p * p;
                target.localPosition = Vector3.Lerp(startPos, targetLocalPos, fall);
                target.localRotation = Quaternion.Slerp(startTilt, Quaternion.identity, p);
                yield return null;
            }

            if (target == null) yield break;
            target.localPosition = targetLocalPos;
            target.localRotation = Quaternion.identity;

            TriggerBoxJolt(0.008f);

            if (placeBurstPS != null)
            {
                placeBurstPS.transform.localPosition = targetLocalPos + new Vector3(0f, 0.04f, 0f);
                var main = placeBurstPS.main;
                main.startColor = isMatch ? new Color(1.0f, 0.85f, 0.25f, 1f) : new Color(0.96f, 0.96f, 0.94f, 0.7f);
                placeBurstPS.Emit(isMatch ? 12 : 5);
            }

            float squashDur = 0.16f;
            elapsed = 0f;
            while (elapsed < squashDur)
            {
                if (target == null) yield break;
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / squashDur);
                float s = Mathf.Sin(p * Mathf.PI * 1.5f) * (1f - p);
                target.localScale = new Vector3(1f + s * 0.16f, 1f - s * 0.22f, 1f + s * 0.16f);
                yield return null;
            }

            if (target != null) target.localScale = Vector3.one;
        }

        // --- Craft Pixel Food Mesh Builders ---

        private GameObject CreateDetailedFoodMesh(FoodItem food, Vector3 targetPos, Vector3 baseScale)
        {
            GameObject foodObj = new GameObject("DetailedFood_" + food.id);
            foodObj.transform.SetParent(bentoRoot, false);
            foodObj.transform.localPosition = targetPos;

            switch (food.category)
            {
                case FoodCategory.Rice: BuildDetailedRice(food, foodObj, baseScale); break;
                case FoodCategory.Main: BuildDetailedMain(food, foodObj, baseScale); break;
                case FoodCategory.Side1: BuildDetailedSide1(food, foodObj, baseScale); break;
                case FoodCategory.Side2: BuildDetailedSide2(food, foodObj, baseScale); break;
                case FoodCategory.Pickle: BuildDetailedPickle(food, foodObj, baseScale); break;
            }

            return foodObj;
        }

        private void BuildDetailedRice(FoodItem food, GameObject parent, Vector3 baseScale)
        {
            Mesh riceMesh = EkibenMeshGenerator.CreateMoundedRiceMesh(baseScale.x, baseScale.y, baseScale.z);
            Texture2D riceTex = EkibenTextureGenerator.CreateRiceTexture(food.primaryColor, food.secondaryColor);
            Material riceMat = CreatePixelMat(Color.white, riceTex, 0.85f, 18f);

            CreateMeshPart("Mounded_Rice", riceMesh, riceMat, parent.transform, Vector3.zero, Vector3.zero, Vector3.one);

            if (food.id.Contains("chestnut"))
            {
                Material matChestnut = CreatePixelMat(new Color(0.88f, 0.65f, 0.18f), null, 0.9f, 18f);
                Vector3[] offsets = {
                    new Vector3(-0.045f, baseScale.y * 0.84f, -0.07f),
                    new Vector3(0.040f, baseScale.y * 0.88f, 0.02f),
                    new Vector3(-0.030f, baseScale.y * 0.82f, 0.09f),
                    new Vector3(0.045f, baseScale.y * 0.78f, -0.08f)
                };
                for (int i = 0; i < offsets.Length; i++)
                {
                    GameObject nut = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    nut.name = "Chestnut_" + i;
                    nut.transform.SetParent(parent.transform, false);
                    nut.transform.localPosition = offsets[i];
                    nut.transform.localScale = new Vector3(0.044f, 0.030f, 0.040f);
                    nut.transform.localRotation = Quaternion.Euler(UnityEngine.Random.Range(-10f, 10f), i * 65f, 0f);
                    nut.GetComponent<Renderer>().sharedMaterial = matChestnut;
                }
            }
            else if (food.id.Contains("white"))
            {
                Material matNori = CreatePixelMat(new Color(0.10f, 0.18f, 0.10f), null, 0.75f, 16f);
                CreateRoundedPart("Nori_Accent", new Vector3(0f, baseScale.y * 0.85f, 0f), new Vector3(0.06f, 0.008f, 0.11f), 0.002f, matNori, parent.transform);
            }
        }

        private void BuildDetailedMain(FoodItem food, GameObject parent, Vector3 baseScale)
        {
            if (food.id.Contains("salmon"))
            {
                Mesh salmonMesh = EkibenMeshGenerator.CreateSalmonFilletMesh(baseScale.x * 0.86f, baseScale.z * 0.80f, baseScale.y * 0.90f);
                Texture2D salmonTex = EkibenTextureGenerator.CreateCharGrillTexture(food.primaryColor, new Color(0.42f, 0.18f, 0.12f));
                Material salmonMat = CreatePixelMat(Color.white, salmonTex, 1.0f, 20f);
                GameObject salmonObj = CreateMeshPart("Salmon_Fillet", salmonMesh, salmonMat, parent.transform, new Vector3(-0.01f, 0.004f, 0f), Vector3.zero, Vector3.one);

                Material matSkin = CreatePixelMat(new Color(0.75f, 0.78f, 0.82f), null, 0.8f, 18f);
                CreateRoundedPart("Skin_Strip", new Vector3(0f, baseScale.y * 0.42f, baseScale.z * 0.28f), new Vector3(baseScale.x * 0.72f, 0.009f, 0.018f), 0.002f, matSkin, salmonObj.transform);

                Material matLemon = CreatePixelMat(new Color(0.98f, 0.88f, 0.20f), null, 0.85f, 18f);
                Mesh lemonMesh = EkibenMeshGenerator.CreateHalfMoonSliceMesh(0.024f, 0.009f, 10);
                CreateMeshPart("Lemon_Wedge", lemonMesh, matLemon, parent.transform, new Vector3(baseScale.x * 0.36f, 0.018f, -0.015f), new Vector3(18f, 40f, 0f), Vector3.one);
            }
            else if (food.id.Contains("gyutan") || food.id.Contains("chicken") || food.id.Contains("beef"))
            {
                Texture2D meatTex = EkibenTextureGenerator.CreateCharGrillTexture(food.primaryColor, food.secondaryColor);
                Material meatMat = CreatePixelMat(Color.white, meatTex, 1.0f, 20f);

                int slices = 3;
                float sliceW = (baseScale.x * 0.88f) / slices;
                for (int i = 0; i < slices; i++)
                {
                    float x = (i - 1) * (sliceW * 1.02f);
                    GameObject slice = CreateRoundedPart("Meat_Cut_" + i, new Vector3(x, baseScale.y * 0.36f, 0f),
                        new Vector3(sliceW * 0.94f, baseScale.y * 0.68f, baseScale.z * 0.82f), 0.008f, meatMat, parent.transform);
                    slice.transform.localRotation = Quaternion.Euler(0f, (i - 1) * 5f, (i - 1) * 3f);
                }

                Material matScallion = CreatePixelMat(new Color(0.24f, 0.76f, 0.22f), null, 0.7f, 16f);
                Mesh ringMesh = EkibenMeshGenerator.CreateTorusMesh(0.009f, 0.003f, 10, 6);
                for (int s = 0; s < 4; s++)
                {
                    CreateMeshPart("Scallion_" + s, ringMesh, matScallion, parent.transform,
                        new Vector3((s - 1.5f) * 0.04f, baseScale.y * 0.74f, ((s % 2) - 0.5f) * 0.02f),
                        new Vector3(UnityEngine.Random.Range(-10f, 10f), 0f, UnityEngine.Random.Range(-10f, 10f)), Vector3.one);
                }
            }
            else
            {
                Texture2D codTex = EkibenTextureGenerator.CreateCharGrillTexture(food.primaryColor, new Color(0.55f, 0.38f, 0.15f));
                Material codMat = CreatePixelMat(Color.white, codTex, 1.0f, 20f);
                CreateRoundedPart("Saikyo_Cod", new Vector3(0f, baseScale.y * 0.38f, 0f),
                    new Vector3(baseScale.x * 0.82f, baseScale.y * 0.72f, baseScale.z * 0.80f), 0.010f, codMat, parent.transform);
            }
        }

        private void BuildDetailedSide1(FoodItem food, GameObject parent, Vector3 baseScale)
        {
            if (food.id.Contains("tamago"))
            {
                Texture2D tamagoTex = EkibenTextureGenerator.CreateTamagoTexture();
                Material matTamago = CreatePixelMat(Color.white, tamagoTex, 1.0f, 20f);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 pos = new Vector3(i * baseScale.x * 0.22f, baseScale.y * 0.38f, 0f);
                    GameObject tSlice = CreateRoundedPart("Tamago_" + i, pos,
                        new Vector3(baseScale.x * 0.38f, baseScale.y * 0.74f, baseScale.z * 0.80f), 0.008f, matTamago, parent.transform);
                    tSlice.transform.localRotation = Quaternion.Euler(0f, i * 6f, 0f);
                }
            }
            else if (food.id.Contains("ikura"))
            {
                Material matNori = CreatePixelMat(new Color(0.10f, 0.16f, 0.10f), null, 0.75f, 16f);
                CreateRoundedPart("Ikura_Base", new Vector3(0f, 0.008f, 0f), new Vector3(baseScale.x * 0.85f, 0.010f, baseScale.z * 0.82f), 0.003f, matNori, parent.transform);

                Material matIkura = CreatePixelMat(new Color(0.99f, 0.30f, 0.08f), null, 0.7f, 18f);
                for (int i = 0; i < 14; i++)
                {
                    GameObject pearl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    pearl.name = "Ikura_" + i;
                    pearl.transform.SetParent(parent.transform, false);
                    float px = UnityEngine.Random.Range(-baseScale.x * 0.28f, baseScale.x * 0.28f);
                    float pz = UnityEngine.Random.Range(-baseScale.z * 0.26f, baseScale.z * 0.26f);
                    float py = 0.020f + (i / 14f) * 0.014f;
                    pearl.transform.localPosition = new Vector3(px, py, pz);
                    pearl.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.022f, 0.030f);
                    pearl.GetComponent<Renderer>().sharedMaterial = matIkura;
                }
            }
            else if (food.id.Contains("shiitake"))
            {
                Material capMat = CreatePixelMat(food.primaryColor, null, 0.95f, 18f);
                Material carveMat = CreatePixelMat(new Color(0.80f, 0.70f, 0.52f), null, 0f, 18f);
                Mesh capMesh = EkibenMeshGenerator.CreateShiitakeCapMesh(0.038f, 0.028f);

                for (int i = -1; i <= 1; i += 2)
                {
                    GameObject cap = CreateMeshPart("Shiitake_" + i, capMesh, capMat, parent.transform,
                        new Vector3(i * 0.055f, 0.004f, 0f), new Vector3(0f, i * 18f, 0f), Vector3.one);
                    CreateRoundedPart("Star_1", new Vector3(0f, 0.027f, 0f), new Vector3(0.032f, 0.003f, 0.007f), 0.001f, carveMat, cap.transform);
                    CreateRoundedPart("Star_2", new Vector3(0f, 0.027f, 0f), new Vector3(0.007f, 0.003f, 0.032f), 0.001f, carveMat, cap.transform);
                }
            }
            else if (food.id.Contains("peas"))
            {
                Material peaMat = CreatePixelMat(food.primaryColor, null, 0.9f, 18f);
                Mesh podMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
                {
                    new Vector2(0.002f, -0.044f),
                    new Vector2(0.013f, -0.020f),
                    new Vector2(0.015f, 0f),
                    new Vector2(0.013f, 0.020f),
                    new Vector2(0.002f, 0.044f)
                }, 12, false);
                for (int i = -1; i <= 1; i++)
                {
                    CreateMeshPart("SnapPea_" + i, podMesh, peaMat, parent.transform,
                        new Vector3(i * 0.052f, 0.016f, 0f), new Vector3(90f, 15f + i * 18f, 0f), new Vector3(1.05f, 1f, 0.6f));
                }
            }
            else
            {
                Material tofuMat = CreatePixelMat(food.primaryColor, null, 0.9f, 18f);
                Material glazeMat = CreatePixelMat(food.secondaryColor, null, 0.5f, 18f);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 pos = new Vector3(i * 0.052f, 0.018f, 0f);
                    CreateRoundedPart("Tofu_" + i, pos, new Vector3(0.078f, 0.032f, 0.072f), 0.007f, tofuMat, parent.transform);
                    CreateRoundedPart("Miso_Top_" + i, pos + new Vector3(0f, 0.016f, 0f), new Vector3(0.052f, 0.005f, 0.048f), 0.002f, glazeMat, parent.transform);
                }
            }
        }

        private void BuildDetailedSide2(FoodItem food, GameObject parent, Vector3 baseScale)
        {
            if (food.id.Contains("lotus"))
            {
                Texture2D renkonTex = EkibenTextureGenerator.CreateRenkonTexture(food.primaryColor, new Color(0.28f, 0.16f, 0.10f));
                Material matRenkon = CreatePixelMat(Color.white, renkonTex, 0.95f, 18f);
                Mesh renkonMesh = EkibenMeshGenerator.CreateLotusRootMesh(0.035f, 0.012f, 20);

                CreateMeshPart("Renkon_1", renkonMesh, matRenkon, parent.transform, new Vector3(-0.026f, 0.012f, 0.006f), new Vector3(6f, 12f, -8f), Vector3.one);
                CreateMeshPart("Renkon_2", renkonMesh, matRenkon, parent.transform, new Vector3(0.026f, 0.017f, -0.006f), new Vector3(-8f, 45f, 10f), Vector3.one);
            }
            else if (food.id.Contains("kombu"))
            {
                Material kelpMat = CreatePixelMat(food.primaryColor, null, 0.9f, 16f);
                Material tieMat = CreatePixelMat(new Color(0.88f, 0.80f, 0.62f), null, 0.5f, 16f);
                Mesh rollMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[] { new Vector2(0.018f, -0.034f), new Vector2(0.020f, 0f), new Vector2(0.018f, 0.034f) }, 14, true);
                Mesh tieMesh = EkibenMeshGenerator.CreateTorusMesh(0.020f, 0.0035f, 12, 6);

                for (int i = -1; i <= 1; i += 2)
                {
                    GameObject roll = CreateMeshPart("Kombu_" + i, rollMesh, kelpMat, parent.transform, new Vector3(i * 0.032f, 0.020f, 0f), new Vector3(90f, i * 10f, 0f), Vector3.one);
                    CreateMeshPart("Kanpyo_Tie", tieMesh, tieMat, roll.transform, Vector3.zero, Vector3.zero, Vector3.one);
                }
            }
            else if (food.id.Contains("sweetpotato"))
            {
                Material matPotato = CreatePixelMat(food.primaryColor, null, 0.9f, 18f);
                Material matSesame = CreatePixelMat(new Color(0.10f, 0.10f, 0.10f), null, 0f, 12f);
                Vector3[] offsets = { new Vector3(-0.030f, 0.016f, 0.012f), new Vector3(0.028f, 0.018f, -0.010f), new Vector3(0f, 0.022f, 0f) };
                for (int i = 0; i < offsets.Length; i++)
                {
                    GameObject chunk = CreateRoundedPart("DaigakuImo_" + i, offsets[i], new Vector3(0.044f, 0.028f, 0.042f), 0.007f, matPotato, parent.transform);
                    chunk.transform.localRotation = Quaternion.Euler(10f + i * 8f, i * 35f, 8f);
                    CreateRoundedPart("Sesame", new Vector3(0f, 0.014f, 0f), new Vector3(0.006f, 0.003f, 0.006f), 0.001f, matSesame, chunk.transform);
                }
            }
            else if (food.id.Contains("bamboo"))
            {
                Material matBamboo = CreatePixelMat(food.primaryColor, null, 0.9f, 18f);
                Mesh wedge = EkibenMeshGenerator.CreateSalmonFilletMesh(0.056f, 0.036f, 0.020f);
                CreateMeshPart("Bamboo_1", wedge, matBamboo, parent.transform, new Vector3(-0.024f, 0.005f, 0.008f), new Vector3(0f, 20f, 0f), Vector3.one);
                CreateMeshPart("Bamboo_2", wedge, matBamboo, parent.transform, new Vector3(0.024f, 0.007f, -0.008f), new Vector3(0f, -25f, 0f), Vector3.one);
            }
            else
            {
                Material chiliMat = CreatePixelMat(food.primaryColor, null, 0.9f, 18f);
                Mesh podMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[] { new Vector2(0.002f, -0.032f), new Vector2(0.011f, 0f), new Vector2(0.005f, 0.032f) }, 10, false);
                for (int i = -1; i <= 1; i++)
                {
                    CreateMeshPart("Chili_" + i, podMesh, chiliMat, parent.transform,
                        new Vector3(i * 0.028f, 0.012f, 0f), new Vector3(88f, i * 22f, 0f), Vector3.one);
                }
            }
        }

        private void BuildDetailedPickle(FoodItem food, GameObject parent, Vector3 baseScale)
        {
            if (food.id.Contains("umeboshi"))
            {
                Material matPlum = CreatePixelMat(food.primaryColor, null, 0.9f, 18f);
                Mesh plumMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
                {
                    new Vector2(0f, -0.018f),
                    new Vector2(0.022f, -0.011f),
                    new Vector2(0.026f, 0f),
                    new Vector2(0.022f, 0.012f),
                    new Vector2(0.006f, 0.018f),
                    new Vector2(0f, 0.015f)
                }, 14, false);
                CreateMeshPart("Umeboshi_Plum", plumMesh, matPlum, parent.transform, new Vector3(0f, 0.020f, 0f), Vector3.zero, Vector3.one);
            }
            else if (food.id.Contains("takuan"))
            {
                Material matTakuan = CreatePixelMat(food.primaryColor, null, 0.9f, 18f);
                Mesh sliceMesh = EkibenMeshGenerator.CreateHalfMoonSliceMesh(0.024f, 0.008f, 10);
                for (int i = 0; i < 3; i++)
                {
                    CreateMeshPart("Takuan_" + i, sliceMesh, matTakuan, parent.transform,
                        new Vector3(0f, 0.010f + i * 0.005f, (i - 1) * 0.014f), new Vector3(14f, (i - 1) * 28f, 0f), Vector3.one);
                }
            }
            else if (food.id.Contains("ginger"))
            {
                Material matGinger = CreatePixelMat(food.primaryColor, null, 0.8f, 18f);
                Mesh ribbon = EkibenMeshGenerator.CreateCurvedRibbonMesh(0.044f, 0.008f, 0.010f, 8);
                for (int i = 0; i < 5; i++)
                {
                    CreateMeshPart("Ginger_" + i, ribbon, matGinger, parent.transform,
                        new Vector3(((i % 2) - 0.5f) * 0.012f, 0.008f + i * 0.003f, ((i % 3) - 1) * 0.012f),
                        new Vector3(UnityEngine.Random.Range(-10f, 10f), i * 42f, 0f), Vector3.one);
                }
            }
            else
            {
                Material matPickle = CreatePixelMat(food.primaryColor, null, 0.85f, 18f);
                Mesh mound = EkibenMeshGenerator.CreateMoundedRiceMesh(baseScale.x * 0.80f, 0.026f, baseScale.z * 0.78f, 8, 10);
                CreateMeshPart("Pickle_Mound", mound, matPickle, parent.transform, new Vector3(0f, 0.004f, 0f), Vector3.zero, Vector3.one);
            }
        }
    }
}
