using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public partial class ProductionWindow : MonoBehaviour
    {
        private static readonly Color OverlayColor =
            new Color(0f, 0f, 0f, 0f);
        private static readonly Color PanelColor =
            new Color32(33, 31, 41, 254);
        private static readonly Color CardColor =
            new Color32(51, 46, 59, 255);
        private static readonly Color SecondaryColor =
            new Color32(74, 69, 82, 255);
        private static readonly Color OutlineColor =
            new Color(0.04f, 0.04f, 0.06f, 0.82f);
        private static readonly Color AccentColor =
            new Color(0.94f, 0.56f, 0.10f, 1f);
        private static readonly Color CollectColor =
            new Color(0.20f, 0.72f, 0.27f, 1f);
        private static readonly Color RewardedColor =
            new Color(0.12f, 0.61f, 0.86f, 1f);
        private static readonly Color DisabledColor =
            new Color(0.34f, 0.32f, 0.38f, 1f);
        private static readonly Color MutedTextColor =
            new Color(1f, 1f, 1f, 0.72f);

        private const float RefreshInterval = 0.2f;

        [Header("Style")]
        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private Sprite arrowSprite;
        [SerializeField] private Sprite videoAdSprite;

        [Header("Text")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text inputAmountText;
        [SerializeField] private TMP_Text outputAmountText;
        [SerializeField] private TMP_Text progressHeaderText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text queueHeaderText;
        [SerializeField] private TMP_Text queueInputAmountText;
        [SerializeField] private TMP_Text completedHeaderText;
        [SerializeField] private TMP_Text completedText;
        [SerializeField] private TMP_Text addBatchButtonText;
        [SerializeField] private TMP_Text addBatchCostText;
        [SerializeField] private TMP_Text collectButtonText;
        [SerializeField] private TMP_Text collectAmountText;
        [SerializeField] private TMP_Text rewardedCollectButtonText;
        [SerializeField] private TMP_Text rewardedCollectAmountText;

        [Header("Visuals")]
        [SerializeField] private Image inputIcon;
        [SerializeField] private Image outputIcon;
        [SerializeField] private Image queueInputIcon;
        [SerializeField] private Image completedOutputIcon;
        [SerializeField] private Image addBatchCostIcon;
        [SerializeField] private Image collectOutputIcon;
        [SerializeField] private Image rewardedVideoIcon;
        [SerializeField] private Image rewardedCollectOutputIcon;
        [SerializeField] private Image statusBackground;
        [SerializeField] private Image addBatchButtonImage;
        [SerializeField] private Image collectButtonImage;
        [SerializeField] private Image rewardedCollectButtonImage;
        [SerializeField] private Slider progressSlider;

        [Header("Buttons")]
        [SerializeField] private Button addBatchButton;
        [SerializeField] private Button collectButton;
        [SerializeField] private Button rewardedCollectButton;
        [SerializeField] private Button closeButton;

        private ProductionBuilding productionBuilding;
        private PlayerController player;
        private TMP_FontAsset font;
        private float refreshTimer;
        private bool rewardedCollectInProgress;
        private Color neutralSurfaceColor = SecondaryColor;
        private Vector2 collectButtonOriginalPosition;
        private Vector2 collectButtonOriginalSize;
        private bool? collectLayoutWithRewarded;

        private void Awake()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null
                || panel.Find("ProductionCard") == null
                || panel.Find("UpgradeContent/SummaryCard/SpeedRow/CurrentValue") == null)
            {
                Debug.LogError(
                    "ProductionWindow prefab layout is missing. Rebuild the UI prefabs in Edit Mode.",
                    this);
                enabled = false;
                return;
            }

            CacheUiReferences();
            CacheCollectButtonLayout();
            CacheProductionContentObjects(panel);
            CacheUpgradeUiReferences();
            CachePaletteColors();
            BindUiEvents();
            ShowProductionTab();
        }

        private void Start()
        {
            if (productionBuilding == null)
                Hide();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            RefreshLocalizedText();

            if (productionBuilding != null)
                Refresh();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void OnDestroy()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;

            if (addBatchButton != null)
                addBatchButton.onClick.RemoveListener(AddBatch);
            if (collectButton != null)
                collectButton.onClick.RemoveListener(Collect);
            if (rewardedCollectButton != null)
            {
                rewardedCollectButton.onClick.RemoveListener(
                    CollectWithRewardedAd);
            }
            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleClose);

            UnbindUpgradeUiEvents();
        }

        private void Update()
        {
            if (productionBuilding == null) return;

            refreshTimer -= Time.deltaTime;
            if (refreshTimer > 0f) return;

            refreshTimer = RefreshInterval;
            RefreshDynamic();
        }

        public void Show(
            ProductionBuilding productionBuilding,
            PlayerController player)
        {
            this.productionBuilding = productionBuilding;
            this.player = player;
            refreshTimer = 0f;

            WindowScaleAnimation.Show(gameObject, HandleClose);
            ShowProductionTab();
            Refresh();
            QuestManager.Instance?.RefreshTutorialState();
            ShowTutorialGuide();
        }

        public void Hide()
        {
            TutorialOverlay.HideCurrent();
            WindowScaleAnimation.Hide(gameObject);
        }

        private void ShowTutorialGuide()
        {
            if (productionBuilding == null ||
                productionBuilding.ProductionId != "sawmill_01_production" ||
                QuestManager.Instance == null)
                return;

            if (QuestManager.Instance.IsMakingPlanks &&
                productionBuilding.LoadedBatchCount == 0 &&
                addBatchButton != null && addBatchButton.interactable)
                ShowTutorialTarget(addBatchButton);
            else if (QuestManager.Instance.IsCollectingPlanks &&
                collectButton != null && collectButton.interactable)
                ShowTutorialTarget(collectButton);
        }

        private void ShowTutorialTarget(Button target)
        {
            TutorialOverlay.Show(new[]
            {
                target.transform as RectTransform,
                closeButton != null ? closeButton.transform as RectTransform : null
            });
        }

        public void Refresh()
        {
            ProductionRecipeData recipe = productionBuilding != null
                ? productionBuilding.Recipe
                : null;
            Inventory inventory = player != null ? player.Inventory : null;

            RefreshLocalizedText();
            RefreshTitles(recipe);
            RefreshIcons(recipe);
            if (selectedTab == ProductionWindowTab.Production)
            {
                RefreshProgress(recipe);
                RefreshButtons(recipe, inventory);
            }
            else
            {
                RefreshUpgradeUi(inventory);
            }
        }

        private void RefreshDynamic()
        {
            if (productionBuilding == null)
                return;

            ProductionRecipeData recipe = productionBuilding.Recipe;
            Inventory inventory = player != null ? player.Inventory : null;
            if (selectedTab == ProductionWindowTab.Production)
            {
                RefreshProgress(recipe);
                RefreshButtons(recipe, inventory);
            }
            else
            {
                RefreshUpgradeUi(inventory);
            }
        }

        private void RefreshTitles(ProductionRecipeData recipe)
        {
            if (titleText != null)
                titleText.text = GetBuildingTitle(recipe);

            if (subtitleText != null)
                subtitleText.text = GetProductionSubtitle(recipe);
        }

        private void RefreshIcons(ProductionRecipeData recipe)
        {
            ProductionItemStack input = recipe != null
                ? recipe.FirstInput
                : null;
            ProductionItemStack output = recipe != null
                ? recipe.FirstOutput
                : null;

            SetIcon(inputIcon, input);
            SetIcon(outputIcon, output);
            SetIcon(queueInputIcon, input);
            SetIcon(completedOutputIcon, output);
            SetIcon(addBatchCostIcon, input);
            SetIcon(collectOutputIcon, output);
            SetIcon(rewardedCollectOutputIcon, output);
            SetVideoAdIcon();

            if (inputAmountText != null)
                inputAmountText.text = input != null
                    ? input.Amount.ToString()
                    : "0";
            if (outputAmountText != null)
                outputAmountText.text = output != null
                    && productionBuilding != null
                    ? productionBuilding.GetOutputAmount(output, 1)
                        .ToString()
                    : "0";
            if (addBatchCostText != null)
                addBatchCostText.text = input != null
                    ? input.Amount.ToString()
                    : "0";
        }

        private void RefreshProgress(ProductionRecipeData recipe)
        {
            if (productionBuilding == null) return;

            bool active = productionBuilding.HasActiveBatch;
            if (progressSlider != null)
                progressSlider.value = productionBuilding.Progress01;

            if (statusText != null)
            {
                statusText.text = active
                    ? LocalizationManager.Tr(
                        "ui.production.working",
                        "WORKING")
                    : LocalizationManager.Tr(
                        "ui.production.idle",
                        "IDLE");
            }

            if (statusBackground != null)
                statusBackground.color = active
                    ? AccentColor
                    : neutralSurfaceColor;

            if (progressText != null)
            {
                progressText.text = active
                    ? LocalizationManager.TrFormat(
                        "ui.production.progress_format",
                        Mathf.CeilToInt(
                            productionBuilding.CurrentBatchRemainingSeconds))
                    : LocalizationManager.Tr(
                        "ui.production.no_active_batch",
                        "No active production");
            }

            int loadedBatches = productionBuilding.LoadedBatchCount;
            ProductionItemStack queuedInput = recipe != null
                ? recipe.FirstInput
                : null;
            int queuedInputAmount = queuedInput != null
                ? queuedInput.Amount * loadedBatches
                : 0;
            int queueInputCapacity = queuedInput != null
                ? queuedInput.Amount * productionBuilding.QueueCapacity
                : 0;

            if (queueInputAmountText != null)
            {
                queueInputAmountText.text =
                    $"{queuedInputAmount}/{queueInputCapacity}";
            }

            int completedAmount = GetCompletedOutputAmount(recipe);
            if (completedText != null)
                completedText.text = completedAmount.ToString();
            if (collectAmountText != null)
                collectAmountText.text = completedAmount.ToString();
            if (rewardedCollectAmountText != null)
            {
                ProductionItemStack output = recipe != null
                    ? recipe.FirstOutput
                    : null;
                rewardedCollectAmountText.text =
                    productionBuilding.GetCollectableOutputAmount(
                        output,
                        rewardMultiplier: 2).ToString();
            }
        }

        private void RefreshButtons(
            ProductionRecipeData recipe,
            Inventory inventory)
        {
            int availableBatches = productionBuilding != null
                ? productionBuilding.GetAvailableInputBatches(inventory)
                : 0;

            bool canAddBatch = recipe != null
                && recipe.IsValid
                && availableBatches > 0
                && productionBuilding != null
                && productionBuilding.CanQueueBatches();
            bool canCollect = productionBuilding != null
                && productionBuilding.CanCollect(inventory);
            bool canCollectDouble = productionBuilding != null
                && productionBuilding.CanCollect(
                    inventory,
                    rewardMultiplier: 2);
            GamePushService service = GamePushService.Instance;
            bool rewardedAvailable = service != null
                && service.AreRewardedAdsAvailable();
            UpdateCollectButtonLayout(rewardedAvailable);
            bool canShowRewarded = rewardedAvailable
                && service.CanShowRewardedAd();
            bool canCollectWithRewarded = canCollectDouble
                && canShowRewarded
                && !rewardedCollectInProgress;

            if (addBatchButton != null)
                addBatchButton.interactable = canAddBatch;
            if (collectButton != null)
                collectButton.interactable = canCollect;
            if (addBatchButtonImage != null)
                addBatchButtonImage.color = canAddBatch
                    ? AccentColor
                    : neutralSurfaceColor;
            if (collectButtonImage != null)
                collectButtonImage.color = canCollect
                    ? CollectColor
                    : neutralSurfaceColor;
            if (rewardedCollectButton != null)
            {
                rewardedCollectButton.gameObject.SetActive(rewardedAvailable);
                rewardedCollectButton.interactable =
                    canCollectWithRewarded;
            }
            if (rewardedCollectButtonImage != null)
            {
                rewardedCollectButtonImage.color =
                    canCollectWithRewarded
                        ? RewardedColor
                        : neutralSurfaceColor;
            }
        }

        private void CacheCollectButtonLayout()
        {
            if (collectButton == null) return;

            RectTransform rect = collectButton.transform as RectTransform;
            if (rect == null) return;

            collectButtonOriginalPosition = rect.anchoredPosition;
            collectButtonOriginalSize = rect.sizeDelta;
            collectLayoutWithRewarded = null;
        }

        private void UpdateCollectButtonLayout(bool rewardedAvailable)
        {
            if (collectLayoutWithRewarded == rewardedAvailable ||
                collectButton == null || addBatchButton == null)
                return;

            RectTransform collectRect = collectButton.transform as RectTransform;
            RectTransform addRect = addBatchButton.transform as RectTransform;
            if (collectRect == null || addRect == null) return;

            collectRect.anchoredPosition = rewardedAvailable
                ? collectButtonOriginalPosition
                : new Vector2(collectButtonOriginalPosition.x, addRect.anchoredPosition.y);
            collectRect.sizeDelta = rewardedAvailable
                ? collectButtonOriginalSize
                : addRect.sizeDelta;
            collectLayoutWithRewarded = rewardedAvailable;
        }

        private void CachePaletteColors()
        {
            if (upgradeTabImage != null)
                neutralSurfaceColor = upgradeTabImage.color;
        }

        private int GetCompletedOutputAmount(ProductionRecipeData recipe)
        {
            if (productionBuilding == null || recipe == null)
                return 0;

            ProductionItemStack output = recipe.FirstOutput;
            return productionBuilding.GetCollectableOutputAmount(output);
        }

        public static string GetBuildingTitle(ProductionRecipeData recipe)
        {
            switch (recipe != null ? recipe.RecipeId : string.Empty)
            {
                case "sawmill_planks":
                    return LocalizationManager.Tr(
                        "ui.production.sawmill.title",
                        "SAWMILL");
                case "stone_cutter_bricks":
                    return LocalizationManager.Tr(
                        "ui.production.stonecutter.title",
                        "STONECUTTER");
                case "windmill_flour":
                    return LocalizationManager.Tr(
                        "ui.production.windmill.title",
                        "WINDMILL");
                default:
                    return LocalizationManager.Tr(
                        "ui.production.title",
                        "PRODUCTION");
            }
        }

        private string GetProductionSubtitle(ProductionRecipeData recipe)
        {
            switch (recipe != null ? recipe.RecipeId : string.Empty)
            {
                case "sawmill_planks":
                    return LocalizationManager.Tr(
                        "ui.production.sawmill.subtitle",
                        "PLANK PRODUCTION");
                case "stone_cutter_bricks":
                    return LocalizationManager.Tr(
                        "ui.production.stonecutter.subtitle",
                        "BRICK PRODUCTION");
                case "windmill_flour":
                    return LocalizationManager.Tr(
                        "ui.production.windmill.subtitle",
                        "FLOUR PRODUCTION");
                default:
                    return recipe != null
                        ? recipe.DisplayName
                        : string.Empty;
            }
        }

        private void RefreshLocalizedText()
        {
            if (progressHeaderText != null)
            {
                progressHeaderText.text = LocalizationManager.Tr(
                    "ui.production.section.production",
                    "PRODUCTION");
            }

            if (queueHeaderText != null)
            {
                queueHeaderText.text = LocalizationManager.Tr(
                    "ui.production.section.queue",
                    "IN QUEUE");
            }

            if (completedHeaderText != null)
            {
                completedHeaderText.text = LocalizationManager.Tr(
                    "ui.production.section.ready",
                    "READY");
            }

            if (addBatchButtonText != null)
            {
                addBatchButtonText.text = LocalizationManager.Tr(
                    "ui.production.add_to_queue",
                    "ADD TO QUEUE");
            }

            if (collectButtonText != null)
            {
                collectButtonText.text = LocalizationManager.Tr(
                    "ui.production.collect",
                    "COLLECT");
            }

            if (rewardedCollectButtonText != null)
            {
                rewardedCollectButtonText.text =
                    LocalizationManager.Tr(
                        "ui.production.video_x2",
                        "BONUS ×2");
            }

            RefreshUpgradeLocalizedText();
        }

        private void SetIcon(Image image, ProductionItemStack stack)
        {
            if (image == null) return;

            Sprite icon = stack != null && stack.Item != null
                ? stack.Item.Icon
                : null;
            image.sprite = icon;
            image.enabled = icon != null;
        }

        private void SetVideoAdIcon()
        {
            if (rewardedVideoIcon == null)
                return;

            rewardedVideoIcon.sprite = videoAdSprite;
            rewardedVideoIcon.enabled = videoAdSprite != null;
        }

        private void AddBatch()
        {
            if (productionBuilding == null || player == null) return;

            if (productionBuilding.TryQueueBatch(player.Inventory))
                TutorialOverlay.HideCurrent();
            Refresh();
        }

        private void Collect()
        {
            if (productionBuilding == null || player == null) return;

            if (productionBuilding.TryCollect(player.Inventory))
                TutorialOverlay.HideCurrent();
            Refresh();
        }

        private void CollectWithRewardedAd()
        {
            if (rewardedCollectInProgress
                || productionBuilding == null
                || player == null
                || !productionBuilding.CanCollect(
                    player.Inventory,
                    rewardMultiplier: 2))
            {
                return;
            }

            GamePushService gamePushService = GamePushService.Instance;
            if (gamePushService == null
                || !gamePushService.CanShowRewardedAd())
            {
                UIManager.Instance?.ShowMessage(
                    LocalizationManager.Tr(
                        "ui.toast.rewarded_ad_unavailable",
                        "Реклама пока недоступна"));
                Refresh();
                return;
            }

            rewardedCollectInProgress = true;
            Refresh();

            bool rewardReceived = false;
            bool started = gamePushService.TryShowRewarded(
                "production_collect_x2",
                _ =>
                {
                    if (rewardReceived)
                        return;

                    rewardReceived = true;
                    productionBuilding.TryCollect(
                        player.Inventory,
                        rewardMultiplier: 2);
                    Refresh();
                },
                _ =>
                {
                    rewardedCollectInProgress = false;
                    Refresh();
                });

            if (started)
                return;

            rewardedCollectInProgress = false;
            UIManager.Instance?.ShowMessage(
                LocalizationManager.Tr(
                    "ui.toast.rewarded_ad_unavailable",
                    "Реклама пока недоступна"));
            Refresh();
        }

        private void OnLanguageChanged(GameLanguage language)
        {
            Refresh();
        }

        private void BindUiEvents()
        {
            if (addBatchButton != null)
            {
                addBatchButton.onClick.RemoveListener(AddBatch);
                addBatchButton.onClick.AddListener(AddBatch);
            }

            if (collectButton != null)
            {
                collectButton.onClick.RemoveListener(Collect);
                collectButton.onClick.AddListener(Collect);
            }

            if (rewardedCollectButton != null)
            {
                rewardedCollectButton.onClick.RemoveListener(
                    CollectWithRewardedAd);
                rewardedCollectButton.onClick.AddListener(
                    CollectWithRewardedAd);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(HandleClose);
                closeButton.onClick.AddListener(HandleClose);
            }

            BindUpgradeUiEvents();
        }

        private void HandleClose()
        {
            if (productionBuilding != null)
                productionBuilding.CloseWindow();
            else
                Hide();
        }

        private void BuildEditorLayout()
        {
            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.localScale = Vector3.one;

            Image overlay = GetComponent<Image>();
            if (overlay == null)
                overlay = gameObject.AddComponent<Image>();
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                PanelColor,
                new Vector2(630f, 720f));
            panel.localScale = Vector3.one * 2.25f;
            AddOutline(panel.gameObject, OutlineColor, new Vector2(2f, -2f));

            titleText = CreateText(
                "Title",
                panel,
                string.Empty,
                32f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 298f),
                new Vector2(460f, 48f));
            subtitleText = CreateText(
                "Subtitle",
                panel,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 265f),
                new Vector2(450f, 30f));
            subtitleText.color = MutedTextColor;

            closeButton = CreateButton(
                "CloseButton",
                panel,
                new Vector2(282f, 299f),
                new Vector2(48f, 48f),
                new Color(0.72f, 0.20f, 0.18f, 1f),
                "X",
                27f);

            RectTransform inputCard = CreatePanel(
                "InputCard",
                panel,
                CardColor,
                new Vector2(230f, 130f));
            inputCard.anchoredPosition = new Vector2(-168f, 181f);
            AddOutline(inputCard.gameObject, SecondaryColor, Vector2.one);
            inputIcon = CreateImage(
                "Icon",
                inputCard,
                new Vector2(0f, 15f),
                new Vector2(72f, 72f));
            inputAmountText = CreateText(
                "Amount",
                inputCard,
                "0",
                27f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -44f),
                new Vector2(130f, 36f));

            RectTransform outputCard = CreatePanel(
                "OutputCard",
                panel,
                CardColor,
                new Vector2(230f, 130f));
            outputCard.anchoredPosition = new Vector2(168f, 181f);
            AddOutline(outputCard.gameObject, SecondaryColor, Vector2.one);
            outputIcon = CreateImage(
                "Icon",
                outputCard,
                new Vector2(0f, 15f),
                new Vector2(72f, 72f));
            outputAmountText = CreateText(
                "Amount",
                outputCard,
                "0",
                27f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -44f),
                new Vector2(130f, 36f));

            Image mainArrow = CreateImage(
                "RecipeArrow",
                panel,
                new Vector2(0f, 181f),
                new Vector2(64f, 54f));
            mainArrow.sprite = arrowSprite;
            mainArrow.enabled = arrowSprite != null;
            if (arrowSprite == null)
            {
                CreateText(
                    "RecipeArrowFallback",
                    panel,
                    "->",
                    34f,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center,
                    new Vector2(0f, 181f),
                    new Vector2(62f, 48f));
            }

            RectTransform productionCard = CreatePanel(
                "ProductionCard",
                panel,
                CardColor,
                new Vector2(570f, 126f));
            productionCard.anchoredPosition = new Vector2(0f, 42f);
            AddOutline(productionCard.gameObject, SecondaryColor, Vector2.one);

            progressHeaderText = CreateText(
                "Header",
                productionCard,
                string.Empty,
                19f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(-193f, 43f),
                new Vector2(165f, 30f));

            RectTransform badge = CreatePanel(
                "StatusBadge",
                productionCard,
                SecondaryColor,
                new Vector2(126f, 32f));
            badge.anchoredPosition = new Vector2(204f, 43f);
            statusBackground = badge.GetComponent<Image>();
            statusText = CreateText(
                "Label",
                badge,
                string.Empty,
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(118f, 28f));

            progressSlider = CreateProgressBar(
                productionCard,
                new Vector2(0f, 2f),
                new Vector2(530f, 26f));
            progressText = CreateText(
                "Remaining",
                productionCard,
                string.Empty,
                16f,
                FontStyles.Normal,
                TextAlignmentOptions.Left,
                new Vector2(0f, -38f),
                new Vector2(530f, 28f));
            progressText.color = MutedTextColor;

            RectTransform queueCard = CreatePanel(
                "QueueCard",
                panel,
                CardColor,
                new Vector2(278f, 112f));
            queueCard.anchoredPosition = new Vector2(-146f, -88f);
            AddOutline(queueCard.gameObject, SecondaryColor, Vector2.one);
            queueHeaderText = CreateText(
                "Header",
                queueCard,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 36f),
                new Vector2(240f, 30f));
            queueInputIcon = CreateImage(
                "InputIcon",
                queueCard,
                new Vector2(-35f, -13f),
                new Vector2(52f, 52f));
            queueInputAmountText = CreateText(
                "InputAmount",
                queueCard,
                "0",
                29f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(35f, -13f),
                new Vector2(70f, 42f));

            RectTransform completedCard = CreatePanel(
                "CompletedCard",
                panel,
                CardColor,
                new Vector2(278f, 112f));
            completedCard.anchoredPosition = new Vector2(146f, -88f);
            AddOutline(completedCard.gameObject, SecondaryColor, Vector2.one);
            completedHeaderText = CreateText(
                "Header",
                completedCard,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 36f),
                new Vector2(240f, 30f));
            completedOutputIcon = CreateImage(
                "OutputIcon",
                completedCard,
                new Vector2(-42f, -13f),
                new Vector2(58f, 58f));
            completedText = CreateText(
                "Amount",
                completedCard,
                "0",
                32f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(48f, -13f),
                new Vector2(90f, 46f));

            addBatchButton = CreateButton(
                "AddBatchButton",
                panel,
                new Vector2(-146f, -260f),
                new Vector2(278f, 104f),
                AccentColor,
                string.Empty,
                18f);
            addBatchButtonImage = addBatchButton.GetComponent<Image>();
            addBatchButtonText = CreateText(
                "ActionLabel",
                addBatchButton.transform as RectTransform,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 19f),
                new Vector2(250f, 34f));
            addBatchCostIcon = CreateImage(
                "CostIcon",
                addBatchButton.transform as RectTransform,
                new Vector2(-17f, -22f),
                new Vector2(31f, 31f));
            addBatchCostText = CreateText(
                "CostAmount",
                addBatchButton.transform as RectTransform,
                "0",
                22f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(34f, -22f),
                new Vector2(65f, 34f));

            collectButton = CreateButton(
                "CollectButton",
                panel,
                new Vector2(146f, -208f),
                new Vector2(278f, 90f),
                CollectColor,
                string.Empty,
                18f);
            collectButtonImage = collectButton.GetComponent<Image>();
            collectButtonText = CreateText(
                "ActionLabel",
                collectButton.transform as RectTransform,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 19f),
                new Vector2(250f, 34f));
            collectOutputIcon = CreateImage(
                "OutputIcon",
                collectButton.transform as RectTransform,
                new Vector2(-17f, -22f),
                new Vector2(31f, 31f));
            collectAmountText = CreateText(
                "OutputAmount",
                collectButton.transform as RectTransform,
                "0",
                22f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(34f, -22f),
                new Vector2(65f, 34f));

            rewardedCollectButton = CreateButton(
                "RewardedCollectButton",
                panel,
                new Vector2(146f, -312f),
                new Vector2(278f, 90f),
                RewardedColor,
                string.Empty,
                18f);
            rewardedCollectButtonImage =
                rewardedCollectButton.GetComponent<Image>();
            rewardedCollectButtonText = CreateText(
                "ActionLabel",
                rewardedCollectButton.transform as RectTransform,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(31f, 18f),
                new Vector2(188f, 34f));
            rewardedVideoIcon = CreateImage(
                "VideoIcon",
                rewardedCollectButton.transform as RectTransform,
                new Vector2(-96f, 0f),
                new Vector2(58f, 58f));
            SetVideoAdIcon();
            rewardedCollectOutputIcon = CreateImage(
                "OutputIcon",
                rewardedCollectButton.transform as RectTransform,
                new Vector2(3f, -20f),
                new Vector2(29f, 29f));
            rewardedCollectAmountText = CreateText(
                "OutputAmount",
                rewardedCollectButton.transform as RectTransform,
                "0",
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(53f, -20f),
                new Vector2(65f, 34f));
        }

        private Slider CreateProgressBar(
            RectTransform parent,
            Vector2 position,
            Vector2 size)
        {
            RectTransform background = CreatePanel(
                "ProgressBar",
                parent,
                SecondaryColor,
                size);
            background.anchoredPosition = position;

            GameObject fillAreaObject = new GameObject(
                "Fill Area",
                typeof(RectTransform));
            fillAreaObject.transform.SetParent(background, false);
            RectTransform fillArea =
                fillAreaObject.GetComponent<RectTransform>();
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = new Vector2(3f, 3f);
            fillArea.offsetMax = new Vector2(-3f, -3f);

            RectTransform fill = CreatePanel(
                "Fill",
                fillArea,
                AccentColor,
                Vector2.zero);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            Slider slider = background.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.wholeNumbers = false;
            slider.fillRect = fill;
            slider.direction = Slider.Direction.LeftToRight;
            slider.interactable = false;
            return slider;
        }

        private void CacheUiReferences()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            font = ResolveFont();
            titleText = FindComponent<TMP_Text>(panel, "Title");
            subtitleText = FindComponent<TMP_Text>(panel, "Subtitle");
            closeButton = FindComponent<Button>(panel, "CloseButton/CloseButton")
                ?? FindComponent<Button>(panel, "CloseButton");

            inputIcon = FindComponent<Image>(panel, "InputCard/Icon");
            inputAmountText = FindComponent<TMP_Text>(panel, "InputCard/Amount");
            outputIcon = FindComponent<Image>(panel, "OutputCard/Icon");
            outputAmountText = FindComponent<TMP_Text>(panel, "OutputCard/Amount");

            progressHeaderText = FindComponent<TMP_Text>(panel, "ProductionCard/Header");
            statusBackground = FindComponent<Image>(panel, "ProductionCard/StatusBadge");
            statusText = FindComponent<TMP_Text>(panel, "ProductionCard/StatusBadge/Label");
            progressSlider = FindComponent<Slider>(panel, "ProductionCard/ProgressBar");
            progressText = FindComponent<TMP_Text>(panel, "ProductionCard/Remaining");

            queueHeaderText = FindComponent<TMP_Text>(panel, "QueueCard/Header");
            queueInputIcon = FindComponent<Image>(panel, "QueueCard/InputIcon");
            queueInputAmountText = FindComponent<TMP_Text>(panel, "QueueCard/InputAmount");

            completedHeaderText = FindComponent<TMP_Text>(panel, "CompletedCard/Header");
            completedOutputIcon = FindComponent<Image>(panel, "CompletedCard/OutputIcon");
            completedText = FindComponent<TMP_Text>(panel, "CompletedCard/Amount");

            addBatchButton = FindComponent<Button>(panel, "AddBatchButton");
            addBatchButtonImage = FindComponent<Image>(panel, "AddBatchButton");
            addBatchButtonText = FindComponent<TMP_Text>(panel, "AddBatchButton/ActionLabel");
            addBatchCostIcon = FindComponent<Image>(panel, "AddBatchButton/CostIcon");
            addBatchCostText = FindComponent<TMP_Text>(panel, "AddBatchButton/CostAmount");

            collectButton = FindComponent<Button>(panel, "CollectButton");
            collectButtonImage = FindComponent<Image>(panel, "CollectButton");
            collectButtonText = FindComponent<TMP_Text>(panel, "CollectButton/ActionLabel");
            collectOutputIcon = FindComponent<Image>(panel, "CollectButton/OutputIcon");
            collectAmountText = FindComponent<TMP_Text>(panel, "CollectButton/OutputAmount");

            rewardedCollectButton = FindComponent<Button>(panel, "RewardedCollectButton");
            rewardedCollectButtonImage = FindComponent<Image>(panel, "RewardedCollectButton");
            rewardedCollectButtonText = FindComponent<TMP_Text>(panel, "RewardedCollectButton/ActionLabel");
            rewardedVideoIcon = FindComponent<Image>(panel, "RewardedCollectButton/VideoIcon");
            rewardedCollectOutputIcon = FindComponent<Image>(panel, "RewardedCollectButton/OutputIcon");
            rewardedCollectAmountText = FindComponent<TMP_Text>(panel, "RewardedCollectButton/OutputAmount");
        }

        private RectTransform CreatePanel(
            string objectName,
            RectTransform parent,
            Color color,
            Vector2 size)
        {
            GameObject panelObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panelObject.transform.SetParent(parent, false);

            RectTransform rect = panelObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            Image image = panelObject.GetComponent<Image>();
            image.color = color;
            image.sprite = roundedSprite;
            image.type = roundedSprite != null
                ? Image.Type.Sliced
                : Image.Type.Simple;
            return rect;
        }

        private Button CreateButton(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            string label,
            float fontSize)
        {
            RectTransform rect = CreatePanel(
                objectName,
                parent,
                color,
                size);
            rect.anchoredPosition = position;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (!string.IsNullOrEmpty(label))
            {
                CreateText(
                    "Label",
                    rect,
                    label,
                    fontSize,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center,
                    Vector2.zero,
                    size - new Vector2(12f, 8f));
            }

            return button;
        }

        private Image CreateImage(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size)
        {
            GameObject imageObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = imageObject.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text CreateText(
            string objectName,
            RectTransform parent,
            string value,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Vector2 position,
            Vector2 size)
        {
            GameObject textObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            TextMeshProUGUI text =
                textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return text;
        }

        private TMP_FontAsset ResolveFont()
        {
            if (LocalizationManager.Instance != null)
            {
                TMP_FontAsset localizedFont =
                    LocalizationManager.Instance.GetCurrentTmpFont();
                if (localizedFont != null)
                    return localizedFont;
            }

            if (UIManager.Instance != null)
            {
                TMP_Text existingText =
                    UIManager.Instance.GetComponentInChildren<TMP_Text>(true);
                if (existingText != null && existingText.font != null)
                    return existingText.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private void ClearChildren(bool immediate)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (immediate)
                    DestroyImmediate(child);
                else
                {
                    child.name = $"Legacy_{child.name}_{i}";
                    Destroy(child);
                }
            }
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
        }

        private static T FindComponent<T>(
            Transform parent,
            string childPath)
            where T : Component
        {
            if (parent == null) return null;

            Transform child = parent.Find(childPath);
            return child != null ? child.GetComponent<T>() : null;
        }

#if UNITY_EDITOR
        public void SetRoundedSprite(Sprite sprite)
        {
            roundedSprite = sprite;
        }

        public void SetArrowSprite(Sprite sprite)
        {
            arrowSprite = sprite;
        }

        public void SetVideoAdSprite(Sprite sprite)
        {
            videoAdSprite = sprite;
        }

        public void RebuildEditorLayout()
        {
            ClearChildren(true);
            BuildEditorLayout();
            CacheUiReferences();
            EnsureUpgradeUi();
            CacheUpgradeUiReferences();
            CacheCollectButtonLayout();
            ShowProductionTab();
        }
#endif
    }
}
