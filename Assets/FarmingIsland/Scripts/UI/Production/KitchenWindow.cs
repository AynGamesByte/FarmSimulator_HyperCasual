using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class KitchenWindow : MonoBehaviour
    {
        private sealed class RecipeEntry
        {
            public ProductionRecipeData Recipe;
            public Button Button;
            public Image Background;
            public Image Icon;
            public TMP_Text Label;
        }

        private sealed class IngredientEntry
        {
            public ProductionItemStack Stack;
            public GameObject Root;
            public Image Background;
            public Image Icon;
            public TMP_Text NameText;
            public TMP_Text AmountText;
        }

        private const float RefreshInterval = 0.2f;

        private static readonly Color OverlayColor = new Color(0.04f, 0.04f, 0.06f, 0.78f);
        private static readonly Color PanelColor = new Color(0.13f, 0.12f, 0.16f, 0.99f);
        private static readonly Color CardColor = new Color(0.20f, 0.18f, 0.23f, 1f);
        private static readonly Color EntryColor = new Color(0.26f, 0.23f, 0.29f, 1f);
        private static readonly Color SelectedColor = new Color(0.88f, 0.55f, 0.16f, 1f);
        private static readonly Color CookColor = new Color(0.24f, 0.70f, 0.31f, 1f);
        private static readonly Color DisabledColor = new Color(0.34f, 0.34f, 0.38f, 1f);
        private static readonly Color EnoughColor = new Color(0.25f, 0.55f, 0.30f, 1f);
        private static readonly Color MissingColor = new Color(0.55f, 0.25f, 0.25f, 1f);

        private readonly List<RecipeEntry> recipeEntries = new List<RecipeEntry>();
        private readonly List<IngredientEntry> ingredientEntries = new List<IngredientEntry>();

        private KitchenBuilding kitchen;
        private PlayerController player;
        private ProductionRecipeData selectedRecipe;
        private TMP_FontAsset font;
        private float refreshTimer;
        private ProductionRecipeData displayedIngredientRecipe;

        private RectTransform recipeListContent;
        private GameObject recipeButtonTemplate;
        private TMP_Text emptyRecipesText;
        private TMP_Text selectedNameText;
        private Image selectedIcon;
        private RectTransform ingredientContainer;
        private GameObject ingredientTemplate;
        private Image progressFill;
        private TMP_Text statusText;
        private Button cookButton;
        private Image cookButtonImage;
        private TMP_Text cookButtonText;
        private Button closeButton;

        private void Awake()
        {
            if (transform.Find("Panel") == null)
                BuildRuntimeUi();

            CacheUiReferences();
            BindUiEvents();
            LocalizationManager.LanguageChanged += OnLanguageChanged;
        }

        private void Start()
        {
            if (kitchen == null)
                Hide();
        }

        private void OnDestroy()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void Update()
        {
            if (kitchen == null) return;

            refreshTimer -= Time.deltaTime;
            if (refreshTimer > 0f) return;

            refreshTimer = RefreshInterval;
            Refresh();
        }

        public void Show(KitchenBuilding kitchen, PlayerController player)
        {
            this.kitchen = kitchen;
            this.player = player;
            refreshTimer = 0f;

            gameObject.SetActive(true);
            SelectInitialRecipe();
            RebuildRecipeList();
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            kitchen = null;
            player = null;
        }

        public void Refresh()
        {
            if (kitchen == null) return;

            EnsureSelectedRecipe();
            RefreshRecipeEntries();
            RefreshRecipeDetails();
            RefreshProgress();
            RefreshActionButton();
        }

        private void SelectInitialRecipe()
        {
            selectedRecipe = kitchen.ActiveRecipe != null
                ? kitchen.ActiveRecipe
                : kitchen.CompletedRecipe;

            if (selectedRecipe != null) return;

            IReadOnlyList<ProductionRecipeData> recipes = kitchen.Recipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i] != null && recipes[i].IsValid)
                {
                    selectedRecipe = recipes[i];
                    return;
                }
            }
        }

        private void EnsureSelectedRecipe()
        {
            if (selectedRecipe != null) return;
            SelectInitialRecipe();
        }

        private void RebuildRecipeList()
        {
            ClearRecipeEntries();

            if (kitchen == null || recipeButtonTemplate == null || recipeListContent == null)
                return;

            IReadOnlyList<ProductionRecipeData> recipes = kitchen.Recipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                ProductionRecipeData recipe = recipes[i];
                if (recipe == null || !recipe.IsValid) continue;

                GameObject entryObject = Instantiate(recipeButtonTemplate, recipeListContent);
                entryObject.name = $"Recipe_{recipe.RecipeId}";
                entryObject.SetActive(true);

                Button button = entryObject.GetComponent<Button>();
                Image background = entryObject.GetComponent<Image>();
                Image icon = FindComponent<Image>(entryObject.transform, "Icon");
                TMP_Text label = FindComponent<TMP_Text>(entryObject.transform, "Label");

                ProductionRecipeData capturedRecipe = recipe;
                button.onClick.AddListener(() =>
                {
                    selectedRecipe = capturedRecipe;
                    Refresh();
                });

                recipeEntries.Add(new RecipeEntry
                {
                    Recipe = recipe,
                    Button = button,
                    Background = background,
                    Icon = icon,
                    Label = label
                });
            }

            if (emptyRecipesText != null)
                emptyRecipesText.gameObject.SetActive(recipeEntries.Count == 0);
        }

        private void ClearRecipeEntries()
        {
            for (int i = 0; i < recipeEntries.Count; i++)
            {
                if (recipeEntries[i].Button != null)
                    Destroy(recipeEntries[i].Button.gameObject);
            }

            recipeEntries.Clear();
        }

        private void RefreshRecipeEntries()
        {
            for (int i = 0; i < recipeEntries.Count; i++)
            {
                RecipeEntry entry = recipeEntries[i];
                bool selected = entry.Recipe == selectedRecipe;
                ProductionItemStack output = entry.Recipe.FirstOutput;

                if (entry.Background != null)
                    entry.Background.color = selected ? SelectedColor : EntryColor;

                if (entry.Icon != null)
                {
                    entry.Icon.sprite = output != null ? output.Item.Icon : null;
                    entry.Icon.enabled = entry.Icon.sprite != null;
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
                    : LocalizationManager.Tr("ui.kitchen.no_recipe", "NO RECIPE SELECTED");
            }

            ProductionItemStack output = selectedRecipe != null
                ? selectedRecipe.FirstOutput
                : null;

            if (selectedIcon != null)
            {
                selectedIcon.sprite = output != null ? output.Item.Icon : null;
                selectedIcon.enabled = selectedIcon.sprite != null;
            }

            if (displayedIngredientRecipe != selectedRecipe)
                RebuildIngredientCards();
            else
                RefreshIngredientCards();
        }

        private void RebuildIngredientCards()
        {
            for (int i = 0; i < ingredientEntries.Count; i++)
            {
                if (ingredientEntries[i].Root != null)
                    Destroy(ingredientEntries[i].Root);
            }

            ingredientEntries.Clear();
            displayedIngredientRecipe = selectedRecipe;

            if (selectedRecipe == null || ingredientTemplate == null || ingredientContainer == null)
                return;

            IReadOnlyList<ProductionItemStack> inputs = selectedRecipe.Inputs;

            for (int i = 0; i < inputs.Count; i++)
            {
                ProductionItemStack input = inputs[i];
                if (input == null || !input.IsValid) continue;

                GameObject card = Instantiate(ingredientTemplate, ingredientContainer);
                card.name = $"Ingredient_{input.Item.ItemId}";
                card.SetActive(true);

                Image background = card.GetComponent<Image>();
                Image icon = FindComponent<Image>(card.transform, "Icon");
                TMP_Text nameText = FindComponent<TMP_Text>(card.transform, "Name");
                TMP_Text amountText = FindComponent<TMP_Text>(card.transform, "Amount");

                ingredientEntries.Add(new IngredientEntry
                {
                    Stack = input,
                    Root = card,
                    Background = background,
                    Icon = icon,
                    NameText = nameText,
                    AmountText = amountText
                });
            }

            RefreshIngredientCards();
        }

        private void RefreshIngredientCards()
        {
            Inventory inventory = player != null ? player.Inventory : null;

            for (int i = 0; i < ingredientEntries.Count; i++)
            {
                IngredientEntry entry = ingredientEntries[i];
                ProductionItemStack input = entry.Stack;
                if (input == null || !input.IsValid) continue;

                int owned = inventory != null ? inventory.CountItem(input.Item.ItemId) : 0;
                bool enough = owned >= input.Amount;

                if (entry.Background != null)
                    entry.Background.color = enough ? EnoughColor : MissingColor;

                if (entry.Icon != null)
                {
                    entry.Icon.sprite = input.Item.Icon;
                    entry.Icon.enabled = entry.Icon.sprite != null;
                }

                if (entry.NameText != null)
                    entry.NameText.text = input.Item.DisplayName;

                if (entry.AmountText != null)
                    entry.AmountText.text = $"\u00d7{input.Amount}  ({owned})";
            }
        }

        private void RefreshProgress()
        {
            if (progressFill != null)
                progressFill.fillAmount = kitchen != null ? kitchen.Progress01 : 0f;

            if (statusText == null) return;

            if (kitchen.HasActiveRecipe)
            {
                statusText.text = LocalizationManager.TrFormat(
                    "ui.kitchen.cooking_format",
                    Mathf.CeilToInt(kitchen.RemainingSeconds));
            }
            else if (kitchen.HasCompletedRecipe)
            {
                ProductionRecipeData readyRecipe = kitchen.CompletedRecipe;
                statusText.text = readyRecipe != null
                    ? LocalizationManager.TrFormat(
                        "ui.kitchen.ready_format",
                        readyRecipe.DisplayName)
                    : LocalizationManager.Tr("ui.kitchen.ready", "READY");
            }
            else if (selectedRecipe != null)
            {
                statusText.text = LocalizationManager.TrFormat(
                    "ui.kitchen.time_format",
                    Mathf.CeilToInt(selectedRecipe.SecondsPerBatch));
            }
            else
            {
                statusText.text = string.Empty;
            }
        }

        private void RefreshActionButton()
        {
            if (cookButton == null || kitchen == null) return;

            Inventory inventory = player != null ? player.Inventory : null;
            bool hasReadyDish = kitchen.HasCompletedRecipe;
            bool isCooking = kitchen.HasActiveRecipe;
            bool canCook = selectedRecipe != null && kitchen.CanCook(selectedRecipe, inventory);

            cookButton.interactable = hasReadyDish || canCook;

            if (cookButtonImage != null)
                cookButtonImage.color = cookButton.interactable ? CookColor : DisabledColor;

            if (cookButtonText == null) return;

            if (hasReadyDish)
            {
                cookButtonText.text = LocalizationManager.Tr("ui.kitchen.collect", "COLLECT");
            }
            else if (isCooking)
            {
                cookButtonText.text = LocalizationManager.Tr("ui.kitchen.cooking", "COOKING...");
            }
            else if (canCook)
            {
                cookButtonText.text = LocalizationManager.Tr("ui.kitchen.cook", "COOK");
            }
            else
            {
                cookButtonText.text = LocalizationManager.Tr(
                    "ui.kitchen.not_enough",
                    "NOT ENOUGH INGREDIENTS");
            }
        }

        private void HandleAction()
        {
            if (kitchen == null || player == null) return;

            if (kitchen.HasCompletedRecipe)
                kitchen.TryCollect(player.Inventory);
            else if (selectedRecipe != null)
                kitchen.TryCook(selectedRecipe, player.Inventory);

            Refresh();
        }

        private void HandleClose()
        {
            if (kitchen != null)
                kitchen.CloseWindow();
            else
                Hide();
        }

        private void BindUiEvents()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(HandleClose);

            if (cookButton != null)
                cookButton.onClick.AddListener(HandleAction);
        }

        private void CacheUiReferences()
        {
            RectTransform panel = transform.Find("Panel") as RectTransform;
            if (panel == null) return;

            font = ResolveFont();
            closeButton = FindComponent<Button>(panel, "CloseButton");

            Transform left = panel.Find("RecipeList");
            if (left != null)
            {
                recipeListContent = left.Find("RecipeScroll/Viewport/Content") as RectTransform;
                recipeButtonTemplate = recipeListContent != null
                    ? recipeListContent.Find("RecipeButtonTemplate")?.gameObject
                    : null;
                emptyRecipesText = FindComponent<TMP_Text>(left, "EmptyRecipes");
            }

            Transform details = panel.Find("RecipeDetails");
            if (details != null)
            {
                selectedNameText = FindComponent<TMP_Text>(details, "SelectedName");
                selectedIcon = FindComponent<Image>(details, "SelectedIcon");
                ingredientContainer = details.Find("Ingredients") as RectTransform;
                ingredientTemplate = ingredientContainer != null
                    ? ingredientContainer.Find("IngredientTemplate")?.gameObject
                    : null;
                progressFill = FindComponent<Image>(details, "ProgressBar/Fill");
                statusText = FindComponent<TMP_Text>(details, "Status");
                cookButton = FindComponent<Button>(details, "CookButton");
                cookButtonImage = cookButton != null ? cookButton.GetComponent<Image>() : null;
                cookButtonText = cookButton != null
                    ? cookButton.GetComponentInChildren<TMP_Text>(true)
                    : null;
            }
        }

        private void BuildRuntimeUi()
        {
            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Image overlay = GetComponent<Image>();
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();

            RectTransform panel = CreatePanel("Panel", root, PanelColor, new Vector2(940f, 620f));
            panel.localScale = Vector3.one * 2f;

            CreateText("Title", panel, LocalizationManager.Tr("ui.kitchen.title", "KITCHEN"),
                36f, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 272f), new Vector2(560f, 52f));

            CreateButton("CloseButton", panel, new Vector2(425f, 272f),
                new Vector2(54f, 54f), new Color(0.68f, 0.22f, 0.20f, 1f), "\u00d7", 34f);

            RectTransform recipeList = CreatePanel(
                "RecipeList", panel, CardColor, new Vector2(320f, 500f));
            recipeList.anchoredPosition = new Vector2(-292f, -18f);

            CreateText("Header", recipeList, LocalizationManager.Tr("ui.kitchen.recipes", "RECIPES"),
                24f, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 216f), new Vector2(280f, 40f));

            BuildRecipeScroll(recipeList);

            emptyRecipesText = CreateText(
                "EmptyRecipes", recipeList,
                LocalizationManager.Tr("ui.kitchen.empty", "NO RECIPES CONFIGURED"),
                18f, FontStyles.Italic, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(260f, 80f));

            RectTransform details = CreatePanel(
                "RecipeDetails", panel, CardColor, new Vector2(560f, 500f));
            details.anchoredPosition = new Vector2(177f, -18f);

            selectedNameText = CreateText(
                "SelectedName", details, string.Empty,
                30f, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 210f), new Vector2(510f, 44f));

            selectedIcon = CreateImage(
                "SelectedIcon", details, new Vector2(0f, 112f), new Vector2(145f, 145f));

            CreateText("IngredientsHeader", details,
                LocalizationManager.Tr("ui.kitchen.ingredients", "INGREDIENTS"),
                22f, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 24f), new Vector2(480f, 36f));

            BuildIngredientContainer(details);
            BuildProgressBar(details);

            statusText = CreateText(
                "Status", details, string.Empty,
                18f, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, -165f), new Vector2(480f, 34f));

            cookButton = CreateButton(
                "CookButton", details, new Vector2(0f, -215f),
                new Vector2(400f, 58f), CookColor, string.Empty, 22f);
        }

        private void BuildRecipeScroll(RectTransform parent)
        {
            RectTransform scroll = CreatePanel(
                "RecipeScroll", parent, new Color(0.11f, 0.10f, 0.13f, 1f),
                new Vector2(286f, 410f));
            scroll.anchoredPosition = new Vector2(0f, -15f);

            ScrollRect scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 24f;

            GameObject viewportObject = new GameObject(
                "Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            viewportObject.transform.SetParent(scroll, false);

            RectTransform viewport = viewportObject.GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(8f, 8f);
            viewport.offsetMax = new Vector2(-8f, -8f);

            Image viewportImage = viewportObject.GetComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;

            GameObject contentObject = new GameObject(
                "Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObject.transform.SetParent(viewport, false);

            recipeListContent = contentObject.GetComponent<RectTransform>();
            recipeListContent.anchorMin = new Vector2(0f, 1f);
            recipeListContent.anchorMax = new Vector2(1f, 1f);
            recipeListContent.pivot = new Vector2(0.5f, 1f);
            recipeListContent.anchoredPosition = Vector2.zero;
            recipeListContent.sizeDelta = Vector2.zero;

            VerticalLayoutGroup layout = contentObject.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentObject.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            recipeButtonTemplate = CreateRecipeButtonTemplate(recipeListContent);
            recipeButtonTemplate.SetActive(false);

            scrollRect.viewport = viewport;
            scrollRect.content = recipeListContent;
        }

        private GameObject CreateRecipeButtonTemplate(RectTransform parent)
        {
            RectTransform rect = CreatePanel(
                "RecipeButtonTemplate", parent, EntryColor, new Vector2(260f, 70f));

            LayoutElement layoutElement = rect.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = 70f;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();

            CreateImage("Icon", rect, new Vector2(-96f, 0f), new Vector2(48f, 48f));
            CreateText("Label", rect, string.Empty, 19f, FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(35f, 0f), new Vector2(190f, 58f));

            return rect.gameObject;
        }

        private void BuildIngredientContainer(RectTransform parent)
        {
            GameObject containerObject = new GameObject(
                "Ingredients", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            containerObject.transform.SetParent(parent, false);

            ingredientContainer = containerObject.GetComponent<RectTransform>();
            ingredientContainer.anchorMin = ingredientContainer.anchorMax =
                ingredientContainer.pivot = new Vector2(0.5f, 0.5f);
            ingredientContainer.anchoredPosition = new Vector2(0f, -47f);
            ingredientContainer.sizeDelta = new Vector2(500f, 90f);

            HorizontalLayoutGroup layout = containerObject.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            ingredientTemplate = CreateIngredientTemplate(ingredientContainer);
            ingredientTemplate.SetActive(false);
        }

        private GameObject CreateIngredientTemplate(RectTransform parent)
        {
            RectTransform rect = CreatePanel(
                "IngredientTemplate", parent, MissingColor, new Vector2(112f, 86f));

            LayoutElement layoutElement = rect.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 112f;
            layoutElement.preferredHeight = 86f;

            CreateImage("Icon", rect, new Vector2(-30f, 8f), new Vector2(42f, 42f));
            CreateText("Name", rect, string.Empty, 14f, FontStyles.Normal,
                TextAlignmentOptions.Center,
                new Vector2(0f, -29f), new Vector2(104f, 24f));
            CreateText("Amount", rect, string.Empty, 15f, FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(27f, 8f), new Vector2(58f, 34f));

            return rect.gameObject;
        }

        private void BuildProgressBar(RectTransform parent)
        {
            RectTransform background = CreatePanel(
                "ProgressBar", parent, new Color(0.10f, 0.10f, 0.12f, 1f),
                new Vector2(480f, 20f));
            background.anchoredPosition = new Vector2(0f, -136f);

            RectTransform fillRect = CreatePanel(
                "Fill", background, SelectedColor, new Vector2(0f, 20f));
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            progressFill = fillRect.GetComponent<Image>();
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = 0;
            progressFill.fillAmount = 0f;
        }

        private RectTransform CreatePanel(string objectName, RectTransform parent, Color color, Vector2 size)
        {
            GameObject panelObject = new GameObject(
                objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObject.transform.SetParent(parent, false);

            RectTransform rect = panelObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            Image image = panelObject.GetComponent<Image>();
            image.color = color;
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
            RectTransform rect = CreatePanel(objectName, parent, color, size);
            rect.anchoredPosition = position;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();

            TMP_Text text = CreateText(
                "Label", rect, label, fontSize, FontStyles.Bold,
                TextAlignmentOptions.Center, Vector2.zero, size - new Vector2(12f, 8f));
            text.raycastTarget = false;
            return button;
        }

        private Image CreateImage(string objectName, RectTransform parent, Vector2 position, Vector2 size)
        {
            GameObject imageObject = new GameObject(
                objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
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
                objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return text;
        }

        private TMP_FontAsset ResolveFont()
        {
            if (LocalizationManager.Instance != null)
            {
                TMP_FontAsset localizedFont = LocalizationManager.Instance.GetCurrentTmpFont();
                if (localizedFont != null)
                    return localizedFont;
            }

            if (UIManager.Instance != null)
            {
                TMP_Text existingText = UIManager.Instance.GetComponentInChildren<TMP_Text>(true);
                if (existingText != null && existingText.font != null)
                    return existingText.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static T FindComponent<T>(Transform parent, string childPath) where T : Component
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

            RebuildRecipeList();
            Refresh();
        }

#if UNITY_EDITOR
        public void RebuildEditorLayout()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            recipeEntries.Clear();
            ingredientEntries.Clear();
            displayedIngredientRecipe = null;
            BuildRuntimeUi();
            CacheUiReferences();
        }
#endif
    }
}
