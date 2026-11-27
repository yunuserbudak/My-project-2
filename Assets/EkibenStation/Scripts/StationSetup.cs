using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace EkibenStation
{
    public class StationSetup : MonoBehaviour
    {
        public static StationSetup Instance { get; private set; }
        public Camera SceneCamera { get; private set; }

        private RenderTexture pixelRT;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void InitializeScene()
        {
            if (FindAnyObjectByType<StationSetup>() != null) return;

            GameObject root = new GameObject("Ekiben_Station_Root");
            root.AddComponent<StationSetup>();
        }

        private void Awake()
        {
            Instance = this;
            SetupCamera();
            EnsureCoreManagers();
        }

        private void OnDestroy()
        {
            if (SceneCamera != null && SceneCamera.targetTexture == pixelRT)
            {
                SceneCamera.targetTexture = null;
            }
            if (pixelRT != null)
            {
                pixelRT.Release();
                Destroy(pixelRT);
                pixelRT = null;
            }
        }

        public static Material CreatePixelMaterial(Color baseColor, Texture2D tex = null, float outlinePixels = 1.15f, float quantizeSteps = 24f, Color? emission = null)
        {
            Shader s = Shader.Find("Ekiben/PixelLit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");

            Material mat = new Material(s);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            mat.color = baseColor;

            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_OutlineColor"))
                mat.SetColor("_OutlineColor", new Color(0.14f, 0.10f, 0.08f, 1f));
            if (mat.HasProperty("_OutlinePixels"))
                mat.SetFloat("_OutlinePixels", outlinePixels);
            if (mat.HasProperty("_QuantizeSteps"))
                mat.SetFloat("_QuantizeSteps", quantizeSteps);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            return mat;
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
                cam = FindAnyObjectByType<Camera>();

            if (cam != null)
            {
                SceneCamera = cam;
                if (cam.GetComponent<StationCameraController>() == null)
                    cam.gameObject.AddComponent<StationCameraController>();

                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.16f, 0.14f, 0.22f);
                cam.fieldOfView = 48f;
                cam.nearClipPlane = 0.08f;

                var urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
                if (urpCam != null)
                {
                    urpCam.renderPostProcessing = true;
                    urpCam.antialiasing = AntialiasingMode.None;
                }

                // Native 640x360 crisp pixel-art RenderTexture (3x integer scale at 1920x1080)
                pixelRT = new RenderTexture(640, 360, 24, RenderTextureFormat.Default);
                pixelRT.name = "EkibenPixelRT";
                pixelRT.filterMode = FilterMode.Point;
                pixelRT.antiAliasing = 1;
                pixelRT.useMipMap = false;
                pixelRT.Create();
                cam.targetTexture = pixelRT;

                // Fullscreen backdrop canvas displaying pixelRT beneath the crisp UI canvas
                GameObject bgCanvasObj = new GameObject("Pixel_Backdrop_Canvas");
                bgCanvasObj.transform.SetParent(transform, false);
                Canvas bgCanvas = bgCanvasObj.AddComponent<Canvas>();
                bgCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                bgCanvas.sortingOrder = 0;

                GameObject rawObj = new GameObject("Pixel_Screen_View");
                rawObj.transform.SetParent(bgCanvasObj.transform, false);
                RectTransform rt = rawObj.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                RawImage raw = rawObj.AddComponent<RawImage>();
                raw.texture = pixelRT;
                raw.color = Color.white;
                raw.raycastTarget = false;

                // Lightweight screen display camera so Unity Display 1 stays active with zero warnings
                GameObject dispCamObj = new GameObject("Display_Camera");
                dispCamObj.transform.SetParent(transform, false);
                Camera dispCam = dispCamObj.AddComponent<Camera>();
                dispCam.cullingMask = 0;
                dispCam.clearFlags = CameraClearFlags.Depth;
                dispCam.depth = 10f;
                dispCam.targetTexture = null;
                var dispUrp = dispCamObj.AddComponent<UniversalAdditionalCameraData>();
                dispUrp.renderPostProcessing = false;
                dispUrp.antialiasing = AntialiasingMode.None;
            }
        }

        private void EnsureCoreManagers()
        {
            if (FindAnyObjectByType<ProceduralAudio>() == null)
            {
                GameObject audioObj = new GameObject("Procedural_Audio");
                audioObj.transform.SetParent(transform);
                audioObj.AddComponent<ProceduralAudio>();
            }

            if (FindAnyObjectByType<StationEnvironment>() == null)
            {
                GameObject envObj = new GameObject("Station_Environment");
                envObj.transform.SetParent(transform);
                envObj.AddComponent<StationEnvironment>();
            }

            if (FindAnyObjectByType<BentoVisualizer>() == null)
            {
                GameObject bentoObj = new GameObject("Bento_Visualizer");
                bentoObj.transform.SetParent(transform);
                bentoObj.AddComponent<BentoVisualizer>();
            }

            if (FindAnyObjectByType<CustomerManager>() == null)
            {
                GameObject custObj = new GameObject("Customer_Manager");
                custObj.transform.SetParent(transform);
                custObj.AddComponent<CustomerManager>();
            }

            if (FindAnyObjectByType<EkibenKitchenManager>() == null)
            {
                GameObject kitchenObj = new GameObject("Ekiben_Kitchen_Manager");
                kitchenObj.transform.SetParent(transform);
                kitchenObj.AddComponent<EkibenKitchenManager>();
            }

            if (FindAnyObjectByType<EkibenGameManager>() == null)
            {
                GameObject gmObj = new GameObject("Ekiben_Game_Manager");
                gmObj.transform.SetParent(transform);
                gmObj.AddComponent<EkibenGameManager>();
            }

            if (FindAnyObjectByType<EkibenUI>() == null)
            {
                GameObject uiObj = new GameObject("Ekiben_UI");
                uiObj.transform.SetParent(transform);
                uiObj.AddComponent<EkibenUI>();
            }
        }
    }
}
