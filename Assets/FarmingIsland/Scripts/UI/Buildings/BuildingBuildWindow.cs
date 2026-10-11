using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class BuildingBuildWindow : MonoBehaviour
    {
        private static readonly Color OverlayColor =
            new Color(0f, 0f, 0f, 0f);
        private static readonly Color PanelColor =
            new Color(0.13f, 0.12f, 0.16f, 0.99f);
        private static readonly Color CardColor =
            new Color(0.20f, 0.18f, 0.23f, 1f);
        private static readonly Color AccentColor =
            new Color(0.24f, 0.70f, 0.31f, 1f);
        private static readonly Color DisabledColor =
            new Color(0.34f, 0.34f, 0.38f, 1f);
        private static readonly Color EnoughColor =
            new Color(0.31f, 0.86f, 0.36f, 1f);
        private static readonly Color MissingColor =
            new Color(0.92f, 0.29f, 0.29f, 1f);
        private static readonly Color DividerColor =
            new Color(0.30f, 0.28f, 0.33f, 0.80f);

        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Image previewImage;
        [SerializeField] private TextMeshProUGUI previewPlaceholder;
        [SerializeField] private RectTransform costContainer;
        [SerializeField] private TextMeshProUGUI freeText;
        [SerializeField] private TextMeshProUGUI buildButtonText;
        [SerializeField] private Button buildButton;
        [SerializeField] private Button closeButton;

        [Header("Construction resource offer")]
        [SerializeField] private SpecialGoodsCatalog constructionOffers;
        [SerializeField] private SpecialGoodsOfferCard constructionOfferCard;
        [SerializeField] private SpecialGoodsShopWindow constructionPurchaseSource;
        [SerializeField, Min(0f)] private float constructionOfferDelay = 1f;
        [SerializeField, Min(0f)] private float constructionOfferSlideDuration = 0.45f;

        private sealed class CostView
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Amount;
        }

        private readonly List<CostView> costViews =
            new List<CostView>();

        private BuildingManager manager;
        private BuildSite site;
        private PlayerController player;
        private TMP_FontAsset font;
        private RectTransform topDivider;
        private RectTransform bottomDivider;
        private Color neutralSurfaceColor = DisabledColor;
        private RectTransform panel;
        private Vector2 authoredPanelPosition;
        private SpecialGoodsOffer constructionOffer;
        private PlayerController offerPlayer;
        private RectTransform constructionOfferRect;
        private Vector2 authoredOfferPosition;
        private Tween constructionOfferTween;
        private bool constructionOfferVisible;

        public bool IsPurchasePending => constructionPurchaseSource != null
            && constructionPurchaseSource.IsPurchasePending;

        private void Awake()
        {
            if (transform.Find("Panel") == null)
            {
                Debug.LogError(
                    "BuildingBuildWindow prefab layout is missing. Rebuild the UI prefabs in Edit Mode.",
                    this);
                enabled = false;
                return;
            }

            font = ResolveFont();
            CacheUiReferences();
            CachePaletteColors();
            BindUiEvents();

            // The Resources prefab is instantiated inactive and receives its
            // context in Show() before Awake runs. Do not close that instance.
            if (site == null)
                Hide();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += HandleLanguageChanged;
            SpecialGoodsProgression.Changed += Refresh;
            if (constructionPurchaseSource != null)
                constructionPurchaseSource.Refreshed += Refresh;
        }

        private void OnDisable()
        {
            ResetConstructionOfferAnimation();
            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            SpecialGoodsProgression.Changed -= Refresh;
            if (constructionPurchaseSource != null)
                constructionPurchaseSource.Refreshed -= Refresh;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private void OnDestroy()
        {
            constructionOfferTween?.Kill();
            if (buildButton != null)
                buildButton.onClick.RemoveListener(Build);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Close);
        }

        public void Show(
            BuildingManager manager,
            BuildSite site,
            PlayerController player)
        {
            if (IsPurchasePending)
                return;

            this.manager = manager;
            this.site = site;
            this.player = player;

            ResetConstructionOfferAnimation();
            WindowScaleAnimation.Show(gameObject, Close);
            Refresh();
        }

        public void Hide()
        {
            if (IsPurchasePending)
                return;

            ResetConstructionOfferAnimation();
            WindowScaleAnimation.Hide(gameObject);
        }

        public void Refresh()
        {
            BuildingData data =
                site != null ? site.BuildingData : null;
            Inventory inventory =
                player != null ? player.Inventory : null;

            if (titleText != null)
            {
                titleText.text = data != null
                    ? data.DisplayName
                    : LocalizationManager.Tr(
                        "ui.build.title",
                        "Постройка");
            }

            if (descriptionText != null)
            {
                string description =
                    data != null ? data.Description : string.Empty;
                descriptionText.gameObject.SetActive(
                    !string.IsNullOrWhiteSpace(description));
                descriptionText.text = description;
            }

            Sprite buildingIcon = data != null ? data.Icon : null;
            if (previewImage != null)
            {
                previewImage.sprite = buildingIcon;
                previewImage.enabled = buildingIcon != null;
            }

            if (previewPlaceholder != null)
            {
                previewPlaceholder.gameObject.SetActive(
                    buildingIcon == null);
            }

            RefreshCosts(data, inventory);
            RefreshConstructionOffer(data, inventory);

            bool canBuild = !IsPurchasePending
                && manager != null && manager.CanBuild(site, player);
            if (closeButton != null)
                closeButton.interactable = !IsPurchasePending;
            SetButtonState(buildButton, canBuild);

            if (buildButtonText != null)
            {
                buildButtonText.text = canBuild
                    ? LocalizationManager.Tr(
                        "ui.button.build",
                        "Построить")
                    : LocalizationManager.Tr(
                        "ui.toast.not_enough_resources",
                        "Не хватает ресурсов");
            }
        }

        private void RefreshConstructionOffer(BuildingData data, Inventory inventory)
        {
            if (constructionOfferCard == null || constructionPurchaseSource == null)
                return;

            SpecialGoodsOffer offer = IsPurchasePending
                ? constructionOffer
                : FindConstructionOffer(data, inventory);
            bool bind = offer != null
                && (constructionOffer != offer || offerPlayer != player);
            constructionOffer = offer;
            offerPlayer = player;

            bool visible = offer != null;
            bool reveal = visible && (!constructionOfferVisible || bind);
            constructionOfferVisible = visible;
            if (panel != null && constructionOfferRect != null)
            {
                float sideWidth = authoredOfferPosition.x
                    + constructionOfferRect.rect.width * (1f - constructionOfferRect.pivot.x);
                panel.anchoredPosition = authoredPanelPosition
                    - (visible ? Vector2.right * (sideWidth * 0.5f) : Vector2.zero);
            }

            if (!visible)
                ResetConstructionOfferAnimation();
            else if (reveal)
                RevealConstructionOffer();
            if (bind)
                constructionPurchaseSource.BindInlineOffer(offer, player, constructionOfferCard);
        }

        private void RevealConstructionOffer()
        {
            constructionOfferTween?.Kill();
            constructionOfferRect.anchoredPosition = HiddenOfferPosition();
            constructionOfferCard.gameObject.SetActive(true);
            constructionOfferTween = constructionOfferRect
                .DOAnchorPos(authoredOfferPosition, constructionOfferSlideDuration)
                .SetDelay(constructionOfferDelay)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .OnComplete(() => constructionOfferTween = null);
        }

        private Vector2 HiddenOfferPosition()
        {
            // The authored mask starts at the panel edge; keep the whole card behind it.
            return new Vector2(
                -constructionOfferRect.rect.width * (1f - constructionOfferRect.pivot.x),
                authoredOfferPosition.y);
        }

        private void ResetConstructionOfferAnimation()
        {
            constructionOfferTween?.Kill();
            constructionOfferTween = null;
            constructionOfferVisible = false;
            if (constructionOfferRect != null)
                constructionOfferRect.anchoredPosition = HiddenOfferPosition();
            if (constructionOfferCard != null)
                constructionOfferCard.gameObject.SetActive(false);
        }

        private SpecialGoodsOffer FindConstructionOffer(BuildingData data, Inventory inventory)
        {
            if (site == null || site.IsBuilt || data == null || data.BuildCosts == null)
                return null;

            if (constructionOffers == null)
                constructionOffers = Resources.Load<SpecialGoodsCatalog>("Data/SpecialGoodsCatalog");
            if (constructionOffers == null)
                return null;

            for (int i = 0; i < data.BuildCosts.Count; i++)
            {
                BuildingCost cost = data.BuildCosts[i];
                if (cost == null || !cost.IsValid || cost.Item == null
                    || cost.Type != BuildingCostType.Item || cost.HasEnough(inventory))
                {
                    continue;
                }

                for (int j = 0; j < constructionOffers.Offers.Count; j++)
                {
                    SpecialGoodsOffer offer = constructionOffers.Offers[j];
                    if (offer != null && offer.IsValid
                        && offer.RewardType == SpecialGoodsRewardType.Item
                        && offer.RealMoneyPurchaseEnabled && offer.Item != null
                        && offer.Item.ItemId == cost.Item.ItemId)
                    {
                        return offer;
                    }
                }
            }

            return null;
        }

        private void RefreshCosts(
            BuildingData data,
            Inventory inventory)
        {
            int visibleCount = 0;

            if (data != null && data.BuildCosts != null)
            {
                for (int i = 0; i < data.BuildCosts.Count; i++)
                {
                    BuildingCost cost = data.BuildCosts[i];
                    if (cost == null || !cost.IsValid)
                        continue;

                    EnsureCostView(visibleCount);
                    CostView view = costViews[visibleCount];
                    view.Root.SetActive(true);

                    Sprite icon = cost.Type == BuildingCostType.Coins
                        ? ResolveCoinIcon()
                        : cost.Item != null
                            ? cost.Item.Icon
                            : null;

                    if (view.Icon != null)
                    {
                        view.Icon.sprite = icon;
                        view.Icon.enabled = icon != null;
                    }

                    if (view.Amount != null)
                    {
                        view.Amount.text = cost.Amount.ToString();
                        view.Amount.color = cost.HasEnough(inventory)
                            ? EnoughColor
                            : MissingColor;
                    }

                    visibleCount++;
                }
            }

            for (int i = visibleCount; i < costViews.Count; i++)
                costViews[i].Root.SetActive(false);

            if (freeText != null)
            {
                freeText.gameObject.SetActive(visibleCount == 0);
                freeText.text = LocalizationManager.Tr(
                    "ui.build.free",
                    "Бесплатно");
                freeText.color = EnoughColor;
            }

            LayoutCostViews(visibleCount);
        }

        private void LayoutCostViews(int visibleCount)
        {
            if (costContainer == null)
                return;

            HorizontalLayoutGroup oldLayout =
                costContainer.GetComponent<HorizontalLayoutGroup>();
            if (oldLayout != null)
                oldLayout.enabled = false;

            bool useTwoRows = visibleCount > 3;
            if (visibleCount <= 0)
                return;

            int firstRowCount = useTwoRows
                ? Mathf.CeilToInt(visibleCount * 0.5f)
                : visibleCount;
            int secondRowCount = visibleCount - firstRowCount;
            int largestRowCount = Mathf.Max(firstRowCount, secondRowCount);

            float containerWidth = costContainer.rect.width;
            if (containerWidth <= 0f)
                containerWidth = Mathf.Abs(costContainer.sizeDelta.x);

            float horizontalSpacing = useTwoRows ? 14f : 22f;
            float maximumItemWidth = useTwoRows
                ? (visibleCount == 4 ? 220f : 164f)
                : 176f;
            float itemWidth = Mathf.Min(
                maximumItemWidth,
                (containerWidth
                    - horizontalSpacing * (largestRowCount - 1))
                / largestRowCount);
            const float itemHeight = 58f;
            const float iconSize = 52f;
            float twoRowCenter = 0f;
            float twoRowOffset = 32f;
            if (useTwoRows
                && topDivider != null
                && bottomDivider != null)
            {
                float top = topDivider.anchoredPosition.y
                    - costContainer.anchoredPosition.y;
                float bottom = bottomDivider.anchoredPosition.y
                    - costContainer.anchoredPosition.y;
                float availableHeight = Mathf.Abs(top - bottom);
                twoRowCenter = (top + bottom) * 0.5f;
                twoRowOffset = Mathf.Clamp(
                    (availableHeight - itemHeight - 8f) * 0.5f,
                    28f,
                    38f);
            }

            for (int i = 0; i < visibleCount; i++)
            {
                bool secondRow = useTwoRows && i >= firstRowCount;
                int rowItemCount = secondRow
                    ? secondRowCount
                    : firstRowCount;
                int indexInRow = secondRow
                    ? i - firstRowCount
                    : i;

                float rowWidth = rowItemCount * itemWidth
                    + (rowItemCount - 1) * horizontalSpacing;
                float x = -rowWidth * 0.5f + itemWidth * 0.5f
                    + indexInRow * (itemWidth + horizontalSpacing);
                float y = useTwoRows
                    ? twoRowCenter
                        + (secondRow ? -twoRowOffset : twoRowOffset)
                    : 0f;

                CostView view = costViews[i];
                RectTransform rootRect =
                    view.Root.transform as RectTransform;
                if (rootRect != null)
                {
                    rootRect.anchorMin = rootRect.anchorMax =
                        new Vector2(0.5f, 0.5f);
                    rootRect.pivot = new Vector2(0.5f, 0.5f);
                    rootRect.anchoredPosition = new Vector2(x, y);
                    rootRect.sizeDelta =
                        new Vector2(itemWidth, itemHeight);
                }

                LayoutElement element =
                    view.Root.GetComponent<LayoutElement>();
                if (element != null)
                {
                    element.minWidth = itemWidth;
                    element.preferredWidth = itemWidth;
                    element.minHeight = itemHeight;
                    element.preferredHeight = itemHeight;
                }

                if (view.Icon != null)
                {
                    RectTransform iconRect = view.Icon.rectTransform;
                    iconRect.sizeDelta = Vector2.one * iconSize;
                    iconRect.anchoredPosition = new Vector2(
                        -itemWidth * 0.5f + iconSize * 0.5f + 4f,
                        0f);
                    view.Icon.preserveAspect = true;
                }

                if (view.Amount != null)
                {
                    float left = -itemWidth * 0.5f
                        + iconSize + 12f;
                    float right = itemWidth * 0.5f - 2f;
                    RectTransform amountRect = view.Amount.rectTransform;
                    amountRect.sizeDelta = new Vector2(
                        Mathf.Max(1f, right - left),
                        itemHeight);
                    amountRect.anchoredPosition = new Vector2(
                        (left + right) * 0.5f,
                        0f);
                    view.Amount.alignment =
                        TextAlignmentOptions.MidlineLeft;
                    view.Amount.enableAutoSizing = true;
                    view.Amount.fontSizeMin = 20f;
                    view.Amount.fontSizeMax = 30f;
                    view.Amount.textWrappingMode =
                        TextWrappingModes.NoWrap;
                }
            }
        }

        private void EnsureCostView(int index)
        {
            while (costViews.Count <= index)
                costViews.Add(CreateCostView(costContainer));
        }

        private void Build()
        {
            if (site == null || IsPurchasePending)
                return;

            site.TryBuild();
            Refresh();
        }

        private void Close()
        {
            if (IsPurchasePending)
                return;

            if (manager != null)
                manager.CloseBuildWindow(site);
            else
                Hide();
        }

        private void BindUiEvents()
        {
            if (buildButton != null)
            {
                buildButton.onClick.RemoveListener(Build);
                buildButton.onClick.AddListener(Build);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }
        }

        private void CacheUiReferences()
        {
            panel = transform.Find("Panel") as RectTransform;
            if (panel == null)
                return;
            authoredPanelPosition = panel.anchoredPosition;

            Transform offerRoot = panel.Find("ConstructionOfferReveal/ConstructionOffer")
                ?? panel.Find("ConstructionOffer");
            if (offerRoot != null)
            {
                if (constructionOfferCard == null)
                    constructionOfferCard = offerRoot.GetComponent<SpecialGoodsOfferCard>();
                if (constructionPurchaseSource == null)
                    constructionPurchaseSource = offerRoot.GetComponent<SpecialGoodsShopWindow>();
            }

            if (constructionOfferCard != null)
            {
                constructionOfferRect = (RectTransform)constructionOfferCard.transform;
                authoredOfferPosition = constructionOfferRect.anchoredPosition;
            }

            titleText = FindComponent<TextMeshProUGUI>(panel, "Title");
            descriptionText =
                FindComponent<TextMeshProUGUI>(panel, "Description");

            RectTransform preview =
                panel.Find("PreviewCard") as RectTransform;
            if (preview != null)
            {
                previewImage = FindComponent<Image>(preview, "Icon");
                previewPlaceholder =
                    FindComponent<TextMeshProUGUI>(
                        preview,
                        "Placeholder");
            }

            costContainer =
                panel.Find("Costs") as RectTransform;
            topDivider =
                panel.Find("TopDivider") as RectTransform;
            bottomDivider =
                panel.Find("BottomDivider") as RectTransform;
            freeText = FindComponent<TextMeshProUGUI>(panel, "FreeText");
            buildButton = FindComponent<Button>(panel, "BuildButton");
            buildButtonText = buildButton != null
                ? buildButton.GetComponentInChildren<TextMeshProUGUI>(true)
                : null;
            closeButton = FindComponent<Button>(panel, "CloseButton/CloseButton")
                ?? FindComponent<Button>(panel, "CloseButton");

            costViews.Clear();
            if (costContainer == null)
                return;

            for (int i = 0; i < costContainer.childCount; i++)
            {
                Transform child = costContainer.GetChild(i);
                if (!child.name.StartsWith("Cost"))
                    continue;

                costViews.Add(new CostView
                {
                    Root = child.gameObject,
                    Icon = FindComponent<Image>(child, "Icon"),
                    Amount = FindComponent<TextMeshProUGUI>(
                        child,
                        "Amount")
                });
            }
        }

        private void BuildEditorLayout()
        {
            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Image overlay = GetComponent<Image>();
            overlay.sprite = null;
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                PanelColor,
                new Vector2(600f, 620f));
            panel.localScale = Vector3.one * 2f;
            AddOutline(
                panel.gameObject,
                new Color(0f, 0f, 0f, 0.9f),
                new Vector2(2f, -2f));

            TMP_Text title = CreateText(
                "Title",
                panel,
                string.Empty,
                31f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 264f),
                new Vector2(480f, 52f));
            title.enableAutoSizing = true;
            title.fontSizeMin = 20f;
            title.fontSizeMax = 31f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            AddTextShadow(title);

            CreateButton(
                "CloseButton",
                panel,
                new Vector2(255f, 264f),
                new Vector2(52f, 52f),
                new Color(0.68f, 0.22f, 0.20f, 1f),
                "\u00D7",
                34f);

            TMP_Text description = CreateText(
                "Description",
                panel,
                string.Empty,
                18f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                new Vector2(0f, 207f),
                new Vector2(510f, 60f));
            description.lineSpacing = 3f;

            RectTransform preview = CreatePanel(
                "PreviewCard",
                panel,
                CardColor,
                new Vector2(530f, 260f));
            preview.anchoredPosition = new Vector2(0f, 35f);
            AddOutline(
                preview.gameObject,
                new Color(0.30f, 0.28f, 0.33f, 1f),
                new Vector2(1f, -1f));

            CreateImage(
                "Icon",
                preview,
                Vector2.zero,
                new Vector2(320f, 225f));

            TMP_Text placeholder = CreateText(
                "Placeholder",
                preview,
                "?",
                92f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(180f, 150f));
            placeholder.color =
                new Color(0.48f, 0.46f, 0.53f, 0.75f);

            RectTransform topDivider = CreatePanel(
                "TopDivider",
                panel,
                DividerColor,
                new Vector2(530f, 2f));
            topDivider.anchoredPosition = new Vector2(0f, -110f);

            GameObject costsObject = new GameObject(
                "Costs",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup));
            costsObject.transform.SetParent(panel, false);
            RectTransform costs =
                costsObject.GetComponent<RectTransform>();
            costs.anchorMin = costs.anchorMax = costs.pivot =
                new Vector2(0.5f, 0.5f);
            costs.anchoredPosition = new Vector2(0f, -154f);
            costs.sizeDelta = new Vector2(530f, 68f);

            HorizontalLayoutGroup costsLayout =
                costsObject.GetComponent<HorizontalLayoutGroup>();
            costsLayout.spacing = 42f;
            costsLayout.childAlignment = TextAnchor.MiddleCenter;
            costsLayout.childControlWidth = false;
            costsLayout.childControlHeight = false;
            costsLayout.childForceExpandWidth = false;
            costsLayout.childForceExpandHeight = false;

            for (int i = 0; i < 3; i++)
                CreateCostView(costs);

            TMP_Text free = CreateText(
                "FreeText",
                panel,
                string.Empty,
                22f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -154f),
                new Vector2(300f, 42f));
            free.gameObject.SetActive(false);

            RectTransform bottomDivider = CreatePanel(
                "BottomDivider",
                panel,
                DividerColor,
                new Vector2(530f, 2f));
            bottomDivider.anchoredPosition = new Vector2(0f, -198f);

            CreateButton(
                "BuildButton",
                panel,
                new Vector2(0f, -252f),
                new Vector2(320f, 62f),
                AccentColor,
                LocalizationManager.Tr(
                    "ui.button.build",
                    "Построить"),
                24f);
        }

        private CostView CreateCostView(RectTransform parent)
        {
            int index = parent != null ? parent.childCount : 0;
            GameObject rootObject = new GameObject(
                $"Cost{index + 1}",
                typeof(RectTransform),
                typeof(LayoutElement));
            rootObject.transform.SetParent(parent, false);

            RectTransform rect =
                rootObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(176f, 58f);

            LayoutElement layout =
                rootObject.GetComponent<LayoutElement>();
            layout.preferredWidth = 176f;
            layout.preferredHeight = 58f;

            Image icon = CreateImage(
                "Icon",
                rect,
                new Vector2(-58f, 0f),
                new Vector2(52f, 52f));
            TMP_Text amount = CreateText(
                "Amount",
                rect,
                string.Empty,
                30f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(32f, 0f),
                new Vector2(100f, 58f));

            return new CostView
            {
                Root = rootObject,
                Icon = icon,
                Amount = amount
            };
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

            RectTransform rect =
                panelObject.GetComponent<RectTransform>();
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
            RectTransform rect =
                CreatePanel(objectName, parent, color, size);
            rect.anchoredPosition = position;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation =
                new Navigation { mode = Navigation.Mode.None };

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor =
                new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            TMP_Text text = CreateText(
                "Label",
                rect,
                label,
                fontSize,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                size - new Vector2(12f, 8f));
            text.raycastTarget = false;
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

            RectTransform rect =
                imageObject.GetComponent<RectTransform>();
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
                TMP_Text existing = UIManager.Instance
                    .GetComponentInChildren<TMP_Text>(true);
                if (existing != null && existing.font != null)
                    return existing.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static Sprite ResolveCoinIcon()
        {
            ItemData coin = Resources.Load<ItemData>("Items/Coin");
            return coin != null ? coin.Icon : null;
        }

        private void SetButtonState(
            Button button,
            bool interactable)
        {
            if (button == null)
                return;

            button.interactable = interactable;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = interactable
                    ? AccentColor
                    : neutralSurfaceColor;
            }
        }

        private void CachePaletteColors()
        {
            Image previewBackground = FindComponent<Image>(
                transform,
                "Panel/PreviewCard");
            if (previewBackground != null)
                neutralSurfaceColor = previewBackground.color;
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
        }

        private static void AddTextShadow(TMP_Text text)
        {
            if (text == null)
                return;

            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
            shadow.useGraphicAlpha = true;
        }

        private static T FindComponent<T>(
            Transform parent,
            string childPath)
            where T : Component
        {
            if (parent == null)
                return null;

            Transform child = parent.Find(childPath);
            return child != null ? child.GetComponent<T>() : null;
        }

#if UNITY_EDITOR
        public void SetRoundedSprite(Sprite sprite)
        {
            roundedSprite = sprite;
        }

        public void RebuildEditorLayout()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            costViews.Clear();
            BuildEditorLayout();
            CacheUiReferences();
        }
#endif
    }
}
