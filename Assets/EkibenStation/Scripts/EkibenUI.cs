using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace EkibenStation
{
    public class EkibenUI : MonoBehaviour
    {
        public static EkibenUI Instance { get; private set; }

        private Font uiFont;
        private Sprite roundedPanelSprite;
        private Sprite roundedCardSprite;
        private Sprite pillSprite;

        // Canvas & Panels
        private Canvas mainCanvas;
        private RectTransform mainCanvasRect;
        private GameObject topBoardPanel;
        private GameObject stovePanel;
        private GameObject customerPanel;
        private RectTransform customerPanelRect;
        private GameObject counterDockPanel;
        private GameObject recipeBookPanel;
        private GameObject marketPanel;
        private GameObject shiftSummaryPanel;
        private GameObject toastPanel;
        private CanvasGroup toastCanvasGroup;

        // Top Board Elements
        private Text textStationTitle;
        private Text textTrainDeparture;
        private Text textTrainTimer;
        private Image imgTrainTimeBar;
        private Text textShiftTime;
        private Text textRevenue;

        // Kitchen Stations HUD (4 specialized stations)
        private readonly List<Image> stoveIcons = new();
        private readonly List<Text> stoveLabels = new();
        private readonly List<Image> stoveBars = new();

        public bool IsAnyModalOpen => (marketPanel != null && marketPanel.activeSelf) ||
                                      (recipeBookPanel != null && recipeBookPanel.activeSelf);

        // Drag-and-Drop Floating Ghost
        private GameObject dragGhostObj;
        private RectTransform dragGhostRect;
        private Image dragGhostIcon;
        private Image dragGhostPillBg;
        private Text dragGhostLabel;
        private FoodItem currentDraggedFood;

        // Customer Panel Elements
        private Text textCustomerHeader;
        private Text textCustomerTitleSub;
        private Text textCustomerQuote;
        private Text textRecipeName;
        private Text textOrderPrice;

        private class OrderRowUI
        {
            public Image rowBg;
            public Text markText;
            public Image badgeBg;
            public Text badgeText;
            public Image iconImage;
            public Text nameEnText;
            public Text nameJpText;
        }
        private readonly List<OrderRowUI> orderRows = new();

        // Action Controls
        private Button btnWrap;
        private Button btnServe;
        private Button btnReset;
        private Button btnViewToggle;
        private Button btnRecipeBookToggle;
        private Button btnMarketToggle;
        private Button btnAudioToggle;
        private Text textKitchenBtnLabel;
        private Text textKitchenHeaderBtnLabel;

        // Market Modal Controls
        private Text textMarketBalance;
        private Text textMarketOrderInfo;
        private Button btnBuyOrderMissing;
        private Button btnEmergencyLoan;
        private Transform marketListContainer;
        private int marketCategoryIndex = 0;
        private readonly List<Image> marketTabBgs = new();
        private readonly List<GameObject> activeMarketRows = new();

        // Toast
        private Text textToast;
        private float toastTimer = 0f;
        private const float ToastDuration = 3.2f;

        // Ingredients Tray & Scroll
        private int activeTabIndex = 1;
        private FoodCategory currentCategoryFilter = FoodCategory.Rice;
        private bool showAllCategories = false;
        private ScrollRect ingredientScrollRect;
        private RectTransform ingredientGridRect;

        private class CardUI
        {
            public GameObject cardObj;
            public Image cardBg;
            public RectTransform cardRt;
            public FoodItem food;
            public Image freshnessFill;
            public Image freshnessBg;
            public Image statusPillBg;
            public Text statusPillText;
            public Text infoLeftText;
            public Text rawStockText;
            public Button actionBtn;
            public Image actionBtnBg;
            public Text actionBtnText;
        }
        private readonly List<CardUI> activeCardUIs = new();
        private readonly List<GameObject> activeIngredientCards = new();
        private readonly List<RectTransform> activeCardRects = new();
        private readonly List<FoodItem> displayedFoods = new();
        private readonly List<Image> categoryTabBgs = new();

        // Animation State
        private float customerSlideTargetX = 22f;
        private float customerSlideCurrentX = -480f;
        private int targetRevenue = 2500;
        private float displayedRevenue = 2500f;
        private float revenuePunchTimer = 0f;
        private bool bentoIsComplete = false;
        private bool bentoIsWrapped = false;
        private float kitchenUiTickTimer = 0f;

        // Audio state
        private bool isMuted = false;

        private void Awake()
        {
            Instance = this;
            LoadSystemFont();
            roundedPanelSprite = EkibenTextureGenerator.CreatePixelFrameSprite(32, 2, new Color(1f, 0.96f, 0.86f, 0.28f), new Color(0.10f, 0.07f, 0.05f, 0.35f));
            roundedCardSprite = EkibenTextureGenerator.CreatePixelFrameSprite(32, 2, new Color(0.95f, 0.84f, 0.56f, 0.36f), new Color(0.08f, 0.05f, 0.04f, 0.55f));
            pillSprite = EkibenTextureGenerator.CreatePixelBarSprite(16);
            BuildUIHierarchy();
        }

        private void Start()
        {
            if (EkibenGameManager.Instance != null)
            {
                EkibenGameManager.Instance.OnRevenueChanged += UpdateRevenueDisplay;
                EkibenGameManager.Instance.OnEarnedPopup += SpawnFloatingEarnedPopup;
                EkibenGameManager.Instance.OnBentoChanged += UpdateBentoDisplay;
                EkibenGameManager.Instance.OnNotification += ShowNotification;
                EkibenGameManager.Instance.OnStateChanged += HandleStateChanged;

                targetRevenue = EkibenGameManager.Instance.totalRevenueYen;
                displayedRevenue = targetRevenue;
                RefreshRevenueText();
            }

            if (EkibenKitchenManager.Instance != null)
            {
                EkibenKitchenManager.Instance.OnKitchenChanged += HandleKitchenChanged;
            }

            if (CustomerManager.Instance != null)
            {
                CustomerManager.Instance.OnCustomerArrived += HandleCustomerArrived;
                CustomerManager.Instance.OnCustomerServed += HandleCustomerServed;
                CustomerManager.Instance.OnCustomerMissedTrain += HandleCustomerMissed;
            }

            SelectCategoryTab(1);
            UpdateBentoDisplay(EkibenGameManager.Instance?.currentBento);
            RefreshStoveHUD();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Update customer timer bar + urgent pulse
            var cust = CustomerManager.Instance?.CurrentCustomer;
            if (cust != null)
            {
                float ratio = Mathf.Clamp01(cust.remainingTime / cust.timeLimitSeconds);
                if (imgTrainTimeBar != null)
                {
                    imgTrainTimeBar.enabled = ratio > 0.005f;
                    imgTrainTimeBar.rectTransform.anchorMax = new Vector2(ratio, 1f);
                    if (ratio > 0.45f)
                    {
                        imgTrainTimeBar.color = new Color(0.24f, 0.80f, 0.36f);
                    }
                    else if (ratio > 0.25f)
                    {
                        imgTrainTimeBar.color = new Color(0.96f, 0.74f, 0.14f);
                    }
                    else
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 12f);
                        imgTrainTimeBar.color = Color.Lerp(new Color(0.94f, 0.18f, 0.16f), new Color(1.0f, 0.54f, 0.22f), pulse);
                    }
                }

                if (textTrainTimer != null)
                {
                    textTrainTimer.text = $"DEPARTURE IN {Mathf.CeilToInt(cust.remainingTime)}s";
                }
            }
            else
            {
                if (imgTrainTimeBar != null) imgTrainTimeBar.enabled = false;
                if (textTrainTimer != null) textTrainTimer.text = "WAITING FOR TRAVELER...";
            }

            // Update shift countdown
            if (EkibenGameManager.Instance != null && textShiftTime != null)
            {
                int sec = Mathf.Max(0, Mathf.CeilToInt(EkibenGameManager.Instance.remainingShiftTime));
                int m = sec / 60;
                int s = sec % 60;
                textShiftTime.text = $"Day {EkibenGameManager.Instance.currentDay}  •  {m:D2}:{s:D2}";
            }

            // Smooth slide-in/out for Customer Order Ticket
            if (customerPanelRect != null)
            {
                customerSlideCurrentX = Mathf.Lerp(customerSlideCurrentX, customerSlideTargetX, dt * 10f);
                customerPanelRect.anchoredPosition = new Vector2(customerSlideCurrentX, 68f);
            }

            // Smooth rolling Yen counter + scale punch
            if (textRevenue != null)
            {
                if (Mathf.Abs(displayedRevenue - targetRevenue) > 0.5f)
                {
                    displayedRevenue = Mathf.MoveTowards(displayedRevenue, targetRevenue, Mathf.Max(250f, Mathf.Abs(targetRevenue - displayedRevenue) * 6f) * dt);
                    RefreshRevenueText();
                }

                if (revenuePunchTimer > 0f)
                {
                    revenuePunchTimer = Mathf.Max(0f, revenuePunchTimer - dt);
                    float p = revenuePunchTimer / 0.30f;
                    float sc = 1f + Mathf.Sin(p * Mathf.PI) * 0.22f;
                    textRevenue.rectTransform.localScale = Vector3.one * sc;
                }
                else
                {
                    textRevenue.rectTransform.localScale = Vector3.one;
                }
            }

            // Pulse ready-action buttons
            if (btnWrap != null)
            {
                float sWrap = (bentoIsComplete && !bentoIsWrapped) ? 1f + 0.045f * Mathf.Sin(Time.time * 6f) : 1f;
                btnWrap.transform.localScale = Vector3.one * sWrap;
            }
            if (btnServe != null)
            {
                float sServe = bentoIsWrapped ? 1f + 0.055f * Mathf.Sin(Time.time * 7f) : 1f;
                btnServe.transform.localScale = Vector3.one * sServe;
            }

            // Smooth toast fade
            if (toastTimer > 0f && toastPanel != null)
            {
                toastTimer -= dt;
                if (toastCanvasGroup != null)
                {
                    float fadeIn = Mathf.Clamp01((ToastDuration - toastTimer) / 0.15f);
                    float fadeOut = Mathf.Clamp01(toastTimer / 0.35f);
                    toastCanvasGroup.alpha = Mathf.Min(fadeIn, fadeOut);
                }
                if (toastTimer <= 0f)
                {
                    toastPanel.SetActive(false);
                }
            }

            HandleKeyboardHotkeys();

            RefreshStoveHUD();
            kitchenUiTickTimer += dt;
            if (kitchenUiTickTimer >= 0.1f)
            {
                kitchenUiTickTimer = 0f;
                RefreshCardKitchenStates();
            }
        }

        private void HandleKeyboardHotkeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.mKey.wasPressedThisFrame)
                ToggleMarket();
            if (kb.tabKey.wasPressedThisFrame)
                ToggleRecipeBook();
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (marketPanel != null && marketPanel.activeSelf) marketPanel.SetActive(false);
                if (recipeBookPanel != null && recipeBookPanel.activeSelf) recipeBookPanel.SetActive(false);
            }

            bool anyModalOpen = (marketPanel != null && marketPanel.activeSelf) ||
                                (recipeBookPanel != null && recipeBookPanel.activeSelf);
            if (anyModalOpen) return;

            if (kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                EkibenGameManager.Instance?.WrapCurrentBento();
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                EkibenGameManager.Instance?.ServeCurrentBento();
            if (kb.rKey.wasPressedThisFrame)
                EkibenGameManager.Instance?.ResetCurrentBento();

            if (kb.qKey.wasPressedThisFrame)
                SelectCategoryTab((activeTabIndex + 5) % 6);
            if (kb.eKey.wasPressedThisFrame)
                SelectCategoryTab((activeTabIndex + 1) % 6);

            // Quick pick 1-5 for displayed ingredient cards
            if (kb.digit1Key.wasPressedThisFrame) TriggerQuickPick(0);
            if (kb.digit2Key.wasPressedThisFrame) TriggerQuickPick(1);
            if (kb.digit3Key.wasPressedThisFrame) TriggerQuickPick(2);
            if (kb.digit4Key.wasPressedThisFrame) TriggerQuickPick(3);
            if (kb.digit5Key.wasPressedThisFrame) TriggerQuickPick(4);
        }

        private void TriggerQuickPick(int idx)
        {
            if (idx < 0 || idx >= displayedFoods.Count) return;
            if (idx < activeCardRects.Count)
                StartCoroutine(PulseRectRoutine(activeCardRects[idx]));
            EkibenGameManager.Instance?.AddFoodToBento(displayedFoods[idx]);
        }

        private void LoadSystemFont()
        {
            string[] preferredFonts = { "Segoe UI", "Meiryo", "Yu Gothic", "MS Gothic", "Arial" };
            uiFont = Font.CreateDynamicFontFromOSFont(preferredFonts, 24);
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private void BuildUIHierarchy()
        {
            GameObject canvasObj = new GameObject("Ekiben_Canvas");
            canvasObj.transform.SetParent(transform);
            mainCanvas = canvasObj.AddComponent<Canvas>();
            mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            mainCanvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                var inputModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputModuleType != null)
                    es.AddComponent(inputModuleType);
                else
                    es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            BuildTopBoard(canvasObj.transform);
            mainCanvasRect = canvasObj.GetComponent<RectTransform>();
            BuildKitchenStationsPanel(canvasObj.transform);
            BuildCustomerPanel(canvasObj.transform);
            BuildUnifiedBottomDock(canvasObj.transform);
            BuildToastPanel(canvasObj.transform);
            BuildRecipeBookModal(canvasObj.transform);
            BuildMarketModal(canvasObj.transform);
            BuildShiftSummaryModal(canvasObj.transform);
            BuildDragGhost(canvasObj.transform);
        }

        private void BuildTopBoard(Transform parent)
        {
            topBoardPanel = CreatePanel("Top_Board", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(-28f, 102f), new Color(0.10f, 0.10f, 0.13f, 0.94f), roundedPanelSprite, true);

            CreateImage("Gold_Trim", topBoardPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 1f), new Vector2(-16f, 4f), new Color(0.90f, 0.74f, 0.24f), pillSprite);

            textStationTitle = CreateText("Station_Title", topBoardPanel.transform, "◆ 東京駅  EKIBEN STALL",
                24, FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(26f, 18f), new Vector2(620f, 36f), new Color(0.97f, 0.93f, 0.83f), true);

            textTrainDeparture = CreateText("Train_Line", topBoardPanel.transform, "Next: Hikari Super Express No. 204 (Tokaido)",
                17, FontStyle.Normal, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(26f, -18f), new Vector2(640f, 30f), new Color(0.75f, 0.88f, 1.0f), true);

            // Center Departure Timer Container
            GameObject timerContainer = CreatePanel("Timer_Container", topBoardPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(430f, 74f), new Color(0.16f, 0.16f, 0.21f, 0.90f), roundedPanelSprite, false);
            textTrainTimer = CreateText("Timer_Text", timerContainer.transform, "DEPARTURE IN 45s",
                21, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(400f, 28f), Color.white, true);

            GameObject barBg = CreatePanel("Bar_BG", timerContainer.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(396f, 18f), new Color(0.07f, 0.07f, 0.09f), pillSprite, false);
            barBg.AddComponent<RectMask2D>();
            imgTrainTimeBar = CreateImage("Bar_Fill", barBg.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.24f, 0.80f, 0.36f), pillSprite);

            // Right side Shift, Revenue & Utility buttons (non-overlapping pixel layout)
            textShiftTime = CreateText("Shift_Clock", topBoardPanel.transform, "Day 1  •  03:00",
                17, FontStyle.Bold, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-418f, 18f), new Vector2(210f, 30f), new Color(0.95f, 0.90f, 0.80f), true);
            textRevenue = CreateText("Revenue_Text", topBoardPanel.transform, "¥2,500",
                30, FontStyle.Bold, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-418f, -18f), new Vector2(210f, 40f), new Color(1.0f, 0.85f, 0.26f), true);

            btnAudioToggle = CreateButton("Btn_Audio", topBoardPanel.transform, "SFX ON", 14,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-322f, 0f), new Vector2(82f, 56f), new Color(0.25f, 0.26f, 0.32f), Color.white, roundedPanelSprite);
            btnAudioToggle.onClick.AddListener(ToggleAudioMute);

            btnMarketToggle = CreateButton("Btn_Market", topBoardPanel.transform, "Market [M]", 16,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-170f, 0f), new Vector2(144f, 56f), new Color(0.16f, 0.48f, 0.44f), Color.white, roundedPanelSprite);
            btnMarketToggle.onClick.AddListener(ToggleMarket);

            btnRecipeBookToggle = CreateButton("Btn_Book", topBoardPanel.transform, "Recipes [Tab]", 16,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-14f, 0f), new Vector2(148f, 56f), new Color(0.62f, 0.20f, 0.18f), Color.white, roundedPanelSprite);
            btnRecipeBookToggle.onClick.AddListener(ToggleRecipeBook);
        }

        private void BuildKitchenStationsPanel(Transform parent)
        {
            stovePanel = CreatePanel("Kitchen_Stations_Panel", parent, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -114f), new Vector2(326f, 158f), new Color(0.11f, 0.10f, 0.12f, 0.92f), roundedPanelSprite, true);

            CreateText("Kitchen_Header", stovePanel.transform, "KITCHEN STATIONS (4)", 13, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(12f, -6f), new Vector2(210f, 22f), new Color(0.96f, 0.80f, 0.30f), true);

            Button btnHeaderView = CreateButton("Btn_Kitchen_Header", stovePanel.transform, "VIEW [K]", 11,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-10f, -5f), new Vector2(78f, 22f), new Color(0.70f, 0.36f, 0.14f), Color.white, roundedPanelSprite);
            textKitchenHeaderBtnLabel = btnHeaderView.GetComponentInChildren<Text>();
            btnHeaderView.onClick.AddListener(() => StationCameraController.Instance?.ToggleKitchenView());

            stoveIcons.Clear();
            stoveLabels.Clear();
            stoveBars.Clear();

            for (int i = 0; i < EkibenKitchenManager.StationCount; i++)
            {
                CookingStationType station = (CookingStationType)i;
                float y = -32f - i * 30f;
                GameObject row = CreatePanel("Station_Row_" + i, stovePanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, y), new Vector2(306f, 27f), new Color(0.17f, 0.15f, 0.14f, 0.95f), roundedPanelSprite, false);

                Button rowBtn = row.AddComponent<Button>();
                ColorBlock rcb = rowBtn.colors;
                rcb.normalColor = new Color(0.17f, 0.15f, 0.14f, 0.95f);
                rcb.highlightedColor = new Color(0.28f, 0.24f, 0.20f, 0.98f);
                rcb.pressedColor = new Color(0.12f, 0.10f, 0.09f, 0.98f);
                rowBtn.colors = rcb;
                CookingStationType capturedStation = station;
                rowBtn.onClick.AddListener(() =>
                {
                    GoToKitchenIfInFront();
                    var km = EkibenKitchenManager.Instance;
                    if (km != null && km.IsStationBusy(capturedStation))
                        km.BoostStation(capturedStation);
                });

                Image badgeBg = CreateImage("Station_Badge", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(5f, 0f), new Vector2(46f, 20f), CookingStationMeta.GetStationColor(station), pillSprite);
                badgeBg.raycastTarget = false;
                CreateText("Badge_Text", badgeBg.transform, CookingStationMeta.GetShortBadge(station), 10, FontStyle.Bold, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);

                Image icon = CreateImage("Station_Icon", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(55f, 0f), new Vector2(20f, 20f), Color.white, null);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.enabled = false;

                Text lbl = CreateText("Station_Label", row.transform, $"{CookingStationMeta.GetDisplayName(station)} — Ready", 11, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(56f, 0f), new Vector2(145f, 22f), new Color(0.68f, 0.65f, 0.60f));

                GameObject barBg = CreatePanel("Station_Bar_BG", row.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-5f, 0f), new Vector2(96f, 14f), new Color(0.06f, 0.06f, 0.08f), pillSprite, false);
                barBg.AddComponent<RectMask2D>();
                Image barBgImg = barBg.GetComponent<Image>();
                if (barBgImg != null) barBgImg.raycastTarget = false;

                Image fill = CreateImage("Station_Bar_Fill", barBg.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero, CookingStationMeta.GetStationColor(station), pillSprite);
                fill.raycastTarget = false;

                stoveIcons.Add(icon);
                stoveLabels.Add(lbl);
                stoveBars.Add(fill);
            }
        }

        private void BuildDragGhost(Transform parent)
        {
            dragGhostObj = CreatePanel("Drag_Ghost_Root", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(134f, 122f), Color.clear, null, false);
            CanvasGroup cg = dragGhostObj.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            dragGhostRect = dragGhostObj.GetComponent<RectTransform>();

            Image frame = CreateImage("Ghost_Frame", dragGhostObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(90f, 90f), new Color(0.22f, 0.16f, 0.12f, 0.96f), roundedCardSprite);
            frame.raycastTarget = false;

            dragGhostIcon = CreateImage("Ghost_Icon", frame.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(64f, 64f), Color.white, null);
            dragGhostIcon.preserveAspect = true;
            dragGhostIcon.raycastTarget = false;

            dragGhostPillBg = CreateImage("Ghost_Pill", dragGhostObj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(134f, 26f), new Color(0.16f, 0.12f, 0.10f, 0.94f), pillSprite);
            dragGhostPillBg.raycastTarget = false;

            dragGhostLabel = CreateText("Ghost_Label", dragGhostPillBg.transform, "Drag to Bento Box", 12, FontStyle.Bold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white, true);

            dragGhostObj.SetActive(false);
        }

        private void BuildCustomerPanel(Transform parent)
        {
            customerPanel = CreatePanel("Customer_Order_Ticket", parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-480f, 68f), new Vector2(448f, 560f), new Color(0.97f, 0.94f, 0.87f, 0.98f), roundedPanelSprite, true);
            customerPanelRect = customerPanel.GetComponent<RectTransform>();

            GameObject stampHeader = CreatePanel("Stamp_Header", customerPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 52f), new Color(0.70f, 0.18f, 0.15f), roundedPanelSprite, false);
            CreateText("Header_Label", stampHeader.transform, "TRAVELER ORDER  •  ご注文",
                19, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(420f, 38f), Color.white, true);

            textCustomerHeader = CreateText("Customer_Name", customerPanel.transform, "Waiting for traveler...",
                23, FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -60f), new Vector2(412f, 30f), new Color(0.14f, 0.13f, 0.12f));

            textCustomerTitleSub = CreateText("Customer_Title", customerPanel.transform, "Tokyo Station Platform 2",
                15, FontStyle.Italic, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -88f), new Vector2(412f, 24f), new Color(0.55f, 0.24f, 0.20f));

            GameObject speechBg = CreatePanel("Speech_Bubble", customerPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -114f), new Vector2(412f, 66f), new Color(0.90f, 0.86f, 0.76f, 0.94f), roundedPanelSprite, false);
            textCustomerQuote = CreateText("Customer_Quote", speechBg.transform, "\"Express approaching Platform 2...\"",
                15, FontStyle.Italic, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(388f, 56f), new Color(0.24f, 0.21f, 0.19f));

            textRecipeName = CreateText("Recipe_Name", customerPanel.transform, "Tokaido Special Ekiben\n東海道新幹線弁当",
                22, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -186f), new Vector2(414f, 54f), new Color(0.11f, 0.23f, 0.48f));

            GameObject farePill = CreatePanel("Fare_Pill", customerPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -244f), new Vector2(300f, 32f), new Color(0.94f, 0.85f, 0.62f, 0.95f), pillSprite, false);
            textOrderPrice = CreateText("Recipe_Price", farePill.transform, "¥1,150  •  Platform 2",
                17, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(284f, 28f), new Color(0.68f, 0.16f, 0.13f));

            // 5 Dedicated Visual Compartment Checklist Rows
            GameObject listContainer = CreatePanel("Ingredient_List_Box", customerPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(414f, 256f), new Color(0.92f, 0.88f, 0.80f, 0.72f), roundedPanelSprite, false);

            orderRows.Clear();
            string[] shortLabels = { "RICE", "MAIN", "SIDE 1", "SIDE 2", "PICKLE" };
            for (int i = 0; i < 5; i++)
            {
                float y = -6f - i * 49f;
                GameObject rowObj = CreatePanel("OrderRow_" + i, listContainer.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, y), new Vector2(400f, 45f), new Color(1f, 1f, 1f, 0.92f), roundedPanelSprite, false);

                Text markTxt = CreateText("Mark", rowObj.transform, "☐", 20, FontStyle.Bold, TextAnchor.MiddleCenter,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20f, 0f), new Vector2(28f, 34f), new Color(0.45f, 0.45f, 0.48f));

                GameObject badgeObj = CreatePanel("Badge", rowObj.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(36f, 0f), new Vector2(58f, 24f), new Color(0.24f, 0.22f, 0.20f), pillSprite, false);
                Text badgeTxt = CreateText("BadgeLabel", badgeObj.transform, shortLabels[i], 11, FontStyle.Bold, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);

                Image iconImg = CreateImage("FoodIcon", rowObj.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(98f, 0f), new Vector2(32f, 32f), Color.white, null);
                iconImg.preserveAspect = true;

                Text enTxt = CreateText("NameEn", rowObj.transform, "Loading...", 15, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(136f, 9f), new Vector2(258f, 22f), new Color(0.14f, 0.14f, 0.16f));

                Text jpTxt = CreateText("NameJp", rowObj.transform, "", 12, FontStyle.Normal, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(136f, -11f), new Vector2(258f, 18f), new Color(0.44f, 0.42f, 0.40f));

                orderRows.Add(new OrderRowUI
                {
                    rowBg = rowObj.GetComponent<Image>(),
                    markText = markTxt,
                    badgeBg = badgeObj.GetComponent<Image>(),
                    badgeText = badgeTxt,
                    iconImage = iconImg,
                    nameEnText = enTxt,
                    nameJpText = jpTxt
                });
            }
        }

        private void BuildUnifiedBottomDock(Transform parent)
        {
            counterDockPanel = CreatePanel("Counter_Bottom_Dock", parent, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 10f), new Vector2(-28f, 236f), new Color(0.15f, 0.11f, 0.08f, 0.96f), roundedPanelSprite, true);

            CreateImage("Dock_Gold_Top", counterDockPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -1f), new Vector2(-16f, 3f), new Color(0.90f, 0.74f, 0.24f), pillSprite);

            // Left Section: Tabs + Scrollable Large Ingredient Cards (width = 1360)
            GameObject leftSection = CreatePanel("Left_Ingredients_Section", counterDockPanel.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(1360f, 214f), Color.clear, null, false);

            GameObject tabRoot = CreatePanel("Category_Tabs", leftSection.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(1360f, 44f), Color.clear, null, false);
            string[] tabNames = { "All [Q/E]", "Rice ご飯", "Mains 主菜", "Side 1 副菜", "Side 2 小鉢", "Pickles 香の物" };

            categoryTabBgs.Clear();
            for (int i = 0; i < tabNames.Length; i++)
            {
                int tabIdx = i;
                float xOffset = (i - 2.5f) * 226f;
                Button tabBtn = CreateButton("Tab_" + i, tabRoot.transform, tabNames[i], 16,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(xOffset, 0f), new Vector2(214f, 40f), new Color(0.27f, 0.20f, 0.14f), Color.white, roundedPanelSprite);
                tabBtn.onClick.AddListener(() => SelectCategoryTab(tabIdx));
                categoryTabBgs.Add(tabBtn.GetComponent<Image>());
            }

            // ScrollRect Viewport
            GameObject viewport = CreatePanel("Viewport", leftSection.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(1360f, 158f), new Color(0f, 0f, 0f, 0.01f), null, false);
            viewport.AddComponent<RectMask2D>();
            ingredientScrollRect = viewport.AddComponent<ScrollRect>();
            ingredientScrollRect.horizontal = true;
            ingredientScrollRect.vertical = false;
            ingredientScrollRect.scrollSensitivity = 42f;
            ingredientScrollRect.viewport = viewport.GetComponent<RectTransform>();

            GameObject grid = CreatePanel("Ingredient_Grid", viewport.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1360f, 152f), Color.clear, null, false);
            ingredientGridRect = grid.GetComponent<RectTransform>();
            ingredientScrollRect.content = ingredientGridRect;

            // Vertical Gold Divider
            CreateImage("Dock_Divider", counterDockPanel.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-486f, 0f), new Vector2(3f, 204f), new Color(0.88f, 0.72f, 0.24f, 0.75f), pillSprite);

            // Right Packing Controls Section (width = 456)
            GameObject rightSection = CreatePanel("Right_Controls_Section", counterDockPanel.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(456f, 214f), Color.clear, null, false);

            btnWrap = CreateButton("Btn_Wrap", rightSection.transform, "WRAP & SEAL  [W]", 20,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(452f, 62f), new Color(0.18f, 0.55f, 0.36f), Color.white, roundedPanelSprite);
            btnWrap.onClick.AddListener(() =>
            {
                GoToCounterIfInKitchen();
                EkibenGameManager.Instance?.WrapCurrentBento();
            });

            btnServe = CreateButton("Btn_Serve", rightSection.transform, "DELIVER TO TRAVELER  [Enter]", 20,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -78f), new Vector2(452f, 62f), new Color(0.86f, 0.42f, 0.14f), Color.white, roundedPanelSprite);
            btnServe.onClick.AddListener(() =>
            {
                GoToCounterIfInKitchen();
                EkibenGameManager.Instance?.ServeCurrentBento();
            });

            btnReset = CreateButton("Btn_Reset", rightSection.transform, "RESET  [R]", 14,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(2f, 6f), new Vector2(146f, 48f), new Color(0.52f, 0.21f, 0.19f), Color.white, roundedPanelSprite);
            btnReset.onClick.AddListener(() =>
            {
                GoToCounterIfInKitchen();
                EkibenGameManager.Instance?.ResetCurrentBento();
            });

            Button btnKitchenView = CreateButton("Btn_Kitchen_View", rightSection.transform, "KITCHEN  [K]", 14,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(146f, 48f), new Color(0.70f, 0.36f, 0.14f), Color.white, roundedPanelSprite);
            textKitchenBtnLabel = btnKitchenView.GetComponentInChildren<Text>();
            btnKitchenView.onClick.AddListener(() => StationCameraController.Instance?.ToggleKitchenView());

            btnViewToggle = CreateButton("Btn_View", rightSection.transform, "PLATFORM  [C]", 14,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-2f, 6f), new Vector2(146f, 48f), new Color(0.24f, 0.32f, 0.48f), Color.white, roundedPanelSprite);
            btnViewToggle.onClick.AddListener(() => StationCameraController.Instance?.ToggleView());
        }

        public void SelectCategoryFromWorld(FoodCategory? category)
        {
            SelectCategoryTab(category.HasValue ? (int)category.Value + 1 : 0);
        }

        private void SelectCategoryTab(int tabIndex)
        {
            activeTabIndex = tabIndex;
            if (tabIndex == 0)
            {
                showAllCategories = true;
            }
            else
            {
                showAllCategories = false;
                currentCategoryFilter = (FoodCategory)(tabIndex - 1);
            }
            RefreshTabHighlights(tabIndex);
            PopulateIngredientCards();
            RefreshCardKitchenStates();
        }

        private void RefreshTabHighlights(int tabIdx)
        {
            Color activeCol = new Color(0.82f, 0.50f, 0.14f);
            Color idleCol = new Color(0.27f, 0.20f, 0.14f);
            for (int i = 0; i < categoryTabBgs.Count; i++)
            {
                if (categoryTabBgs[i] != null)
                    categoryTabBgs[i].color = (i == tabIdx) ? activeCol : idleCol;
            }
        }

        private void PopulateIngredientCards()
        {
            foreach (var card in activeIngredientCards)
                Destroy(card);
            activeIngredientCards.Clear();
            activeCardUIs.Clear();
            activeCardRects.Clear();
            displayedFoods.Clear();

            foreach (var kvp in EkibenDatabase.Foods)
            {
                if (showAllCategories || kvp.Value.category == currentCategoryFilter)
                    displayedFoods.Add(kvp.Value);
            }

            int count = displayedFoods.Count;
            float viewportW = 1360f;
            float cardWidth = showAllCategories ? 216f : 248f;
            float cardHeight = 148f;
            float spacing = 14f;
            float totalW = Mathf.Max(0f, count * (cardWidth + spacing) - spacing);
            float contentW = Mathf.Max(viewportW, totalW + 32f);

            if (ingredientGridRect != null)
            {
                ingredientGridRect.sizeDelta = new Vector2(contentW, 152f);
                ingredientGridRect.anchoredPosition = Vector2.zero;
            }
            if (ingredientScrollRect != null)
                ingredientScrollRect.horizontalNormalizedPosition = 0f;

            float startX = (contentW - totalW) * 0.5f + cardWidth * 0.5f;

            for (int i = 0; i < count; i++)
            {
                FoodItem food = displayedFoods[i];
                float x = startX + i * (cardWidth + spacing);

                GameObject cardObj = CreatePanel("Card_" + food.id, ingredientGridRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(cardWidth, cardHeight), new Color(0.25f, 0.19f, 0.15f, 0.98f), roundedCardSprite, true);
                RectTransform cardRt = cardObj.GetComponent<RectTransform>();
                Image cardBg = cardObj.GetComponent<Image>();

                // Top-left pixel icon slot + live freshness bar along bottom edge
                Color slotBgColor = Color.Lerp(new Color(0.15f, 0.11f, 0.09f, 0.96f), food.primaryColor, 0.22f);
                Image iconSlot = CreateImage("Icon_Slot", cardObj.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(10f, -8f), new Vector2(62f, 56f), slotBgColor, roundedPanelSprite);
                iconSlot.raycastTarget = false;

                Image foodIcon = CreateImage("Food_Icon", iconSlot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 3f), new Vector2(44f, 44f), Color.white, null);
                foodIcon.sprite = EkibenPixelArtIcons.GetIcon(food.id);
                foodIcon.preserveAspect = true;
                foodIcon.raycastTarget = false;

                Image freshBg = CreateImage("Freshness_Bar_Bg", iconSlot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 2f), new Vector2(54f, 5f), new Color(0.06f, 0.05f, 0.05f, 0.95f), pillSprite);
                freshBg.raycastTarget = false;

                Image freshFill = CreateImage("Freshness_Bar_Fill", freshBg.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero, new Color(0.32f, 0.86f, 0.38f), pillSprite);
                freshFill.raycastTarget = false;

                // Compact hotkey badge [1]-[5]
                if (!showAllCategories && i < 5)
                {
                    GameObject keyBadge = CreatePanel("KeyBadge", cardObj.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(6f, -6f), new Vector2(20f, 18f), new Color(0.08f, 0.08f, 0.10f, 0.94f), pillSprite, false);
                    Image kbImg = keyBadge.GetComponent<Image>();
                    if (kbImg != null) kbImg.raycastTarget = false;
                    CreateText("KeyLabel", keyBadge.transform, (i + 1).ToString(), 11, FontStyle.Bold, TextAnchor.MiddleCenter,
                        Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(1.0f, 0.85f, 0.25f));
                }

                // Top-right Dish Title & Status Pill
                CreateText("Name_En", cardObj.transform, food.nameEn, showAllCategories ? 13 : 15, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(78f, -8f), new Vector2(cardWidth - 86f, 22f), Color.white, true);

                Image statusPillBg = CreateImage("Status_Pill", cardObj.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(78f, -34f), new Vector2(cardWidth - 86f, 24f), new Color(0.18f, 0.44f, 0.26f), pillSprite);
                statusPillBg.raycastTarget = false;
                Text statusPillText = CreateText("Status_Text", statusPillBg.transform, "READY", 11, FontStyle.Bold, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);

                // Middle Shelf-Life & Raw Stock Info Strip
                Text infoLeft = CreateText("Info_Left", cardObj.transform, "Fresh: --", 11, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(10f, -68f), new Vector2(cardWidth * 0.58f, 18f), new Color(0.84f, 0.88f, 0.78f));

                Text rawRight = CreateText("Raw_Right", cardObj.transform, "Raw: 3", 11, FontStyle.Bold, TextAnchor.MiddleRight,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-10f, -68f), new Vector2(cardWidth * 0.34f, 18f), new Color(0.98f, 0.84f, 0.42f));

                // Bottom Action Button (Cook / Buy Raw / Toss Spoiled)
                Button actionBtn = CreateButton("Btn_Card_Action", cardObj.transform, $"COOK +{food.batchYield} ({food.cookTimeSeconds:0.#}s)", 13,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 7f), new Vector2(cardWidth - 18f, 34f), new Color(0.78f, 0.40f, 0.14f), Color.white, roundedPanelSprite);
                Image actionBtnBg = actionBtn.GetComponent<Image>();
                Text actionBtnText = actionBtn.GetComponentInChildren<Text>();
                FoodItem capturedFood = food;
                actionBtn.onClick.AddListener(() => HandleCardActionClick(capturedFood));

                // Draggable & clickable upper card body
                FoodCardDraggable drag = cardObj.AddComponent<FoodCardDraggable>();
                drag.food = food;
                drag.parentScrollRect = ingredientScrollRect;
                drag.cardRect = cardRt;
                drag.allowHorizontalScrollPassThrough = showAllCategories;

                activeIngredientCards.Add(cardObj);
                activeCardRects.Add(cardRt);
                activeCardUIs.Add(new CardUI
                {
                    cardObj = cardObj,
                    cardBg = cardBg,
                    cardRt = cardRt,
                    food = food,
                    freshnessFill = freshFill,
                    freshnessBg = freshBg,
                    statusPillBg = statusPillBg,
                    statusPillText = statusPillText,
                    infoLeftText = infoLeft,
                    rawStockText = rawRight,
                    actionBtn = actionBtn,
                    actionBtnBg = actionBtnBg,
                    actionBtnText = actionBtnText
                });
            }
        }

        private void GoToKitchenIfInFront()
        {
            var cam = StationCameraController.Instance;
            if (cam != null && cam.CurrentMode != StationCameraMode.Kitchen)
                cam.SetCameraMode(StationCameraMode.Kitchen);
        }

        private void GoToCounterIfInKitchen()
        {
            var cam = StationCameraController.Instance;
            if (cam != null && cam.CurrentMode == StationCameraMode.Kitchen)
                cam.SetCameraMode(StationCameraMode.Counter);
        }

        private void HandleCardActionClick(FoodItem food)
        {
            var kitchen = EkibenKitchenManager.Instance;
            if (kitchen == null || food == null) return;

            if (kitchen.GetSpoiledPortions(food.id) > 0 && !kitchen.HasFreshPortion(food.id))
            {
                GoToKitchenIfInFront();
                kitchen.TossSpoiledBatches(food.id);
            }
            else if (kitchen.GetRawStock(food.id) > 0)
            {
                GoToKitchenIfInFront();
                kitchen.StartCookingBatch(food.id);
            }
            else
            {
                kitchen.BuyRawIngredient(food.id, 1);
            }
        }

        public void HandleFoodCardClick(FoodItem food, RectTransform cardRt)
        {
            if (food == null) return;
            if (cardRt != null) StartCoroutine(PulseRectRoutine(cardRt));
            if (EkibenKitchenManager.Instance == null || EkibenKitchenManager.Instance.HasFreshPortion(food.id))
                GoToCounterIfInKitchen();
            EkibenGameManager.Instance?.AddFoodToBento(food);
        }

        public bool BeginFoodDrag(FoodItem food, Vector2 screenPos)
        {
            if (food == null || dragGhostObj == null) return false;
            var gm = EkibenGameManager.Instance;
            var kitchen = EkibenKitchenManager.Instance;
            if (gm == null || gm.currentState != GameShiftState.Playing) return false;

            if (gm.currentBento.isWrapped)
            {
                gm.Notify("Bento is already wrapped! Serve it or reset to repack.");
                ProceduralAudio.Instance?.PlayError();
                return false;
            }

            if (kitchen != null && !kitchen.HasFreshPortion(food.id))
            {
                gm.AddFoodToBento(food);
                return false;
            }

            GoToCounterIfInKitchen();
            currentDraggedFood = food;
            if (dragGhostIcon != null)
                dragGhostIcon.sprite = EkibenPixelArtIcons.GetIcon(food.id);
            dragGhostObj.SetActive(true);
            dragGhostObj.transform.SetAsLastSibling();
            UpdateFoodDrag(screenPos);
            return true;
        }

        public void UpdateFoodDrag(Vector2 screenPos)
        {
            if (dragGhostObj == null || !dragGhostObj.activeSelf) return;

            if (mainCanvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(mainCanvasRect, screenPos, null, out Vector2 localPos))
            {
                dragGhostRect.anchoredPosition = localPos;
            }

            bool overBento = BentoVisualizer.Instance != null && BentoVisualizer.Instance.IsScreenPointOverBento(screenPos);
            BentoVisualizer.Instance?.SetDropHighlight(overBento);

            if (dragGhostPillBg != null)
                dragGhostPillBg.color = overBento ? new Color(0.16f, 0.62f, 0.30f, 0.96f) : new Color(0.16f, 0.12f, 0.10f, 0.94f);
            if (dragGhostLabel != null)
                dragGhostLabel.text = overBento ? "✔ DROP IN BOX!" : "Drag to Bento Box";
        }

        public void EndFoodDrag(Vector2 screenPos)
        {
            if (dragGhostObj != null)
                dragGhostObj.SetActive(false);
            BentoVisualizer.Instance?.SetDropHighlight(false);

            FoodItem dropped = currentDraggedFood;
            currentDraggedFood = null;
            if (dropped != null && BentoVisualizer.Instance != null && BentoVisualizer.Instance.IsScreenPointOverBento(screenPos))
            {
                EkibenGameManager.Instance?.AddFoodToBento(dropped);
            }
        }

        private void HandleKitchenChanged()
        {
            RefreshCardKitchenStates();
            RefreshStoveHUD();
            if (marketPanel != null && marketPanel.activeSelf)
            {
                RefreshMarketHeader();
                PopulateMarketRows();
            }
        }

        private void RefreshStoveHUD()
        {
            bool inKitchen = StationCameraController.Instance != null &&
                             StationCameraController.Instance.CurrentMode == StationCameraMode.Kitchen;
            if (textKitchenBtnLabel != null)
                textKitchenBtnLabel.text = inKitchen ? "FRONT  [K]" : "KITCHEN  [K]";
            if (textKitchenHeaderBtnLabel != null)
                textKitchenHeaderBtnLabel.text = inKitchen ? "FRONT [K]" : "VIEW [K]";

            var kitchen = EkibenKitchenManager.Instance;
            if (kitchen == null || stoveLabels.Count < EkibenKitchenManager.StationCount) return;

            for (int b = 0; b < EkibenKitchenManager.StationCount; b++)
            {
                CookingStationType station = (CookingStationType)b;
                CookingJob job = kitchen.GetJobForStation(station);

                if (job != null && EkibenDatabase.Foods.TryGetValue(job.foodId, out var food))
                {
                    stoveIcons[b].enabled = true;
                    stoveIcons[b].sprite = EkibenPixelArtIcons.GetIcon(food.id);
                    stoveLabels[b].rectTransform.anchoredPosition = new Vector2(79f, 0f);
                    stoveLabels[b].rectTransform.sizeDelta = new Vector2(122f, 22f);
                    stoveLabels[b].text = $"{food.nameEn} ({job.RemainingSeconds:0.0}s)";
                    stoveLabels[b].color = new Color(1.0f, 0.92f, 0.72f);
                    stoveBars[b].enabled = true;
                    stoveBars[b].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(job.Progress), 1f);
                    stoveBars[b].color = CookingStationMeta.GetStationColor(station);
                }
                else
                {
                    stoveIcons[b].enabled = false;
                    stoveLabels[b].rectTransform.anchoredPosition = new Vector2(56f, 0f);
                    stoveLabels[b].rectTransform.sizeDelta = new Vector2(145f, 22f);
                    stoveLabels[b].text = $"{CookingStationMeta.GetDisplayName(station)} — Ready";
                    stoveLabels[b].color = new Color(0.68f, 0.65f, 0.60f);
                    stoveBars[b].enabled = false;
                }
            }
        }

        private void RefreshCardKitchenStates()
        {
            var bento = EkibenGameManager.Instance?.currentBento;
            var kitchen = EkibenKitchenManager.Instance;

            for (int i = 0; i < activeCardUIs.Count; i++)
            {
                CardUI c = activeCardUIs[i];
                FoodItem f = c.food;
                if (f == null) continue;

                bool packed = bento != null && bento.GetSlot(f.category) == f.id;
                int raw = kitchen != null ? kitchen.GetRawStock(f.id) : 0;
                int fresh = kitchen != null ? kitchen.GetFreshPortions(f.id) : 0;
                int spoiled = kitchen != null ? kitchen.GetSpoiledPortions(f.id) : 0;
                CookedBatch oldestFresh = kitchen != null ? kitchen.GetOldestFreshBatch(f.id) : null;
                CookingJob job = kitchen != null ? kitchen.GetActiveCookingJob(f.id) : null;

                // Card tint
                c.cardBg.color = (fresh == 0 && spoiled > 0)
                    ? new Color(0.32f, 0.14f, 0.14f, 0.98f)
                    : (packed ? new Color(0.20f, 0.27f, 0.18f, 0.98f) : new Color(0.25f, 0.19f, 0.15f, 0.98f));

                // Status pill + Freshness bar
                if (packed && fresh > 0)
                {
                    c.statusPillBg.color = new Color(0.16f, 0.58f, 0.28f);
                    c.statusPillText.text = $"✔ PACKED ({fresh})";
                }
                else if (packed)
                {
                    c.statusPillBg.color = new Color(0.18f, 0.54f, 0.34f);
                    c.statusPillText.text = "✔ PACKED";
                }
                else if (fresh > 0)
                {
                    c.statusPillBg.color = new Color(0.20f, 0.52f, 0.28f);
                    c.statusPillText.text = $"READY: {fresh} • Drag";
                }
                else if (job != null)
                {
                    c.statusPillBg.color = new Color(0.84f, 0.46f, 0.12f);
                    c.statusPillText.text = $"COOKING {Mathf.RoundToInt(job.Progress * 100f)}%";
                }
                else if (spoiled > 0)
                {
                    c.statusPillBg.color = new Color(0.68f, 0.18f, 0.18f);
                    c.statusPillText.text = $"☠ SPOILED ({spoiled})";
                }
                else
                {
                    c.statusPillBg.color = new Color(0.30f, 0.28f, 0.28f);
                    c.statusPillText.text = "NONE COOKED";
                }

                // Freshness bar + Left Info
                if (oldestFresh != null)
                {
                    float ratio = oldestFresh.FreshnessRatio;
                    c.freshnessFill.enabled = true;
                    c.freshnessFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
                    c.freshnessFill.color = ratio > 0.45f
                        ? new Color(0.28f, 0.84f, 0.36f)
                        : (ratio > 0.22f ? new Color(0.95f, 0.72f, 0.16f) : new Color(0.95f, 0.24f, 0.20f));

                    if (oldestFresh.remainingFreshness < 12f)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 12f);
                        c.infoLeftText.text = $"⚠ EXPIRING {Mathf.CeilToInt(oldestFresh.remainingFreshness)}s!";
                        c.infoLeftText.color = Color.Lerp(new Color(1.0f, 0.34f, 0.26f), new Color(1.0f, 0.84f, 0.32f), pulse);
                    }
                    else
                    {
                        c.infoLeftText.text = $"Fresh: {Mathf.CeilToInt(oldestFresh.remainingFreshness)}s";
                        c.infoLeftText.color = new Color(0.82f, 0.90f, 0.76f);
                    }
                }
                else if (job != null)
                {
                    c.freshnessFill.enabled = true;
                    c.freshnessFill.rectTransform.anchorMax = new Vector2(job.Progress, 1f);
                    c.freshnessFill.color = new Color(0.96f, 0.58f, 0.16f);
                    c.infoLeftText.text = $"Cooking {job.RemainingSeconds:0.0}s";
                    c.infoLeftText.color = new Color(1.0f, 0.82f, 0.38f);
                }
                else if (spoiled > 0)
                {
                    c.freshnessFill.enabled = true;
                    c.freshnessFill.rectTransform.anchorMax = Vector2.one;
                    c.freshnessFill.color = new Color(0.55f, 0.24f, 0.36f);
                    c.infoLeftText.text = "Batch went bad!";
                    c.infoLeftText.color = new Color(1.0f, 0.50f, 0.50f);
                }
                else
                {
                    c.freshnessFill.enabled = false;
                    c.infoLeftText.text = "Needs cooking";
                    c.infoLeftText.color = new Color(0.76f, 0.70f, 0.64f);
                }

                // Right raw stock count
                c.rawStockText.text = $"Raw: {raw}";
                c.rawStockText.color = raw > 0 ? new Color(0.98f, 0.84f, 0.42f) : new Color(0.96f, 0.40f, 0.36f);

                // Bottom contextual button
                Color btnCol;
                if (spoiled > 0 && fresh == 0)
                {
                    c.actionBtnText.text = "TOSS SPOILED";
                    btnCol = new Color(0.68f, 0.18f, 0.20f);
                }
                else if (raw > 0)
                {
                    c.actionBtnText.text = $"{CookingStationMeta.GetActionVerb(f.cookingStation)} +{f.batchYield} ({f.cookTimeSeconds:0.#}s)";
                    btnCol = CookingStationMeta.GetStationColor(f.cookingStation);
                }
                else
                {
                    c.actionBtnText.text = $"BUY RAW ¥{f.rawCostYen}";
                    btnCol = new Color(0.16f, 0.50f, 0.44f);
                }
                c.actionBtnBg.color = btnCol;
                ColorBlock cb = c.actionBtn.colors;
                cb.normalColor = btnCol;
                cb.highlightedColor = Color.Lerp(btnCol, Color.white, 0.22f);
                cb.pressedColor = Color.Lerp(btnCol, Color.black, 0.22f);
                c.actionBtn.colors = cb;
            }
        }

        private IEnumerator PulseRectRoutine(RectTransform rt)
        {
            if (rt == null) yield break;
            float t = 0f;
            while (t < 0.16f)
            {
                if (rt == null) yield break;
                t += Time.deltaTime;
                float s = 1f + Mathf.Sin((t / 0.16f) * Mathf.PI) * 0.10f;
                rt.localScale = Vector3.one * s;
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        private void BuildToastPanel(Transform parent)
        {
            toastPanel = CreatePanel("Toast_Notification", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -118f), new Vector2(740f, 52f), new Color(0.10f, 0.10f, 0.13f, 0.92f), pillSprite, true);
            toastCanvasGroup = toastPanel.AddComponent<CanvasGroup>();
            textToast = CreateText("Toast_Text", toastPanel.transform, "", 18, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(700f, 40f), new Color(1.0f, 0.88f, 0.38f), true);
            toastPanel.SetActive(false);
        }

        private void BuildRecipeBookModal(Transform parent)
        {
            recipeBookPanel = CreatePanel("Recipe_Book_Modal", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1160f, 760f), new Color(0.97f, 0.94f, 0.87f, 0.99f), roundedPanelSprite, true);
            recipeBookPanel.SetActive(false);

            GameObject header = CreatePanel("Book_Header", recipeBookPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 68f), new Color(0.58f, 0.18f, 0.15f), roundedPanelSprite, false);
            CreateText("Header_Title", header.transform, "REGIONAL EKIBEN GUIDEBOOK  •  全国名物駅弁案内", 24, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 48f), Color.white, true);

            Button btnClose = CreateButton("Btn_Close", header.transform, "Close [Tab]", 16,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-18f, 0f), new Vector2(138f, 44f), new Color(0.35f, 0.12f, 0.10f), Color.white, roundedPanelSprite);
            btnClose.onClick.AddListener(() => recipeBookPanel.SetActive(false));

            for (int i = 0; i < EkibenDatabase.Recipes.Count; i++)
            {
                var r = EkibenDatabase.Recipes[i];
                float y = -84f - (i * 132f);

                GameObject recRow = CreatePanel("Recipe_Row_" + i, recipeBookPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1100f, 120f), new Color(1f, 1f, 1f, 0.92f), roundedPanelSprite, true);

                CreateImage("Recipe_Color", recRow.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(14f, 0f), new Vector2(22f, 96f), r.wrapPaperColor, pillSprite);

                CreateText("Recipe_Name", recRow.transform, $"{r.nameEn} ({r.nameJp})  —  ¥{r.priceYen:N0}", 20, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -10f), new Vector2(1010f, 28f), new Color(0.12f, 0.22f, 0.44f));

                CreateText("Recipe_Train", recRow.transform, $"Train: {r.associatedTrain}  •  Region: {r.region}", 15, FontStyle.Italic, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -40f), new Vector2(1010f, 22f), new Color(0.45f, 0.35f, 0.28f));

                string ingLine = $"Pack: {EkibenDatabase.Foods[r.riceId].nameEn}  •  {EkibenDatabase.Foods[r.mainId].nameEn}  •  {EkibenDatabase.Foods[r.side1Id].nameEn}  •  {EkibenDatabase.Foods[r.side2Id].nameEn}  •  {EkibenDatabase.Foods[r.pickleId].nameEn}";
                CreateText("Recipe_Ingredients", recRow.transform, ingLine, 15, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -66f), new Vector2(1020f, 24f), new Color(0.65f, 0.20f, 0.15f));

                CreateText("Recipe_Desc", recRow.transform, r.description, 14, FontStyle.Normal, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -92f), new Vector2(1020f, 22f), new Color(0.24f, 0.24f, 0.24f));
            }
        }

        private void BuildMarketModal(Transform parent)
        {
            marketPanel = CreatePanel("Market_Modal", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1180f, 760f), new Color(0.97f, 0.94f, 0.87f, 0.99f), roundedPanelSprite, true);
            marketPanel.SetActive(false);

            GameObject header = CreatePanel("Market_Header", marketPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 66f), new Color(0.14f, 0.42f, 0.38f), roundedPanelSprite, false);
            CreateText("Market_Title", header.transform, "WHOLESALE EKIBEN MARKET  •  食材市場", 24, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(640f, 44f), Color.white, true);

            textMarketBalance = CreateText("Market_Balance", header.transform, "Balance: ¥2,500", 22, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(280f, 40f), new Color(1.0f, 0.88f, 0.40f), true);

            Button btnClose = CreateButton("Btn_Close_Market", header.transform, "Close [M]", 16,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-18f, 0f), new Vector2(138f, 44f), new Color(0.22f, 0.16f, 0.14f), Color.white, roundedPanelSprite);
            btnClose.onClick.AddListener(() => marketPanel.SetActive(false));

            // Order Quick-Buy Strip
            GameObject quickStrip = CreatePanel("Order_Quick_Strip", marketPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -74f), new Vector2(1120f, 56f), new Color(0.91f, 0.85f, 0.72f, 0.98f), roundedPanelSprite, false);

            textMarketOrderInfo = CreateText("Market_Order_Info", quickStrip.transform, "Current Order: Stock ingredients to cook batches", 16, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(600f, 40f), new Color(0.22f, 0.16f, 0.12f));

            btnEmergencyLoan = CreateButton("Btn_Emergency_Grant", quickStrip.transform, "Emergency Grant +¥500", 14,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-278f, 0f), new Vector2(210f, 42f), new Color(0.76f, 0.48f, 0.14f), Color.white, roundedPanelSprite);
            btnEmergencyLoan.onClick.AddListener(() =>
            {
                EkibenGameManager.Instance?.AddEmergencyFunds(500);
                RefreshMarketHeader();
            });
            btnEmergencyLoan.gameObject.SetActive(false);

            btnBuyOrderMissing = CreateButton("Btn_Buy_Order_Missing", quickStrip.transform, "BUY ORDER INGREDIENTS", 15,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-14f, 0f), new Vector2(254f, 42f), new Color(0.18f, 0.55f, 0.36f), Color.white, roundedPanelSprite);
            btnBuyOrderMissing.onClick.AddListener(() =>
            {
                var r = CustomerManager.Instance?.CurrentCustomer?.recipe;
                if (r != null) EkibenKitchenManager.Instance?.BuyMissingForRecipe(r);
            });

            // 5 Category Tabs
            GameObject tabStrip = CreatePanel("Market_Tabs", marketPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -138f), new Vector2(1120f, 42f), Color.clear, null, false);
            string[] mTabNames = { "Rice ご飯", "Mains 主菜", "Side 1 副菜", "Side 2 小鉢", "Pickles 香の物" };
            marketTabBgs.Clear();
            for (int i = 0; i < mTabNames.Length; i++)
            {
                int idx = i;
                Button tabBtn = CreateButton("MTab_" + i, tabStrip.transform, mTabNames[i], 15,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2((i - 2f) * 224f, 0f), new Vector2(214f, 38f), new Color(0.28f, 0.22f, 0.18f), Color.white, roundedPanelSprite);
                tabBtn.onClick.AddListener(() => SelectMarketCategory(idx));
                marketTabBgs.Add(tabBtn.GetComponent<Image>());
            }

            GameObject listBox = CreatePanel("Market_Rows_Container", marketPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -190f), new Vector2(1120f, 540f), Color.clear, null, false);
            marketListContainer = listBox.transform;
        }

        private void SelectMarketCategory(int categoryIdx)
        {
            marketCategoryIndex = Mathf.Clamp(categoryIdx, 0, 4);
            Color activeCol = new Color(0.16f, 0.50f, 0.44f);
            Color idleCol = new Color(0.28f, 0.22f, 0.18f);
            for (int i = 0; i < marketTabBgs.Count; i++)
            {
                if (marketTabBgs[i] != null)
                    marketTabBgs[i].color = (i == marketCategoryIndex) ? activeCol : idleCol;
            }
            RefreshMarketHeader();
            PopulateMarketRows();
        }

        private void RefreshMarketHeader()
        {
            if (textMarketBalance != null && EkibenGameManager.Instance != null)
                textMarketBalance.text = $"Balance: ¥{EkibenGameManager.Instance.totalRevenueYen:N0}";

            var cust = CustomerManager.Instance?.CurrentCustomer;
            if (textMarketOrderInfo != null)
            {
                textMarketOrderInfo.text = cust != null
                    ? $"Active Order: {cust.recipe.nameEn} ({cust.recipe.nameJp})"
                    : "Waiting for next express traveler...";
            }
            if (btnBuyOrderMissing != null)
                btnBuyOrderMissing.interactable = cust != null;

            if (btnEmergencyLoan != null && EkibenKitchenManager.Instance != null)
                btnEmergencyLoan.gameObject.SetActive(EkibenKitchenManager.Instance.CanUseEmergencyLoan());
        }

        private void PopulateMarketRows()
        {
            if (marketListContainer == null) return;
            for (int i = 0; i < activeMarketRows.Count; i++)
                Destroy(activeMarketRows[i]);
            activeMarketRows.Clear();

            FoodCategory cat = (FoodCategory)marketCategoryIndex;
            var kitchen = EkibenKitchenManager.Instance;
            int rowIdx = 0;

            foreach (var kvp in EkibenDatabase.Foods)
            {
                FoodItem f = kvp.Value;
                if (f.category != cat) continue;

                float y = -6f - rowIdx * 104f;
                GameObject row = CreatePanel("MarketRow_" + f.id, marketListContainer, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1110f, 94f), new Color(1f, 1f, 1f, 0.94f), roundedPanelSprite, true);

                Image slot = CreateImage("IconSlot", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f, 0f), new Vector2(68f, 68f), new Color(0.18f, 0.14f, 0.12f, 0.96f), roundedPanelSprite);
                Image icon = CreateImage("FoodIcon", slot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(56f, 56f), Color.white, null);
                icon.sprite = EkibenPixelArtIcons.GetIcon(f.id);
                icon.preserveAspect = true;

                CreateText("Title", row.transform, $"{f.nameEn} ({f.nameJp})", 18, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(92f, 18f), new Vector2(495f, 26f), new Color(0.12f, 0.22f, 0.44f));

                CreateText("Stats", row.transform, $"{CookingStationMeta.GetDisplayName(f.cookingStation)} • Yields {f.batchYield} • {f.cookTimeSeconds:0.#}s • Lasts {f.shelfLifeSeconds:0.#}s", 14, FontStyle.Normal, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(92f, -16f), new Vector2(495f, 22f), new Color(0.42f, 0.32f, 0.24f));

                int raw = kitchen != null ? kitchen.GetRawStock(f.id) : 0;
                int fresh = kitchen != null ? kitchen.GetFreshPortions(f.id) : 0;
                int spoiled = kitchen != null ? kitchen.GetSpoiledPortions(f.id) : 0;
                string stockStr = spoiled > 0 && fresh == 0
                    ? $"Raw: {raw}  |  ☠ Spoiled: {spoiled}"
                    : $"Raw: {raw}  |  Cooked: {fresh}";

                CreateText("Stock", row.transform, stockStr, 15, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(595f, 0f), new Vector2(190f, 44f), (spoiled > 0 && fresh == 0) ? new Color(0.72f, 0.18f, 0.18f) : new Color(0.20f, 0.24f, 0.18f));

                FoodItem capFood = f;
                Button btnBuy1 = CreateButton("Btn_Buy1", row.transform, $"BUY 1\n¥{f.rawCostYen}", 13,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-220f, 0f), new Vector2(96f, 56f), new Color(0.16f, 0.50f, 0.44f), Color.white, roundedPanelSprite);
                btnBuy1.onClick.AddListener(() => EkibenKitchenManager.Instance?.BuyRawIngredient(capFood.id, 1));

                Button btnBuy3 = CreateButton("Btn_Buy3", row.transform, $"BUY 3\n¥{f.rawCostYen * 3}", 13,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-116f, 0f), new Vector2(96f, 56f), new Color(0.14f, 0.38f, 0.54f), Color.white, roundedPanelSprite);
                btnBuy3.onClick.AddListener(() => EkibenKitchenManager.Instance?.BuyRawIngredient(capFood.id, 3));

                Button btnCook = CreateButton("Btn_Cook", row.transform, $"{CookingStationMeta.GetActionVerb(f.cookingStation)} +{f.batchYield}", 14,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-12f, 0f), new Vector2(96f, 56f), CookingStationMeta.GetStationColor(f.cookingStation), Color.white, roundedPanelSprite);
                btnCook.interactable = raw > 0;
                btnCook.onClick.AddListener(() =>
                {
                    if (EkibenKitchenManager.Instance != null && EkibenKitchenManager.Instance.StartCookingBatch(capFood.id))
                    {
                        if (marketPanel != null) marketPanel.SetActive(false);
                        GoToKitchenIfInFront();
                    }
                });

                activeMarketRows.Add(row);
                rowIdx++;
            }
        }

        private void BuildShiftSummaryModal(Transform parent)
        {
            shiftSummaryPanel = CreatePanel("Shift_Summary_Modal", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 560f), new Color(0.11f, 0.11f, 0.14f, 0.98f), roundedPanelSprite, true);
            shiftSummaryPanel.SetActive(false);

            CreateText("Summary_Title", shiftSummaryPanel.transform, "STATION MASTER'S SHIFT REVIEW\n駅長業務日報", 28, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(780f, 76f), new Color(1.0f, 0.85f, 0.25f), true);

            GameObject statBox = CreatePanel("Stats_Box", shiftSummaryPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 6f), new Vector2(720f, 270f), new Color(0.17f, 0.17f, 0.22f), roundedPanelSprite, false);
            CreateText("Summary_Stats", statBox.transform, "Evaluating shift performance...", 22, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 240f), Color.white);

            Button btnNextShift = CreateButton("Btn_NextShift", shiftSummaryPanel.transform, "Begin Next Train Rush", 21,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(420f, 62f), new Color(0.18f, 0.56f, 0.36f), Color.white, roundedPanelSprite);
            btnNextShift.onClick.AddListener(() =>
            {
                shiftSummaryPanel.SetActive(false);
                EkibenGameManager.Instance?.StartNewShift(EkibenGameManager.Instance.currentDay + 1);
            });
        }

        // --- Event Handlers & Updaters ---

        private void HandleCustomerArrived(TravelerCustomer cust)
        {
            if (cust == null) return;
            customerSlideTargetX = 22f;

            if (textCustomerHeader != null) textCustomerHeader.text = cust.customerName;
            if (textCustomerTitleSub != null) textCustomerTitleSub.text = cust.customerTitle;
            if (textCustomerQuote != null) textCustomerQuote.text = $"\"{cust.quote}\"";
            if (textRecipeName != null) textRecipeName.text = $"{cust.recipe.nameEn}\n{cust.recipe.nameJp}";
            if (textOrderPrice != null) textOrderPrice.text = $"¥{cust.recipe.priceYen:N0}  •  Platform {cust.platformNumber}";
            if (textTrainDeparture != null) textTrainDeparture.text = $"Next: {cust.trainLine} ({cust.destination})";

            RefreshChecklist();
        }

        private void RefreshChecklist()
        {
            var cust = CustomerManager.Instance?.CurrentCustomer;
            var bento = EkibenGameManager.Instance?.currentBento;
            if (cust == null || orderRows.Count < 5) return;

            var r = cust.recipe;
            string[] needed = { r.riceId, r.mainId, r.side1Id, r.side2Id, r.pickleId };
            string[] have = { bento?.riceId, bento?.mainId, bento?.side1Id, bento?.side2Id, bento?.pickleId };

            // Determine first empty slot to subtly highlight as next step
            int nextEmptyIdx = -1;
            for (int i = 0; i < 5; i++)
            {
                if (string.IsNullOrEmpty(have[i])) { nextEmptyIdx = i; break; }
            }

            for (int i = 0; i < 5; i++)
            {
                FoodItem f = EkibenDatabase.Foods[needed[i]];
                OrderRowUI row = orderRows[i];
                if (row.iconImage != null)
                {
                    row.iconImage.sprite = EkibenPixelArtIcons.GetIcon(needed[i]);
                    row.iconImage.color = Color.white;
                }
                row.nameEnText.text = f.nameEn;
                row.nameJpText.text = f.nameJp;

                if (string.IsNullOrEmpty(have[i]))
                {
                    row.markText.text = "☐";
                    row.markText.color = new Color(0.45f, 0.45f, 0.48f);
                    row.rowBg.color = (i == nextEmptyIdx)
                        ? new Color(1.0f, 0.96f, 0.82f, 0.98f)
                        : new Color(1f, 1f, 1f, 0.92f);
                    row.badgeBg.color = (i == nextEmptyIdx)
                        ? new Color(0.76f, 0.44f, 0.14f)
                        : new Color(0.24f, 0.22f, 0.20f);
                }
                else if (have[i] == needed[i])
                {
                    row.markText.text = "✔";
                    row.markText.color = new Color(0.14f, 0.58f, 0.24f);
                    row.rowBg.color = new Color(0.86f, 0.97f, 0.87f, 0.96f);
                    row.badgeBg.color = new Color(0.16f, 0.55f, 0.26f);
                }
                else
                {
                    row.markText.text = "✘";
                    row.markText.color = new Color(0.78f, 0.18f, 0.16f);
                    row.rowBg.color = new Color(0.99f, 0.86f, 0.86f, 0.96f);
                    row.badgeBg.color = new Color(0.74f, 0.18f, 0.16f);
                }
            }
        }

        private void HandleCustomerServed(TravelerCustomer cust, bool success, int earnedYen)
        {
            customerSlideTargetX = -480f;
            if (textCustomerHeader != null) textCustomerHeader.text = "Waiting for traveler...";
            if (textCustomerTitleSub != null) textCustomerTitleSub.text = "Platform 2 Express Approaching";
            if (textCustomerQuote != null) textCustomerQuote.text = "\"Next express approaching the platform...\"";
        }

        private void HandleCustomerMissed(TravelerCustomer cust)
        {
            customerSlideTargetX = -480f;
            ShowNotification($"Train Departed! {cust.customerName} had to run for the train!");
        }

        private void UpdateRevenueDisplay(int totalYen)
        {
            targetRevenue = totalYen;
            revenuePunchTimer = 0.30f;
            RefreshRevenueText();
            if (marketPanel != null && marketPanel.activeSelf)
                RefreshMarketHeader();
        }

        private void RefreshRevenueText()
        {
            if (textRevenue == null) return;
            int val = Mathf.RoundToInt(displayedRevenue);
            int c = EkibenGameManager.Instance != null ? EkibenGameManager.Instance.combo : 0;
            textRevenue.text = c >= 2 ? $"¥{val:N0}  [x{c}]" : $"¥{val:N0}";
        }

        private void SpawnFloatingEarnedPopup(int totalEarned, int comboBonus)
        {
            if (mainCanvas == null) return;
            string msg = comboBonus > 0 ? $"+¥{totalEarned:N0}  (COMBO +¥{comboBonus}!)" : $"+¥{totalEarned:N0}!";
            Text pop = CreateText("Earned_Popup", mainCanvas.transform, msg, 34, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(-540f, -118f), new Vector2(420f, 54f), new Color(1.0f, 0.88f, 0.22f), true);
            Outline outline = pop.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.08f, 0.04f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            StartCoroutine(FloatingPopupRoutine(pop));
        }

        private IEnumerator FloatingPopupRoutine(Text pop)
        {
            RectTransform rt = pop.rectTransform;
            Vector2 start = rt.anchoredPosition;
            float dur = 1.25f;
            float t = 0f;
            while (t < dur)
            {
                if (pop == null) yield break;
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                rt.anchoredPosition = start + new Vector2(0f, p * 62f);
                Color c = pop.color;
                c.a = 1f - p * p;
                pop.color = c;
                yield return null;
            }
            if (pop != null) Destroy(pop.gameObject);
        }

        private void UpdateBentoDisplay(PackedBento bento)
        {
            if (bento == null) return;

            bentoIsComplete = bento.IsComplete;
            bentoIsWrapped = bento.isWrapped;

            RefreshChecklist();
            RefreshCardKitchenStates();

            if (!showAllCategories)
            {
                FoodCategory? next = null;
                if (string.IsNullOrEmpty(bento.riceId)) next = FoodCategory.Rice;
                else if (string.IsNullOrEmpty(bento.mainId)) next = FoodCategory.Main;
                else if (string.IsNullOrEmpty(bento.side1Id)) next = FoodCategory.Side1;
                else if (string.IsNullOrEmpty(bento.side2Id)) next = FoodCategory.Side2;
                else if (string.IsNullOrEmpty(bento.pickleId)) next = FoodCategory.Pickle;

                if (next.HasValue && next.Value != currentCategoryFilter && ingredientGridRect != null)
                {
                    SelectCategoryTab((int)next.Value + 1);
                }
            }
        }

        public void ShowNotification(string msg)
        {
            if (textToast != null && toastPanel != null)
            {
                textToast.text = msg;
                toastPanel.SetActive(true);
                if (toastCanvasGroup != null) toastCanvasGroup.alpha = 0f;
                toastTimer = ToastDuration;
            }
        }

        public void ToggleRecipeBook()
        {
            if (recipeBookPanel != null)
            {
                bool open = !recipeBookPanel.activeSelf;
                if (open && marketPanel != null) marketPanel.SetActive(false);
                recipeBookPanel.SetActive(open);
            }
        }

        public void ToggleMarket()
        {
            if (marketPanel != null)
            {
                bool open = !marketPanel.activeSelf;
                if (open && recipeBookPanel != null) recipeBookPanel.SetActive(false);
                marketPanel.SetActive(open);
                if (open)
                {
                    int initCat = showAllCategories ? 0 : (int)currentCategoryFilter;
                    SelectMarketCategory(initCat);
                }
            }
        }

        public void ToggleAudioMute()
        {
            isMuted = !isMuted;
            ProceduralAudio.Instance?.SetMute(isMuted);
            if (btnAudioToggle != null)
            {
                var txt = btnAudioToggle.GetComponentInChildren<Text>();
                if (txt != null) txt.text = isMuted ? "MUTED" : "SFX ON";
            }
        }

        private void HandleStateChanged(GameShiftState state)
        {
            if (state == GameShiftState.ShiftSummary && shiftSummaryPanel != null)
            {
                shiftSummaryPanel.SetActive(true);
                Text stats = shiftSummaryPanel.transform.Find("Stats_Box/Summary_Stats")?.GetComponent<Text>();
                if (stats != null && EkibenGameManager.Instance != null)
                {
                    int served = EkibenGameManager.Instance.successfulBentosServed;
                    int missed = EkibenGameManager.Instance.missedTrainsCount;
                    int yen = EkibenGameManager.Instance.totalRevenueYen;
                    int earned = EkibenGameManager.Instance.shiftEarnedYen;
                    int spent = EkibenGameManager.Instance.shiftSpentYen;
                    int batches = EkibenKitchenManager.Instance != null ? EkibenKitchenManager.Instance.batchesCookedCount : 0;
                    int spoiled = EkibenKitchenManager.Instance != null ? EkibenKitchenManager.Instance.spoiledPortionsCount : 0;
                    string stars = served >= 4 ? "★★★ Station Master Gold Award!" : (served >= 2 ? "★★☆ Diligent Station Worker" : "★☆☆ Apprentice Vendor");

                    stats.text = $"Shift Evaluation: {stars}\n\n" +
                                 $"Current Balance: ¥{yen:N0}  (Earned ¥{earned:N0} / Spent ¥{spent:N0})\n" +
                                 $"Bentos Served: {served}  •  Departures Missed: {missed}\n" +
                                 $"Batches Cooked: {batches}  •  Spoiled Portions: {spoiled}\n" +
                                 $"Best Combo: x{EkibenGameManager.Instance.bestCombo}";
                }
                Button nextBtn = shiftSummaryPanel.transform.Find("Btn_NextShift")?.GetComponent<Button>();
                Text nextTxt = nextBtn != null ? nextBtn.GetComponentInChildren<Text>() : null;
                if (nextTxt != null && EkibenGameManager.Instance != null)
                    nextTxt.text = $"Begin Next Train Rush (Day {EkibenGameManager.Instance.currentDay + 1})";
            }
        }

        // --- Helper Factory Methods ---

        private GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color color, Sprite sprite = null, bool addShadow = false)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            if (color != Color.clear)
            {
                Image img = obj.AddComponent<Image>();
                img.color = color;
                if (sprite != null)
                {
                    img.sprite = sprite;
                    img.type = Image.Type.Sliced;
                }
                if (addShadow)
                {
                    Shadow s = obj.AddComponent<Shadow>();
                    s.effectColor = new Color(0.12f, 0.09f, 0.07f, 0.78f);
                    s.effectDistance = new Vector2(3f, -3f);
                }
            }

            return obj;
        }

        private Image CreateImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color color, Sprite sprite = null)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = obj.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        private Text CreateText(string name, Transform parent, string text, int fontSize, FontStyle style, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color color, bool addShadow = false)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Text txt = obj.AddComponent<Text>();
            txt.text = text;
            txt.font = uiFont;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;

            if (addShadow)
            {
                Shadow s = obj.AddComponent<Shadow>();
                s.effectColor = new Color(0.12f, 0.09f, 0.07f, 0.85f);
                s.effectDistance = new Vector2(2f, -2f);
            }

            return txt;
        }

        private Button CreateButton(string name, Transform parent, string label, int fontSize, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor, Color textColor, Sprite sprite = null)
        {
            GameObject obj = CreatePanel(name, parent, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta, bgColor, sprite, true);
            Button btn = obj.AddComponent<Button>();

            ColorBlock cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = Color.Lerp(bgColor, Color.white, 0.25f);
            cb.pressedColor = Color.Lerp(bgColor, Color.black, 0.25f);
            btn.colors = cb;

            CreateText("Label", obj.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, textColor, true);

            return btn;
        }
    }
}
