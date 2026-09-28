using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SimpleInputNamespace;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        public bool IsInitialized { get; private set; }
        public bool IsScreenFaderActive => screenFader != null
            && screenFader.gameObject.activeInHierarchy;

        [SerializeField, Tooltip("The virtual joystick used for movement input.")]
        private Joystick joystick;
        private bool joystickRequestedActive = true;

        [SerializeField, Tooltip("Authored mobile controls with editable button images and action sprites.")]
        private MobileControlsUI mobileControlsPrefab;

        [SerializeField, Tooltip("First-play visual control hints prefab.")]
        private ControlTutorialHints controlHintsPrefab;

        [SerializeField, Tooltip("Contextual primary-action hint prefab.")]
        private ContextActionHint contextActionHintPrefab;

        [SerializeField, Tooltip("Button used for triggering activity-related actions.")]
        private Button activityButton;

        [SerializeField, Tooltip("Displays the progress of an action.")]
        private ProgressBar progressBar;

        [SerializeField, Tooltip("Handles the line tension for fishing mini game.")]
        private LineTension lineTension;

        [SerializeField, Tooltip("Displays the minimap on the screen.")]
        private Minimap minimap;

        [SerializeField, Tooltip("Button used to toggle the minimap display.")]
        private Button minimapButton;

        [SerializeField, Tooltip("Image used to fade screen in and out.")]
        private Image screenFader;

        [SerializeField, Tooltip("List of UI elements representing the HUD (hidden when doing activities).")]
        private List<GameObject> huds;

        [Header("Core Resources")]
        [SerializeField] private ItemInfo woodHudItem;
        [SerializeField] private ItemInfo stoneHudItem;
        [SerializeField] private ItemInfo plankHudItem;
        [SerializeField] private ItemInfo brickHudItem;

        [Header("Inventories")]

        [SerializeField, Tooltip("Button used to open the player inventory window.")]
        private Button inventoryButton;

        [SerializeField, Tooltip("Optional label on the inventory button.")]
        private TMP_Text inventoryButtonText;

        [SerializeField, Tooltip("Window used to display player inventory items.")]
        private InventoryWindow inventoryWindow;

        [SerializeField, Tooltip("Short message shown when the player inventory has no free slots.")]
        private InventoryFullMessageUI inventoryFullMessageUI;

        [SerializeField, Tooltip("Text shown when the player inventory has no free slots.")]
        private string inventoryFullMessage = "\u0418\u043d\u0432\u0435\u043d\u0442\u0430\u0440\u044c \u043f\u043e\u043b\u043e\u043d";

        [SerializeField, Tooltip("Text shown when the player does not have enough coins.")]
        private string notEnoughCoinsMessage = "\u041c\u0430\u043b\u043e \u043c\u043e\u043d\u0435\u0442";

        [SerializeField, Tooltip("Text shown when the player does not have enough resources.")]
        private string notEnoughResourcesMessage = "\u041d\u0435 \u0445\u0432\u0430\u0442\u0430\u0435\u0442 \u0440\u0435\u0441\u0443\u0440\u0441\u043e\u0432";

        [Header("Harvest Feedback")]
        [SerializeField, Tooltip("Prefab for small harvest popups with item icon and amount.")]
        private HarvestPopupUI harvestPopupPrefab;

        [SerializeField, Tooltip("Optional container for harvest popups. Uses the main canvas if empty.")]
        private Transform harvestPopupContainer;

        [SerializeField, Min(1), Tooltip("Maximum harvest popups alive at once.")]
        private int maxHarvestPopups = 8;

        [Header("Farming")]
        [SerializeField, Tooltip("Button for triggering farming-related actions.")]
        private Button farmingButton;

        [SerializeField, Tooltip("Icons representing different farming states.")]
        private Sprite[] farmingIcons;

        [SerializeField, Tooltip("Displays information about the silo.")]
        private SiloInfo siloInfo;

        [SerializeField, Tooltip("Prefab for displaying a 'full' message (when silo's inventory is full).")]
        private FullMessage fullMessagePrefab;

        [SerializeField, Tooltip("Handles upgrading the silo.")]
        private SiloUpgrade siloUpgrade;

        [SerializeField, Tooltip("Prefab for displaying product information.")]
        private ProductInfo productInfoPrefab;

        [SerializeField, Tooltip("Prefab for displaying merchant information.")]
        private MerchantInfo merchantInfoPrefab;

        [SerializeField, Tooltip("Existing order board window in the UI hierarchy.")]
        private OrderBoardWindow orderBoardWindow;

        // Public Getters
        public SiloInfo SiloInfo => siloInfo;
        public SiloUpgrade SiloUpgrade => siloUpgrade;
        public ProgressBar ProgressBar => progressBar;
        public LineTension LineTension => lineTension;
        private FishingMinigameUI fishingMinigame;
        public FishingMinigameUI FishingMinigame => fishingMinigame != null
            ? fishingMinigame
            : fishingMinigame = FishingMinigameUI.Create(UiRoot);
        public Minimap Minimap => minimap;
        public Transform UiRoot =>
            canvas != null
                ? LandscapeCanvasAdapter.ResolveContentRoot(canvas)
                : transform;
        internal Canvas FeedbackCanvas => canvas;
        internal HarvestPopupUI HarvestPopupPrefab => harvestPopupPrefab;
        internal Transform HarvestFeedbackContainer =>
            harvestPopupContainer != null
                ? harvestPopupContainer
                : UiRoot;
        internal RectTransform InventoryFeedbackTarget =>
            inventoryButton != null
                ? inventoryButton.transform as RectTransform
                : null;
        internal RectTransform CoinFeedbackTarget
        {
            get
            {
                if (coinFeedbackTarget == null)
                {
                    CoinDisplay display =
                        GetComponentInChildren<CoinDisplay>(true);
                    if (display != null)
                    {
                        coinFeedbackTarget =
                            display.transform.parent as RectTransform
                            ?? display.transform as RectTransform;
                    }
                }

                return coinFeedbackTarget;
            }
        }
        internal int MaxHarvestFeedbackPopups =>
            Mathf.Max(1, maxHarvestPopups);

        private readonly List<Item> emptyPlayerItems = new List<Item>(0);
        private List<Item> currentPlayerItems;
        private int currentPlayerSlotCount;
        private readonly List<HarvestPopupUI> harvestPopups = new List<HarvestPopupUI>();
        private readonly Dictionary<GameObject, bool> hudVisibilityBeforeHide =
            new Dictionary<GameObject, bool>();
        private bool hasStoredHudVisibility;
        private RectTransform coinFeedbackTarget;
        private Sprite diamondCurrencyIconSprite;
        private IslandManager coreResourceEventSource;

        internal Sprite DiamondCurrencyIconSprite
        {
            get
            {
                if (diamondCurrencyIconSprite != null)
                    return diamondCurrencyIconSprite;

                DiamondDisplay display =
                    GetComponentInChildren<DiamondDisplay>(true);
                Transform icon = display != null
                    ? display.transform.parent?.Find("Icon")
                    : null;
                Image image = icon != null
                    ? icon.GetComponent<Image>()
                    : null;
                diamondCurrencyIconSprite = image != null
                    ? image.sprite
                    : null;
                return diamondCurrencyIconSprite;
            }
        }

        // Stores the last recorded position of the joystick to calculate shake intensity in tree mini game.
        private Vector2 lastJoystickPosition;

        // Lazy-loaded property to get the Canvas component from the children, initializing it only when accessed.
        private Canvas _canvas;
        private Canvas canvas
        {
            get
            {
                if (_canvas == null) _canvas = GetComponentInChildren<Canvas>(true);
                return _canvas;
            }
        }

        void Awake()
        {
            Instance = this;
            currentPlayerItems = emptyPlayerItems;
            currentPlayerSlotCount = 18;

            if (inventoryWindow != null)
                inventoryWindow.Hide();

            if (inventoryFullMessageUI != null)
                inventoryFullMessageUI.HideImmediate();

            RefreshLocalizedStaticText();
            GameFeelManager.Ensure(this);

            // Fade out the screen with a 1-second delay to ensure the scene has fully loaded.
            screenFader.gameObject.SetActive(true);
            screenFader.DOFade(0f, 1f)
                .SetDelay(1f)
                .OnComplete(() =>
                {
                    screenFader.gameObject.SetActive(false);
                });
        }

        private void Start()
        {
            RefreshJoystickVisibility();
            MobileControlsUI.Create(mobileControlsPrefab, UiRoot, joystick);
            ControlTutorialHints controlHints = null;
            if (controlHintsPrefab != null)
                controlHints = Instantiate(controlHintsPrefab, UiRoot, false);
            if (contextActionHintPrefab != null)
                Instantiate(contextActionHintPrefab, UiRoot, false)
                    .BindTutorial(controlHints);
            SubscribeToCoreResourceEvents();
            RefreshCoreResourceHud();
            IsInitialized = true;
        }

        private void Update()
        {
            RefreshJoystickVisibility();
        }

        private void RefreshJoystickVisibility()
        {
            if (joystick == null) return;
            bool visible = joystickRequestedActive && GameplayInput.UsesMobileControls;
            if (joystick.gameObject.activeSelf != visible)
                joystick.gameObject.SetActive(visible);
            // The floating joystick's hit area is a separate sibling of its visuals.
            if (joystick.DynamicMovementArea != null
                && joystick.DynamicMovementArea.gameObject.activeSelf != visible)
                joystick.DynamicMovementArea.gameObject.SetActive(visible);
        }

        void OnEnable()
        {
            if (minimapButton != null)
                minimapButton.onClick.AddListener(OpenMinimap);

            if (inventoryButton != null)
                inventoryButton.onClick.AddListener(OpenInventory);

            LocalizationManager.LanguageChanged += OnLanguageChanged;
            RefreshLocalizedStaticText();
            SubscribeToCoreResourceEvents();
        }

        void OnDisable()
        {
            if (minimapButton != null)
                minimapButton.onClick.RemoveListener(OpenMinimap);

            if (inventoryButton != null)
                inventoryButton.onClick.RemoveListener(OpenInventory);

            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            UnsubscribeFromCoreResourceEvents();
        }

        public IEnumerator FadeInScreen()
        {
            screenFader.gameObject.SetActive(true);
            yield return screenFader.DOFade(1f, 1f).WaitForCompletion();
        }

        /// <summary>
        /// Toggles the farming button's visibility and sets its click action based on the farm's state.
        /// Updates the button's icon to match the given farm state and assigns a click action that hides the button after invocation.
        /// </summary>
        /// <param name="farmState">The current state of the farm used to determine the button's icon.</param>
        /// <param name="farmingAction">The action to be invoked when the button is clicked.</param>
        public void ToggleFarmingButton(Farm.State farmState, System.Action farmingAction)
        {
            // Get the Image component from the first child of the farmingButton (assuming it contains the icon)
            var iconImage = farmingButton.transform.GetChild(0).GetComponent<Image>();

            // Set the icon of the farming button based on the current state of the farm
            iconImage.sprite = farmingIcons[(int)farmState];

            // Remove any existing listeners from the farming button's onClick event
            farmingButton.onClick.RemoveAllListeners();

            // Add a new listener to the farming button's onClick event that invokes the provided farmingAction
            // and then hides the button
            farmingButton.onClick.AddListener(() =>
            {
                farmingAction.Invoke();
                farmingButton.gameObject.SetActive(false);
            });

            // Make the farming button visible
            farmingButton.gameObject.SetActive(true);
        }

        /// <summary>
        /// Disables the farming button by hiding it from view.
        /// This method is used to hide the farming button when it's not needed or when the farm's state does not require it.
        /// </summary>
        public void DisableFarmingButton()
        {
            // Hide the farming button, making it inactive and not visible
            farmingButton.gameObject.SetActive(false);
        }

        /// <summary>
        /// Updates the display of item information in the UI based on the provided list of items.
        /// This method ensures that the number of item info displays matches the number of items.
        /// It handles the creation of new item info displays, the removal of excess ones, and the
        /// updating of existing item info displays with the latest data from the items list.
        /// </summary>
        /// <param name="items">The list of items whose information should be updated.</param>
        public void UpdateItemInfos(List<Item> items)
        {
            UpdatePlayerItemDisplay(items, currentPlayerSlotCount);
        }

        public void UpdateInventory(Inventory inventory)
        {
            if (inventory == null)
            {
                UpdatePlayerItemDisplay(emptyPlayerItems, currentPlayerSlotCount);
                return;
            }

            UpdatePlayerItemDisplay(inventory.Items, inventory.MaxSlots);
        }

        private void UpdatePlayerItemDisplay(List<Item> items, int slotCount)
        {
            currentPlayerItems = items ?? emptyPlayerItems;
            currentPlayerSlotCount = Mathf.Max(0, slotCount);

            RefreshCoreResourceHud();

            if (inventoryWindow != null)
                inventoryWindow.Refresh(currentPlayerItems, currentPlayerSlotCount);
        }

        public void OpenInventory()
        {
            if (inventoryWindow == null)
            {
                Debug.LogWarning("Inventory window is not assigned in UIManager.");
                return;
            }

            inventoryWindow.transform.SetAsLastSibling();
            inventoryWindow.Show(currentPlayerItems, currentPlayerSlotCount);
        }

        public void CloseInventory()
        {
            if (inventoryWindow != null)
                inventoryWindow.Hide();
        }

        public void ShowInventoryFullMessage()
        {
            ShowMessage(LocalizationManager.Tr("ui.toast.inventory_full", inventoryFullMessage));
        }

        public void ShowNotEnoughCoinsMessage()
        {
            ShowMessage(LocalizationManager.Tr("ui.toast.not_enough_coins", notEnoughCoinsMessage));
        }

        public void ShowNotEnoughResourcesMessage()
        {
            ShowMessage(LocalizationManager.Tr("ui.toast.not_enough_resources", notEnoughResourcesMessage));
        }

        public void ShowMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return;

            if (inventoryFullMessageUI != null)
            {
                inventoryFullMessageUI.Show(message);
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log(message);
#endif
        }

        public void ShowHarvestPopup(ItemData itemData, int amount, Vector3 worldPosition)
        {
            if (itemData == null || amount <= 0) return;

            GameFeelManager gameFeel = GameFeelManager.Ensure(this);
            PunchCoreResourceHud(itemData.ItemId, gameFeel);

            if (gameFeel != null
                && gameFeel.ShowWorldItemGain(itemData, amount, worldPosition))
            {
                return;
            }

            var popup = GetHarvestPopup();
            if (popup == null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log($"+{amount} {itemData.ItemId}");
#endif
                return;
            }

            popup.transform.SetAsLastSibling();
            popup.Show(itemData.Icon, amount, worldPosition, Camera.main);
        }

        private void PunchCoreResourceHud(
            string itemId,
            GameFeelManager gameFeel)
        {
            if (gameFeel == null || !CoreResourceCatalog.Contains(itemId))
                return;

            ItemInfo hudItem;
            switch (itemId)
            {
                case CoreResourceCatalog.Wood:
                    hudItem = woodHudItem;
                    break;

                case CoreResourceCatalog.Stone:
                    hudItem = stoneHudItem;
                    break;

                case CoreResourceCatalog.Plank:
                    hudItem = plankHudItem;
                    break;

                case CoreResourceCatalog.Brick:
                    hudItem = brickHudItem;
                    break;

                default:
                    return;
            }

            if (hudItem != null)
                gameFeel.PunchTarget(hudItem.transform as RectTransform);
        }

        private HarvestPopupUI GetHarvestPopup()
        {
            if (harvestPopupPrefab == null) return null;

            for (int i = harvestPopups.Count - 1; i >= 0; i--)
            {
                if (harvestPopups[i] == null)
                    harvestPopups.RemoveAt(i);
            }

            for (int i = 0; i < harvestPopups.Count; i++)
            {
                if (harvestPopups[i] != null && !harvestPopups[i].IsPlaying)
                    return harvestPopups[i];
            }

            if (harvestPopups.Count < Mathf.Max(1, maxHarvestPopups))
            {
                Transform parent = harvestPopupContainer != null
                    ? harvestPopupContainer
                    : UiRoot;
                var popup = Instantiate(harvestPopupPrefab, parent);
                harvestPopups.Add(popup);
                return popup;
            }

            var reusedPopup = harvestPopups[0];
            harvestPopups.RemoveAt(0);
            harvestPopups.Add(reusedPopup);
            reusedPopup.HideImmediate();
            return reusedPopup;
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshLocalizedStaticText();
        }

        private void RefreshLocalizedStaticText()
        {
            if (inventoryButtonText == null && inventoryButton != null)
                inventoryButtonText = inventoryButton.GetComponentInChildren<TMP_Text>(true);

            if (inventoryButtonText != null)
                inventoryButtonText.text = LocalizationManager.Tr("ui.inventory.title", "Inventory");

            Transform root = UiRoot;
            SetLocalizedHudLabel(root, "PlaytimeRewardButton/Text", "ui.hud.playtime", "Playtime");
            SetLocalizedHudLabel(root, "DailyQuestButton/Text", "ui.hud.quests", "Quests");
            SetLocalizedHudLabel(root, "DailyRewardButton/Text", "ui.hud.gift", "Gift");
            SetLocalizedHudLabel(root, "RewardTestPanel/Test Diamonds/Text", "ui.reward_test.diamonds", "+100 DIAMONDS");
        }

        private static void SetLocalizedHudLabel(Transform root, string path, string key, string fallback)
        {
            TMP_Text label = root != null ? root.Find(path)?.GetComponent<TMP_Text>() : null;
            if (label != null)
                label.text = LocalizationManager.Tr(key, fallback);
        }

        private void RefreshCoreResourceHud()
        {
            IslandManager islandManager = IslandManager.Instance;
            RefreshCoreResourceHudItem(
                woodHudItem,
                CoreResourceCatalog.Wood,
                islandManager);
            RefreshCoreResourceHudItem(
                stoneHudItem,
                CoreResourceCatalog.Stone,
                islandManager);
            RefreshCoreResourceHudItem(
                plankHudItem,
                CoreResourceCatalog.Plank,
                islandManager);
            RefreshCoreResourceHudItem(
                brickHudItem,
                CoreResourceCatalog.Brick,
                islandManager);
        }

        private static void RefreshCoreResourceHudItem(
            ItemInfo hudItem,
            string itemId,
            IslandManager islandManager)
        {
            if (hudItem == null) return;

            ItemData itemData = ItemDatabase.GetItemDataById(itemId);
            if (itemData == null) return;

            int amount = islandManager != null
                ? islandManager.GetCoreResourceAmount(itemId)
                : 0;

            hudItem.Init(itemData);
            hudItem.UpdateInfo(new Item(itemId, amount));
        }

        private void SubscribeToCoreResourceEvents()
        {
            IslandManager islandManager = IslandManager.Instance;
            if (islandManager == null
                || coreResourceEventSource == islandManager)
            {
                return;
            }

            UnsubscribeFromCoreResourceEvents();
            coreResourceEventSource = islandManager;
            coreResourceEventSource.OnCoreResourceChanged +=
                HandleCoreResourceChanged;
        }

        private void UnsubscribeFromCoreResourceEvents()
        {
            if (coreResourceEventSource == null) return;

            coreResourceEventSource.OnCoreResourceChanged -=
                HandleCoreResourceChanged;
            coreResourceEventSource = null;
        }

        private void HandleCoreResourceChanged(string _, int __)
        {
            RefreshCoreResourceHud();
        }

        private void OpenMinimap()
        {
            if (minimap != null)
                minimap.Show();
        }

        /// <summary>
        /// Temporarily hides the HUD and restores each element to the state it had before hiding.
        /// </summary>
        /// <param name="active">True to restore the HUD; false to hide it.</param>
        public void ToggleHUD(bool active)
        {
            if (active)
            {
                RestoreHudVisibility();
                return;
            }

            StoreHudVisibility();
            SetHudElementsActive(false);
        }

        private void StoreHudVisibility()
        {
            if (hasStoredHudVisibility)
                return;

            hudVisibilityBeforeHide.Clear();

            if (huds != null)
            {
                for (int i = 0; i < huds.Count; i++)
                    StoreHudElementVisibility(huds[i]);
            }

            StoreHudItemVisibility(woodHudItem);
            StoreHudItemVisibility(stoneHudItem);
            StoreHudItemVisibility(plankHudItem);
            StoreHudItemVisibility(brickHudItem);
            hasStoredHudVisibility = true;
        }

        private void StoreHudItemVisibility(ItemInfo hudItem)
        {
            if (hudItem != null)
                StoreHudElementVisibility(hudItem.gameObject);
        }

        private void StoreHudElementVisibility(GameObject hud)
        {
            if (hud != null && !hudVisibilityBeforeHide.ContainsKey(hud))
                hudVisibilityBeforeHide.Add(hud, hud.activeSelf);
        }

        private void RestoreHudVisibility()
        {
            if (!hasStoredHudVisibility)
                return;

            foreach (KeyValuePair<GameObject, bool> state in hudVisibilityBeforeHide)
            {
                if (state.Key != null)
                    state.Key.SetActive(state.Value);
            }

            hudVisibilityBeforeHide.Clear();
            hasStoredHudVisibility = false;
        }

        private void SetHudElementsActive(bool active)
        {
            if (huds != null)
            {
                for (int i = 0; i < huds.Count; i++)
                {
                    if (huds[i] != null)
                        huds[i].SetActive(active);
                }
            }

            SetHudItemActive(woodHudItem, active);
            SetHudItemActive(stoneHudItem, active);
            SetHudItemActive(plankHudItem, active);
            SetHudItemActive(brickHudItem, active);
        }

        private static void SetHudItemActive(ItemInfo hudItem, bool active)
        {
            if (hudItem != null)
                hudItem.gameObject.SetActive(active);
        }

        /// <summary>
        /// Resets the joystick input and sets its last position to zero.
        /// This method triggers the joystick's pointer up event to release any ongoing input
        /// and resets the last known joystick position to zero. This is useful for stopping
        /// joystick-based actions or clearing the joystick state when necessary.
        /// </summary>
        public void ReleaseJoystick()
        {
            // Trigger the joystick's pointer up event to release any ongoing input.
            joystick.ReleasePointer();

            // Reset the last known joystick position to zero.
            lastJoystickPosition = Vector3.zero;
        }

        /// <summary>
        /// Reads mouse shaking while LMB is held on Desktop, or joystick movement on Mobile.
        /// </summary>
        /// <returns>The intensity of the joystick shake as a float value.</returns>
        public float GetJoystickShakeIntensity()
        {
            if (!GameplayInput.UsesMobileControls)
                return Input.GetMouseButton(0) ? Mathf.Abs(Input.GetAxisRaw("Mouse X")) : 0f;

            // Get the current joystick position.
            Vector2 currentJoystickPosition = joystick.Value;

            // Calculate the distance between the current position and the last recorded position.
            float shakeIntensity = Vector2.Distance(currentJoystickPosition, lastJoystickPosition);

            // Update the last joystick position to the current position.
            lastJoystickPosition = currentJoystickPosition;

            return shakeIntensity;
        }

        /// <summary>
        /// Configures and toggles the activity button based on the provided icon and action.
        /// This method sets the activity button's visibility based on whether the provided
        /// <paramref name="activity"/> action is null. If an action is provided, the button is made visible,
        /// its icon is set, and a click listener is added to invoke the action when the button is pressed.
        /// If no action is provided, the button is hidden.
        /// </summary>
        /// <param name="icon">The sprite to display on the activity button.</param>
        /// <param name="activity">The action to invoke when the activity button is clicked. If null, the button is hidden.</param>
        public void ToggleActivityButton(Sprite icon, System.Action activity)
        {
            // Set the activity button's visibility based on whether the 'activity' action is null.
            activityButton.gameObject.SetActive(activity != null);

            // If no action is provided, exit the method.
            if (activity == null) return;

            // Set the button's icon to the provided sprite.
            activityButton.transform.GetChild(0).GetComponent<Image>().sprite = icon;

            // Remove any existing click listeners and add a new listener to invoke the provided action.
            activityButton.onClick.RemoveAllListeners();
            activityButton.onClick.AddListener(() =>
            {
                activity.Invoke();
            });
        }

        /// <summary>
        /// Sets the joystick's active state.
        /// This method enables or disables the joystick based on the provided <paramref name="active"/> parameter.
        /// When <paramref name="active"/> is true, the joystick is shown; otherwise, it is hidden.
        /// </summary>
        /// <param name="active">True to show the joystick; false to hide it.</param>
        public void SetActiveJoystick(bool active)
        {
            joystickRequestedActive = active;
            RefreshJoystickVisibility();
        }

        /// <summary>
        /// Instantiates and displays a full message UI element at the specified position.
        /// This method creates a <see cref="FullMessage"/> UI element from the prefab and sets its position
        /// in the canvas based on the provided <paramref name="displayPosition"/>. The new message is then
        /// initialized and set to be the first sibling in the canvas hierarchy to ensure it appears on top.
        /// </summary>
        /// <param name="displayPosition">The world position where the full message should be displayed.</param>
        /// <returns>The instantiated <see cref="FullMessage"/> component.</returns>
        public FullMessage DisplayFullMessage(Vector3 displayPosition)
        {
            // Instantiate the FullMessage prefab and set its parent to the canvas.
            var fullMessage = Instantiate(fullMessagePrefab, UiRoot);

            // Set the new FullMessage as the first sibling in the canvas hierarchy.
            fullMessage.transform.SetAsFirstSibling();

            // Initialize the FullMessage with the specified display position.
            fullMessage.Initialize(displayPosition);

            return fullMessage;
        }

        /// <summary>
        /// Instantiates and displays a product info UI element at a specific position relative to the animal.
        /// This method creates a <see cref="ProductInfo"/> UI element from the prefab and sets its position
        /// in the canvas relative to the <paramref name="animal"/> transform. The new product info is then
        /// initialized with the provided <paramref name="offset"/> and <paramref name="icon"/>. The product info
        /// element is set to be the first sibling in the canvas hierarchy to ensure it appears on top.
        /// </summary>
        /// <param name="animal">The transform of the animal to which the product info is related.</param>
        /// <param name="offset">The position offset from the animal's transform for the product info display.</param>
        /// <param name="icon">The sprite icon to display on the product info UI element.</param>
        /// <returns>The instantiated <see cref="ProductInfo"/> component.</returns>
        public ProductInfo DisplayProductInfo(Transform animal, Vector3 offset, Sprite icon)
        {
            // Instantiate the ProductInfo prefab and set its parent to the canvas.
            var productInfo = Instantiate(productInfoPrefab, UiRoot);

            // Set the new ProductInfo as the first sibling in the canvas hierarchy.
            productInfo.transform.SetAsFirstSibling();

            // Initialize the ProductInfo with the specified animal transform, offset, and icon.
            productInfo.Initialize(animal, offset, icon);

            return productInfo;
        }

        /// <summary>
        /// Instantiates and displays a merchant info UI element.
        /// This method creates a <see cref="MerchantInfo"/> UI element from the prefab and sets its position
        /// in the canvas based on the provided <paramref name="merchant"/>. The new merchant info is then
        /// initialized with the provided merchant data and set to be the first sibling in the canvas hierarchy
        /// to ensure it appears on top.
        /// </summary>
        /// <param name="merchant">The merchant data to initialize the merchant info UI element.</param>
        /// <returns>The instantiated <see cref="MerchantInfo"/> component.</returns>
        public MerchantInfo DisplayMerchantInfo(Merchant merchant)
        {
            // Instantiate the MerchantInfo prefab and set its parent to the canvas.
            var merchantInfo = Instantiate(merchantInfoPrefab, UiRoot);

            // Set the new MerchantInfo as the first sibling in the canvas hierarchy.
            merchantInfo.transform.SetAsFirstSibling();

            // Initialize the MerchantInfo with the specified merchant data.
            merchantInfo.Initialize(merchant);

            return merchantInfo;
        }

        public OrderBoardWindow DisplayOrderBoard(OrderBoard orderBoard, List<OrderBoardOrder> orders)
        {
            if (orderBoardWindow == null)
            {
                orderBoardWindow = GetComponentInChildren<OrderBoardWindow>(true);
            }

            if (orderBoardWindow == null)
            {
                Debug.LogWarning("Order board window is not assigned in UIManager and was not found in children.");
                return null;
            }

            orderBoardWindow.transform.SetAsLastSibling();
            orderBoardWindow.Show(orderBoard, orders);

            return orderBoardWindow;
        }
    }
}
