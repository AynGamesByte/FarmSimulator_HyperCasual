using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class AnimalHabitatWindow : MonoBehaviour
    {
        private sealed class CostEntry
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text AmountText;
            public BuildingCost Cost;
        }

        private const float RefreshInterval = 0.2f;

        private static readonly Color OverlayColor =
            new Color(0.04f, 0.04f, 0.06f, 0.78f);
        private static readonly Color PanelColor =
            new Color(0.13f, 0.12f, 0.16f, 0.99f);
        private static readonly Color CardColor =
            new Color(0.20f, 0.18f, 0.23f, 1f);
        private static readonly Color EntryColor =
            new Color(0.26f, 0.23f, 0.29f, 1f);
        private static readonly Color AccentColor =
            new Color(0.88f, 0.55f, 0.16f, 1f);
        private static readonly Color ActionColor =
            new Color(0.24f, 0.70f, 0.31f, 1f);
        private static readonly Color DisabledColor =
            new Color(0.34f, 0.34f, 0.38f, 1f);
        private static readonly Color EnoughColor =
            new Color(0.32f, 0.90f, 0.40f, 1f);
        private static readonly Color MissingColor =
            new Color(1f, 0.32f, 0.32f, 1f);
        private static readonly Color BorderColor =
            new Color(0.10f, 0.09f, 0.13f, 1f);
        private static readonly Color StatRowColor =
            new Color(0.16f, 0.15f, 0.20f, 1f);

        private readonly List<AnimalHabitatCard> cards =
            new List<AnimalHabitatCard>();
        private readonly List<CostEntry> habitatCostEntries =
            new List<CostEntry>();

        private AnimalHabitat habitat;
        private PlayerController player;
        private AnimalDefinition selectedAnimal;
        private TMP_FontAsset font;
        private float refreshTimer;

        private TMP_Text titleText;
        private TMP_Text habitatNameText;
        private TMP_Text habitatLevelText;
        private RectTransform animalList;
        private GameObject animalCardTemplate;
        private RectTransform habitatUpgradeCosts;
        private GameObject habitatCostTemplate;
        private AnimalHabitatUpgradeCost displayedHabitatCost;
        private Button habitatUpgradeButton;
        private Image habitatUpgradeButtonImage;
        private TMP_Text habitatUpgradeButtonText;

        private TMP_Text animalNameText;
        private Image animalPortrait;
        private TMP_Text animalLevelText;
        private TMP_Text productLabelText;
        private TMP_Text productText;
        private TMP_Text productionLabelText;
        private TMP_Text productionText;
        private Image actionCostIcon;
        private TMP_Text actionCostText;
        private Button actionButton;
        private Image actionButtonImage;
        private TMP_Text actionButtonText;
        private Button closeButton;
        private Sprite coinIcon;
        private bool coinIconResolved;
        private Color neutralSurfaceColor = DisabledColor;

        [SerializeField] private Sprite roundedSprite;

        private void Awake()
        {
            if (transform.Find("Panel") == null)
            {
                Debug.LogError(
                    "AnimalHabitatWindow prefab layout is missing. Rebuild the UI prefabs in Edit Mode.",
                    this);
                enabled = false;
                return;
            }

            CacheUiReferences();
            CachePaletteColors();
            BindUiEvents();
            LocalizationManager.LanguageChanged += OnLanguageChanged;
        }

        private void Start()
        {
            if (habitat == null)
                Hide();
        }

        private void OnDestroy()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            Unsubscribe();
        }

        private void Update()
        {
            if (habitat == null) return;

            refreshTimer -= Time.deltaTime;
            if (refreshTimer > 0f) return;

            refreshTimer = RefreshInterval;
            RefreshDynamic();
        }

        public void Show(
            AnimalHabitat newHabitat,
            PlayerController newPlayer)
        {
            Unsubscribe();

            habitat = newHabitat;
            player = newPlayer;
            refreshTimer = 0f;

            if (habitat != null)
                habitat.Changed += HandleHabitatChanged;
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged += HandleCoinChanged;

            WindowScaleAnimation.Show(gameObject, HandleClose);
            SelectInitialAnimal();
            RebuildCards();
            Refresh();
        }

        public void Hide()
        {
            Unsubscribe();
            WindowScaleAnimation.Hide(gameObject);
            habitat = null;
            player = null;
            selectedAnimal = null;
        }

        public void Refresh()
        {
            if (habitat == null) return;

            EnsureSelectedAnimal();
            RefreshHeader();
            RefreshCards();
            RefreshDetails();
            RefreshHabitatUpgrade();
            RefreshAnimalAction();
        }

        private void RefreshDynamic()
        {
            if (habitat == null) return;

            RefreshHabitatUpgrade();
            RefreshAnimalAction();
        }

        private void RefreshHeader()
        {
            if (titleText != null)
            {
                titleText.text = LocalizationManager.Tr(
                    "ui.animal_habitat.title",
                    "ANIMALS");
            }

            if (habitatNameText != null)
            {
                habitatNameText.text = habitat.Config != null
                    ? habitat.Config.DisplayName.ToUpperInvariant()
                    : LocalizationManager.Tr(
                        "ui.animal_habitat.title",
                        "ЖИВОТНЫЕ");
            }

            if (habitatLevelText != null)
            {
                habitatLevelText.text = LocalizationManager.TrFormat(
                    "ui.animal_habitat.building_level_format",
                    habitat.Level,
                    habitat.MaxLevel);
            }
        }

        private void RefreshCards()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                AnimalHabitatCard card = cards[i];
                if (card == null || !card.gameObject.activeSelf)
                    continue;

                card.Refresh();
                card.SetSelected(card.Definition == selectedAnimal);
            }
        }

        private void RefreshDetails()
        {
            if (selectedAnimal == null)
            {
                SetDetailsVisible(false);
                return;
            }

            SetDetailsVisible(true);

            if (animalNameText != null)
                animalNameText.text =
                    selectedAnimal.DisplayName.ToUpperInvariant();

            Sprite portrait = selectedAnimal.Portrait;
            if (portrait == null && selectedAnimal.Product != null)
                portrait = selectedAnimal.Product.Icon;

            if (animalPortrait != null)
            {
                animalPortrait.sprite = portrait;
                animalPortrait.enabled = portrait != null;
            }

            bool unlocked = habitat.IsAnimalUnlocked(selectedAnimal);
            bool owned = habitat.IsAnimalOwned(selectedAnimal);
            int level = habitat.GetAnimalLevel(selectedAnimal);

            if (animalLevelText != null)
            {
                if (!unlocked)
                {
                    animalLevelText.text = LocalizationManager.TrFormat(
                        "ui.animal_habitat.locked_badge_format",
                        selectedAnimal.RequiredHabitatLevel);
                }
                else if (!owned)
                {
                    animalLevelText.text = LocalizationManager.Tr(
                        "ui.animal_habitat.not_owned",
                        "Животное ещё не куплено");
                }
                else
                {
                    animalLevelText.text = LocalizationManager.TrFormat(
                        "ui.animal_habitat.animal_level_format",
                        level,
                        selectedAnimal.MaxLevel);
                }
            }

            if (productText != null)
            {
                string productName = selectedAnimal.Product != null
                    ? selectedAnimal.Product.DisplayName
                    : "—";
                productText.text = productName;
            }

            if (productLabelText != null)
            {
                productLabelText.text = LocalizationManager.Tr(
                    "ui.animal_habitat.produces_label",
                    "PRODUCES");
            }

            if (productionLabelText != null)
            {
                productionLabelText.text = LocalizationManager.Tr(
                    "ui.animal_habitat.interval_label",
                    "INTERVAL");
            }

            if (productionText != null)
            {
                float currentTime =
                    selectedAnimal.CalculateProductionTime(level);

                if (owned && level < selectedAnimal.MaxLevel)
                {
                    float nextTime =
                        selectedAnimal.CalculateProductionTime(level + 1);
                    productionText.text = LocalizationManager.TrFormat(
                        "ui.animal_habitat.interval_next_value_format",
                        currentTime,
                        nextTime);
                }
                else
                {
                    productionText.text = LocalizationManager.TrFormat(
                        "ui.animal_habitat.interval_value_format",
                        currentTime);
                }
            }
        }

        private void RefreshHabitatUpgrade()
        {
            if (habitatUpgradeButton == null)
                return;

            Inventory inventory = player != null ? player.Inventory : null;
            bool isMax = habitat.Level >= habitat.MaxLevel;
            AnimalHabitatUpgradeCost cost =
                habitat.GetNextHabitatUpgradeCost();
            bool canUpgrade = !isMax
                && (cost == null || cost.HasEnough(inventory));

            habitatUpgradeButton.interactable = canUpgrade;

            if (habitatUpgradeButtonImage != null)
            {
                habitatUpgradeButtonImage.color =
                    canUpgrade ? AccentColor : neutralSurfaceColor;
            }

            if (habitatUpgradeButtonText != null)
            {
                habitatUpgradeButtonText.text = isMax
                    ? LocalizationManager.Tr("ui.label.max", "МАКС")
                    : LocalizationManager.Tr(
                        "ui.animal_habitat.upgrade_building",
                        "УЛУЧШИТЬ ЗДАНИЕ");
            }

            RefreshHabitatCostEntries(
                isMax ? null : cost,
                inventory);
        }

        private void RefreshAnimalAction()
        {
            if (actionButton == null || selectedAnimal == null)
                return;

            bool unlocked = habitat.IsAnimalUnlocked(selectedAnimal);
            bool owned = habitat.IsAnimalOwned(selectedAnimal);
            int level = habitat.GetAnimalLevel(selectedAnimal);
            int coin = IslandManager.Instance != null
                ? IslandManager.Instance.Coin
                : 0;

            bool interactable;
            string buttonLabel;

            if (!unlocked)
            {
                interactable = false;
                buttonLabel = LocalizationManager.Tr(
                    "ui.animal_habitat.locked",
                    "ЗАКРЫТО");
            }
            else if (!owned)
            {
                int price = selectedAnimal.PurchasePrice;
                interactable = coin >= price;
                buttonLabel = LocalizationManager.Tr(
                    "ui.animal_habitat.buy",
                    "КУПИТЬ");
            }
            else if (level >= selectedAnimal.MaxLevel)
            {
                interactable = false;
                buttonLabel = LocalizationManager.Tr(
                    "ui.animal_habitat.max_level",
                    "МАКС. УРОВЕНЬ");
            }
            else
            {
                int price =
                    selectedAnimal.CalculateUpgradeCost(level);
                interactable = coin >= price;
                buttonLabel = LocalizationManager.Tr(
                    "ui.animal_habitat.upgrade_animal",
                    "УЛУЧШИТЬ");
            }

            actionButton.interactable = interactable;

            if (actionButtonImage != null)
            {
                actionButtonImage.color =
                    interactable ? ActionColor : neutralSurfaceColor;
            }

            if (actionButtonText != null)
                actionButtonText.text = buttonLabel;

            bool showCoinCost = unlocked
                && (!owned || level < selectedAnimal.MaxLevel);
            int displayedPrice = !owned
                ? selectedAnimal.PurchasePrice
                : level < selectedAnimal.MaxLevel
                    ? selectedAnimal.CalculateUpgradeCost(level)
                    : 0;

            if (actionButtonText != null)
            {
                RectTransform labelRect =
                    actionButtonText.rectTransform;
                labelRect.anchoredPosition = showCoinCost
                    ? new Vector2(-72f, 0f)
                    : Vector2.zero;
                labelRect.sizeDelta = showCoinCost
                    ? new Vector2(260f, 50f)
                    : new Vector2(470f, 50f);
            }

            if (actionCostIcon != null)
            {
                actionCostIcon.sprite = ResolveCoinIcon();
                actionCostIcon.enabled =
                    showCoinCost && actionCostIcon.sprite != null;
                actionCostIcon.gameObject.SetActive(showCoinCost);
            }

            if (actionCostText != null)
            {
                actionCostText.gameObject.SetActive(showCoinCost);
                actionCostText.text = showCoinCost
                    ? displayedPrice.ToAbbreviatedString()
                    : string.Empty;
                actionCostText.color =
                    coin >= displayedPrice ? Color.white : MissingColor;
            }
        }

        private void RefreshHabitatCostEntries(
            AnimalHabitatUpgradeCost upgradeCost,
            Inventory inventory)
        {
            if (habitatUpgradeCosts == null)
                return;

            habitatUpgradeCosts.gameObject.SetActive(upgradeCost != null);

            if (displayedHabitatCost != upgradeCost)
                RebuildHabitatCostEntries(upgradeCost);

            for (int i = 0; i < habitatCostEntries.Count; i++)
            {
                CostEntry entry = habitatCostEntries[i];
                BuildingCost cost = entry.Cost;
                if (cost == null) continue;

                if (entry.Icon != null)
                {
                    entry.Icon.sprite = cost.Type == BuildingCostType.Coins
                        ? ResolveCoinIcon()
                        : cost.Item != null
                            ? cost.Item.Icon
                            : null;
                    entry.Icon.enabled = entry.Icon.sprite != null;
                }

                if (entry.AmountText != null)
                {
                    int effectiveAmount = UpgradeCostUtility
                        .GetBuildingUpgradeAmount(cost);
                    entry.AmountText.text = effectiveAmount.ToString();
                    entry.AmountText.color = cost.HasEnough(
                        inventory,
                        effectiveAmount)
                        ? EnoughColor
                        : MissingColor;
                }
            }
        }

        private void RebuildHabitatCostEntries(
            AnimalHabitatUpgradeCost upgradeCost)
        {
            for (int i = 0; i < habitatCostEntries.Count; i++)
            {
                if (habitatCostEntries[i].Root != null)
                    Destroy(habitatCostEntries[i].Root);
            }

            habitatCostEntries.Clear();
            displayedHabitatCost = upgradeCost;

            if (upgradeCost == null
                || habitatCostTemplate == null
                || habitatUpgradeCosts == null)
            {
                return;
            }

            IReadOnlyList<BuildingCost> costs = upgradeCost.Costs;
            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost cost = costs[i];
                if (cost == null || !cost.IsValid) continue;

                GameObject entryObject = Instantiate(
                    habitatCostTemplate,
                    habitatUpgradeCosts);
                entryObject.name = $"Cost_{cost.Type}_{i}";
                entryObject.SetActive(true);

                habitatCostEntries.Add(new CostEntry
                {
                    Root = entryObject,
                    Icon = FindComponent<Image>(
                        entryObject.transform,
                        "Icon"),
                    AmountText = FindComponent<TMP_Text>(
                        entryObject.transform,
                        "Amount"),
                    Cost = cost
                });
            }
        }

        private Sprite ResolveCoinIcon()
        {
            if (coinIconResolved)
                return coinIcon;

            coinIconResolved = true;
            ItemData coin = Resources.Load<ItemData>("Items/Coin");
            coinIcon = coin != null ? coin.Icon : null;
            return coinIcon;
        }

        private void RebuildCards()
        {
            if (habitat == null
                || animalCardTemplate == null
                || animalList == null)
            {
                return;
            }

            IReadOnlyList<AnimalDefinition> definitions = habitat.Animals;
            int cardIndex = 0;
            for (int i = 0; i < definitions.Count; i++)
            {
                AnimalDefinition definition = definitions[i];
                if (definition == null) continue;

                AnimalHabitatCard card;
                if (cardIndex < cards.Count)
                {
                    card = cards[cardIndex];
                }
                else
                {
                    GameObject newCardObject =
                        Instantiate(animalCardTemplate, animalList);
                    card = newCardObject.GetComponent<AnimalHabitatCard>();
                    if (card == null)
                        card = newCardObject.AddComponent<AnimalHabitatCard>();
                    cards.Add(card);
                }

                GameObject cardObject = card.gameObject;
                cardObject.name = $"Animal_{definition.SpeciesId}";
                cardObject.SetActive(true);
                card.Setup(habitat, definition, SelectAnimal);
                cardIndex++;
            }

            for (int i = cardIndex; i < cards.Count; i++)
            {
                AnimalHabitatCard card = cards[i];
                if (card != null)
                    card.gameObject.SetActive(false);
            }
        }

        private void SelectInitialAnimal()
        {
            selectedAnimal = null;
            if (habitat == null) return;

            IReadOnlyList<AnimalDefinition> definitions = habitat.Animals;
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i] != null)
                {
                    selectedAnimal = definitions[i];
                    return;
                }
            }
        }

        private void EnsureSelectedAnimal()
        {
            if (selectedAnimal == null)
                SelectInitialAnimal();
        }

        private void SelectAnimal(AnimalDefinition definition)
        {
            selectedAnimal = definition;
            Refresh();
        }

        private void HandleHabitatUpgrade()
        {
            if (habitat == null) return;

            habitat.TryUpgradeHabitat(
                player != null ? player.Inventory : null);
            Refresh();
        }

        private void HandleAnimalAction()
        {
            if (habitat == null || selectedAnimal == null)
                return;

            if (!habitat.IsAnimalOwned(selectedAnimal))
            {
                habitat.TryPurchaseAnimal(
                    selectedAnimal,
                    player != null ? player.Inventory : null);
            }
            else
            {
                habitat.TryUpgradeAnimal(selectedAnimal);
            }

            Refresh();
        }

        private void HandleClose()
        {
            if (habitat != null)
                habitat.CloseWindow();
            else
                Hide();
        }

        private void HandleHabitatChanged()
        {
            Refresh();
        }

        private void HandleCoinChanged(int _)
        {
            Refresh();
        }

        private void BindUiEvents()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleClose);
            if (habitatUpgradeButton != null)
                habitatUpgradeButton.onClick.AddListener(HandleHabitatUpgrade);
            if (actionButton != null)
                actionButton.onClick.AddListener(HandleAnimalAction);
        }

        private void Unsubscribe()
        {
            if (habitat != null)
                habitat.Changed -= HandleHabitatChanged;
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnCoinChanged -= HandleCoinChanged;
        }

        private void CacheUiReferences()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            font = ResolveFont();
            titleText = FindComponent<TMP_Text>(panel, "Title");
            closeButton = FindComponent<Button>(panel, "CloseButton");

            Transform left = panel.Find("Habitat");
            if (left != null)
            {
                habitatNameText =
                    FindComponent<TMP_Text>(
                        left,
                        "SelectionSection/HabitatName");
                habitatLevelText =
                    FindComponent<TMP_Text>(
                        left,
                        "SelectionSection/HabitatLevelBadge/Label");
                animalList = left.Find(
                    "SelectionSection/AnimalList") as RectTransform;
                animalCardTemplate = animalList != null
                    ? animalList.Find("AnimalCardTemplate")?.gameObject
                    : null;
                habitatUpgradeCosts =
                    left.Find(
                        "UpgradeSection/UpgradeCosts") as RectTransform;
                habitatCostTemplate = habitatUpgradeCosts != null
                    ? habitatUpgradeCosts.Find("CostTemplate")?.gameObject
                    : null;
                habitatUpgradeButton =
                    FindComponent<Button>(
                        left,
                        "UpgradeSection/UpgradeButton");
                habitatUpgradeButtonImage =
                    habitatUpgradeButton != null
                        ? habitatUpgradeButton.GetComponent<Image>()
                        : null;
                habitatUpgradeButtonText =
                    habitatUpgradeButton != null
                        ? habitatUpgradeButton.GetComponentInChildren<TMP_Text>(true)
                        : null;
            }

            Transform details = panel.Find("AnimalDetails");
            if (details != null)
            {
                animalNameText =
                    FindComponent<TMP_Text>(details, "AnimalName");
                animalPortrait =
                    FindComponent<Image>(details, "AnimalPortrait");
                animalLevelText =
                    FindComponent<TMP_Text>(
                        details,
                        "AnimalLevelBadge/Label");
                productLabelText =
                    FindComponent<TMP_Text>(
                        details,
                        "ProductRow/Label");
                productText =
                    FindComponent<TMP_Text>(
                        details,
                        "ProductRow/Value");
                productionLabelText =
                    FindComponent<TMP_Text>(
                        details,
                        "ProductionRow/Label");
                productionText =
                    FindComponent<TMP_Text>(
                        details,
                        "ProductionRow/Value");
                actionCostIcon =
                    FindComponent<Image>(
                        details,
                        "ActionButton/ActionCostIcon");
                actionCostText =
                    FindComponent<TMP_Text>(
                        details,
                        "ActionButton/ActionCost");
                actionButton =
                    FindComponent<Button>(details, "ActionButton");
                actionButtonImage = actionButton != null
                    ? actionButton.GetComponent<Image>()
                    : null;
                actionButtonText = actionButton != null
                    ? FindComponent<TMP_Text>(
                        actionButton.transform,
                        "Label")
                    : null;
            }
        }

        private void CachePaletteColors()
        {
            Image templateImage = animalCardTemplate != null
                ? animalCardTemplate.GetComponent<Image>()
                : null;
            if (templateImage != null)
                neutralSurfaceColor = templateImage.color;
        }

        private void SetDetailsVisible(bool visible)
        {
            if (animalNameText != null)
                animalNameText.gameObject.SetActive(visible);
            if (animalPortrait != null)
                animalPortrait.gameObject.SetActive(visible);
            if (animalLevelText != null)
                animalLevelText.gameObject.SetActive(visible);
            if (productLabelText != null)
                productLabelText.gameObject.SetActive(visible);
            if (productText != null)
                productText.gameObject.SetActive(visible);
            if (productionLabelText != null)
                productionLabelText.gameObject.SetActive(visible);
            if (productionText != null)
                productionText.gameObject.SetActive(visible);
            if (actionCostIcon != null)
                actionCostIcon.gameObject.SetActive(visible);
            if (actionCostText != null)
                actionCostText.gameObject.SetActive(visible);
            if (actionButton != null)
                actionButton.gameObject.SetActive(visible);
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
                new Vector2(960f, 620f));
            panel.localScale = Vector3.one * 2f;
            AddOutline(
                panel.gameObject,
                new Color(0f, 0f, 0f, 0.88f),
                new Vector2(2f, -2f));

            titleText = CreateText(
                "Title",
                panel,
                LocalizationManager.Tr(
                    "ui.animal_habitat.title",
                    "ЖИВОТНЫЕ"),
                36f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 272f),
                new Vector2(600f, 52f));
            AddTextShadow(titleText);

            CreateButton(
                "CloseButton",
                panel,
                new Vector2(435f, 272f),
                new Vector2(54f, 54f),
                new Color(0.68f, 0.22f, 0.20f, 1f),
                "X",
                30f);

            RectTransform habitatPanel = CreatePanel(
                "Habitat",
                panel,
                Color.clear,
                new Vector2(370f, 500f));
            habitatPanel.anchoredPosition = new Vector2(-280f, -18f);
            habitatPanel.GetComponent<Image>().raycastTarget = false;

            RectTransform selectionSection = CreatePanel(
                "SelectionSection",
                habitatPanel,
                CardColor,
                new Vector2(360f, 365f));
            selectionSection.anchoredPosition = new Vector2(0f, 67.5f);
            AddOutline(
                selectionSection.gameObject,
                BorderColor,
                new Vector2(1f, -1f));

            CreateText(
                "HabitatName",
                selectionSection,
                string.Empty,
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 145f),
                new Vector2(330f, 40f));

            RectTransform habitatLevelBadge = CreatePanel(
                "HabitatLevelBadge",
                selectionSection,
                StatRowColor,
                new Vector2(185f, 34f));
            habitatLevelBadge.anchoredPosition = new Vector2(0f, 108f);
            CreateText(
                "Label",
                habitatLevelBadge,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(175f, 30f));

            BuildAnimalList(selectionSection);

            RectTransform upgradeSection = CreatePanel(
                "UpgradeSection",
                habitatPanel,
                CardColor,
                new Vector2(360f, 122f));
            upgradeSection.anchoredPosition = new Vector2(0f, -189f);
            AddOutline(
                upgradeSection.gameObject,
                BorderColor,
                new Vector2(1f, -1f));

            BuildHabitatUpgradeCosts(upgradeSection);

            CreateButton(
                "UpgradeButton",
                upgradeSection,
                new Vector2(0f, -29f),
                new Vector2(330f, 56f),
                AccentColor,
                string.Empty,
                20f);

            RectTransform detailsPanel = CreatePanel(
                "AnimalDetails",
                panel,
                CardColor,
                new Vector2(540f, 500f));
            detailsPanel.anchoredPosition = new Vector2(180f, -18f);
            AddOutline(
                detailsPanel.gameObject,
                BorderColor,
                new Vector2(1f, -1f));

            CreateText(
                "AnimalName",
                detailsPanel,
                string.Empty,
                30f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 215f),
                new Vector2(500f, 44f));

            CreateImage(
                "AnimalPortrait",
                detailsPanel,
                new Vector2(0f, 103f),
                new Vector2(215f, 215f));

            RectTransform animalLevelBadge = CreatePanel(
                "AnimalLevelBadge",
                detailsPanel,
                StatRowColor,
                new Vector2(285f, 40f));
            animalLevelBadge.anchoredPosition = new Vector2(0f, -22f);
            CreateText(
                "Label",
                animalLevelBadge,
                string.Empty,
                20f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(270f, 34f));

            RectTransform productRow = CreateStatInfoRow(
                "ProductRow",
                detailsPanel,
                -83f);
            productLabelText = FindComponent<TMP_Text>(
                productRow,
                "Label");
            productText = FindComponent<TMP_Text>(
                productRow,
                "Value");

            RectTransform productionRow = CreateStatInfoRow(
                "ProductionRow",
                detailsPanel,
                -143f);
            productionLabelText = FindComponent<TMP_Text>(
                productionRow,
                "Label");
            productionText = FindComponent<TMP_Text>(
                productionRow,
                "Value");

            actionButton = CreateButton(
                "ActionButton",
                detailsPanel,
                new Vector2(0f, -215f),
                new Vector2(500f, 62f),
                ActionColor,
                string.Empty,
                24f);
            actionButtonText =
                actionButton.GetComponentInChildren<TMP_Text>();
            RectTransform actionLabelRect =
                actionButtonText.rectTransform;
            actionLabelRect.anchoredPosition =
                new Vector2(-72f, 0f);
            actionLabelRect.sizeDelta = new Vector2(260f, 50f);
            actionButtonText.enableAutoSizing = true;
            actionButtonText.fontSizeMin = 15f;
            actionButtonText.fontSizeMax = 24f;
            actionButtonText.textWrappingMode =
                TextWrappingModes.NoWrap;

            actionCostIcon = CreateImage(
                "ActionCostIcon",
                actionButton.GetComponent<RectTransform>(),
                new Vector2(87f, 0f),
                new Vector2(36f, 36f));
            actionCostText = CreateText(
                "ActionCost",
                actionButton.GetComponent<RectTransform>(),
                string.Empty,
                24f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(156f, 0f),
                new Vector2(100f, 44f));
            actionCostText.enableAutoSizing = true;
            actionCostText.fontSizeMin = 17f;
            actionCostText.fontSizeMax = 24f;
            actionCostText.textWrappingMode =
                TextWrappingModes.NoWrap;
        }

        private RectTransform CreateStatInfoRow(
            string objectName,
            RectTransform parent,
            float y)
        {
            RectTransform row = CreatePanel(
                objectName,
                parent,
                StatRowColor,
                new Vector2(500f, 52f));
            row.anchoredPosition = new Vector2(0f, y);

            TMP_Text label = CreateText(
                "Label",
                row,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-150f, 0f),
                new Vector2(185f, 38f));
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = 17f;

            TMP_Text value = CreateText(
                "Value",
                row,
                string.Empty,
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineRight,
                new Vector2(105f, 0f),
                new Vector2(285f, 38f));
            value.enableAutoSizing = true;
            value.fontSizeMin = 13f;
            value.fontSizeMax = 18f;
            return row;
        }

        private void BuildAnimalList(RectTransform parent)
        {
            GameObject listObject = new GameObject(
                "AnimalList",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup));
            listObject.transform.SetParent(parent, false);

            animalList = listObject.GetComponent<RectTransform>();
            animalList.anchorMin = animalList.anchorMax =
                animalList.pivot = new Vector2(0.5f, 0.5f);
            animalList.anchoredPosition = new Vector2(0f, -34f);
            animalList.sizeDelta = new Vector2(330f, 260f);

            VerticalLayoutGroup layout =
                listObject.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            animalCardTemplate = CreateAnimalCardTemplate(animalList);
            animalCardTemplate.SetActive(false);
        }

        private void BuildHabitatUpgradeCosts(RectTransform parent)
        {
            GameObject rowObject = new GameObject(
                "UpgradeCosts",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup));
            rowObject.transform.SetParent(parent, false);

            habitatUpgradeCosts = rowObject.GetComponent<RectTransform>();
            habitatUpgradeCosts.anchorMin =
                habitatUpgradeCosts.anchorMax =
                habitatUpgradeCosts.pivot =
                    new Vector2(0.5f, 0.5f);
            habitatUpgradeCosts.anchoredPosition =
                new Vector2(0f, 27f);
            habitatUpgradeCosts.sizeDelta = new Vector2(330f, 40f);

            HorizontalLayoutGroup layout =
                rowObject.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            habitatCostTemplate =
                CreateHabitatCostTemplate(habitatUpgradeCosts);
            habitatCostTemplate.SetActive(false);
        }

        private GameObject CreateHabitatCostTemplate(
            RectTransform parent)
        {
            GameObject entryObject = new GameObject(
                "CostTemplate",
                typeof(RectTransform),
                typeof(LayoutElement));
            entryObject.transform.SetParent(parent, false);

            RectTransform rect =
                entryObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(90f, 36f);

            LayoutElement layoutElement =
                entryObject.GetComponent<LayoutElement>();
            layoutElement.preferredWidth = 90f;
            layoutElement.preferredHeight = 36f;

            CreateImage(
                "Icon",
                rect,
                new Vector2(-27f, 0f),
                new Vector2(28f, 28f));
            CreateText(
                "Amount",
                rect,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(18f, 0f),
                new Vector2(58f, 32f));

            return entryObject;
        }

        private GameObject CreateAnimalCardTemplate(RectTransform parent)
        {
            RectTransform rect = CreatePanel(
                "AnimalCardTemplate",
                parent,
                EntryColor,
                new Vector2(330f, 80f));

            LayoutElement layoutElement =
                rect.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = 80f;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            ConfigureButtonColors(button);
            button.navigation =
                new Navigation { mode = Navigation.Mode.None };
            rect.gameObject.AddComponent<AnimalHabitatCard>();

            CreateImage(
                "Icon",
                rect,
                new Vector2(-122f, 0f),
                new Vector2(66f, 66f));
            CreateText(
                "Name",
                rect,
                string.Empty,
                20f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(42f, 13f),
                new Vector2(225f, 32f));
            CreateText(
                "Status",
                rect,
                string.Empty,
                15f,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(42f, -18f),
                new Vector2(225f, 28f));

            return rect.gameObject;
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
            rect.anchorMin = rect.anchorMax =
                rect.pivot = new Vector2(0.5f, 0.5f);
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
            ConfigureButtonColors(button);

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
            rect.anchorMin = rect.anchorMax =
                rect.pivot = new Vector2(0.5f, 0.5f);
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
            rect.anchorMin = rect.anchorMax =
                rect.pivot = new Vector2(0.5f, 0.5f);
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

        private static void ConfigureButtonColors(Button button)
        {
            if (button == null)
                return;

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
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
            if (target == null)
                return;

            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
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
            if (parent == null) return null;

            Transform child = parent.Find(childPath);
            return child != null ? child.GetComponent<T>() : null;
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                LocalizationManager.ApplyCurrentFont(texts[i]);

            Refresh();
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

            cards.Clear();
            BuildEditorLayout();
            CacheUiReferences();
        }
#endif
    }
}
