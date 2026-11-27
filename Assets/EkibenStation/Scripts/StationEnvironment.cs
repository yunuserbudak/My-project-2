using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EkibenStation
{
    public class CounterTrayInteractive : MonoBehaviour
    {
        public FoodCategory category;
        public bool selectAllInstead = false;
        private Vector3 restPos;
        private Coroutine bounceRoutine;

        public void Init(FoodCategory cat, bool selectAll = false)
        {
            category = cat;
            selectAllInstead = selectAll;
            restPos = transform.localPosition;
        }

        public void TriggerClickBounce()
        {
            if (bounceRoutine != null) StopCoroutine(bounceRoutine);
            bounceRoutine = StartCoroutine(BounceRoutine());
        }

        private IEnumerator BounceRoutine()
        {
            float t = 0f;
            while (t < 0.16f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.16f);
                transform.localPosition = restPos + new Vector3(0f, Mathf.Sin(p * Mathf.PI) * 0.028f, 0f);
                yield return null;
            }
            transform.localPosition = restPos;
            bounceRoutine = null;
        }
    }

    public class KitchenStationInteractive : MonoBehaviour
    {
        public CookingStationType stationType;
        private Vector3 restPos;
        private Coroutine bounceRoutine;

        public void Init(CookingStationType type)
        {
            stationType = type;
            restPos = transform.localPosition;
        }

        public void TriggerClickBounce()
        {
            if (bounceRoutine != null) StopCoroutine(bounceRoutine);
            bounceRoutine = StartCoroutine(BounceRoutine());
        }

        private IEnumerator BounceRoutine()
        {
            float t = 0f;
            while (t < 0.16f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.16f);
                transform.localPosition = restPos + new Vector3(0f, Mathf.Sin(p * Mathf.PI) * 0.030f, 0f);
                yield return null;
            }
            transform.localPosition = restPos;
            bounceRoutine = null;
        }
    }

    public class StationEnvironment : MonoBehaviour
    {
        public static StationEnvironment Instance { get; private set; }

        [Header("Lighting & Atmosphere")]
        public Color warmLightColor = new Color(1.0f, 0.86f, 0.68f);
        public Color lanternGlowColor = new Color(1.0f, 0.65f, 0.30f);

        [Header("Stall References")]
        public Transform counterTransform;
        public Transform bentoPlacementPoint;
        public Transform customerStandPoint;

        private Material matWoodDark;
        private Material matWoodLight;
        private Material matStoneCounter;
        private Material matBrushedSteel;
        private Material matOhitsuStaves;
        private Material matPlatformConcrete;
        private Material matYellowTactile;
        private Material matTrackGravel;
        private Material matSteelRail;
        private Material matTrainLower;
        private Material matTrainUpper;
        private Material matTrainRoof;
        private Material matGlowingWindow;
        private Material matLanternPaper;
        private Material matNorenFabric;
        private Material matHeadlightChrome;
        private Material matGlassTransparent;
        private Material matParticlePixel;

        // Animated Train 1 (Platform 2)
        private Transform trainRoot;
        private Material trainLowerMatInstance;
        private Material trainUpperMatInstance;
        private readonly List<Transform> trainDoorsLeft = new();
        private readonly List<Transform> trainDoorsRight = new();
        private readonly List<Transform> trainWheels = new();
        private ParticleSystem trainSteamPS;
        private float doorOpenAmount = 1f;
        private float targetDoorOpenAmount = 1f;
        private bool isTrainTransitioning = false;
        private int liveryIndex = 0;

        // Animated Distant Train 2
        private Transform passingTrainRoot;
        private float passingTrainCooldown = 14f;
        private bool isPassingTrainActive = false;

        // Animated Stall Props
        private readonly List<Transform> norenPanels = new();
        private readonly List<Transform> lanternPivots = new();
        private readonly List<Light> lanternLights = new();
        private Light signalGreenLight;
        private Transform clockMinuteHand;
        private Transform clockHourHand;
        private float windGustStrength = 0f;

        // Animated 4-Station Back Kitchen Line
        private readonly Dictionary<CookingStationType, KitchenStationInteractive> kitchenInteractives = new();
        private Transform boilFlameRing;
        private Transform boilPotLid;
        private Vector3 boilPotLidRestPos;
        private ParticleSystem boilSteamPS;

        private Transform simmerFlameRing;
        private Transform simmerPanPivot;
        private Vector3 simmerPanRestPos;
        private GameObject simmerFoodVisual;
        private Material matSimmerFood;
        private string lastSimmerFoodId;
        private ParticleSystem simmerSteamPS;

        private GameObject grillFoodVisual;
        private Material matGrillFood;
        private string lastGrillFoodId;
        private Material matGrillEmbers;
        private Light grillLight;
        private ParticleSystem grillSmokePS;

        private GameObject cutVeggieVisual;
        private Material matCutVeggie;
        private string lastCutFoodId;
        private Transform cutKnifePivot;
        private Vector3 cutKnifeRestPos;

        private readonly (Color lower, Color upper)[] trainLiveries =
        {
            (new Color(0.11f, 0.34f, 0.22f), new Color(0.92f, 0.88f, 0.78f)),
            (new Color(0.16f, 0.36f, 0.68f), new Color(0.95f, 0.96f, 0.98f)),
            (new Color(0.46f, 0.14f, 0.16f), new Color(0.94f, 0.89f, 0.76f))
        };

        private void Awake()
        {
            Instance = this;
            BuildMaterials();
            BuildStationPlatform();
            BuildRailTracks();
            BuildExpressTrain();
            BuildDistantTrackAndCity();
            BuildEkibenStall();
            BuildStationDecorations();
            SetupLightingAndAtmosphere();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (windGustStrength > 0f) windGustStrength = Mathf.Max(0f, windGustStrength - dt * 0.8f);

            HandleWorldTrayClicks();

            if (trainRoot != null && !isTrainTransitioning)
            {
                float idleSway = Mathf.Sin(Time.time * 2.5f) * 0.003f;
                trainRoot.position = new Vector3(trainRoot.position.x, idleSway, -6.5f);
            }

            doorOpenAmount = Mathf.MoveTowards(doorOpenAmount, targetDoorOpenAmount, dt * 2.4f);
            for (int i = 0; i < trainDoorsLeft.Count; i++)
            {
                if (trainDoorsLeft[i] != null)
                    trainDoorsLeft[i].localPosition = new Vector3(-0.34f - doorOpenAmount * 0.44f, 0f, 0f);
                if (i < trainDoorsRight.Count && trainDoorsRight[i] != null)
                    trainDoorsRight[i].localPosition = new Vector3(0.34f + doorOpenAmount * 0.44f, 0f, 0f);
            }

            if (clockMinuteHand != null)
                clockMinuteHand.localRotation = Quaternion.Euler(0f, 0f, -Time.time * 6f);
            if (clockHourHand != null)
                clockHourHand.localRotation = Quaternion.Euler(0f, 0f, -Time.time * 0.5f);

            float gustBoost = 1f + windGustStrength * 3.5f;
            for (int i = 0; i < norenPanels.Count; i++)
            {
                if (norenPanels[i] == null) continue;
                float sway = Mathf.Sin(Time.time * (1.8f + windGustStrength * 3f) + i * 0.75f) * 4.5f * gustBoost
                           + Mathf.Sin(Time.time * 4.1f + i * 1.3f) * 1.4f * gustBoost;
                norenPanels[i].localRotation = Quaternion.Euler(sway, 0f, 0f);
            }

            for (int i = 0; i < lanternPivots.Count; i++)
            {
                if (lanternPivots[i] != null)
                {
                    float swingX = Mathf.Sin(Time.time * 1.3f + i * 1.7f) * (2.2f + windGustStrength * 6f);
                    float swingZ = Mathf.Cos(Time.time * 1.05f + i * 2.1f) * (1.8f + windGustStrength * 4f);
                    lanternPivots[i].localRotation = Quaternion.Euler(swingX, 0f, swingZ);
                }
                if (i < lanternLights.Count && lanternLights[i] != null)
                {
                    float flicker = 2.0f + Mathf.Sin(Time.time * 8.5f + i * 2.3f) * 0.12f + Mathf.PerlinNoise(Time.time * 5f, i) * 0.14f;
                    lanternLights[i].intensity = flicker;
                }
            }

            if (signalGreenLight != null)
                signalGreenLight.intensity = isTrainTransitioning ? (Mathf.Sin(Time.time * 12f) > 0f ? 2.5f : 0.4f) : 1.6f;

            if (!isPassingTrainActive && passingTrainRoot != null)
            {
                passingTrainCooldown -= dt;
                if (passingTrainCooldown <= 0f)
                    StartCoroutine(PassingTrainRoutine());
            }

            UpdateKitchenStationVisuals();
        }

        private void HandleWorldTrayClicks()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Camera cam = StationSetup.Instance != null ? StationSetup.Instance.SceneCamera : Camera.main;
            if (cam == null || Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 mp = mouse.position.ReadValue();
            Ray ray = cam.ViewportPointToRay(new Vector3(mp.x / Screen.width, mp.y / Screen.height, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 12f))
            {
                var tray = hit.collider.GetComponentInParent<CounterTrayInteractive>();
                if (tray != null)
                {
                    tray.TriggerClickBounce();
                    ProceduralAudio.Instance?.PlayFoodPlaced();
                    if (tray.selectAllInstead)
                        EkibenUI.Instance?.SelectCategoryFromWorld(null);
                    else
                        EkibenUI.Instance?.SelectCategoryFromWorld(tray.category);
                    return;
                }

                var station = hit.collider.GetComponentInParent<KitchenStationInteractive>();
                if (station != null)
                {
                    if (EkibenKitchenManager.Instance != null && EkibenKitchenManager.Instance.IsStationBusy(station.stationType))
                    {
                        EkibenKitchenManager.Instance.BoostStation(station.stationType);
                    }
                    else
                    {
                        station.TriggerClickBounce();
                        ProceduralAudio.Instance?.PlayFoodPlaced();
                        FoodCategory cat = station.stationType switch
                        {
                            CookingStationType.BoilingStove => FoodCategory.Rice,
                            CookingStationType.CharcoalGrill => FoodCategory.Main,
                            CookingStationType.IngredientStove => FoodCategory.Side1,
                            _ => FoodCategory.Pickle
                        };
                        EkibenUI.Instance?.SelectCategoryFromWorld(cat);
                    }
                }
            }
        }

        public void OpenTrainDoors() => targetDoorOpenAmount = 1f;
        public void CloseTrainDoors() => targetDoorOpenAmount = 0f;
        public Vector3 GetNearestTrainDoorPosition() => new Vector3(1.5f, 0f, -4.75f);

        public void TriggerTrainDepartureAndArrival()
        {
            if (!isTrainTransitioning && trainRoot != null)
                StartCoroutine(TrainDepartureAndArrivalRoutine());
        }

        private IEnumerator TrainDepartureAndArrivalRoutine()
        {
            isTrainTransitioning = true;
            CloseTrainDoors();
            yield return new WaitForSeconds(0.55f);

            if (trainSteamPS != null) trainSteamPS.Play();
            ProceduralAudio.Instance?.PlayTrainWhistle();
            StationCameraController.Instance?.TriggerTrainRumble(1.8f);
            windGustStrength = 1.0f;

            float departDur = 2.0f;
            float t = 0f;
            while (t < departDur)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / departDur);
                float easeIn = p * p * p;
                trainRoot.position = new Vector3(Mathf.Lerp(0f, -30f, easeIn), Mathf.Sin(Time.time * 12f) * 0.004f, -6.5f);
                SpinWheels(-Time.deltaTime * Mathf.Lerp(0f, 680f, p));
                yield return null;
            }

            if (trainSteamPS != null) trainSteamPS.Stop();
            yield return new WaitForSeconds(0.6f);

            liveryIndex = (liveryIndex + 1) % trainLiveries.Length;
            var liv = trainLiveries[liveryIndex];
            if (trainLowerMatInstance != null && trainLowerMatInstance.HasProperty("_BaseColor"))
                trainLowerMatInstance.SetColor("_BaseColor", liv.lower);
            if (trainUpperMatInstance != null && trainUpperMatInstance.HasProperty("_BaseColor"))
                trainUpperMatInstance.SetColor("_BaseColor", liv.upper);

            StationCameraController.Instance?.TriggerTrainRumble(1.6f);
            windGustStrength = 0.9f;
            float arriveDur = 2.1f;
            t = 0f;
            while (t < arriveDur)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / arriveDur);
                float easeOut = 1f - Mathf.Pow(1f - p, 3f);
                trainRoot.position = new Vector3(Mathf.Lerp(30f, 0f, easeOut), Mathf.Sin(Time.time * 10f) * 0.003f, -6.5f);
                SpinWheels(-Time.deltaTime * Mathf.Lerp(620f, 0f, p));
                yield return null;
            }

            trainRoot.position = new Vector3(0f, 0f, -6.5f);
            OpenTrainDoors();
            isTrainTransitioning = false;
        }

        private void SpinWheels(float deg)
        {
            for (int i = 0; i < trainWheels.Count; i++)
            {
                if (trainWheels[i] != null)
                    trainWheels[i].Rotate(Vector3.up, deg, Space.Self);
            }
        }

        private IEnumerator PassingTrainRoutine()
        {
            isPassingTrainActive = true;
            windGustStrength = Mathf.Max(windGustStrength, 0.7f);
            float dur = 2.6f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                passingTrainRoot.position = new Vector3(Mathf.Lerp(-38f, 38f, p), 0f, -12.2f);
                yield return null;
            }
            passingTrainRoot.position = new Vector3(-38f, 0f, -12.2f);
            passingTrainCooldown = UnityEngine.Random.Range(22f, 34f);
            isPassingTrainActive = false;
        }

        private Material CreateTransparentGlassMaterial(Color tint)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            Material mat = new Material(s);
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            return mat;
        }

        private Material CreateParticleMaterial(Color tint, Texture2D softTex)
        {
            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (pShader == null) pShader = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = new Material(pShader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            if (softTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", softTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", softTex);
            }
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            return mat;
        }

        private void BuildMaterials()
        {
            Texture2D woodDarkTex = EkibenTextureGenerator.CreateWoodTexture(new Color(0.26f, 0.16f, 0.10f), new Color(0.14f, 0.08f, 0.05f), 128, 128);
            Texture2D woodLightTex = EkibenTextureGenerator.CreateWoodTexture(new Color(0.76f, 0.56f, 0.35f), new Color(0.56f, 0.37f, 0.21f), 128, 128);
            Texture2D stoneTex = EkibenTextureGenerator.CreateStoneCounterTexture(128, 64);
            Texture2D steelTex = EkibenTextureGenerator.CreateBrushedSteelTexture(64, 64);
            Texture2D staveTex = EkibenTextureGenerator.CreateOhitsuStaveTexture(128, 64);

            Texture2D concreteTex = EkibenTextureGenerator.CreateConcretePaverTexture();
            Texture2D tactileTex = EkibenTextureGenerator.CreateTactilePaverTexture();
            Texture2D norenTex = EkibenTextureGenerator.CreateNorenTexture(new Color(0.13f, 0.21f, 0.44f), new Color(0.96f, 0.94f, 0.88f));
            Texture2D lanternTex = EkibenTextureGenerator.CreateLanternTexture(new Color(1f, 0.65f, 0.25f), new Color(0.35f, 0.12f, 0.08f));

            // Flat wide ground/walls omit outline; foreground props get crisp dark espresso ink outlines
            matWoodDark = StationSetup.CreatePixelMaterial(Color.white, woodDarkTex, 0.85f, 20f);
            matWoodLight = StationSetup.CreatePixelMaterial(Color.white, woodLightTex, 1.0f, 20f);
            matStoneCounter = StationSetup.CreatePixelMaterial(Color.white, stoneTex, 1.30f, 22f);
            matBrushedSteel = StationSetup.CreatePixelMaterial(Color.white, steelTex, 1.25f, 20f);
            matOhitsuStaves = StationSetup.CreatePixelMaterial(Color.white, staveTex, 1.25f, 20f);

            matPlatformConcrete = StationSetup.CreatePixelMaterial(Color.white, concreteTex, 0f, 20f);
            matPlatformConcrete.SetTextureScale("_BaseMap", new Vector2(6f, 3f));
            matYellowTactile = StationSetup.CreatePixelMaterial(Color.white, tactileTex, 0.9f, 18f);
            matTrackGravel = StationSetup.CreatePixelMaterial(new Color(0.24f, 0.23f, 0.23f), null, 0f, 16f);
            matSteelRail = StationSetup.CreatePixelMaterial(new Color(0.74f, 0.78f, 0.83f), null, 0.9f, 20f);

            matTrainLower = StationSetup.CreatePixelMaterial(trainLiveries[0].lower, null, 1.15f, 22f);
            matTrainUpper = StationSetup.CreatePixelMaterial(trainLiveries[0].upper, null, 1.15f, 22f);
            trainLowerMatInstance = matTrainLower;
            trainUpperMatInstance = matTrainUpper;

            matTrainRoof = StationSetup.CreatePixelMaterial(new Color(0.18f, 0.18f, 0.22f), null, 1.0f, 18f);
            matGlowingWindow = StationSetup.CreatePixelMaterial(new Color(1f, 0.94f, 0.76f), null, 0.8f, 24f, new Color(0.85f, 0.72f, 0.45f));
            matLanternPaper = StationSetup.CreatePixelMaterial(Color.white, lanternTex, 1.15f, 20f, new Color(0.92f, 0.48f, 0.18f));
            matNorenFabric = StationSetup.CreatePixelMaterial(Color.white, norenTex, 1.10f, 20f);
            matHeadlightChrome = StationSetup.CreatePixelMaterial(new Color(0.90f, 0.90f, 0.94f), null, 0.9f, 20f);
            matGlassTransparent = CreateTransparentGlassMaterial(new Color(0.84f, 0.92f, 0.98f, 0.24f));
            matParticlePixel = CreateParticleMaterial(Color.white, EkibenTextureGenerator.CreatePixelSteamTexture(16));
        }

        private GameObject CreatePrimitive(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.position = pos;
            obj.transform.localScale = scale;
            if (parent != null) obj.transform.SetParent(parent, true);
            if (mat != null)
            {
                Renderer r = obj.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mat;
            }
            return obj;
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

        private void BuildStationPlatform()
        {
            GameObject platformRoot = new GameObject("Station_Platform");
            platformRoot.transform.SetParent(transform);

            CreatePrimitive(PrimitiveType.Cube, "Platform_Floor", new Vector3(0f, -0.25f, 3.0f), new Vector3(28f, 0.5f, 12f), matPlatformConcrete, platformRoot.transform);

            for (float x = -12f; x <= 12f; x += 0.8f)
            {
                CreatePrimitive(PrimitiveType.Cube, "Tactile_Tile", new Vector3(x, 0.01f, -2.5f), new Vector3(0.72f, 0.04f, 0.60f), matYellowTactile, platformRoot.transform);
            }

            Material matBackWall = StationSetup.CreatePixelMaterial(new Color(0.24f, 0.16f, 0.12f), null, 0f, 16f);
            CreatePrimitive(PrimitiveType.Cube, "Platform_BackWall", new Vector3(0f, 1.5f, 8.5f), new Vector3(28f, 3.0f, 0.4f), matBackWall, platformRoot.transform);
        }

        private void BuildRailTracks()
        {
            GameObject trackRoot = new GameObject("Station_Tracks");
            trackRoot.transform.SetParent(transform);

            CreatePrimitive(PrimitiveType.Cube, "Ballast_Bed", new Vector3(0f, -1.0f, -6.5f), new Vector3(36f, 1.0f, 7f), matTrackGravel, trackRoot.transform);
            CreatePrimitive(PrimitiveType.Cube, "Rail_Left", new Vector3(0f, -0.38f, -5.7f), new Vector3(36f, 0.22f, 0.15f), matSteelRail, trackRoot.transform);
            CreatePrimitive(PrimitiveType.Cube, "Rail_Right", new Vector3(0f, -0.38f, -7.3f), new Vector3(36f, 0.22f, 0.15f), matSteelRail, trackRoot.transform);

            for (float x = -16f; x <= 16f; x += 1.2f)
            {
                CreatePrimitive(PrimitiveType.Cube, "Track_Sleeper", new Vector3(x, -0.48f, -6.5f), new Vector3(0.35f, 0.18f, 2.6f), matWoodDark, trackRoot.transform);
            }
        }

        private void BuildExpressTrain()
        {
            GameObject trainObj = new GameObject("Retro_Express_Train");
            trainObj.transform.SetParent(transform, false);
            trainRoot = trainObj.transform;
            trainRoot.position = new Vector3(0f, 0f, -6.5f);

            Mesh lowerMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(26f, 1.38f, 2.7f), 0.12f, 2);
            CreateMeshChild("Train_LowerHull", lowerMesh, trainLowerMatInstance, trainRoot, new Vector3(0f, 0.42f, 0f), Vector3.zero, Vector3.one);

            Mesh upperMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(26f, 1.10f, 2.66f), 0.12f, 2);
            CreateMeshChild("Train_UpperBand", upperMesh, trainUpperMatInstance, trainRoot, new Vector3(0f, 1.60f, 0f), Vector3.zero, Vector3.one);

            Material matStripe = StationSetup.CreatePixelMaterial(new Color(0.88f, 0.72f, 0.24f), null, 0.8f, 18f);
            CreateMeshChild("Train_BeltStripe", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(26.02f, 0.08f, 2.72f), 0.02f, 1),
                matStripe, trainRoot, new Vector3(0f, 1.08f, 0f), Vector3.zero, Vector3.one);

            GameObject roof = CreatePrimitive(PrimitiveType.Cylinder, "Train_Roof", Vector3.zero, new Vector3(2.58f, 13f, 0.62f), matTrainRoof, trainRoot);
            roof.transform.localPosition = new Vector3(0f, 2.20f, 0f);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            Mesh acMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(2.2f, 0.28f, 1.4f), 0.06f, 1);
            for (float rx = -8f; rx <= 8f; rx += 4.0f)
                CreateMeshChild("AC_Pod", acMesh, matTrainRoof, trainRoot, new Vector3(rx, 2.58f, 0f), Vector3.zero, Vector3.one);

            Material matFrame = StationSetup.CreatePixelMaterial(new Color(0.82f, 0.84f, 0.88f), null, 0.9f, 20f);
            for (float x = -11f; x <= 11f; x += 2.15f)
            {
                if (Mathf.Abs(x - 1.5f) < 1.15f || Mathf.Abs(x + 8.0f) < 1.15f) continue;
                CreateMeshChild("Window_Frame", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(1.42f, 0.88f, 0.09f), 0.03f, 1),
                    matFrame, trainRoot, new Vector3(x, 1.60f, 1.34f), Vector3.zero, Vector3.one);
                CreateMeshChild("Train_Window", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(1.24f, 0.72f, 0.08f), 0.02f, 1),
                    matGlowingWindow, trainRoot, new Vector3(x, 1.60f, 1.36f), Vector3.zero, Vector3.one);
            }

            float[] doorX = { 1.5f, -8.0f };
            Material matDarkRecess = StationSetup.CreatePixelMaterial(new Color(0.10f, 0.12f, 0.14f), null, 0f, 16f);
            Mesh leafMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.68f, 1.98f, 0.06f), 0.02f, 1);
            Mesh doorGlassMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.38f, 0.82f, 0.07f), 0.02f, 1);

            foreach (float dx in doorX)
            {
                GameObject doorway = new GameObject("Doorway_" + dx);
                doorway.transform.SetParent(trainRoot, false);
                doorway.transform.localPosition = new Vector3(dx, 1.02f, 1.36f);

                CreateMeshChild("Door_Interior", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(1.32f, 1.96f, 0.04f), 0.02f, 1),
                    matDarkRecess, doorway.transform, new Vector3(0f, 0f, -0.04f), Vector3.zero, Vector3.one);

                GameObject leafL = CreateMeshChild("Door_Leaf_L", leafMesh, trainLowerMatInstance, doorway.transform, new Vector3(-0.34f, 0f, 0f), Vector3.zero, Vector3.one);
                CreateMeshChild("Leaf_Glass_L", doorGlassMesh, matGlowingWindow, leafL.transform, new Vector3(0f, 0.35f, 0.01f), Vector3.zero, Vector3.one);

                GameObject leafR = CreateMeshChild("Door_Leaf_R", leafMesh, trainLowerMatInstance, doorway.transform, new Vector3(0.34f, 0f, 0f), Vector3.zero, Vector3.one);
                CreateMeshChild("Leaf_Glass_R", doorGlassMesh, matGlowingWindow, leafR.transform, new Vector3(0f, 0.35f, 0.01f), Vector3.zero, Vector3.one);

                trainDoorsLeft.Add(leafL.transform);
                trainDoorsRight.Add(leafR.transform);
            }

            for (int h = -1; h <= 1; h += 2)
            {
                Vector3 hPos = new Vector3(h * 1.1f, 1.85f, 1.36f);
                CreateMeshChild("Headlight_Rim", EkibenMeshGenerator.CreateLatheMesh(new Vector2[] { new Vector2(0.11f, 0f), new Vector2(0.11f, 0.09f) }, 14, true),
                    matHeadlightChrome, trainRoot, hPos, new Vector3(90f, 0f, 0f), Vector3.one);
                GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lens.name = "Headlight_Lens";
                lens.transform.SetParent(trainRoot, false);
                lens.transform.localPosition = hPos + new Vector3(0f, 0f, 0.06f);
                lens.transform.localScale = new Vector3(0.16f, 0.16f, 0.05f);
                lens.GetComponent<Renderer>().sharedMaterial = matGlowingWindow;
            }

            CreateMeshChild("Train_DestBoard", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(2.4f, 0.34f, 0.06f), 0.02f, 1),
                matGlowingWindow, trainRoot, new Vector3(-2.6f, 2.15f, 1.36f), Vector3.zero, Vector3.one);

            for (int b = -1; b <= 1; b += 2)
            {
                Vector3 bPos = new Vector3(b * 7.5f, -0.22f, 0f);
                CreateMeshChild("Bogie_Frame", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(3.4f, 0.34f, 2.2f), 0.04f, 1),
                    matTrainRoof, trainRoot, bPos, Vector3.zero, Vector3.one);
                for (int w = -1; w <= 1; w += 2)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        wheel.name = "Steel_Wheel";
                        wheel.transform.SetParent(trainRoot, false);
                        wheel.transform.localPosition = bPos + new Vector3(w * 1.1f, -0.10f, side * 0.80f);
                        wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        wheel.transform.localScale = new Vector3(0.72f, 0.11f, 0.72f);
                        wheel.GetComponent<Renderer>().sharedMaterial = matSteelRail;
                        trainWheels.Add(wheel.transform);
                    }
                }
            }

            GameObject steamObj = new GameObject("Train_Steam_PS");
            steamObj.transform.SetParent(trainRoot, false);
            steamObj.transform.localPosition = new Vector3(4.5f, 0.15f, 1.45f);
            trainSteamPS = steamObj.AddComponent<ParticleSystem>();
            trainSteamPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = trainSteamPS.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startColor = new Color(0.95f, 0.94f, 0.92f, 0.42f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = trainSteamPS.emission;
            em.rateOverTime = 24f;
            var shape = trainSteamPS.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            trainSteamPS.transform.localRotation = Quaternion.Euler(-20f, 0f, -65f);
            trainSteamPS.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticlePixel;
            trainSteamPS.Stop();
        }

        private void BuildDistantTrackAndCity()
        {
            GameObject distRoot = new GameObject("Distant_Background");
            distRoot.transform.SetParent(transform);

            CreatePrimitive(PrimitiveType.Cube, "Dist_Ballast", new Vector3(0f, -1.0f, -12.2f), new Vector3(42f, 1.0f, 5f), matTrackGravel, distRoot.transform);
            CreatePrimitive(PrimitiveType.Cube, "Dist_Rail_L", new Vector3(0f, -0.38f, -11.4f), new Vector3(42f, 0.2f, 0.14f), matSteelRail, distRoot.transform);
            CreatePrimitive(PrimitiveType.Cube, "Dist_Rail_R", new Vector3(0f, -0.38f, -13.0f), new Vector3(42f, 0.2f, 0.14f), matSteelRail, distRoot.transform);

            Material matCity = StationSetup.CreatePixelMaterial(new Color(0.11f, 0.11f, 0.16f), null, 0.8f, 14f);
            Material matCityWin = StationSetup.CreatePixelMaterial(new Color(1f, 0.85f, 0.55f), null, 0f, 16f, new Color(0.95f, 0.72f, 0.38f));
            for (int i = -6; i <= 6; i++)
            {
                float bx = i * 3.8f;
                float bh = 5.5f + Mathf.Abs(Mathf.Sin(i * 1.9f)) * 5.0f;
                float bz = -20f - (Mathf.Abs(i) % 2) * 2.5f;
                CreatePrimitive(PrimitiveType.Cube, "City_Tower_" + i, new Vector3(bx, bh * 0.5f - 1f, bz), new Vector3(2.8f, bh, 2.8f), matCity, distRoot.transform);
                for (int w = 0; w < 3; w++)
                    CreatePrimitive(PrimitiveType.Cube, "Tower_Win", new Vector3(bx + (w - 1) * 0.65f, bh * 0.6f, bz + 1.42f), new Vector3(0.32f, 0.45f, 0.04f), matCityWin, distRoot.transform);
            }

            GameObject sigPost = new GameObject("Railway_Signal_Post");
            sigPost.transform.SetParent(distRoot.transform);
            sigPost.transform.position = new Vector3(-4.2f, 0f, -3.2f);
            CreatePrimitive(PrimitiveType.Cylinder, "Signal_Pole", sigPost.transform.position + new Vector3(0f, 1.5f, 0f), new Vector3(0.10f, 1.5f, 0.10f), matTrainRoof, sigPost.transform);
            CreatePrimitive(PrimitiveType.Cube, "Signal_Head", sigPost.transform.position + new Vector3(0f, 2.8f, 0f), new Vector3(0.28f, 0.62f, 0.22f), matTrainRoof, sigPost.transform);
            Material matGreenSig = StationSetup.CreatePixelMaterial(new Color(0.2f, 0.95f, 0.4f), null, 0.6f, 18f, new Color(0.3f, 1.4f, 0.5f));
            CreatePrimitive(PrimitiveType.Sphere, "Signal_Lamp", sigPost.transform.position + new Vector3(0f, 2.94f, 0.10f), Vector3.one * 0.14f, matGreenSig, sigPost.transform);
            signalGreenLight = new GameObject("Signal_Light").AddComponent<Light>();
            signalGreenLight.transform.SetParent(sigPost.transform, false);
            signalGreenLight.transform.localPosition = new Vector3(0f, 2.94f, 0.25f);
            signalGreenLight.type = LightType.Point;
            signalGreenLight.color = new Color(0.2f, 1f, 0.45f);
            signalGreenLight.range = 3.0f;
            signalGreenLight.intensity = 1.6f;

            GameObject passObj = new GameObject("Passing_Express_Train");
            passObj.transform.SetParent(distRoot.transform, false);
            passingTrainRoot = passObj.transform;
            passingTrainRoot.position = new Vector3(-38f, 0f, -12.2f);
            Material matPassBody = StationSetup.CreatePixelMaterial(new Color(0.92f, 0.94f, 0.96f), null, 1.0f, 20f);
            Material matPassStripe = StationSetup.CreatePixelMaterial(new Color(0.12f, 0.34f, 0.72f), null, 0.8f, 20f);
            CreateMeshChild("Pass_Body", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(22f, 2.3f, 2.5f), 0.15f, 1), matPassBody, passingTrainRoot, new Vector3(0f, 1.0f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Pass_Stripe", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(22.02f, 0.35f, 2.54f), 0.04f, 1), matPassStripe, passingTrainRoot, new Vector3(0f, 0.9f, 0f), Vector3.zero, Vector3.one);
            for (float px = -9f; px <= 9f; px += 2.0f)
                CreateMeshChild("Pass_Win", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(1.2f, 0.55f, 0.06f), 0.02f, 1), matGlowingWindow, passingTrainRoot, new Vector3(px, 1.5f, 1.25f), Vector3.zero, Vector3.one);
        }

        private void BuildEkibenStall()
        {
            GameObject stallObj = new GameObject("Ekiben_Stall");
            stallObj.transform.SetParent(transform);

            Vector3 stallCenter = new Vector3(0f, 0f, 1.32f);

            // Cedar Base + Weathered Stone Prep Counter Top (matching reference image)
            GameObject counter = CreateMeshChild("Counter_Base",
                EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(4.6f, 0.90f, 1.24f), 0.03f, 1),
                matWoodDark, stallObj.transform, stallCenter + new Vector3(0f, 0.45f, 0f), Vector3.zero, Vector3.one);
            counterTransform = counter.transform;

            GameObject counterTop = CreateMeshChild("Counter_Top",
                EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(4.8f, 0.10f, 1.44f), 0.022f, 2),
                matStoneCounter, stallObj.transform, stallCenter + new Vector3(0f, 0.91f, 0f), Vector3.zero, Vector3.one);
            counterTop.AddComponent<BoxCollider>();

            // Pillars supporting stall roof
            Vector3[] pillarOffsets = {
                new Vector3(-2.25f, 1.6f, -0.55f),
                new Vector3(2.25f, 1.6f, -0.55f),
                new Vector3(-2.25f, 1.6f, 0.55f),
                new Vector3(2.25f, 1.6f, 0.55f)
            };
            foreach (var offset in pillarOffsets)
                CreatePrimitive(PrimitiveType.Cylinder, "Stall_Pillar", stallCenter + offset, new Vector3(0.12f, 1.4f, 0.12f), matWoodDark, stallObj.transform);

            GameObject roof = CreatePrimitive(PrimitiveType.Cube, "Stall_Roof", stallCenter + new Vector3(0f, 3.05f, 0f), new Vector3(5.4f, 0.15f, 2.0f), matWoodDark, stallObj.transform);
            roof.transform.rotation = Quaternion.Euler(6f, 0f, 0f);

            // Bamboo Rod + 5-Panel Split Swaying Noren Curtains
            Vector3 norenRodPos = new Vector3(0f, 2.66f, 0.65f);
            CreatePrimitive(PrimitiveType.Cylinder, "Noren_Rod", norenRodPos, new Vector3(0.035f, 2.35f, 0.035f), matWoodLight, stallObj.transform).transform.rotation = Quaternion.Euler(0f, 0f, 90f);

            for (int p = 0; p < 5; p++)
            {
                float px = (p - 2) * 0.72f;
                GameObject hinge = new GameObject("Noren_Panel_Pivot_" + p);
                hinge.transform.SetParent(stallObj.transform, false);
                hinge.transform.position = norenRodPos + new Vector3(px, 0f, 0f);
                CreateMeshChild("Noren_Cloth",
                    EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.66f, 0.42f, 0.018f), 0.004f, 1),
                    matNorenFabric, hinge.transform, new Vector3(0f, -0.21f, 0f), Vector3.zero, Vector3.one);
                norenPanels.Add(hinge.transform);
            }

            // Two Swinging Ribbed Paper Lanterns
            CreateLantern(new Vector3(1.68f, 2.60f, 0.65f), stallObj.transform);
            CreateLantern(new Vector3(-1.68f, 2.60f, 0.65f), stallObj.transform);

            // --- Reference-Image Back Row of 5 Brushed Stainless-Steel Gastronorm Food Trays ---
            float trayY = 0.96f;
            float trayZ = 0.88f;

            // Tray 1 (Screen Far-Left, X = +0.94): Stacked Spare Empty Stainless-Steel Trays
            GameObject tray1 = BuildSteelTray("Tray_1_Spare", new Vector3(0.94f, trayY, trayZ), stallObj.transform, true);
            tray1.AddComponent<CounterTrayInteractive>().Init(FoodCategory.Rice, true);

            // Tray 2 (Screen Mid-Left, X = +0.49): Glazed Brown Teriyaki/Gyutan Meat Slices + Steam
            GameObject tray2 = BuildSteelTray("Tray_2_Meats", new Vector3(0.49f, trayY, trayZ), stallObj.transform, false);
            PopulateTrayMeats(tray2.transform);
            AttachCounterSteam(tray2.transform, new Vector3(0f, 0.11f, 0f), 2.5f);
            tray2.AddComponent<CounterTrayInteractive>().Init(FoodCategory.Main);

            // Tray 3 (Screen Center, X = +0.04): Grilled Orange Salmon + 2 Scalloped Renkon Slices + Steam
            GameObject tray3 = BuildSteelTray("Tray_3_Salmon_Renkon", new Vector3(0.04f, trayY, trayZ), stallObj.transform, false);
            PopulateTraySalmonAndRenkon(tray3.transform);
            AttachCounterSteam(tray3.transform, new Vector3(0f, 0.11f, 0f), 2.5f);
            tray3.AddComponent<CounterTrayInteractive>().Init(FoodCategory.Side2);

            // Tray 4 (Screen Mid-Right, X = -0.41): 3 Golden Layered Tamagoyaki Blocks + Steam
            GameObject tray4 = BuildSteelTray("Tray_4_Tamagoyaki", new Vector3(-0.41f, trayY, trayZ), stallObj.transform, false);
            PopulateTrayTamagoyaki(tray4.transform);
            AttachCounterSteam(tray4.transform, new Vector3(0f, 0.11f, 0f), 2.2f);
            tray4.AddComponent<CounterTrayInteractive>().Init(FoodCategory.Side1);

            // Tray 5 (Screen Far-Right, X = -0.86): Sliced Green & Purple/Magenta Pickles
            GameObject tray5 = BuildSteelTray("Tray_5_Pickles", new Vector3(-0.86f, trayY, trayZ), stallObj.transform, false);
            PopulateTrayPickles(tray5.transform);
            tray5.AddComponent<CounterTrayInteractive>().Init(FoodCategory.Pickle);

            // --- Front-Right (X = -0.74, Z = 1.36): Wooden Ohitsu Rice Tub with Iron Hoops & Red Shamoji Handle ---
            BuildOhitsuRiceTub(new Vector3(-0.74f, 0.96f, 1.36f), stallObj.transform);

            // --- Far-Left (X = +1.60, Z = 1.38): Transparent Glass Display Case w/ Sample Ekiben ---
            Vector3 casePos = new Vector3(1.60f, 0.96f, 1.38f);
            CreateMeshChild("Display_Base", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.68f, 0.05f, 0.44f), 0.010f, 1),
                matWoodDark, stallObj.transform, casePos + new Vector3(0f, 0.025f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Display_Glass", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.64f, 0.24f, 0.40f), 0.010f, 1),
                matGlassTransparent, stallObj.transform, casePos + new Vector3(0f, 0.17f, 0f), Vector3.zero, Vector3.one);

            Material matSample1 = StationSetup.CreatePixelMaterial(new Color(0.20f, 0.42f, 0.78f), null, 0.9f, 18f);
            Material matSample2 = StationSetup.CreatePixelMaterial(new Color(0.86f, 0.30f, 0.22f), null, 0.9f, 18f);
            CreateMeshChild("Sample_Bento_1", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.22f, 0.06f, 0.16f), 0.010f, 1),
                matSample1, stallObj.transform, casePos + new Vector3(-0.14f, 0.08f, 0f), new Vector3(0f, 14f, 0f), Vector3.one);
            CreateMeshChild("Sample_Bento_2", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.22f, 0.06f, 0.16f), 0.010f, 1),
                matSample2, stallObj.transform, casePos + new Vector3(0.14f, 0.08f, 0.02f), new Vector3(0f, -12f, 0f), Vector3.one);

            // Placement markers
            GameObject bentoPoint = new GameObject("Bento_Placement_Point");
            bentoPoint.transform.SetParent(stallObj.transform);
            bentoPoint.transform.position = new Vector3(0.06f, 1.00f, 1.36f);
            bentoPlacementPoint = bentoPoint.transform;

            GameObject custPoint = new GameObject("Customer_Stand_Point");
            custPoint.transform.SetParent(stallObj.transform);
            custPoint.transform.position = new Vector3(-0.72f, 0f, -0.46f);
            customerStandPoint = custPoint.transform;

            BuildBackKitchenLine(stallObj.transform);
        }

        private void BuildBackKitchenLine(Transform stallParent)
        {
            GameObject kRoot = new GameObject("Back_Kitchen_Line");
            kRoot.transform.SetParent(stallParent, false);
            kitchenInteractives.Clear();

            Vector3 lineCenter = new Vector3(0f, 0f, 4.22f);

            // Cedar Base + Weathered Stone Kitchen Prep Counter (behind vendor)
            CreateMeshChild("Kitchen_Base", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(3.50f, 0.90f, 0.92f), 0.03f, 1),
                matWoodDark, kRoot.transform, lineCenter + new Vector3(0f, 0.45f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Kitchen_Top", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(3.60f, 0.10f, 1.00f), 0.022f, 2),
                matStoneCounter, kRoot.transform, lineCenter + new Vector3(0f, 0.91f, 0f), Vector3.zero, Vector3.one);

            // Warm Showa Tiled Kitchen Back Wall + Steel Exhaust Range Hood
            Material matTileWall = StationSetup.CreatePixelMaterial(new Color(0.84f, 0.80f, 0.72f), null, 0.8f, 18f);
            CreateMeshChild("Kitchen_Back_Wall", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(4.20f, 2.20f, 0.10f), 0.02f, 1),
                matTileWall, kRoot.transform, new Vector3(0f, 1.95f, 4.78f), Vector3.zero, Vector3.one);

            CreateMeshChild("Range_Hood", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(2.10f, 0.34f, 0.78f), 0.03f, 1),
                matBrushedSteel, kRoot.transform, new Vector3(-0.30f, 2.42f, 4.30f), Vector3.zero, Vector3.one);

            GameObject hoodDuct = CreateMeshChild("Hood_Chimney", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.48f, 0.65f, 0.36f), 0.02f, 1),
                matBrushedSteel, kRoot.transform, new Vector3(-0.30f, 2.86f, 4.42f), Vector3.zero, Vector3.one);

            Light kitchenLight = new GameObject("Kitchen_Work_Light").AddComponent<Light>();
            kitchenLight.transform.SetParent(kRoot.transform, false);
            kitchenLight.transform.position = new Vector3(0f, 2.20f, 3.65f);
            kitchenLight.type = LightType.Point;
            kitchenLight.color = new Color(1.0f, 0.92f, 0.80f);
            kitchenLight.range = 5.5f;
            kitchenLight.intensity = 1.8f;

            Material matCastIron = StationSetup.CreatePixelMaterial(new Color(0.14f, 0.14f, 0.16f), null, 1.0f, 18f);
            Material matBrassKnob = StationSetup.CreatePixelMaterial(new Color(0.90f, 0.72f, 0.24f), null, 0.6f, 18f);
            Material matFlameBlue = StationSetup.CreatePixelMaterial(new Color(0.28f, 0.72f, 1.0f), null, 0f, 20f, new Color(0.30f, 0.82f, 1.4f));
            Material matFlameAmber = StationSetup.CreatePixelMaterial(new Color(1.0f, 0.62f, 0.18f), null, 0f, 20f, new Color(1.3f, 0.65f, 0.16f));

            float sy = 0.96f;
            float sz = 4.22f;

            // --- STATION 1: Rice Boiling Stove (X = -0.90) ---
            GameObject boilRoot = CreateKitchenStationRoot("Station_Boiling_Stove", CookingStationType.BoilingStove, new Vector3(-0.90f, sy, sz), kRoot.transform);
            CreateMeshChild("Stove_Body", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.52f, 0.10f, 0.50f), 0.014f, 1),
                matBrushedSteel, boilRoot.transform, new Vector3(0f, 0.05f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Knob", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.05f, 0.04f, 0.04f), 0.008f, 1),
                matBrassKnob, boilRoot.transform, new Vector3(0f, 0.05f, -0.26f), Vector3.zero, Vector3.one);
            BuildStoveTrivet(boilRoot.transform, matCastIron);
            GameObject bFlame = CreateMeshChild("Flame_Ring", EkibenMeshGenerator.CreateTorusMesh(0.10f, 0.016f, 14, 6),
                matFlameBlue, boilRoot.transform, new Vector3(0f, 0.108f, 0f), Vector3.zero, new Vector3(0.6f, 0.4f, 0.6f));
            boilFlameRing = bFlame.transform;

            Mesh hagamaMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(0.14f, 0f),
                new Vector2(0.17f, 0.05f),
                new Vector2(0.19f, 0.12f),
                new Vector2(0.15f, 0.18f),
                new Vector2(0.14f, 0.20f)
            }, 18, false);
            CreateMeshChild("Hagama_Kettle", hagamaMesh, matCastIron, boilRoot.transform, new Vector3(0f, 0.124f, 0f), Vector3.zero, Vector3.one);
            GameObject bLid = CreateMeshChild("Wooden_Pot_Lid", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.32f, 0.028f, 0.32f), 0.007f, 1),
                matWoodLight, boilRoot.transform, new Vector3(0f, 0.332f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Lid_Handle", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.12f, 0.030f, 0.036f), 0.006f, 1),
                matWoodDark, bLid.transform, new Vector3(0f, 0.024f, 0f), Vector3.zero, Vector3.one);
            boilPotLid = bLid.transform;
            boilPotLidRestPos = boilPotLid.localPosition;
            boilSteamPS = CreateKitchenParticleSystem("Boil_Steam_PS", boilRoot.transform, new Vector3(0f, 0.365f, 0f), new Color(1f, 0.99f, 0.96f, 0.56f), 10f, 0.11f, 0.24f);

            // --- STATION 2: Ingredient Stove (X = -0.30) ---
            GameObject simmerRoot = CreateKitchenStationRoot("Station_Ingredient_Stove", CookingStationType.IngredientStove, new Vector3(-0.30f, sy, sz), kRoot.transform);
            CreateMeshChild("Stove_Body", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.52f, 0.10f, 0.50f), 0.014f, 1),
                matBrushedSteel, simmerRoot.transform, new Vector3(0f, 0.05f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Knob", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.05f, 0.04f, 0.04f), 0.008f, 1),
                matBrassKnob, simmerRoot.transform, new Vector3(0f, 0.05f, -0.26f), Vector3.zero, Vector3.one);
            BuildStoveTrivet(simmerRoot.transform, matCastIron);
            GameObject sFlame = CreateMeshChild("Flame_Ring", EkibenMeshGenerator.CreateTorusMesh(0.10f, 0.016f, 14, 6),
                matFlameAmber, simmerRoot.transform, new Vector3(0f, 0.108f, 0f), Vector3.zero, new Vector3(0.6f, 0.4f, 0.6f));
            simmerFlameRing = sFlame.transform;

            GameObject panObj = new GameObject("Simmer_Pan");
            panObj.transform.SetParent(simmerRoot.transform, false);
            panObj.transform.localPosition = new Vector3(0f, 0.130f, 0f);
            simmerPanPivot = panObj.transform;
            simmerPanRestPos = simmerPanPivot.localPosition;
            Mesh panMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(0.13f, 0f),
                new Vector2(0.165f, 0.032f),
                new Vector2(0.18f, 0.076f),
                new Vector2(0.164f, 0.076f),
                new Vector2(0.125f, 0.022f),
                new Vector2(0f, 0.022f)
            }, 18, false);
            Material matCopperPan = StationSetup.CreatePixelMaterial(new Color(0.56f, 0.30f, 0.18f), null, 0.95f, 18f);
            CreateMeshChild("Pan_Bowl", panMesh, matCopperPan, simmerPanPivot, Vector3.zero, Vector3.zero, Vector3.one);
            CreateMeshChild("Pan_Handle", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.038f, 0.022f, 0.17f), 0.006f, 1),
                matWoodDark, simmerPanPivot, new Vector3(0.125f, 0.092f, -0.205f), new Vector3(18f, -32f, 0f), Vector3.one);

            matSimmerFood = StationSetup.CreatePixelMaterial(new Color(0.95f, 0.78f, 0.22f), null, 0.9f, 18f);
            simmerFoodVisual = new GameObject("Simmer_Food_Visual");
            simmerFoodVisual.transform.SetParent(simmerPanPivot, false);
            simmerFoodVisual.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            CreateMeshChild("Food_Chunk_L", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.12f, 0.05f, 0.10f), 0.012f, 1), matSimmerFood, simmerFoodVisual.transform, new Vector3(-0.04f, 0f, 0f), new Vector3(0f, 12f, 0f), Vector3.one);
            CreateMeshChild("Food_Chunk_R", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.11f, 0.05f, 0.10f), 0.012f, 1), matSimmerFood, simmerFoodVisual.transform, new Vector3(0.05f, 0.01f, 0.02f), new Vector3(0f, -18f, 0f), Vector3.one);
            simmerFoodVisual.SetActive(false);
            simmerSteamPS = CreateKitchenParticleSystem("Simmer_Steam_PS", simmerRoot.transform, new Vector3(0f, 0.24f, 0f), new Color(1f, 0.97f, 0.90f, 0.50f), 8f, 0.09f, 0.18f);

            // --- STATION 3: Charcoal Grill (X = +0.30) ---
            GameObject grillRoot = CreateKitchenStationRoot("Station_Charcoal_Grill", CookingStationType.CharcoalGrill, new Vector3(0.30f, sy, sz), kRoot.transform);
            CreateMeshChild("Shichirin_Box", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.52f, 0.15f, 0.46f), 0.016f, 1),
                matCastIron, grillRoot.transform, new Vector3(0f, 0.075f, 0f), Vector3.zero, Vector3.one);
            matGrillEmbers = StationSetup.CreatePixelMaterial(new Color(0.86f, 0.26f, 0.08f), null, 0f, 16f, new Color(0.6f, 0.18f, 0.04f));
            CreateMeshChild("Charcoal_Bed", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.42f, 0.03f, 0.36f), 0.008f, 1),
                matGrillEmbers, grillRoot.transform, new Vector3(0f, 0.142f, 0f), Vector3.zero, Vector3.one);
            for (int g = -2; g <= 2; g++)
            {
                CreateMeshChild("Grate_Bar_" + g, EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.44f, 0.014f, 0.018f), 0.004f, 1),
                    matBrushedSteel, grillRoot.transform, new Vector3(0f, 0.165f, g * 0.075f), Vector3.zero, Vector3.one);
            }

            matGrillFood = StationSetup.CreatePixelMaterial(new Color(0.92f, 0.45f, 0.30f), null, 0.95f, 18f);
            grillFoodVisual = new GameObject("Grill_Food_Visual");
            grillFoodVisual.transform.SetParent(grillRoot.transform, false);
            grillFoodVisual.transform.localPosition = new Vector3(0f, 0.185f, 0f);
            Mesh cutMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.15f, 0.042f, 0.11f), 0.012f, 1);
            CreateMeshChild("Grill_Cut_1", cutMesh, matGrillFood, grillFoodVisual.transform, new Vector3(-0.09f, 0f, 0f), new Vector3(0f, 10f, 0f), Vector3.one);
            CreateMeshChild("Grill_Cut_2", cutMesh, matGrillFood, grillFoodVisual.transform, new Vector3(0.09f, 0f, 0.02f), new Vector3(0f, -12f, 0f), Vector3.one);
            grillFoodVisual.SetActive(false);

            grillLight = new GameObject("Grill_Ember_Light").AddComponent<Light>();
            grillLight.transform.SetParent(grillRoot.transform, false);
            grillLight.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            grillLight.type = LightType.Point;
            grillLight.color = new Color(1.0f, 0.48f, 0.16f);
            grillLight.range = 1.8f;
            grillLight.intensity = 0.6f;
            grillSmokePS = CreateKitchenParticleSystem("Grill_Smoke_PS", grillRoot.transform, new Vector3(0f, 0.21f, 0f), new Color(0.88f, 0.85f, 0.82f, 0.48f), 9f, 0.10f, 0.22f);

            // --- STATION 4: Vegetable Cutting Station (X = +0.90) ---
            GameObject cutRoot = CreateKitchenStationRoot("Station_Cutting_Board", CookingStationType.CuttingStation, new Vector3(0.90f, sy, sz), kRoot.transform);
            CreateMeshChild("Manaita_Board", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.52f, 0.06f, 0.44f), 0.012f, 2),
                matWoodLight, cutRoot.transform, new Vector3(0f, 0.03f, 0f), Vector3.zero, Vector3.one);
            Material matCeramic = StationSetup.CreatePixelMaterial(new Color(0.24f, 0.38f, 0.48f), null, 0.85f, 18f);
            Mesh bowlMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[] { new Vector2(0.06f, 0f), new Vector2(0.085f, 0.06f), new Vector2(0.075f, 0.06f) }, 14, false);
            CreateMeshChild("Prep_Bowl", bowlMesh, matCeramic, cutRoot.transform, new Vector3(0.17f, 0.06f, 0.12f), Vector3.zero, Vector3.one);

            matCutVeggie = StationSetup.CreatePixelMaterial(new Color(0.45f, 0.78f, 0.28f), null, 0.9f, 18f);
            cutVeggieVisual = new GameObject("Cut_Veggie_Visual");
            cutVeggieVisual.transform.SetParent(cutRoot.transform, false);
            cutVeggieVisual.transform.localPosition = new Vector3(-0.04f, 0.08f, 0f);
            Mesh sliceMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.055f, 0.032f, 0.075f), 0.008f, 1);
            for (int v = -1; v <= 1; v++)
            {
                CreateMeshChild("Veg_Slice_" + v, sliceMesh, matCutVeggie, cutVeggieVisual.transform, new Vector3(v * 0.065f, 0f, (v % 2) * 0.02f), Vector3.zero, Vector3.one);
            }
            cutVeggieVisual.SetActive(false);

            GameObject knifePivot = new GameObject("Santoku_Knife_Pivot");
            knifePivot.transform.SetParent(cutRoot.transform, false);
            knifePivot.transform.localPosition = new Vector3(0.02f, 0.115f, -0.02f);
            cutKnifePivot = knifePivot.transform;
            cutKnifeRestPos = cutKnifePivot.localPosition;
            CreateMeshChild("Knife_Blade", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.20f, 0.062f, 0.016f), 0.003f, 1),
                matBrushedSteel, cutKnifePivot, new Vector3(-0.06f, 0f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Knife_Handle", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.11f, 0.036f, 0.028f), 0.006f, 1),
                matWoodDark, cutKnifePivot, new Vector3(0.09f, 0.012f, 0f), Vector3.zero, Vector3.one);
        }

        private void BuildStoveTrivet(Transform stoveRoot, Material matIron)
        {
            CreateMeshChild("Trivet_Ring", EkibenMeshGenerator.CreateTorusMesh(0.145f, 0.011f, 16, 6),
                matIron, stoveRoot, new Vector3(0f, 0.112f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Trivet_Bar_X", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.31f, 0.016f, 0.018f), 0.004f, 1),
                matIron, stoveRoot, new Vector3(0f, 0.114f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Trivet_Bar_Z", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.018f, 0.016f, 0.31f), 0.004f, 1),
                matIron, stoveRoot, new Vector3(0f, 0.114f, 0f), Vector3.zero, Vector3.one);
        }

        private GameObject CreateKitchenStationRoot(string name, CookingStationType stationType, Vector3 worldPos, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.14f, 0f);
            col.size = new Vector3(0.56f, 0.34f, 0.54f);
            var interactive = go.AddComponent<KitchenStationInteractive>();
            interactive.Init(stationType);
            kitchenInteractives[stationType] = interactive;
            return go;
        }

        private ParticleSystem CreateKitchenParticleSystem(string name, Transform parent, Vector3 localPos, Color tint, float rate, float minSize, float maxSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = tint;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.09f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.60f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticlePixel;
            return ps;
        }

        public void PulseKitchenStation(CookingStationType station)
        {
            if (kitchenInteractives.TryGetValue(station, out var interactive) && interactive != null)
                interactive.TriggerClickBounce();
        }

        private void UpdateKitchenStationVisuals()
        {
            var kitchen = EkibenKitchenManager.Instance;
            if (kitchen == null) return;

            // 1. Boiling Stove
            CookingJob boilJob = kitchen.GetJobForStation(CookingStationType.BoilingStove);
            bool isBoiling = boilJob != null;
            if (boilFlameRing != null)
            {
                float fs = isBoiling ? 1.0f + 0.08f * Mathf.Sin(Time.time * 18f) : 0.45f;
                boilFlameRing.localScale = new Vector3(fs, isBoiling ? 1.0f : 0.3f, fs);
            }
            if (boilPotLid != null)
            {
                if (isBoiling)
                {
                    float rattle = Mathf.Abs(Mathf.Sin(Time.time * 24f)) * 0.016f;
                    boilPotLid.localPosition = boilPotLidRestPos + new Vector3(0f, rattle, 0f);
                    boilPotLid.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 19f) * 3.5f, 0f, Mathf.Cos(Time.time * 22f) * 3.5f);
                }
                else
                {
                    boilPotLid.localPosition = boilPotLidRestPos;
                    boilPotLid.localRotation = Quaternion.identity;
                }
            }
            ToggleStationParticles(boilSteamPS, isBoiling);

            // 2. Ingredient Stove
            CookingJob simmerJob = kitchen.GetJobForStation(CookingStationType.IngredientStove);
            bool isSimmering = simmerJob != null;
            if (simmerFlameRing != null)
            {
                float fs = isSimmering ? 1.0f + 0.08f * Mathf.Sin(Time.time * 16f) : 0.45f;
                simmerFlameRing.localScale = new Vector3(fs, isSimmering ? 1.0f : 0.3f, fs);
            }
            if (simmerFoodVisual != null)
            {
                simmerFoodVisual.SetActive(isSimmering);
                if (isSimmering)
                {
                    SyncStationFoodColor(simmerJob.foodId, matSimmerFood, ref lastSimmerFoodId);
                    simmerFoodVisual.transform.localPosition = new Vector3(0f, 0.055f + Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.012f, 0f);
                }
            }
            if (simmerPanPivot != null)
            {
                simmerPanPivot.localPosition = isSimmering
                    ? simmerPanRestPos + new Vector3(Mathf.Sin(Time.time * 9f) * 0.008f, 0f, 0f)
                    : simmerPanRestPos;
            }
            ToggleStationParticles(simmerSteamPS, isSimmering);

            // 3. Charcoal Grill
            CookingJob grillJob = kitchen.GetJobForStation(CookingStationType.CharcoalGrill);
            bool isGrilling = grillJob != null;
            if (grillFoodVisual != null)
            {
                grillFoodVisual.SetActive(isGrilling);
                if (isGrilling)
                {
                    SyncStationFoodColor(grillJob.foodId, matGrillFood, ref lastGrillFoodId);
                    grillFoodVisual.transform.localPosition = new Vector3(0f, 0.185f + Mathf.Sin(Time.time * 16f) * 0.006f, 0f);
                }
            }
            if (matGrillEmbers != null && matGrillEmbers.HasProperty("_EmissionColor"))
            {
                float glow = isGrilling ? 1.35f + 0.35f * Mathf.Sin(Time.time * 11f) : 0.45f;
                matGrillEmbers.SetColor("_EmissionColor", new Color(1.0f, 0.32f, 0.06f) * glow);
            }
            if (grillLight != null)
                grillLight.intensity = isGrilling ? 1.8f + Mathf.Sin(Time.time * 14f) * 0.45f : 0.5f;
            ToggleStationParticles(grillSmokePS, isGrilling);

            // 4. Cutting Station
            CookingJob cutJob = kitchen.GetJobForStation(CookingStationType.CuttingStation);
            bool isCutting = cutJob != null;
            if (cutVeggieVisual != null)
            {
                cutVeggieVisual.SetActive(isCutting);
                if (isCutting)
                    SyncStationFoodColor(cutJob.foodId, matCutVeggie, ref lastCutFoodId);
            }
            if (cutKnifePivot != null)
            {
                if (isCutting)
                {
                    float chop = Mathf.Abs(Mathf.Sin(Time.time * 18f));
                    cutKnifePivot.localPosition = cutKnifeRestPos + new Vector3(0f, chop * 0.065f, 0f);
                    cutKnifePivot.localRotation = Quaternion.Euler(0f, 0f, -chop * 22f);
                }
                else
                {
                    cutKnifePivot.localPosition = cutKnifeRestPos + new Vector3(0f, -0.012f, 0f);
                    cutKnifePivot.localRotation = Quaternion.Euler(0f, 0f, 8f);
                }
            }
        }

        private void SyncStationFoodColor(string foodId, Material targetMat, ref string lastId)
        {
            if (targetMat == null || foodId == lastId) return;
            lastId = foodId;
            if (EkibenDatabase.Foods.TryGetValue(foodId, out var food))
            {
                targetMat.color = food.primaryColor;
                if (targetMat.HasProperty("_BaseColor"))
                    targetMat.SetColor("_BaseColor", food.primaryColor);
            }
        }

        private void ToggleStationParticles(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            if (active && !ps.isPlaying) ps.Play();
            else if (!active && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private GameObject BuildSteelTray(string name, Vector3 worldPos, Transform parent, bool stackedDouble)
        {
            GameObject tray = new GameObject(name);
            tray.transform.SetParent(parent, false);
            tray.transform.position = worldPos;

            float w = 0.40f;
            float d = 0.34f;
            float h = stackedDouble ? 0.14f : 0.105f;
            float wall = 0.022f;

            Material matDarkInterior = StationSetup.CreatePixelMaterial(new Color(0.32f, 0.36f, 0.39f), null, 0.4f, 18f);

            // Tray base + 4 rim walls so interior cavity is crisp & recessed
            CreateMeshChild("Tray_Floor", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(w, 0.024f, d), 0.008f, 1),
                matDarkInterior, tray.transform, new Vector3(0f, 0.012f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Tray_Wall_F", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(w, h, wall), 0.006f, 1),
                matBrushedSteel, tray.transform, new Vector3(0f, h * 0.5f, -d * 0.5f + wall * 0.5f), Vector3.zero, Vector3.one);
            CreateMeshChild("Tray_Wall_B", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(w, h, wall), 0.006f, 1),
                matBrushedSteel, tray.transform, new Vector3(0f, h * 0.5f, d * 0.5f - wall * 0.5f), Vector3.zero, Vector3.one);
            CreateMeshChild("Tray_Wall_L", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(wall, h, d - wall), 0.006f, 1),
                matBrushedSteel, tray.transform, new Vector3(-w * 0.5f + wall * 0.5f, h * 0.5f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Tray_Wall_R", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(wall, h, d - wall), 0.006f, 1),
                matBrushedSteel, tray.transform, new Vector3(w * 0.5f - wall * 0.5f, h * 0.5f, 0f), Vector3.zero, Vector3.one);

            if (stackedDouble)
            {
                // Double rim groove for stacked spare hotel pans
                Material matSeam = StationSetup.CreatePixelMaterial(new Color(0.24f, 0.27f, 0.30f), null, 0f, 16f);
                CreateMeshChild("Stack_Seam", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(w + 0.006f, 0.012f, d + 0.006f), 0.003f, 1),
                    matSeam, tray.transform, new Vector3(0f, 0.068f, 0f), Vector3.zero, Vector3.one);
            }

            BoxCollider col = tray.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, h * 0.5f, 0f);
            col.size = new Vector3(w, h + 0.04f, d);
            return tray;
        }

        private void PopulateTrayMeats(Transform tray)
        {
            Texture2D meatTex = EkibenTextureGenerator.CreateCharGrillTexture(new Color(0.62f, 0.30f, 0.14f), new Color(0.32f, 0.14f, 0.06f));
            Material matMeat = StationSetup.CreatePixelMaterial(Color.white, meatTex, 0.95f, 18f);
            Mesh pieceMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.088f, 0.042f, 0.082f), 0.012f, 1);

            for (int r = -1; r <= 1; r++)
            {
                for (int c = -1; c <= 1; c++)
                {
                    CreateMeshChild($"TrayMeat_{r}_{c}", pieceMesh, matMeat, tray,
                        new Vector3(c * 0.092f, 0.052f + Mathf.Abs(c) * 0.006f, r * 0.072f),
                        new Vector3(UnityEngine.Random.Range(-8f, 8f), (c + r) * 14f, UnityEngine.Random.Range(-8f, 8f)), Vector3.one);
                }
            }
        }

        private void PopulateTraySalmonAndRenkon(Transform tray)
        {
            Texture2D salmonTex = EkibenTextureGenerator.CreateCharGrillTexture(new Color(0.92f, 0.45f, 0.26f), new Color(0.45f, 0.18f, 0.10f));
            Material matSalmon = StationSetup.CreatePixelMaterial(Color.white, salmonTex, 1.0f, 20f);
            Mesh salmonMesh = EkibenMeshGenerator.CreateSalmonFilletMesh(0.28f, 0.12f, 0.055f);
            CreateMeshChild("Tray_Salmon", salmonMesh, matSalmon, tray, new Vector3(0.03f, 0.056f, -0.04f), new Vector3(0f, 174f, 0f), Vector3.one);

            Texture2D renkonTex = EkibenTextureGenerator.CreateRenkonTexture(new Color(0.90f, 0.84f, 0.72f), new Color(0.30f, 0.20f, 0.14f));
            Material matRenkon = StationSetup.CreatePixelMaterial(Color.white, renkonTex, 0.95f, 18f);
            Mesh renkonMesh = EkibenMeshGenerator.CreateLotusRootMesh(0.048f, 0.018f, 20);
            CreateMeshChild("Tray_Renkon_1", renkonMesh, matRenkon, tray, new Vector3(-0.09f, 0.068f, 0.065f), new Vector3(12f, 0f, 8f), Vector3.one);
            CreateMeshChild("Tray_Renkon_2", renkonMesh, matRenkon, tray, new Vector3(-0.005f, 0.072f, 0.075f), new Vector3(10f, 35f, -6f), Vector3.one);
        }

        private void PopulateTrayTamagoyaki(Transform tray)
        {
            Texture2D tamagoTex = EkibenTextureGenerator.CreateTamagoTexture();
            Material matTamago = StationSetup.CreatePixelMaterial(Color.white, tamagoTex, 1.0f, 20f);
            Mesh blockMesh = EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.16f, 0.064f, 0.078f), 0.012f, 1);

            for (int i = -1; i <= 1; i++)
            {
                CreateMeshChild("Tray_Tamago_" + i, blockMesh, matTamago, tray,
                    new Vector3(-i * 0.065f, 0.056f, i * 0.065f), new Vector3(0f, -12f, 0f), Vector3.one);
            }
        }

        private void PopulateTrayPickles(Transform tray)
        {
            Material matGreenPickle = StationSetup.CreatePixelMaterial(new Color(0.56f, 0.72f, 0.24f), null, 0.9f, 18f);
            Material matPurplePickle = StationSetup.CreatePixelMaterial(new Color(0.68f, 0.22f, 0.56f), null, 0.9f, 18f);
            Mesh sliceMesh = EkibenMeshGenerator.CreateHalfMoonSliceMesh(0.058f, 0.016f, 12);

            for (int i = 0; i < 5; i++)
            {
                // Green cucumber/takuan pickles on one half
                CreateMeshChild("Green_Pickle_" + i, sliceMesh, matGreenPickle, tray,
                    new Vector3(0.08f, 0.042f + i * 0.008f, -0.07f + i * 0.034f), new Vector3(-24f, 165f, 0f), Vector3.one);

                // Purple shiso pickles on the other half
                CreateMeshChild("Purple_Pickle_" + i, sliceMesh, matPurplePickle, tray,
                    new Vector3(-0.08f, 0.042f + i * 0.008f, -0.07f + i * 0.034f), new Vector3(-24f, 195f, 0f), Vector3.one);
            }
        }

        private void BuildOhitsuRiceTub(Vector3 worldPos, Transform parent)
        {
            GameObject tub = new GameObject("Ohitsu_Rice_Tub");
            tub.transform.SetParent(parent, false);
            tub.transform.position = worldPos;

            // Cedar wood staves barrel
            Mesh tubMesh = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
            {
                new Vector2(0.18f, 0f),
                new Vector2(0.195f, 0.07f),
                new Vector2(0.205f, 0.16f),
                new Vector2(0.212f, 0.22f),
                new Vector2(0.185f, 0.22f),
                new Vector2(0.175f, 0.14f)
            }, 22, true);
            CreateMeshChild("Ohitsu_Barrel", tubMesh, matOhitsuStaves, tub.transform, Vector3.zero, Vector3.zero, Vector3.one);

            // Two dark iron barrel hoops
            Material matIronHoop = StationSetup.CreatePixelMaterial(new Color(0.27f, 0.30f, 0.33f), null, 0.85f, 16f);
            Mesh hoopLow = EkibenMeshGenerator.CreateTorusMesh(0.197f, 0.009f, 22, 6);
            Mesh hoopHigh = EkibenMeshGenerator.CreateTorusMesh(0.208f, 0.009f, 22, 6);
            CreateMeshChild("Iron_Hoop_Low", hoopLow, matIronHoop, tub.transform, new Vector3(0f, 0.065f, 0f), Vector3.zero, Vector3.one);
            CreateMeshChild("Iron_Hoop_High", hoopHigh, matIronHoop, tub.transform, new Vector3(0f, 0.165f, 0f), Vector3.zero, Vector3.one);

            // Brimming circular dome of fluffy pixel white rice inside the tub
            Texture2D riceTex = EkibenTextureGenerator.CreateRiceTexture(new Color(0.96f, 0.95f, 0.91f), new Color(0.74f, 0.71f, 0.65f));
            Material matTubRice = StationSetup.CreatePixelMaterial(Color.white, riceTex, 0.8f, 18f);
            matTubRice.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
            Mesh riceMound = EkibenMeshGenerator.CreateLatheMesh(new Vector2[]
            {
                new Vector2(0.188f, 0f),
                new Vector2(0.172f, 0.028f),
                new Vector2(0.125f, 0.052f),
                new Vector2(0.058f, 0.066f),
                new Vector2(0f, 0.070f)
            }, 20, false);
            CreateMeshChild("Ohitsu_Rice_Mound", riceMound, matTubRice, tub.transform, new Vector3(0f, 0.165f, 0f), Vector3.zero, Vector3.one);

            // Angled red lacquer wooden Shamoji ladle handle sticking out to screen right-back (-X, -Z)
            Material matRedLacquer = StationSetup.CreatePixelMaterial(new Color(0.70f, 0.18f, 0.14f), null, 1.15f, 18f);
            GameObject paddlePivot = new GameObject("Shamoji_Paddle");
            paddlePivot.transform.SetParent(tub.transform, false);
            paddlePivot.transform.localPosition = new Vector3(-0.14f, 0.22f, -0.05f);
            paddlePivot.transform.localRotation = Quaternion.Euler(14f, -22f, 52f);
            CreateMeshChild("Paddle_Handle", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(0.055f, 0.20f, 0.022f), 0.006f, 1),
                matRedLacquer, paddlePivot.transform, new Vector3(0f, 0.04f, 0f), Vector3.zero, Vector3.one);

            // Cozy rising pixel steam from Ohitsu rice tub
            AttachCounterSteam(tub.transform, new Vector3(0f, 0.24f, 0f), 4.0f);

            SphereCollider col = tub.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.13f, 0f);
            col.radius = 0.23f;
            tub.AddComponent<CounterTrayInteractive>().Init(FoodCategory.Rice);
        }

        private void AttachCounterSteam(Transform parent, Vector3 localPos, float rate)
        {
            GameObject go = new GameObject("Counter_Steam_PS");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.13f, 0.20f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
            main.startColor = new Color(1f, 0.99f, 0.95f, 0.52f);

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.08f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticlePixel;
            ps.Play();
        }

        private void CreateLantern(Vector3 hingePos, Transform parent)
        {
            GameObject pivot = new GameObject("Lantern_Pendulum");
            pivot.transform.position = hingePos;
            pivot.transform.SetParent(parent, true);
            lanternPivots.Add(pivot.transform);

            Vector3 bodyOffset = new Vector3(0f, -0.26f, 0f);
            CreateMeshChild("Lantern_Body", EkibenMeshGenerator.CreateRibbedLanternMesh(0.20f, 0.38f),
                matLanternPaper, pivot.transform, bodyOffset, Vector3.zero, Vector3.one);

            CreatePrimitive(PrimitiveType.Cylinder, "Lantern_Cap_Top", Vector3.zero, new Vector3(0.20f, 0.03f, 0.20f), matWoodDark, pivot.transform).transform.localPosition = bodyOffset + new Vector3(0f, 0.20f, 0f);
            CreatePrimitive(PrimitiveType.Cylinder, "Lantern_Cap_Bottom", Vector3.zero, new Vector3(0.20f, 0.03f, 0.20f), matWoodDark, pivot.transform).transform.localPosition = bodyOffset - new Vector3(0f, 0.20f, 0f);

            GameObject lightObj = new GameObject("Lantern_PointLight");
            lightObj.transform.SetParent(pivot.transform, false);
            lightObj.transform.localPosition = bodyOffset;
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = lanternGlowColor;
            l.range = 5.5f;
            l.intensity = 2.0f;
            lanternLights.Add(l);
        }

        private void BuildStationDecorations()
        {
            GameObject decorRoot = new GameObject("Station_Decorations");
            decorRoot.transform.SetParent(transform);

            for (float x = -10f; x <= 10f; x += 5.0f)
            {
                if (Mathf.Abs(x) > 0.5f)
                    CreatePrimitive(PrimitiveType.Cube, "Roof_Pillar", new Vector3(x, 2.2f, 4.0f), new Vector3(0.25f, 4.5f, 0.25f), matWoodDark, decorRoot.transform);
                CreatePrimitive(PrimitiveType.Cube, "Roof_Girder", new Vector3(x, 4.4f, 0.5f), new Vector3(0.2f, 0.3f, 7.5f), matWoodDark, decorRoot.transform);
            }
            CreatePrimitive(PrimitiveType.Cube, "Platform_Canopy", new Vector3(0f, 4.6f, 0.5f), new Vector3(26f, 0.15f, 8.0f), matWoodDark, decorRoot.transform);

            Texture2D signTex = EkibenTextureGenerator.CreateStationSignTexture();
            Material matSign = StationSetup.CreatePixelMaterial(Color.white, signTex, 1.15f, 20f, new Color(0.22f, 0.22f, 0.20f));
            GameObject signObj = CreateMeshChild("Station_Enamel_Sign",
                EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(2.2f, 0.68f, 0.08f), 0.02f, 1),
                matSign, decorRoot.transform, new Vector3(0.65f, 1.98f, -2.35f), Vector3.zero, Vector3.one);
            CreatePrimitive(PrimitiveType.Cylinder, "Sign_Hanger_L", Vector3.zero, new Vector3(0.04f, 1.45f, 0.04f), matTrainRoof, signObj.transform).transform.localPosition = new Vector3(-0.85f, 1.65f, 0f);
            CreatePrimitive(PrimitiveType.Cylinder, "Sign_Hanger_R", Vector3.zero, new Vector3(0.04f, 1.45f, 0.04f), matTrainRoof, signObj.transform).transform.localPosition = new Vector3(0.85f, 1.65f, 0f);

            GameObject clockObj = new GameObject("Station_Clock");
            clockObj.transform.SetParent(decorRoot.transform);
            clockObj.transform.position = new Vector3(0f, 3.8f, -0.5f);
            CreatePrimitive(PrimitiveType.Cylinder, "Clock_Rim", clockObj.transform.position, new Vector3(0.85f, 0.1f, 0.85f), matWoodDark, clockObj.transform).transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePrimitive(PrimitiveType.Cylinder, "Clock_Face", clockObj.transform.position + new Vector3(0f, 0f, -0.06f), new Vector3(0.76f, 0.05f, 0.76f), matTrainUpper, clockObj.transform).transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            clockMinuteHand = CreatePrimitive(PrimitiveType.Cube, "MinuteHand", clockObj.transform.position + new Vector3(0f, 0.16f, -0.1f), new Vector3(0.04f, 0.32f, 0.02f), matWoodDark, clockObj.transform).transform;
            clockHourHand = CreatePrimitive(PrimitiveType.Cube, "HourHand", clockObj.transform.position + new Vector3(0f, 0.11f, -0.1f), new Vector3(0.05f, 0.22f, 0.02f), matWoodDark, clockObj.transform).transform;

            Vector3 benchPos = new Vector3(-5.5f, 0.3f, 3.0f);
            CreateMeshChild("Bench_Seat", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(2.5f, 0.10f, 0.70f), 0.02f, 1), matWoodLight, decorRoot.transform, benchPos, Vector3.zero, Vector3.one);
            CreateMeshChild("Bench_Back", EkibenMeshGenerator.CreateRoundedBoxMesh(new Vector3(2.5f, 0.60f, 0.08f), 0.02f, 1), matWoodLight, decorRoot.transform, benchPos + new Vector3(0f, 0.45f, 0.32f), Vector3.zero, Vector3.one);
            CreatePrimitive(PrimitiveType.Cube, "Bench_Leg1", benchPos + new Vector3(-1.0f, -0.2f, 0f), new Vector3(0.12f, 0.4f, 0.6f), matWoodDark, decorRoot.transform);
            CreatePrimitive(PrimitiveType.Cube, "Bench_Leg2", benchPos + new Vector3(1.0f, -0.2f, 0f), new Vector3(0.12f, 0.4f, 0.6f), matWoodDark, decorRoot.transform);
        }

        private void SetupLightingAndAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.30f, 0.44f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.54f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.20f, 0.15f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.20f, 0.18f, 0.26f);
            RenderSettings.fogDensity = 0.014f;

            Light dirLight = FindAnyObjectByType<Light>();
            if (dirLight != null && dirLight.type == LightType.Directional)
            {
                dirLight.transform.rotation = Quaternion.Euler(42f, 155f, 0f);
                dirLight.color = warmLightColor;
                dirLight.intensity = 1.25f;
                dirLight.shadows = LightShadows.Soft;
            }

            GameObject stallSpot = new GameObject("Stall_Counter_Spotlight");
            stallSpot.transform.SetParent(transform);
            stallSpot.transform.position = new Vector3(0f, 2.75f, 2.15f);
            stallSpot.transform.rotation = Quaternion.Euler(52f, 180f, 0f);
            Light spot = stallSpot.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 68f;
            spot.color = new Color(1.0f, 0.93f, 0.82f);
            spot.range = 5.5f;
            spot.intensity = 1.8f;

            GameObject dustObj = new GameObject("Ambient_Dust_Motes");
            dustObj.transform.SetParent(transform);
            dustObj.transform.position = new Vector3(0f, 1.6f, 0.8f);
            ParticleSystem dust = dustObj.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var dm = dust.main;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.032f);
            dm.startColor = new Color(1.0f, 0.88f, 0.62f, 0.35f);
            var de = dust.emission;
            de.rateOverTime = 10f;
            var ds = dust.shape;
            ds.shapeType = ParticleSystemShapeType.Box;
            ds.scale = new Vector3(4.5f, 1.8f, 2.5f);
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = matParticlePixel;
            dust.Play();

            // Tone down Bloom so pixel edges stay razor-sharp with cozy contrast
            Volume vol = FindAnyObjectByType<Volume>();
            if (vol != null && vol.profile != null)
            {
                if (vol.profile.TryGet<Bloom>(out var bloom))
                {
                    bloom.threshold.Override(1.15f);
                    bloom.intensity.Override(0.10f);
                    bloom.scatter.Override(0.35f);
                }
                if (vol.profile.TryGet<Vignette>(out var vignette))
                {
                    vignette.intensity.Override(0.20f);
                }
                if (!vol.profile.TryGet<ColorAdjustments>(out var colorAdj))
                {
                    colorAdj = vol.profile.Add<ColorAdjustments>(true);
                }
                colorAdj.postExposure.Override(0.08f);
                colorAdj.contrast.Override(14f);
                colorAdj.saturation.Override(14f);

                if (!vol.profile.TryGet<WhiteBalance>(out var wb))
                {
                    wb = vol.profile.Add<WhiteBalance>(true);
                }
                wb.temperature.Override(10f);
            }
        }
    }
}
