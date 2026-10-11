using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public sealed class TrapWindow : MonoBehaviour
    {
        private sealed class SlotView
        {
            public GameObject Root;
            public Image Card;
            public Image Icon;
            public GameObject RareBadge;
            public TMP_Text RareText;
            public Button SlotButton;
            public Button CollectButton;
            public TMP_Text CollectText;
        }

        private sealed class CostView
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Amount;
        }

        private sealed class UpgradeView
        {
            public TrapUpgradeType Type;
            public GameObject Root;
            public Image Icon;
            public TMP_Text Label;
            public TMP_Text Values;
            public Button Button;
            public Image ButtonImage;
            public TMP_Text ButtonText;
            public readonly List<CostView> Costs =
                new List<CostView>();
        }

        private static readonly Color OverlayColor =
            new Color(0f, 0f, 0f, 0f);
        private static readonly Color PanelColor =
            new Color32(33, 31, 41, 254);
        private static readonly Color CardColor =
            new Color32(48, 45, 57, 255);
        private static readonly Color SecondaryColor =
            new Color32(75, 72, 86, 255);
        private static readonly Color OutlineColor =
            new Color(0.04f, 0.04f, 0.06f, 0.84f);
        private static readonly Color AccentColor =
            new Color(1f, 0.55f, 0.07f, 1f);
        private static readonly Color CollectColor =
            new Color(0.10f, 0.81f, 0.27f, 1f);
        private static readonly Color DisabledColor =
            new Color(0.34f, 0.32f, 0.38f, 1f);
        private static readonly Color RareColor =
            new Color(1f, 0.64f, 0.06f, 1f);
        private static readonly Color EnoughCostColor =
            new Color(0.31f, 0.86f, 0.36f, 1f);
        private static readonly Color MissingCostColor =
            new Color(0.92f, 0.29f, 0.29f, 1f);
        private static readonly Color MutedTextColor =
            new Color(1f, 1f, 1f, 0.72f);

        private const int InitialSlotViewCount = 6;
        private const int CostViewCount = 3;
        private const float RefreshInterval = 0.2f;

        [Header("Style")]
        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private Sprite arrowSprite;

        private TMP_FontAsset font;
        private TMP_Text titleText;
        private Button closeButton;
        private Button catchTabButton;
        private Button upgradesTabButton;
        private Image catchTabImage;
        private Image upgradesTabImage;
        private TMP_Text catchTabText;
        private TMP_Text upgradesTabText;
        private GameObject catchContent;
        private GameObject upgradesContent;
        private TMP_Text storedCountText;
        private Button collectAllButton;
        private Image collectAllButtonImage;
        private TMP_Text collectAllButtonText;

        private readonly List<SlotView> slotViews =
            new List<SlotView>();
        private readonly List<UpgradeView> upgradeViews =
            new List<UpgradeView>();

        private TrapBuilding trap;
        private PassiveResourceProducer producer;
        private PlayerController player;
        private float refreshTimer;
        private bool showingUpgrades;
        private Color neutralSurfaceColor = SecondaryColor;
        private Color neutralCardColor = CardColor;

        private void Awake()
        {
            if (transform.Find("Panel/CatchContent") == null)
            {
                Debug.LogError(
                    "TrapWindow prefab layout is missing. Rebuild it in Edit Mode.",
                    this);
                enabled = false;
                return;
            }

            CacheUiReferences();
            CachePaletteColors();
            BindUiEvents();
            ShowCatchTab();
        }

        private void Start()
        {
            if (trap == null && producer == null)
                Hide();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void OnDestroy()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            UnbindUiEvents();
        }

        private void Update()
        {
            if (trap == null && producer == null)
                return;

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f)
                return;

            refreshTimer = RefreshInterval;
            Refresh();
        }

        public void Show(
            TrapBuilding targetTrap,
            PlayerController targetPlayer)
        {
            trap = targetTrap;
            producer = null;
            ShowForPlayer(targetPlayer);
        }

        public void Show(
            PassiveResourceProducer targetProducer,
            PlayerController targetPlayer)
        {
            trap = null;
            producer = targetProducer;
            ShowForPlayer(targetPlayer);
        }

        private void ShowForPlayer(PlayerController targetPlayer)
        {
            player = targetPlayer;
            refreshTimer = 0f;
            WindowScaleAnimation.Show(gameObject, HandleClose);
            ShowCatchTab();
            Refresh();
        }

        public void Hide()
        {
            WindowScaleAnimation.Hide(gameObject);
        }

        public void Refresh()
        {
            RefreshLocalizedText();
            if (trap == null && producer == null)
                return;

            if (titleText != null)
            {
                titleText.text = producer != null
                    ? producer.DisplayName.ToUpperInvariant()
                    : trap.Config != null
                    ? trap.Config.DisplayName.ToUpperInvariant()
                    : LocalizationManager.Tr(
                        "ui.trap.title",
                        "TRAP");
            }

            RefreshCatchContent();
            RefreshUpgradeContent();
        }

        private void RefreshCatchContent()
        {
            int capacity = producer != null ? producer.SlotCapacity : trap.CollectionSlotCount;
            int storedCount = producer != null ? producer.StoredCount : trap.StoredCount;
            int visibleCapacity = Mathf.Min(capacity, slotViews.Count);

            for (int i = 0; i < slotViews.Count; i++)
            {
                SlotView view = slotViews[i];
                bool unlocked = i < visibleCapacity;
                view.Root.SetActive(unlocked);
                if (!unlocked)
                    continue;

                ItemData item = producer != null
                    ? (i < storedCount ? producer.ResourceItem : null)
                    : trap.GetSlotItem(i);
                bool filled = item != null;
                bool rare = filled && trap != null && trap.IsSlotRare(i);

                view.Icon.sprite = filled ? item.Icon : null;
                view.Icon.enabled = filled && item.Icon != null;
                if (view.SlotButton != null)
                    view.SlotButton.interactable = filled;
                view.CollectButton.gameObject.SetActive(filled);
                view.RareBadge.SetActive(rare);
                view.Card.color = rare
                    ? new Color32(57, 46, 35, 255)
                    : neutralCardColor;
            }

            if (storedCountText != null)
                storedCountText.text = $"{storedCount} / {capacity}";

            bool canCollect = storedCount > 0;
            if (collectAllButton != null)
                collectAllButton.interactable = canCollect;
            if (collectAllButtonImage != null)
            {
                collectAllButtonImage.color = canCollect
                    ? CollectColor
                    : neutralSurfaceColor;
            }
        }

        private void RefreshUpgradeContent()
        {
            if (trap == null)
                return;

            Inventory inventory = player != null
                ? player.Inventory
                : null;

            for (int i = 0; i < upgradeViews.Count; i++)
            {
                UpgradeView view = upgradeViews[i];
                RefreshUpgradeView(view, inventory);
            }
        }

        private void RefreshUpgradeView(
            UpgradeView view,
            Inventory inventory)
        {
            if (view == null || trap == null)
                return;

            TrapUpgradeLevel next = trap.GetNextUpgrade(view.Type);

            if (view.Icon != null)
            {
                Sprite icon = trap.Config != null
                    ? trap.Config.GetUpgradeIcon(view.Type)
                    : null;
                view.Icon.sprite = icon;
                view.Icon.enabled = icon != null;
            }

            if (view.Label != null)
                view.Label.text = GetUpgradeLabel(view.Type);

            if (view.Values != null)
            {
                view.Values.text = next != null
                    ? $"<color=#45DE63>{FormatUpgradeValue(view.Type, next.Value)}</color>"
                    : $"<color=#FF9E18>{LocalizationManager.Tr("ui.label.max", "MAX")}</color>";
            }

            bool canUpgrade = next != null;
            if (view.Button != null)
                view.Button.interactable = canUpgrade;
            if (view.ButtonImage != null)
            {
                view.ButtonImage.color = canUpgrade
                    ? CollectColor
                    : neutralSurfaceColor;
            }
            if (view.ButtonText != null)
            {
                view.ButtonText.text = canUpgrade
                    ? LocalizationManager.Tr(
                        "ui.trap.upgrade",
                        "UPGRADE")
                    : LocalizationManager.Tr(
                        "ui.trap.max_level",
                        "MAX LEVEL");
            }

            IReadOnlyList<BuildingCost> costs = next != null
                ? next.UpgradeCosts
                : null;
            int visibleCostIndex = 0;
            if (costs != null)
            {
                for (int i = 0;
                     i < costs.Count
                     && visibleCostIndex < view.Costs.Count;
                     i++)
                {
                    BuildingCost cost = costs[i];
                    if (cost == null || !cost.IsValid)
                        continue;

                    RefreshCostView(
                        view.Costs[visibleCostIndex],
                        cost,
                        inventory);
                    visibleCostIndex++;
                }
            }

            for (int i = visibleCostIndex; i < view.Costs.Count; i++)
                view.Costs[i].Root.SetActive(false);
        }

        private static void RefreshCostView(
            CostView view,
            BuildingCost cost,
            Inventory inventory)
        {
            view.Root.SetActive(true);
            ItemData costItem = cost.Type == BuildingCostType.Coins
                ? ItemDatabase.GetItemDataById("Coin")
                : cost.Item;
            Sprite icon = costItem != null ? costItem.Icon : null;
            view.Icon.sprite = icon;
            view.Icon.enabled = icon != null;

            int amount = UpgradeCostUtility
                .GetBuildingUpgradeAmount(cost);
            int owned = cost.GetOwnedAmount(inventory);
            view.Amount.text = amount.ToAbbreviatedString();
            view.Amount.color = owned >= amount
                ? EnoughCostColor
                : MissingCostColor;
        }

        private void CollectSlot(int slotIndex)
        {
            if ((trap == null && producer == null) || player == null)
                return;

            RectTransform source = slotIndex >= 0
                && slotIndex < slotViews.Count
                ? slotViews[slotIndex].Icon.rectTransform
                : null;
            if (producer != null)
            {
                if (slotIndex < 0 || slotIndex >= producer.StoredCount)
                    return;
                int amount = producer.TryCollectCollections(1);
                if (amount > 0)
                    FlyToInventory(producer.ResourceItem, source, amount);
                Refresh();
                return;
            }

            if (!trap.TryCollectSlot(
                    slotIndex,
                    player.Inventory,
                    out ItemData collected))
            {
                return;
            }

            FlyToInventory(collected, source);
            Refresh();
        }

        private void CollectAll()
        {
            if ((trap == null && producer == null) || player == null)
                return;

            if (producer != null)
            {
                int amount = producer.TryCollectCollections(producer.StoredCount);
                if (amount > 0)
                    FlyToInventory(producer.ResourceItem,
                        slotViews.Count > 0 ? slotViews[0].Icon.rectTransform : null, amount);
                Refresh();
                return;
            }

            var items = new List<ItemData>();
            var sources = new List<RectTransform>();
            int capacity = Mathf.Min(trap.CollectionSlotCount, slotViews.Count);
            for (int i = 0; i < capacity; i++)
            {
                items.Add(trap.GetSlotItem(i));
                sources.Add(slotViews[i].Icon.rectTransform);
            }

            var collectedSlots = new List<int>();
            if (!trap.TryCollectAll(
                    player.Inventory,
                    collectedSlots))
                return;

            for (int i = 0; i < collectedSlots.Count; i++)
            {
                int slotIndex = collectedSlots[i];
                if (slotIndex >= 0
                    && slotIndex < items.Count
                    && items[slotIndex] != null)
                {
                    FlyToInventory(
                        items[slotIndex],
                        sources[slotIndex]);
                }
            }

            Refresh();
        }

        private static void FlyToInventory(
            ItemData item,
            RectTransform source,
            int amount = 1)
        {
            GameFeelManager gameFeel = GameFeelManager.Instance;
            if (gameFeel == null && UIManager.Instance != null)
                gameFeel = GameFeelManager.Ensure(UIManager.Instance);

            gameFeel?.FlyItemToInventory(item, amount, source);
        }

        private void Upgrade(TrapUpgradeType type)
        {
            if (trap == null || player == null)
                return;

            trap.TryUpgrade(type, player.Inventory);
            Refresh();
        }

        private void HandleClose()
        {
            if (trap != null)
                trap.CloseWindow();
            else if (producer != null)
                producer.CloseWindow();
            else
                Hide();
        }

        private void ShowCatchTab()
        {
            showingUpgrades = false;
            ApplySelectedTab();
        }

        private void ShowUpgradesTab()
        {
            showingUpgrades = true;
            ApplySelectedTab();
        }

        private void ApplySelectedTab()
        {
            if (producer != null)
                showingUpgrades = false;
            if (upgradesTabButton != null)
                upgradesTabButton.gameObject.SetActive(producer == null);

            if (catchContent != null)
                catchContent.SetActive(!showingUpgrades);
            if (upgradesContent != null)
                upgradesContent.SetActive(showingUpgrades);
            if (catchTabImage != null)
            {
                catchTabImage.color = showingUpgrades
                    ? neutralSurfaceColor
                    : AccentColor;
            }
            if (upgradesTabImage != null)
            {
                upgradesTabImage.color = showingUpgrades
                    ? AccentColor
                    : neutralSurfaceColor;
            }
        }

        private void CachePaletteColors()
        {
            if (upgradesTabImage != null)
                neutralSurfaceColor = upgradesTabImage.color;
            if (slotViews.Count > 0 && slotViews[0].Card != null)
                neutralCardColor = slotViews[0].Card.color;
        }

        private void RefreshLocalizedText()
        {
            if (catchTabText != null)
                catchTabText.text = producer != null
                    ? LocalizationManager.Tr("ui.button.claim", "CLAIM")
                    : LocalizationManager.Tr("ui.trap.catch_tab", "CATCH");
            if (upgradesTabText != null)
                upgradesTabText.text = LocalizationManager.Tr(
                    "ui.trap.upgrades_tab",
                    "UPGRADES");
            if (collectAllButtonText != null)
                collectAllButtonText.text = LocalizationManager.Tr(
                    "ui.trap.collect_all",
                    "COLLECT ALL");

            for (int i = 0; i < slotViews.Count; i++)
            {
                if (slotViews[i].CollectText != null)
                {
                    slotViews[i].CollectText.text =
                        LocalizationManager.Tr(
                            "ui.button.claim",
                            "CLAIM");
                }

                if (slotViews[i].RareText != null)
                {
                    slotViews[i].RareText.text =
                        LocalizationManager.Tr(
                            "ui.trap.rare",
                            "RARE");
                }
            }

            ApplyLocalizedFonts();
        }

        private void ApplyLocalizedFonts()
        {
            TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                LocalizationManager.ApplyCurrentFont(texts[i]);
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private string GetUpgradeLabel(TrapUpgradeType type)
        {
            switch (type)
            {
                case TrapUpgradeType.RareChance:
                    return LocalizationManager.Tr(
                        "ui.trap.rare_chance",
                        "UNIQUE LOOT CHANCE");

                case TrapUpgradeType.ProductionTime:
                    if (trap != null
                        && trap.Config != null
                        && trap.Config.LegacyResourceItem != null
                        && trap.Config.LegacyResourceItem.ItemId == "Honey")
                    {
                        return LocalizationManager.Tr(
                            "ui.trap.collection_time",
                            "COLLECTION TIME");
                    }

                    return LocalizationManager.Tr(
                        "ui.trap.production_time",
                        "CATCH TIME");

                case TrapUpgradeType.SlotCapacity:
                    return LocalizationManager.Tr(
                        "ui.trap.slot_capacity",
                        "SLOT CAPACITY");

                default:
                    return string.Empty;
            }
        }

        private static string FormatUpgradeValue(
            TrapUpgradeType type,
            float value)
        {
            switch (type)
            {
                case TrapUpgradeType.RareChance:
                    return $"{Mathf.RoundToInt(value * 100f)}%";

                case TrapUpgradeType.ProductionTime:
                    return FormatDuration(value);

                case TrapUpgradeType.SlotCapacity:
                    return Mathf.RoundToInt(value).ToString();

                default:
                    return value.ToString("0.##");
            }
        }

        private static string FormatDuration(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
            int minutes = totalSeconds / 60;
            int remainder = totalSeconds % 60;
            return $"{minutes:00}:{remainder:00}";
        }

        private void BindUiEvents()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleClose);
            if (catchTabButton != null)
                catchTabButton.onClick.AddListener(ShowCatchTab);
            if (upgradesTabButton != null)
                upgradesTabButton.onClick.AddListener(ShowUpgradesTab);
            if (collectAllButton != null)
                collectAllButton.onClick.AddListener(CollectAll);

            for (int i = 0; i < slotViews.Count; i++)
            {
                int slotIndex = i;
                if (slotViews[i].SlotButton != null)
                {
                    slotViews[i].SlotButton.onClick.AddListener(
                        () => CollectSlot(slotIndex));
                }

                slotViews[i].CollectButton.onClick.AddListener(
                    () => CollectSlot(slotIndex));
            }

            for (int i = 0; i < upgradeViews.Count; i++)
            {
                TrapUpgradeType type = upgradeViews[i].Type;
                upgradeViews[i].Button.onClick.AddListener(
                    () => Upgrade(type));
            }
        }

        private void UnbindUiEvents()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleClose);
            if (catchTabButton != null)
                catchTabButton.onClick.RemoveListener(ShowCatchTab);
            if (upgradesTabButton != null)
                upgradesTabButton.onClick.RemoveListener(ShowUpgradesTab);
            if (collectAllButton != null)
                collectAllButton.onClick.RemoveListener(CollectAll);

            for (int i = 0; i < slotViews.Count; i++)
            {
                if (slotViews[i].SlotButton != null)
                    slotViews[i].SlotButton.onClick.RemoveAllListeners();
                slotViews[i].CollectButton.onClick.RemoveAllListeners();
            }
            for (int i = 0; i < upgradeViews.Count; i++)
                upgradeViews[i].Button.onClick.RemoveAllListeners();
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
                new Vector2(680f, 760f));
            panel.localScale = Vector3.one * 2.25f;
            AddOutline(
                panel.gameObject,
                OutlineColor,
                new Vector2(2f, -2f));

            titleText = CreateText(
                "Title",
                panel,
                string.Empty,
                31f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 326f),
                new Vector2(500f, 50f));
            closeButton = CreateButton(
                "CloseButton",
                panel,
                new Vector2(304f, 326f),
                new Vector2(50f, 50f),
                new Color(0.82f, 0.15f, 0.15f, 1f),
                "X",
                27f);

            catchTabButton = CreateButton(
                "CatchTab",
                panel,
                new Vector2(-165f, 270f),
                new Vector2(310f, 46f),
                AccentColor,
                string.Empty,
                17f);
            catchTabImage = catchTabButton.GetComponent<Image>();
            catchTabText = CreateText(
                "Label",
                catchTabButton.transform as RectTransform,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(290f, 38f));

            upgradesTabButton = CreateButton(
                "UpgradesTab",
                panel,
                new Vector2(165f, 270f),
                new Vector2(310f, 46f),
                SecondaryColor,
                string.Empty,
                17f);
            upgradesTabImage = upgradesTabButton.GetComponent<Image>();
            upgradesTabText = CreateText(
                "Label",
                upgradesTabButton.transform as RectTransform,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(290f, 38f));

            RectTransform catchRoot = CreateContentRoot(
                "CatchContent",
                panel);
            catchContent = catchRoot.gameObject;
            BuildCatchContent(catchRoot);

            RectTransform upgradesRoot = CreateContentRoot(
                "UpgradesContent",
                panel);
            upgradesContent = upgradesRoot.gameObject;
            BuildUpgradesContent(upgradesRoot);
        }

        private void BuildCatchContent(RectTransform parent)
        {
            for (int i = 0; i < InitialSlotViewCount; i++)
            {
                int column = i % 3;
                int row = i / 3;
                Vector2 position = new Vector2(
                    -205f + column * 205f,
                    130f - row * 210f);
                CreateSlotView(parent, i, position);
            }

            RectTransform footer = CreatePanel(
                "Footer",
                parent,
                CardColor,
                new Vector2(620f, 84f));
            footer.anchoredPosition = new Vector2(0f, -278f);
            AddOutline(footer.gameObject, SecondaryColor, Vector2.one);

            RectTransform counter = CreatePanel(
                "Counter",
                footer,
                PanelColor,
                new Vector2(145f, 62f));
            counter.anchoredPosition = new Vector2(-220f, 0f);
            AddOutline(counter.gameObject, SecondaryColor, Vector2.one);
            storedCountText = CreateText(
                "Value",
                counter,
                "0 / 0",
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(130f, 52f));
            storedCountText.color = RareColor;

            collectAllButton = CreateButton(
                "CollectAllButton",
                footer,
                new Vector2(87f, 0f),
                new Vector2(380f, 62f),
                CollectColor,
                string.Empty,
                21f);
            collectAllButtonImage = collectAllButton.GetComponent<Image>();
            collectAllButtonText = CreateText(
                "Label",
                collectAllButton.transform as RectTransform,
                string.Empty,
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(360f, 52f));
        }

        private void CreateSlotView(
            RectTransform parent,
            int index,
            Vector2 position)
        {
            RectTransform card = CreatePanel(
                $"Slot{index + 1}",
                parent,
                CardColor,
                new Vector2(185f, 194f));
            card.anchoredPosition = position;
            Button slotButton = card.gameObject.AddComponent<Button>();
            slotButton.targetGraphic = card.GetComponent<Image>();
            slotButton.transition = Selectable.Transition.None;
            slotButton.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };

            Image icon = CreateImage(
                "Icon",
                card,
                new Vector2(0f, 28f),
                new Vector2(112f, 112f));

            RectTransform rareBadge = CreatePanel(
                "RareBadge",
                card,
                RareColor,
                new Vector2(82f, 25f));
            rareBadge.anchoredPosition = new Vector2(43f, 77f);
            TMP_Text rareText = CreateText(
                "Label",
                rareBadge,
                "RARE",
                11f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(76f, 21f));
            rareText.color = PanelColor;

            Button collectButton = CreateButton(
                "CollectButton",
                card,
                new Vector2(0f, -68f),
                new Vector2(155f, 47f),
                CollectColor,
                string.Empty,
                15f);
            TMP_Text collectText = CreateText(
                "Label",
                collectButton.transform as RectTransform,
                string.Empty,
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(145f, 39f));

            slotViews.Add(new SlotView
            {
                Root = card.gameObject,
                Card = card.GetComponent<Image>(),
                Icon = icon,
                RareBadge = rareBadge.gameObject,
                RareText = rareText,
                SlotButton = slotButton,
                CollectButton = collectButton,
                CollectText = collectText
            });
        }

        private void BuildUpgradesContent(RectTransform parent)
        {
            CreateUpgradeView(
                parent,
                TrapUpgradeType.RareChance,
                "RareChance",
                137f);
            CreateUpgradeView(
                parent,
                TrapUpgradeType.ProductionTime,
                "ProductionTime",
                -43f);
            CreateUpgradeView(
                parent,
                TrapUpgradeType.SlotCapacity,
                "SlotCapacity",
                -223f);
        }

        private void CreateUpgradeView(
            RectTransform parent,
            TrapUpgradeType type,
            string objectName,
            float y)
        {
            RectTransform card = CreatePanel(
                objectName,
                parent,
                CardColor,
                new Vector2(620f, 156f));
            card.anchoredPosition = new Vector2(0f, y);
            AddOutline(card.gameObject, SecondaryColor, Vector2.one);

            RectTransform iconBackground = CreatePanel(
                "IconBackground",
                card,
                SecondaryColor,
                new Vector2(112f, 112f));
            iconBackground.anchoredPosition = new Vector2(-242f, 0f);
            Image icon = CreateImage(
                "Icon",
                iconBackground,
                Vector2.zero,
                new Vector2(82f, 82f));

            TMP_Text label = CreateText(
                "Label",
                card,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(-90f, 33f),
                new Vector2(184f, 64f));
            TMP_Text values = CreateText(
                "Values",
                card,
                string.Empty,
                32f,
                FontStyles.Bold,
                TextAlignmentOptions.Left,
                new Vector2(-90f, -25f),
                new Vector2(184f, 44f));

            var view = new UpgradeView
            {
                Type = type,
                Root = card.gameObject,
                Icon = icon,
                Label = label,
                Values = values
            };

            for (int i = 0; i < CostViewCount; i++)
            {
                RectTransform costRoot = CreatePanel(
                    $"Cost{i + 1}",
                    card,
                    SecondaryColor,
                    new Vector2(88f, 76f));
                costRoot.anchoredPosition = new Vector2(
                    54f + i * 96f,
                    34f);
                Image costIcon = CreateImage(
                    "Icon",
                    costRoot,
                    new Vector2(0f, 14f),
                    new Vector2(44f, 44f));
                TMP_Text amount = CreateText(
                    "Amount",
                    costRoot,
                    "0",
                    22f,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center,
                    new Vector2(0f, -24f),
                    new Vector2(80f, 28f));
                view.Costs.Add(new CostView
                {
                    Root = costRoot.gameObject,
                    Icon = costIcon,
                    Amount = amount
                });
            }

            view.Button = CreateButton(
                "UpgradeButton",
                card,
                new Vector2(150f, -41f),
                new Vector2(280f, 58f),
                CollectColor,
                string.Empty,
                18f);
            view.ButtonImage = view.Button.GetComponent<Image>();
            view.ButtonText = CreateText(
                "Label",
                view.Button.transform as RectTransform,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(265f, 48f));
            upgradeViews.Add(view);
        }

        private void CacheUiReferences()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null)
                return;

            font = ResolveFont();
            titleText = FindComponent<TMP_Text>(panel, "Title");
            closeButton = FindComponent<Button>(panel, "CloseButton/CloseButton")
                ?? FindComponent<Button>(panel, "CloseButton");
            catchTabButton = FindComponent<Button>(panel, "CatchTab");
            upgradesTabButton = FindComponent<Button>(panel, "UpgradesTab");
            catchTabImage = FindComponent<Image>(panel, "CatchTab");
            upgradesTabImage = FindComponent<Image>(panel, "UpgradesTab");
            catchTabText = FindComponent<TMP_Text>(
                panel,
                "CatchTab/Label");
            upgradesTabText = FindComponent<TMP_Text>(
                panel,
                "UpgradesTab/Label");
            catchContent = panel.Find("CatchContent")?.gameObject;
            upgradesContent = panel.Find("UpgradesContent")?.gameObject;

            slotViews.Clear();
            Transform catchRoot = panel.Find("CatchContent");
            if (catchRoot != null)
            {
                for (int i = 0; i < InitialSlotViewCount; i++)
                {
                    Transform slot = catchRoot.Find($"Slot{i + 1}");
                    if (slot == null)
                        continue;

                    Transform rareBadge = slot.Find("RareBadge");
                    slotViews.Add(new SlotView
                    {
                        Root = slot.gameObject,
                        Card = slot.GetComponent<Image>(),
                        Icon = FindComponent<Image>(slot, "Icon"),
                        RareBadge = rareBadge != null
                            ? rareBadge.gameObject
                            : null,
                        RareText = FindComponent<TMP_Text>(
                            slot,
                            "RareBadge/Label"),
                        SlotButton = slot.GetComponent<Button>(),
                        CollectButton = FindComponent<Button>(
                            slot,
                            "CollectButton"),
                        CollectText = FindComponent<TMP_Text>(
                            slot,
                            "CollectButton/Label")
                    });
                }

                storedCountText = FindComponent<TMP_Text>(
                    catchRoot,
                    "Footer/Counter/Value");
                Transform legacyTimer = catchRoot.Find("Timer");
                if (legacyTimer != null)
                    legacyTimer.gameObject.SetActive(false);
                collectAllButton = FindComponent<Button>(
                    catchRoot,
                    "Footer/CollectAllButton");
                collectAllButtonImage = FindComponent<Image>(
                    catchRoot,
                    "Footer/CollectAllButton");
                collectAllButtonText = FindComponent<TMP_Text>(
                    catchRoot,
                    "Footer/CollectAllButton/Label");
            }

            upgradeViews.Clear();
            Transform upgradesRoot = panel.Find("UpgradesContent");
            if (upgradesRoot != null)
            {
                CacheUpgradeView(
                    upgradesRoot,
                    "RareChance",
                    TrapUpgradeType.RareChance);
                CacheUpgradeView(
                    upgradesRoot,
                    "ProductionTime",
                    TrapUpgradeType.ProductionTime);
                CacheUpgradeView(
                    upgradesRoot,
                    "SlotCapacity",
                    TrapUpgradeType.SlotCapacity);
            }
        }

        private void CacheUpgradeView(
            Transform parent,
            string childName,
            TrapUpgradeType type)
        {
            Transform root = parent.Find(childName);
            if (root == null)
                return;

            var view = new UpgradeView
            {
                Type = type,
                Root = root.gameObject,
                Icon = FindComponent<Image>(
                    root,
                    "IconBackground/Icon"),
                Label = FindComponent<TMP_Text>(root, "Label"),
                Values = FindComponent<TMP_Text>(root, "Values"),
                Button = FindComponent<Button>(root, "UpgradeButton"),
                ButtonImage = FindComponent<Image>(
                    root,
                    "UpgradeButton"),
                ButtonText = FindComponent<TMP_Text>(
                    root,
                    "UpgradeButton/Label")
            };

            for (int i = 0; i < CostViewCount; i++)
            {
                Transform costRoot = root.Find($"Cost{i + 1}");
                if (costRoot == null)
                    continue;

                view.Costs.Add(new CostView
                {
                    Root = costRoot.gameObject,
                    Icon = FindComponent<Image>(costRoot, "Icon"),
                    Amount = FindComponent<TMP_Text>(
                        costRoot,
                        "Amount")
                });
            }

            upgradeViews.Add(view);
        }

        private RectTransform CreateContentRoot(
            string objectName,
            RectTransform parent)
        {
            GameObject contentObject = new GameObject(
                objectName,
                typeof(RectTransform));
            contentObject.transform.SetParent(parent, false);
            RectTransform rect = contentObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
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
                TMP_FontAsset localized =
                    LocalizationManager.Instance.GetCurrentTmpFont();
                if (localized != null)
                    return localized;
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

        private static Outline AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
            return null;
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
        public void SetStyleSprites(
            Sprite panelSprite,
            Sprite upgradeArrowSprite)
        {
            roundedSprite = panelSprite;
            arrowSprite = upgradeArrowSprite;
        }

        public void RebuildEditorLayout()
        {
            ClearChildren(true);
            BuildEditorLayout();
            CacheUiReferences();
            ShowCatchTab();
        }
#endif
    }
}
