using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class KitchenWindow : MonoBehaviour
    {
        private enum KitchenTab
        {
            Recipes,
            Progress,
            Upgrade
        }

        private sealed class RecipeEntry
        {
            public ProductionRecipeData Recipe;
            public Button Button;
            public Image Background;
            public Image Icon;
            public TMP_Text Label;
            public Color NormalColor;
        }

        private sealed class IngredientEntry
        {
            public ProductionItemStack Stack;
            public GameObject Root;
            public Image Background;
            public Image Icon;
            public TMP_Text NameText;
            public TMP_Text AmountText;
            public Color NormalColor;
        }

        private sealed class CookingSlotView
        {
            public int Index;
            public Image Background;
            public Image Icon;
            public GameObject LockIcon;
            public TMP_Text NameText;
            public TMP_Text StatusText;
            public Image ProgressFill;
            public Button CollectButton;
            public TMP_Text CollectButtonText;
            public Color NormalColor;
        }

        private sealed class CostView
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Amount;
        }

        private const float RefreshInterval = 0.2f;
        private const int VisibleCookingSlots = 4;

        private static readonly Color OverlayColor =
            new Color(0f, 0f, 0f, 0f);
        private static readonly Color PanelColor =
            new Color32(33, 31, 41, 254);
        private static readonly Color CardColor =
            new Color32(51, 46, 59, 255);
        private static readonly Color EntryColor =
            new Color32(74, 69, 82, 255);
        private static readonly Color SelectedColor =
            new Color(0.94f, 0.56f, 0.10f, 1f);
        private static readonly Color CookColor =
            new Color(0.24f, 0.70f, 0.31f, 1f);
        private static readonly Color ReadyColor =
            new Color(0.27f, 0.78f, 0.36f, 1f);
        private static readonly Color DisabledColor =
            new Color(0.34f, 0.32f, 0.38f, 1f);
        private static readonly Color LockedColor =
            new Color(0.15f, 0.14f, 0.18f, 1f);
        private static readonly Color EnoughColor =
            new Color(0.27f, 0.87f, 0.39f, 1f);
        private static readonly Color MissingColor =
            new Color(0.92f, 0.29f, 0.29f, 1f);
        private static readonly Color DividerColor =
            new Color(0.48f, 0.46f, 0.54f, 0.65f);

        [Header("Style")]
        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private Sprite dishGlowSprite;

        private readonly List<RecipeEntry> recipeEntries =
            new List<RecipeEntry>();
        private readonly List<IngredientEntry> ingredientEntries =
            new List<IngredientEntry>();
        private readonly List<CookingSlotView> cookingSlotViews =
            new List<CookingSlotView>();
        private readonly List<CostView> upgradeCostViews =
            new List<CostView>();
        private readonly List<Image> levelSegments =
            new List<Image>();

        private KitchenBuilding kitchen;
        private PlayerController player;
        private ProductionRecipeData selectedRecipe;
        private ProductionRecipeData displayedIngredientRecipe;
        private KitchenTab currentTab = KitchenTab.Recipes;
        private TMP_FontAsset font;
        private float refreshTimer;

        private Button closeButton;

        private Button recipesTabButton;
        private Image recipesTabImage;
        private TMP_Text recipesTabText;
        private Button progressTabButton;
        private Image progressTabImage;
        private TMP_Text progressTabText;
        private Button upgradeTabButton;
        private Image upgradeTabImage;
        private TMP_Text upgradeTabText;

        private GameObject recipesRoot;
        private ScrollRect recipeScrollRect;
        private RectTransform recipeListContent;
        private GameObject recipeButtonTemplate;
        private TMP_Text emptyRecipesText;
        private TMP_Text selectedNameText;
        private Image selectedDishGlow;
        private Image selectedIcon;
        private RectTransform ingredientContainer;
        private GameObject ingredientTemplate;
        private TMP_Text recipeTimeText;
        private Button cookButton;
        private Image cookButtonImage;
        private TMP_Text cookButtonText;
        private GameObject progressRoot;

        private GameObject upgradeRoot;
        private TMP_Text kitchenLevelText;
        private TMP_Text currentStatsText;
        private TMP_Text nextUpgradeText;
        private RectTransform upgradeCostsRoot;
        private Button upgradeButton;
        private Image upgradeButtonImage;
        private TMP_Text upgradeButtonText;
        private Color neutralSurfaceColor = EntryColor;
        private Color emptyLevelColor = DisabledColor;
        private Coroutine recipeScrollResetRoutine;

        private void Awake()
        {
            if (transform.Find("Panel/ProgressContent/Slot1/LockIcon") == null)
            {
                Debug.LogError(
                    "KitchenWindow prefab layout is missing. Rebuild the UI prefabs in Edit Mode.",
                    this);
                enabled = false;
                return;
            }

            CacheUiReferences();
            CachePaletteColors();
            BindUiEvents();
            LocalizationManager.LanguageChanged +=
                OnLanguageChanged;

            if (kitchen == null)
                gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            StopRecipeScrollReset();
            Unsubscribe();
            LocalizationManager.LanguageChanged -=
                OnLanguageChanged;

            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleClose);
            if (recipesTabButton != null)
            {
                recipesTabButton.onClick.RemoveListener(
                    ShowRecipesTab);
            }
            if (progressTabButton != null)
            {
                progressTabButton.onClick.RemoveListener(
                    ShowProgressTab);
            }
            if (upgradeTabButton != null)
            {
                upgradeTabButton.onClick.RemoveListener(
                    ShowUpgradeTab);
            }
            if (cookButton != null)
                cookButton.onClick.RemoveListener(HandleCook);
            if (upgradeButton != null)
            {
                upgradeButton.onClick.RemoveListener(
                    HandleUpgrade);
            }
        }

        private void Update()
        {
            if (kitchen == null) return;

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;

            refreshTimer = RefreshInterval;
            RefreshDynamic();
        }

        public void Show(
            KitchenBuilding kitchenBuilding,
            PlayerController currentPlayer)
        {
            Unsubscribe();
            kitchen = kitchenBuilding;
            player = currentPlayer;
            currentTab = KitchenTab.Recipes;
            refreshTimer = 0f;
            Subscribe();

            WindowScaleAnimation.Show(gameObject, HandleClose);
            RefreshStaticLabels();
            SelectInitialRecipe();
            RebuildRecipeList();
            Refresh();
            ScheduleRecipeScrollReset();
        }

        public void Hide()
        {
            StopRecipeScrollReset();
            Unsubscribe();
            WindowScaleAnimation.Hide(gameObject);
            kitchen = null;
            player = null;
        }

        public void Refresh()
        {
            if (kitchen == null) return;

            EnsureSelectedRecipe();
            RefreshTabs();
            if (currentTab == KitchenTab.Recipes)
            {
                RefreshRecipeEntries();
                RefreshRecipeDetails();
                RefreshCookButton();
            }
            else if (currentTab == KitchenTab.Progress)
            {
                RefreshCookingSlots();
            }
            else
            {
                RefreshUpgrade();
            }
        }

        private void RefreshDynamic()
        {
            if (kitchen == null) return;

            RefreshProgressTabSummary();
            if (currentTab == KitchenTab.Recipes)
            {
                RefreshIngredients();
                RefreshCookButton();
            }
            else if (currentTab == KitchenTab.Progress)
            {
                RefreshCookingSlots();
            }
            else
            {
                RefreshUpgrade();
            }
        }

        private void Subscribe()
        {
            if (kitchen != null)
                kitchen.Changed += Refresh;

            if (IslandManager.Instance != null)
            {
                IslandManager.Instance.OnCoinChanged +=
                    HandleCoinChanged;
            }
        }

        private void Unsubscribe()
        {
            if (kitchen != null)
                kitchen.Changed -= Refresh;

            if (IslandManager.Instance != null)
            {
                IslandManager.Instance.OnCoinChanged -=
                    HandleCoinChanged;
            }
        }

        private void SelectInitialRecipe()
        {
            selectedRecipe = null;
            EnsureSelectedRecipe();
        }

        private void EnsureSelectedRecipe()
        {
            if (selectedRecipe != null || kitchen == null)
                return;

            IReadOnlyList<ProductionRecipeData> recipes =
                kitchen.Recipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i] != null && recipes[i].IsValid)
                {
                    selectedRecipe = recipes[i];
                    return;
                }
            }
        }

        private void RebuildRecipeList()
        {
            if (kitchen == null
                || recipeButtonTemplate == null
                || recipeListContent == null)
            {
                return;
            }

            IReadOnlyList<ProductionRecipeData> recipes =
                kitchen.Recipes;
            int entryIndex = 0;
            for (int i = 0; i < recipes.Count; i++)
            {
                ProductionRecipeData recipe = recipes[i];
                if (recipe == null || !recipe.IsValid)
                    continue;

                RecipeEntry entry;
                if (entryIndex < recipeEntries.Count)
                {
                    entry = recipeEntries[entryIndex];
                }
                else
                {
                    GameObject newEntryObject = Instantiate(
                        recipeButtonTemplate,
                        recipeListContent);
                    Button newButton =
                        newEntryObject.GetComponent<Button>();
                    entry = new RecipeEntry
                    {
                        Button = newButton,
                        Background =
                            newEntryObject.GetComponent<Image>(),
                        Icon = FindComponent<Image>(
                            newEntryObject.transform,
                            "Icon"),
                        Label = FindComponent<TMP_Text>(
                            newEntryObject.transform,
                            "Label"),
                        NormalColor = newEntryObject
                            .GetComponent<Image>().color
                    };
                    RecipeEntry capturedEntry = entry;
                    newButton.onClick.AddListener(
                        () => SelectRecipe(capturedEntry));
                    recipeEntries.Add(entry);
                }

                GameObject entryObject = entry.Button.gameObject;
                entryObject.name = $"Recipe_{recipe.RecipeId}";
                entryObject.SetActive(true);
                entry.Recipe = recipe;
                entryIndex++;
            }

            for (int i = entryIndex; i < recipeEntries.Count; i++)
            {
                RecipeEntry entry = recipeEntries[i];
                entry.Recipe = null;
                if (entry.Button != null)
                    entry.Button.gameObject.SetActive(false);
            }

            if (emptyRecipesText != null)
            {
                emptyRecipesText.gameObject.SetActive(
                    entryIndex == 0);
            }
        }

        private void SelectRecipe(RecipeEntry entry)
        {
            if (entry == null || entry.Recipe == null)
                return;

            selectedRecipe = entry.Recipe;
            Refresh();
        }

        private void RefreshRecipeEntries()
        {
            for (int i = 0; i < recipeEntries.Count; i++)
            {
                RecipeEntry entry = recipeEntries[i];
                if (entry.Recipe == null
                    || entry.Button == null
                    || !entry.Button.gameObject.activeSelf)
                {
                    continue;
                }

                bool selected =
                    entry.Recipe == selectedRecipe;
                ProductionItemStack output =
                    entry.Recipe.FirstOutput;

                if (entry.Background != null)
                {
                    entry.Background.color = selected
                        ? SelectedColor
                        : entry.NormalColor;
                }

                if (entry.Icon != null)
                {
                    entry.Icon.sprite =
                        output != null && output.IsValid
                            ? output.Item.Icon
                            : null;
                    entry.Icon.enabled =
                        entry.Icon.sprite != null;
                }

                if (entry.Label != null)
                    entry.Label.text = entry.Recipe.DisplayName;
            }
        }

        private void RefreshRecipeDetails()
        {
            if (selectedNameText != null)
            {
                selectedNameText.text = selectedRecipe != null
                    ? selectedRecipe.DisplayName.ToUpperInvariant()
                    : LocalizationManager.Tr(
                        "ui.kitchen.no_recipe",
                        "РЕЦЕПТ НЕ ВЫБРАН");
            }

            ProductionItemStack output =
                selectedRecipe != null
                    ? selectedRecipe.FirstOutput
                    : null;
            if (selectedIcon != null)
            {
                selectedIcon.sprite =
                    output != null && output.IsValid
                        ? output.Item.Icon
                        : null;
                selectedIcon.enabled =
                    selectedIcon.sprite != null;
            }
            if (selectedDishGlow != null)
                selectedDishGlow.enabled =
                    output != null && output.IsValid;

            RefreshIngredients();

            if (recipeTimeText != null)
            {
                float seconds = selectedRecipe != null
                    ? kitchen.GetEffectiveCookingSeconds(
                        selectedRecipe)
                    : 0f;
                recipeTimeText.text = selectedRecipe != null
                    ? LocalizationManager.TrFormat(
                        "ui.kitchen.time_clock_format",
                        FormatDuration(seconds))
                    : string.Empty;
            }
        }

        private void RefreshIngredients()
        {
            if (selectedRecipe != displayedIngredientRecipe)
            {
                RebuildIngredients();
                displayedIngredientRecipe = selectedRecipe;
            }

            Inventory inventory =
                player != null ? player.Inventory : null;
            for (int i = 0;
                 i < ingredientEntries.Count;
                 i++)
            {
                IngredientEntry entry = ingredientEntries[i];
                ProductionItemStack input = entry.Stack;
                if (input == null || !input.IsValid)
                    continue;

                int owned = inventory != null
                    ? inventory.CountItem(input.Item.ItemId)
                    : 0;
                bool enough = owned >= input.Amount;

                if (entry.Background != null)
                    entry.Background.color = entry.NormalColor;

                if (entry.Icon != null)
                    entry.Icon.sprite = input.Item.Icon;
                if (entry.NameText != null)
                {
                    entry.NameText.text =
                        input.Item.DisplayName;
                }
                if (entry.AmountText != null)
                {
                    entry.AmountText.text =
                        $"{owned}/{input.Amount}";
                    entry.AmountText.color = enough
                        ? EnoughColor
                        : MissingColor;
                }
            }
        }

        private void RebuildIngredients()
        {
            for (int i = 0;
                 i < ingredientEntries.Count;
                 i++)
            {
                IngredientEntry entry = ingredientEntries[i];
                if (entry.Root != null)
                    Destroy(entry.Root);
            }
            ingredientEntries.Clear();

            if (selectedRecipe == null
                || ingredientTemplate == null
                || ingredientContainer == null)
            {
                return;
            }

            IReadOnlyList<ProductionItemStack> inputs =
                selectedRecipe.Inputs;
            for (int i = 0; i < inputs.Count; i++)
            {
                ProductionItemStack input = inputs[i];
                if (input == null || !input.IsValid)
                    continue;

                GameObject root = Instantiate(
                    ingredientTemplate,
                    ingredientContainer);
                root.name = $"Ingredient_{input.Item.ItemId}";
                root.SetActive(true);

                ingredientEntries.Add(new IngredientEntry
                {
                    Stack = input,
                    Root = root,
                    Background = root.GetComponent<Image>(),
                    Icon = FindComponent<Image>(
                        root.transform,
                        "Icon"),
                    NameText = FindComponent<TMP_Text>(
                        root.transform,
                        "Name"),
                    AmountText = FindComponent<TMP_Text>(
                        root.transform,
                        "Amount"),
                    NormalColor = root.GetComponent<Image>().color
                });
            }
        }

        private void RefreshCookButton()
        {
            if (cookButton == null || kitchen == null)
                return;

            Inventory inventory =
                player != null ? player.Inventory : null;
            bool hasIngredients = selectedRecipe != null
                && selectedRecipe.HasEnoughInputs(inventory, 1);
            bool hasFreeSlot = kitchen.HasFreeSlot;
            bool canCook = selectedRecipe != null
                && kitchen.CanCook(selectedRecipe, inventory);

            cookButton.interactable = canCook;
            if (cookButtonImage != null)
            {
                cookButtonImage.color = canCook
                    ? CookColor
                    : neutralSurfaceColor;
            }

            if (cookButtonText == null) return;

            if (!hasFreeSlot)
            {
                cookButtonText.text = LocalizationManager.Tr(
                    "ui.kitchen.no_free_slots",
                    "НЕТ СВОБОДНЫХ СЛОТОВ");
            }
            else if (!hasIngredients)
            {
                cookButtonText.text = LocalizationManager.Tr(
                    "ui.kitchen.not_enough",
                    "НЕ ХВАТАЕТ ИНГРЕДИЕНТОВ");
            }
            else
            {
                cookButtonText.text = LocalizationManager.Tr(
                    "ui.kitchen.cook",
                    "ПРИГОТОВИТЬ");
            }
        }

        private void RefreshCookingSlots()
        {
            if (kitchen == null) return;

            for (int i = 0;
                 i < cookingSlotViews.Count;
                 i++)
            {
                CookingSlotView view = cookingSlotViews[i];
                int slotIndex = view.Index;
                bool unlocked =
                    kitchen.IsSlotUnlocked(slotIndex);
                bool occupied = unlocked
                    && kitchen.IsSlotOccupied(slotIndex);
                bool ready = occupied
                    && kitchen.IsSlotReady(slotIndex);
                ProductionRecipeData recipe = occupied
                    ? kitchen.GetSlotRecipe(slotIndex)
                    : null;

                if (view.StatusText != null)
                    view.StatusText.color = Color.white;

                if (view.Background != null)
                {
                    view.Background.color = !unlocked
                        ? GetLockedColor(view.NormalColor)
                        : ready
                            ? new Color(
                                0.20f,
                                0.38f,
                                0.23f,
                                1f)
                            : view.NormalColor;
                }

                if (view.LockIcon != null)
                    view.LockIcon.SetActive(!unlocked);

                if (!unlocked)
                {
                    SetSlotIcon(view, null);
                    view.NameText.text =
                        LocalizationManager.TrFormat(
                            "ui.kitchen.slot_format",
                            slotIndex + 1);
                    view.StatusText.text =
                        LocalizationManager.TrFormat(
                            "ui.kitchen.unlock_level_format",
                            kitchen.GetSlotUnlockLevel(
                                slotIndex));
                    view.ProgressFill.fillAmount = 0f;
                    view.CollectButton.gameObject.SetActive(
                        false);
                    continue;
                }

                if (!occupied || recipe == null)
                {
                    SetSlotIcon(view, null);
                    view.NameText.text =
                        LocalizationManager.TrFormat(
                            "ui.kitchen.slot_format",
                            slotIndex + 1);
                    view.StatusText.text =
                        LocalizationManager.Tr(
                            "ui.kitchen.free_slot",
                            "СВОБОДНЫЙ СЛОТ");
                    view.ProgressFill.fillAmount = 0f;
                    view.CollectButton.gameObject.SetActive(
                        false);
                    continue;
                }

                ProductionItemStack output =
                    recipe.FirstOutput;
                SetSlotIcon(
                    view,
                    output != null && output.IsValid
                        ? output.Item.Icon
                        : null);
                view.NameText.text =
                    $"{LocalizationManager.TrFormat("ui.kitchen.slot_format", slotIndex + 1)}\n{recipe.DisplayName}";
                view.ProgressFill.fillAmount =
                    kitchen.GetSlotProgress01(slotIndex);

                if (ready)
                {
                    view.StatusText.text =
                        LocalizationManager.Tr(
                            "ui.kitchen.ready",
                            "ГОТОВО");
                    view.StatusText.color = EnoughColor;
                    view.CollectButton.gameObject.SetActive(
                        true);
                    view.CollectButton.interactable = true;
                    view.CollectButton.image.color =
                        ReadyColor;
                    view.CollectButtonText.text =
                        LocalizationManager.Tr(
                            "ui.kitchen.collect",
                            "ЗАБРАТЬ");
                }
                else
                {
                    view.StatusText.text =
                        LocalizationManager.TrFormat(
                            "ui.kitchen.cooking_slot_format",
                            FormatDuration(
                                kitchen
                                    .GetSlotRemainingSeconds(
                                        slotIndex)));
                    view.StatusText.color = Color.white;
                    view.CollectButton.gameObject.SetActive(
                        false);
                }
            }
        }

        private static void SetSlotIcon(
            CookingSlotView view,
            Sprite sprite)
        {
            if (view.Icon == null) return;

            view.Icon.sprite = sprite;
            view.Icon.enabled = sprite != null;
        }

        private void RefreshUpgrade()
        {
            if (kitchen == null) return;

            if (kitchenLevelText != null)
            {
                kitchenLevelText.text =
                    LocalizationManager.TrFormat(
                        "ui.kitchen.level_format",
                        kitchen.Level,
                        kitchen.MaxLevel);
            }

            for (int i = 0; i < levelSegments.Count; i++)
            {
                levelSegments[i].color =
                    i < kitchen.Level
                        ? SelectedColor
                        : emptyLevelColor;
            }

            if (currentStatsText != null)
            {
                currentStatsText.text =
                    LocalizationManager.TrFormat(
                        "ui.kitchen.current_stats_format",
                        kitchen.SlotCapacity,
                        FormatMultiplier(
                            kitchen.SpeedMultiplier));
            }

            KitchenLevelDefinition next =
                kitchen.NextLevelDefinition;
            if (nextUpgradeText != null)
            {
                if (next == null)
                {
                    nextUpgradeText.text =
                        LocalizationManager.Tr(
                            "ui.kitchen.max_level_description",
                            "Кухня полностью улучшена");
                }
                else
                {
                    string slotLine =
                        next.SlotCount > kitchen.SlotCapacity
                            ? LocalizationManager.TrFormat(
                                "ui.kitchen.next_slots_format",
                                kitchen.SlotCapacity,
                                next.SlotCount)
                            : string.Empty;
                    string speedLine =
                        next.SpeedMultiplier
                            > kitchen.SpeedMultiplier
                            ? LocalizationManager.TrFormat(
                                "ui.kitchen.next_speed_format",
                                FormatMultiplier(
                                    kitchen.SpeedMultiplier),
                                FormatMultiplier(
                                    next.SpeedMultiplier))
                            : string.Empty;

                    nextUpgradeText.text =
                        string.IsNullOrEmpty(slotLine)
                            ? speedLine
                            : string.IsNullOrEmpty(speedLine)
                                ? slotLine
                                : $"{slotLine}\n{speedLine}";
                }
            }

            RefreshUpgradeCosts(next);

            Inventory inventory =
                player != null ? player.Inventory : null;
            bool canUpgrade = next != null
                && next.HasEnough(inventory);
            if (upgradeButton != null)
            {
                upgradeButton.interactable = canUpgrade;
            }
            if (upgradeButtonImage != null)
            {
                upgradeButtonImage.color = canUpgrade
                    ? CookColor
                    : neutralSurfaceColor;
            }
            if (upgradeButtonText != null)
            {
                upgradeButtonText.text = next != null
                    ? canUpgrade
                        ? LocalizationManager.Tr(
                            "ui.kitchen.upgrade_button",
                            "УЛУЧШИТЬ КУХНЮ")
                        : LocalizationManager.Tr(
                            "ui.toast.not_enough_resources",
                            "НЕ ХВАТАЕТ РЕСУРСОВ")
                    : LocalizationManager.Tr(
                        "ui.upgrade.max_level",
                        "МАКС. УРОВЕНЬ");
            }
        }

        private void RefreshUpgradeCosts(
            KitchenLevelDefinition next)
        {
            for (int i = 0;
                 i < upgradeCostViews.Count;
                 i++)
            {
                upgradeCostViews[i].Root.SetActive(false);
            }

            if (next == null || upgradeCostsRoot == null)
                return;

            Inventory inventory =
                player != null ? player.Inventory : null;
            IReadOnlyList<BuildingCost> costs =
                next.UpgradeCosts;
            int viewIndex = 0;
            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost cost = costs[i];
                if (cost == null || !cost.IsValid)
                    continue;

                CostView view;
                if (viewIndex < upgradeCostViews.Count)
                {
                    view = upgradeCostViews[viewIndex];
                }
                else
                {
                    view = CreateCostView(
                        upgradeCostsRoot);
                    upgradeCostViews.Add(view);
                }

                view.Root.SetActive(true);
                view.Icon.sprite =
                    cost.Type == BuildingCostType.Coins
                        ? ResolveCoinIcon()
                        : cost.Item != null
                            ? cost.Item.Icon
                            : null;
                view.Icon.enabled =
                    view.Icon.sprite != null;
                int effectiveAmount = UpgradeCostUtility
                    .GetBuildingUpgradeAmount(cost);
                view.Amount.text = effectiveAmount.ToString();
                view.Amount.color = cost.HasEnough(
                    inventory,
                    effectiveAmount)
                    ? EnoughColor
                    : MissingColor;
                viewIndex++;
            }
        }

        private void RefreshTabs()
        {
            bool recipesSelected =
                currentTab == KitchenTab.Recipes;
            bool progressSelected =
                currentTab == KitchenTab.Progress;
            bool upgradeSelected =
                currentTab == KitchenTab.Upgrade;

            if (recipesRoot != null)
                recipesRoot.SetActive(recipesSelected);
            if (progressRoot != null)
                progressRoot.SetActive(progressSelected);
            if (upgradeRoot != null)
                upgradeRoot.SetActive(upgradeSelected);

            SetTabState(
                recipesTabButton,
                recipesTabImage,
                recipesSelected);
            SetTabState(
                progressTabButton,
                progressTabImage,
                progressSelected);
            SetTabState(
                upgradeTabButton,
                upgradeTabImage,
                upgradeSelected);

            if (recipesTabText != null)
            {
                recipesTabText.text = LocalizationManager.Tr(
                    "ui.kitchen.recipes",
                    "РЕЦЕПТЫ");
                recipesTabText.color = Color.white;
            }
            if (progressTabText != null)
                RefreshProgressTabSummary();
            if (upgradeTabText != null)
            {
                upgradeTabText.text = LocalizationManager.Tr(
                    "ui.kitchen.upgrade_tab",
                    "ПРОКАЧКА");
                upgradeTabText.color = Color.white;
            }
        }

        private void RefreshProgressTabSummary()
        {
            if (progressTabText == null || kitchen == null)
                return;

            progressTabText.text = LocalizationManager.TrFormat(
                "ui.kitchen.progress_tab_format",
                kitchen.OccupiedSlotCount,
                kitchen.SlotCapacity);
            progressTabText.color = kitchen.ReadySlotCount > 0
                ? EnoughColor
                : Color.white;
        }

        private void SetTabState(
            Button button,
            Image image,
            bool selected)
        {
            if (button != null)
                button.interactable = !selected;
            if (image != null)
            {
                image.color = selected
                    ? SelectedColor
                    : neutralSurfaceColor;
            }
        }

        private static Color GetLockedColor(Color normalColor)
        {
            normalColor.a *= 0.72f;
            return normalColor;
        }

        private void ShowRecipesTab()
        {
            SwitchTab(KitchenTab.Recipes);
        }

        private void ShowProgressTab()
        {
            SwitchTab(KitchenTab.Progress);
        }

        private void ShowUpgradeTab()
        {
            SwitchTab(KitchenTab.Upgrade);
        }

        private void SwitchTab(KitchenTab tab)
        {
            currentTab = tab;
            AudioManager.Instance?.PlaySFX(AudioID.UI_Select);
            Refresh();
        }

        private void HandleCook()
        {
            if (kitchen == null
                || player == null
                || selectedRecipe == null)
            {
                return;
            }

            kitchen.TryCook(
                selectedRecipe,
                player.Inventory);
            Refresh();
        }

        private void HandleCollectSlot(int slotIndex)
        {
            if (kitchen == null || player == null)
                return;

            ProductionRecipeData recipe =
                kitchen.GetSlotRecipe(slotIndex);
            ProductionItemStack output =
                recipe != null ? recipe.FirstOutput : null;
            CookingSlotView view =
                slotIndex >= 0
                && slotIndex < cookingSlotViews.Count
                    ? cookingSlotViews[slotIndex]
                    : null;

            if (kitchen.TryCollect(
                    slotIndex,
                    player.Inventory,
                    out int collectedAmount)
                && output != null
                && output.IsValid)
            {
                GameFeelManager gameFeel =
                    UIManager.Instance != null
                        ? GameFeelManager.Ensure(
                            UIManager.Instance)
                        : GameFeelManager.Instance;
                gameFeel?.FlyItemToInventory(
                    output.Item,
                    collectedAmount,
                    view != null && view.Icon != null
                        ? view.Icon.rectTransform
                        : null);
            }

            Refresh();
        }

        private void HandleUpgrade()
        {
            kitchen?.TryUpgrade(
                player != null ? player.Inventory : null);
            Refresh();
        }

        private void HandleClose()
        {
            if (kitchen != null)
                kitchen.CloseWindow();
            else
                Hide();
        }

        private void HandleCoinChanged(int _)
        {
            if (currentTab == KitchenTab.Upgrade)
                Refresh();
        }

        private void BindUiEvents()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleClose);
            if (recipesTabButton != null)
            {
                recipesTabButton.onClick.AddListener(
                    ShowRecipesTab);
            }
            if (progressTabButton != null)
            {
                progressTabButton.onClick.AddListener(
                    ShowProgressTab);
            }
            if (upgradeTabButton != null)
            {
                upgradeTabButton.onClick.AddListener(
                    ShowUpgradeTab);
            }
            if (cookButton != null)
                cookButton.onClick.AddListener(HandleCook);
            if (upgradeButton != null)
            {
                upgradeButton.onClick.AddListener(
                    HandleUpgrade);
            }

            for (int i = 0;
                 i < cookingSlotViews.Count;
                 i++)
            {
                int capturedIndex =
                    cookingSlotViews[i].Index;
                cookingSlotViews[i]
                    .CollectButton.onClick.AddListener(
                        () => HandleCollectSlot(
                            capturedIndex));
            }
        }

        private void CacheUiReferences()
        {
            RectTransform panel =
                transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            font = ResolveFont();
            closeButton =
                FindComponent<Button>(panel, "CloseButton/CloseButton")
                ?? FindComponent<Button>(panel, "CloseButton");

            Transform tabs = panel.Find("Tabs");
            if (tabs != null)
            {
                recipesTabButton = FindComponent<Button>(
                    tabs,
                    "RecipesTab");
                recipesTabImage = recipesTabButton != null
                    ? recipesTabButton.GetComponent<Image>()
                    : null;
                recipesTabText = recipesTabButton != null
                    ? recipesTabButton
                        .GetComponentInChildren<TMP_Text>(true)
                    : null;

                progressTabButton = FindComponent<Button>(
                    tabs,
                    "ProgressTab");
                progressTabImage = progressTabButton != null
                    ? progressTabButton.GetComponent<Image>()
                    : null;
                progressTabText = progressTabButton != null
                    ? progressTabButton
                        .GetComponentInChildren<TMP_Text>(true)
                    : null;

                upgradeTabButton = FindComponent<Button>(
                    tabs,
                    "UpgradeTab");
                upgradeTabImage = upgradeTabButton != null
                    ? upgradeTabButton.GetComponent<Image>()
                    : null;
                upgradeTabText = upgradeTabButton != null
                    ? upgradeTabButton
                        .GetComponentInChildren<TMP_Text>(true)
                    : null;
            }

            Transform recipes = panel.Find("RecipesContent");
            recipesRoot =
                recipes != null ? recipes.gameObject : null;
            if (recipes != null)
            {
                Transform recipeScroll = recipes.Find(
                    "RecipeList/RecipeScroll");
                recipeScrollRect = recipeScroll != null
                    ? recipeScroll.GetComponent<ScrollRect>()
                    : null;
                recipeListContent =
                    recipeScroll != null
                        ? recipeScroll.Find("Viewport/Content")
                            as RectTransform
                        : null;
                recipeButtonTemplate =
                    recipeListContent != null
                        ? recipeListContent
                            .Find("RecipeButtonTemplate")
                            ?.gameObject
                        : null;
                emptyRecipesText =
                    FindComponent<TMP_Text>(
                        recipes,
                        "RecipeList/EmptyRecipes");
                selectedNameText =
                    FindComponent<TMP_Text>(
                        recipes,
                        "RecipeDetails/SelectedName");
                selectedDishGlow =
                    FindComponent<Image>(
                        recipes,
                        "RecipeDetails/SelectedDishGlow");
                selectedIcon =
                    FindComponent<Image>(
                        recipes,
                        "RecipeDetails/SelectedIcon");
                ingredientContainer =
                    recipes.Find(
                        "RecipeDetails/Ingredients")
                    as RectTransform;
                ingredientTemplate =
                    ingredientContainer != null
                        ? ingredientContainer
                            .Find("IngredientTemplate")
                            ?.gameObject
                        : null;
                recipeTimeText =
                    FindComponent<TMP_Text>(
                        recipes,
                        "RecipeDetails/RecipeTime");
                cookButton =
                    FindComponent<Button>(
                        recipes,
                        "RecipeDetails/CookButton");
                cookButtonImage = cookButton != null
                    ? cookButton.GetComponent<Image>()
                    : null;
                cookButtonText = cookButton != null
                    ? cookButton
                        .GetComponentInChildren<TMP_Text>(true)
                    : null;
            }

            Transform progress =
                panel.Find("ProgressContent");
            progressRoot =
                progress != null ? progress.gameObject : null;
            cookingSlotViews.Clear();
            if (progress != null)
            {
                for (int i = 0;
                     i < VisibleCookingSlots;
                     i++)
                {
                    Transform slot = progress.Find(
                        $"Slot{i + 1}");
                    if (slot == null) continue;

                    Button collect =
                        FindComponent<Button>(
                            slot,
                            "CollectButton");
                    cookingSlotViews.Add(
                        new CookingSlotView
                        {
                            Index = i,
                            Background =
                                slot.GetComponent<Image>(),
                            Icon = FindComponent<Image>(
                                slot,
                                "Icon"),
                            LockIcon = slot.Find("LockIcon")
                                ?.gameObject,
                            NameText =
                                FindComponent<TMP_Text>(
                                    slot,
                                    "Name"),
                            StatusText =
                                FindComponent<TMP_Text>(
                                    slot,
                                    "Status"),
                            ProgressFill =
                                FindComponent<Image>(
                                    slot,
                                    "ProgressBar/Fill"),
                            CollectButton = collect,
                            CollectButtonText =
                                collect != null
                                    ? collect
                                        .GetComponentInChildren<
                                            TMP_Text>(true)
                                    : null,
                            NormalColor = slot.GetComponent<Image>().color
                        });
                }
            }

            Transform upgrade =
                panel.Find("UpgradeContent");
            upgradeRoot =
                upgrade != null ? upgrade.gameObject : null;
            levelSegments.Clear();
            if (upgrade != null)
            {
                kitchenLevelText =
                    FindComponent<TMP_Text>(
                        upgrade,
                        "Current/Level");
                currentStatsText =
                    FindComponent<TMP_Text>(
                        upgrade,
                        "Current/Stats");
                Transform levelBar =
                    upgrade.Find("Current/LevelBar");
                if (levelBar != null)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        Image segment =
                            FindComponent<Image>(
                                levelBar,
                                $"Level{i + 1}");
                        if (segment != null)
                            levelSegments.Add(segment);
                    }
                }

                nextUpgradeText =
                    FindComponent<TMP_Text>(
                        upgrade,
                        "Next/Benefit");
                upgradeCostsRoot =
                    upgrade.Find("Next/Costs")
                    as RectTransform;
                upgradeCostViews.Clear();
                if (upgradeCostsRoot != null)
                {
                    for (int i = 0;
                         i < upgradeCostsRoot.childCount;
                         i++)
                    {
                        Transform cost =
                            upgradeCostsRoot.GetChild(i);
                        Image icon = FindComponent<Image>(
                            cost,
                            "Icon");
                        TMP_Text amount =
                            FindComponent<TMP_Text>(
                                cost,
                                "Amount");
                        if (icon == null || amount == null)
                            continue;

                        upgradeCostViews.Add(new CostView
                        {
                            Root = cost.gameObject,
                            Icon = icon,
                            Amount = amount
                        });
                    }
                }
                upgradeButton =
                    FindComponent<Button>(
                        upgrade,
                        "Next/UpgradeButton");
                upgradeButtonImage =
                    upgradeButton != null
                        ? upgradeButton
                            .GetComponent<Image>()
                        : null;
                upgradeButtonText =
                    upgradeButton != null
                        ? upgradeButton
                            .GetComponentInChildren<
                                TMP_Text>(true)
                        : null;
            }
        }

        private void ScheduleRecipeScrollReset()
        {
            StopRecipeScrollReset();
            ResetRecipeScrollPosition();
            if (isActiveAndEnabled)
            {
                recipeScrollResetRoutine = StartCoroutine(
                    ResetRecipeScrollPositionAfterLayout());
            }
        }

        private IEnumerator ResetRecipeScrollPositionAfterLayout()
        {
            yield return null;
            ResetRecipeScrollPosition();
            yield return null;
            ResetRecipeScrollPosition();
            recipeScrollResetRoutine = null;
        }

        private void ResetRecipeScrollPosition()
        {
            if (recipeScrollRect == null)
                return;

            if (recipeListContent != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    recipeListContent);
            }

            Canvas.ForceUpdateCanvases();
            recipeScrollRect.StopMovement();
            recipeScrollRect.velocity = Vector2.zero;
            recipeScrollRect.verticalNormalizedPosition = 1f;
        }

        private void StopRecipeScrollReset()
        {
            if (recipeScrollResetRoutine == null)
                return;

            StopCoroutine(recipeScrollResetRoutine);
            recipeScrollResetRoutine = null;
        }

        private void CachePaletteColors()
        {
            if (progressTabImage != null)
                neutralSurfaceColor = progressTabImage.color;

            if (levelSegments.Count > 0 && levelSegments[0] != null)
                emptyLevelColor = levelSegments[0].color;
        }

        private void BuildEditorLayout()
        {
            RectTransform root =
                GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Image overlay = GetComponent<Image>();
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                PanelColor,
                new Vector2(980f, 650f));
            panel.localScale = Vector3.one * 2f;
            AddOutline(
                panel.gameObject,
                new Color(0f, 0f, 0f, 0.82f),
                new Vector2(2f, -2f));

            CreateText(
                "Title",
                panel,
                LocalizationManager.Tr(
                    "ui.kitchen.title",
                    "КУХНЯ"),
                36f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 292f),
                new Vector2(600f, 52f));

            CreateButton(
                "CloseButton",
                panel,
                new Vector2(445f, 292f),
                new Vector2(54f, 54f),
                new Color(0.68f, 0.22f, 0.20f, 1f),
                "X",
                34f);

            BuildTabs(panel);
            BuildRecipesContent(panel);
            BuildProgressContent(panel);
            BuildUpgradeContent(panel);
        }

        private void BuildTabs(RectTransform panel)
        {
            RectTransform tabs = CreatePanel(
                "Tabs",
                panel,
                Color.clear,
                new Vector2(920f, 58f));
            tabs.anchoredPosition = new Vector2(0f, -287f);

            CreateButton(
                "RecipesTab",
                tabs,
                new Vector2(-304f, 0f),
                new Vector2(292f, 54f),
                SelectedColor,
                LocalizationManager.Tr(
                    "ui.kitchen.recipes",
                    "РЕЦЕПТЫ"),
                20f);
            CreateButton(
                "ProgressTab",
                tabs,
                Vector2.zero,
                new Vector2(292f, 54f),
                EntryColor,
                LocalizationManager.Tr(
                    "ui.kitchen.progress_tab",
                    "В ПРОЦЕССЕ"),
                20f);
            CreateButton(
                "UpgradeTab",
                tabs,
                new Vector2(304f, 0f),
                new Vector2(292f, 54f),
                EntryColor,
                LocalizationManager.Tr(
                    "ui.kitchen.upgrade_tab",
                    "ПРОКАЧКА"),
                20f);
        }

        private void BuildRecipesContent(RectTransform panel)
        {
            RectTransform content = CreatePanel(
                "RecipesContent",
                panel,
                Color.clear,
                new Vector2(920f, 480f));
            content.anchoredPosition = new Vector2(0f, -5f);

            RectTransform list = CreatePanel(
                "RecipeList",
                content,
                CardColor,
                new Vector2(320f, 470f));
            list.anchoredPosition = new Vector2(-300f, 0f);
            AddOutline(list.gameObject, EntryColor, Vector2.one);

            CreateText(
                "Header",
                list,
                LocalizationManager.Tr(
                    "ui.kitchen.recipes",
                    "РЕЦЕПТЫ"),
                24f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 203f),
                new Vector2(280f, 40f));
            BuildRecipeScroll(list);
            CreateText(
                "EmptyRecipes",
                list,
                LocalizationManager.Tr(
                    "ui.kitchen.empty",
                    "НЕТ ДОСТУПНЫХ РЕЦЕПТОВ"),
                18f,
                FontStyles.Italic,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(260f, 80f));

            RectTransform details = CreatePanel(
                "RecipeDetails",
                content,
                CardColor,
                new Vector2(580f, 470f));
            details.anchoredPosition = new Vector2(170f, 0f);
            AddOutline(details.gameObject, EntryColor, Vector2.one);

            CreateText(
                "SelectedName",
                details,
                string.Empty,
                29f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 195f),
                new Vector2(530f, 44f));
            Image selectedGlow = CreateImage(
                "SelectedDishGlow",
                details,
                new Vector2(0f, 105f),
                new Vector2(190f, 190f));
            selectedGlow.sprite = dishGlowSprite;
            selectedGlow.color =
                new Color(1f, 0.68f, 0.25f, 0.28f);
            UIFxSpinPulse glowAnimation =
                selectedGlow.gameObject.AddComponent<UIFxSpinPulse>();
            glowAnimation.SetRotationEnabled(false);

            CreateImage(
                "SelectedIcon",
                details,
                new Vector2(0f, 105f),
                new Vector2(144f, 144f));

            RectTransform leftDivider = CreatePanel(
                "IngredientsDividerLeft",
                details,
                DividerColor,
                new Vector2(140f, 2f));
            leftDivider.anchoredPosition =
                new Vector2(-180f, 15f);
            RectTransform rightDivider = CreatePanel(
                "IngredientsDividerRight",
                details,
                DividerColor,
                new Vector2(140f, 2f));
            rightDivider.anchoredPosition =
                new Vector2(180f, 15f);
            CreateText(
                "IngredientsHeader",
                details,
                LocalizationManager.Tr(
                    "ui.kitchen.ingredients",
                    "ИНГРЕДИЕНТЫ"),
                22f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 15f),
                new Vector2(190f, 34f));
            BuildIngredientContainer(details);
            CreateText(
                "RecipeTime",
                details,
                string.Empty,
                18f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                new Vector2(0f, -152f),
                new Vector2(500f, 34f));
            CreateButton(
                "CookButton",
                details,
                new Vector2(0f, -202f),
                new Vector2(430f, 58f),
                CookColor,
                string.Empty,
                21f);
        }

        private void BuildProgressContent(RectTransform panel)
        {
            RectTransform content = CreatePanel(
                "ProgressContent",
                panel,
                CardColor,
                new Vector2(920f, 470f));
            content.anchoredPosition = new Vector2(0f, -5f);
            AddOutline(content.gameObject, EntryColor, Vector2.one);

            CreateText(
                "Header",
                content,
                LocalizationManager.Tr(
                    "ui.kitchen.production_slots",
                    "ПРОИЗВОДСТВЕННЫЕ СЛОТЫ"),
                26f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 205f),
                new Vector2(800f, 40f));

            float[] positions = { 138f, 36f, -66f, -168f };
            for (int i = 0; i < VisibleCookingSlots; i++)
            {
                BuildCookingSlot(
                    content,
                    i,
                    positions[i]);
            }

            content.gameObject.SetActive(false);
        }

        private void BuildCookingSlot(
            RectTransform parent,
            int index,
            float y)
        {
            RectTransform slot = CreatePanel(
                $"Slot{index + 1}",
                parent,
                EntryColor,
                new Vector2(860f, 90f));
            slot.anchoredPosition = new Vector2(0f, y);
            AddOutline(slot.gameObject, EntryColor, Vector2.one);

            CreateImage(
                "Icon",
                slot,
                new Vector2(-382f, 0f),
                new Vector2(68f, 68f));
            GameObject lockIcon = CreateLockIcon(
                slot,
                new Vector2(-382f, 0f));
            lockIcon.SetActive(false);
            CreateText(
                "Name",
                slot,
                string.Empty,
                19f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-242f, 0f),
                new Vector2(210f, 70f));
            CreateText(
                "Status",
                slot,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(55f, 21f),
                new Vector2(350f, 42f));

            RectTransform bar = CreatePanel(
                "ProgressBar",
                slot,
                new Color(0.10f, 0.10f, 0.12f, 1f),
                new Vector2(350f, 18f));
            bar.anchoredPosition = new Vector2(55f, -20f);

            Image fill = CreateImage(
                "Fill",
                bar,
                Vector2.zero,
                new Vector2(346f, 14f));
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin =
                new Vector2(2f, 2f);
            fill.rectTransform.offsetMax =
                new Vector2(-2f, -2f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0f;
            fill.color = SelectedColor;

            Button collect = CreateButton(
                "CollectButton",
                slot,
                new Vector2(355f, 0f),
                new Vector2(130f, 50f),
                ReadyColor,
                LocalizationManager.Tr(
                    "ui.kitchen.collect",
                    "ЗАБРАТЬ"),
                17f);
            collect.gameObject.SetActive(false);
        }

        private void BuildUpgradeContent(RectTransform panel)
        {
            RectTransform content = CreatePanel(
                "UpgradeContent",
                panel,
                Color.clear,
                new Vector2(920f, 480f));
            content.anchoredPosition = new Vector2(0f, -5f);

            RectTransform current = CreatePanel(
                "Current",
                content,
                CardColor,
                new Vector2(340f, 450f));
            current.anchoredPosition = new Vector2(-280f, 0f);
            AddOutline(current.gameObject, EntryColor, Vector2.one);

            CreateText(
                "Header",
                current,
                LocalizationManager.Tr(
                    "ui.kitchen.current_kitchen",
                    "ТЕКУЩАЯ КУХНЯ"),
                24f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 180f),
                new Vector2(300f, 38f));
            CreateText(
                "Level",
                current,
                string.Empty,
                26f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 125f),
                new Vector2(300f, 38f));

            RectTransform levelBar = CreatePanel(
                "LevelBar",
                current,
                Color.clear,
                new Vector2(285f, 28f));
            levelBar.anchoredPosition =
                new Vector2(0f, 82f);
            HorizontalLayoutGroup levelLayout =
                levelBar.gameObject
                    .AddComponent<HorizontalLayoutGroup>();
            levelLayout.spacing = 5f;
            levelLayout.childAlignment =
                TextAnchor.MiddleCenter;
            levelLayout.childControlWidth = false;
            levelLayout.childControlHeight = false;
            levelLayout.childForceExpandWidth = false;
            levelLayout.childForceExpandHeight = false;

            for (int i = 0; i < 10; i++)
            {
                RectTransform segment = CreatePanel(
                    $"Level{i + 1}",
                    levelBar,
                    DisabledColor,
                    new Vector2(23f, 22f));
                LayoutElement element =
                    segment.gameObject
                        .AddComponent<LayoutElement>();
                element.preferredWidth = 23f;
                element.preferredHeight = 22f;
            }

            CreateText(
                "Stats",
                current,
                string.Empty,
                23f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -20f),
                new Vector2(290f, 150f));
            CreateText(
                "Hint",
                current,
                LocalizationManager.Tr(
                    "ui.kitchen.upgrade_hint",
                    "Больше слотов и выше скорость приготовления"),
                16f,
                FontStyles.Italic,
                TextAlignmentOptions.Center,
                new Vector2(0f, -155f),
                new Vector2(290f, 70f));

            RectTransform next = CreatePanel(
                "Next",
                content,
                CardColor,
                new Vector2(560f, 450f));
            next.anchoredPosition = new Vector2(180f, 0f);
            AddOutline(next.gameObject, EntryColor, Vector2.one);

            CreateText(
                "Header",
                next,
                LocalizationManager.Tr(
                    "ui.kitchen.next_upgrade",
                    "СЛЕДУЮЩЕЕ УЛУЧШЕНИЕ"),
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 180f),
                new Vector2(500f, 40f));
            CreateText(
                "Benefit",
                next,
                string.Empty,
                24f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 75f),
                new Vector2(490f, 120f));
            CreateText(
                "CostHeader",
                next,
                LocalizationManager.Tr(
                    "ui.kitchen.upgrade_cost",
                    "СТОИМОСТЬ"),
                18f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -25f),
                new Vector2(460f, 30f));

            GameObject costsObject = new GameObject(
                "Costs",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup));
            costsObject.transform.SetParent(next, false);
            RectTransform costs =
                costsObject.GetComponent<RectTransform>();
            costs.anchorMin = costs.anchorMax =
                costs.pivot = new Vector2(0.5f, 0.5f);
            costs.anchoredPosition = new Vector2(0f, -72f);
            costs.sizeDelta = new Vector2(500f, 42f);

            HorizontalLayoutGroup costsLayout =
                costsObject.GetComponent<HorizontalLayoutGroup>();
            costsLayout.spacing = 18f;
            costsLayout.childAlignment =
                TextAnchor.MiddleCenter;
            costsLayout.childControlWidth = false;
            costsLayout.childControlHeight = false;
            costsLayout.childForceExpandWidth = false;
            costsLayout.childForceExpandHeight = false;

            CreateButton(
                "UpgradeButton",
                next,
                new Vector2(0f, -155f),
                new Vector2(440f, 62f),
                SelectedColor,
                string.Empty,
                21f);

            content.gameObject.SetActive(false);
        }

        private void BuildRecipeScroll(RectTransform parent)
        {
            RectTransform scroll = CreatePanel(
                "RecipeScroll",
                parent,
                LockedColor,
                new Vector2(286f, 380f));
            scroll.anchoredPosition =
                new Vector2(0f, -18f);
            AddOutline(scroll.gameObject, EntryColor, Vector2.one);

            ScrollRect scrollRect =
                scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 24f;

            GameObject viewportObject = new GameObject(
                "Viewport",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(RectMask2D));
            viewportObject.transform.SetParent(scroll, false);

            RectTransform viewport =
                viewportObject.GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(8f, 8f);
            viewport.offsetMax = new Vector2(-8f, -8f);

            Image viewportImage =
                viewportObject.GetComponent<Image>();
            viewportImage.color =
                new Color(1f, 1f, 1f, 0.01f);

            GameObject contentObject = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            contentObject.transform.SetParent(viewport, false);

            RectTransform content =
                contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            VerticalLayoutGroup layout =
                contentObject
                    .GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter =
                contentObject
                    .GetComponent<ContentSizeFitter>();
            fitter.verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = content;

            GameObject template =
                BuildRecipeButtonTemplate(content);
            template.SetActive(false);
        }

        private GameObject BuildRecipeButtonTemplate(
            RectTransform parent)
        {
            RectTransform rect = CreatePanel(
                "RecipeButtonTemplate",
                parent,
                EntryColor,
                new Vector2(270f, 68f));
            AddOutline(
                rect.gameObject,
                new Color(0f, 0f, 0f, 0.36f),
                Vector2.one);
            LayoutElement layout =
                rect.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 68f;

            Button button =
                rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();

            CreateImage(
                "Icon",
                rect,
                new Vector2(-102f, 0f),
                new Vector2(52f, 52f));
            CreateText(
                "Label",
                rect,
                string.Empty,
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(25f, 0f),
                new Vector2(190f, 48f));
            return rect.gameObject;
        }

        private void BuildIngredientContainer(
            RectTransform parent)
        {
            GameObject containerObject = new GameObject(
                "Ingredients",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup));
            containerObject.transform.SetParent(parent, false);

            RectTransform container =
                containerObject.GetComponent<RectTransform>();
            container.anchorMin = container.anchorMax =
                container.pivot = new Vector2(0.5f, 0.5f);
            container.anchoredPosition =
                new Vector2(0f, -65f);
            container.sizeDelta = new Vector2(520f, 118f);

            HorizontalLayoutGroup layout =
                containerObject
                    .GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            GameObject template =
                BuildIngredientTemplate(container);
            template.SetActive(false);
        }

        private GameObject BuildIngredientTemplate(
            RectTransform parent)
        {
            RectTransform rect = CreatePanel(
                "IngredientTemplate",
                parent,
                EntryColor,
                new Vector2(120f, 118f));
            AddOutline(
                rect.gameObject,
                new Color(0f, 0f, 0f, 0.32f),
                Vector2.one);
            LayoutElement layout =
                rect.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 120f;
            layout.preferredHeight = 118f;

            CreateImage(
                "Icon",
                rect,
                new Vector2(0f, 28f),
                new Vector2(46f, 46f));
            CreateText(
                "Name",
                rect,
                string.Empty,
                12.5f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                new Vector2(0f, -16f),
                new Vector2(108f, 24f));
            CreateText(
                "Amount",
                rect,
                string.Empty,
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -43f),
                new Vector2(100f, 26f));
            return rect.gameObject;
        }

        private CostView CreateCostView(
            RectTransform parent)
        {
            GameObject rootObject = new GameObject(
                "Cost",
                typeof(RectTransform),
                typeof(LayoutElement));
            rootObject.transform.SetParent(parent, false);

            RectTransform rect =
                rootObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(130f, 40f);

            LayoutElement layout =
                rootObject.GetComponent<LayoutElement>();
            layout.preferredWidth = 130f;
            layout.preferredHeight = 40f;

            Image icon = CreateImage(
                "Icon",
                rect,
                new Vector2(-42f, 0f),
                new Vector2(32f, 32f));
            TMP_Text amount = CreateText(
                "Amount",
                rect,
                string.Empty,
                19f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(24f, 0f),
                new Vector2(84f, 34f));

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
            RectTransform rect = CreatePanel(
                objectName,
                parent,
                color,
                size);
            rect.anchoredPosition = position;

            Button button =
                rect.gameObject.AddComponent<Button>();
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

        private GameObject CreateLockIcon(
            RectTransform parent,
            Vector2 position)
        {
            GameObject rootObject = new GameObject(
                "LockIcon",
                typeof(RectTransform));
            rootObject.transform.SetParent(parent, false);

            RectTransform root =
                rootObject.GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = root.pivot =
                new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = new Vector2(68f, 68f);

            Color lockColor = new Color(0.72f, 0.71f, 0.74f, 1f);
            RectTransform body = CreatePanel(
                "Body",
                root,
                lockColor,
                new Vector2(38f, 34f));
            body.anchoredPosition = new Vector2(0f, -10f);

            RectTransform left = CreatePanel(
                "ShackleLeft",
                root,
                lockColor,
                new Vector2(7f, 21f));
            left.anchoredPosition = new Vector2(-13f, 14f);
            RectTransform right = CreatePanel(
                "ShackleRight",
                root,
                lockColor,
                new Vector2(7f, 21f));
            right.anchoredPosition = new Vector2(13f, 14f);
            RectTransform top = CreatePanel(
                "ShackleTop",
                root,
                lockColor,
                new Vector2(32f, 7f));
            top.anchoredPosition = new Vector2(0f, 24f);
            return rootObject;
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
            text.textWrappingMode =
                TextWrappingModes.Normal;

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
                    LocalizationManager.Instance
                        .GetCurrentTmpFont();
                if (localizedFont != null)
                    return localizedFont;
            }

            if (UIManager.Instance != null)
            {
                TMP_Text existing =
                    UIManager.Instance
                        .GetComponentInChildren<TMP_Text>(true);
                if (existing != null
                    && existing.font != null)
                {
                    return existing.font;
                }
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static T FindComponent<T>(
            Transform parent,
            string childPath)
            where T : Component
        {
            if (parent == null) return null;

            Transform child = parent.Find(childPath);
            return child != null
                ? child.GetComponent<T>()
                : null;
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
        }

        private static Sprite ResolveCoinIcon()
        {
            ItemData coin =
                Resources.Load<ItemData>("Items/Coin");
            return coin != null ? coin.Icon : null;
        }

        private static string FormatDuration(float seconds)
        {
            int totalSeconds =
                Mathf.Max(0, Mathf.CeilToInt(seconds));
            int minutes = totalSeconds / 60;
            int remainingSeconds = totalSeconds % 60;
            return $"{minutes:00}:{remainingSeconds:00}";
        }

        private static string FormatMultiplier(float value)
        {
            return $"x{value:0.##}";
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            TMP_Text[] texts =
                GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                LocalizationManager.ApplyCurrentFont(
                    texts[i]);
            }

            RefreshStaticLabels();
            Refresh();
        }

        private void RefreshStaticLabels()
        {
            SetStaticLabel("Panel/Title", "ui.kitchen.title", "KITCHEN");
            SetStaticLabel("Panel/RecipesContent/RecipeList/Header", "ui.kitchen.recipes", "RECIPES");
            SetStaticLabel("Panel/RecipesContent/RecipeList/EmptyRecipes", "ui.kitchen.empty", "NO RECIPES CONFIGURED");
            SetStaticLabel("Panel/RecipesContent/RecipeDetails/IngredientsHeader", "ui.kitchen.ingredients", "INGREDIENTS");
            SetStaticLabel("Panel/ProgressContent/Header", "ui.kitchen.production_slots", "COOKING SLOTS");
            SetStaticLabel("Panel/UpgradeContent/Current/Header", "ui.kitchen.current_kitchen", "CURRENT KITCHEN");
            SetStaticLabel("Panel/UpgradeContent/Current/Hint", "ui.kitchen.upgrade_hint", "More slots and faster cooking");
            SetStaticLabel("Panel/UpgradeContent/Next/Header", "ui.kitchen.next_upgrade", "NEXT UPGRADE");
            SetStaticLabel("Panel/UpgradeContent/Next/CostHeader", "ui.kitchen.upgrade_cost", "COST");
        }

        private void SetStaticLabel(string path, string key, string fallback)
        {
            TMP_Text label = transform.Find(path)?.GetComponent<TMP_Text>();
            if (label != null)
                label.text = LocalizationManager.Tr(key, fallback);
        }

#if UNITY_EDITOR
        public void SetRoundedSprite(Sprite sprite)
        {
            roundedSprite = sprite;
        }

        public void SetDishGlowSprite(Sprite sprite)
        {
            dishGlowSprite = sprite;
        }

        public void RebuildEditorLayout()
        {
            for (int i = transform.childCount - 1;
                 i >= 0;
                 i--)
            {
                DestroyImmediate(
                    transform.GetChild(i).gameObject);
            }

            recipeEntries.Clear();
            ingredientEntries.Clear();
            cookingSlotViews.Clear();
            upgradeCostViews.Clear();
            levelSegments.Clear();
            displayedIngredientRecipe = null;
            BuildEditorLayout();
            CacheUiReferences();
        }
#endif
    }
}
