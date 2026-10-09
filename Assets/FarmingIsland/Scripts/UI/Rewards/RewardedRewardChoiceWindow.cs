using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// A reusable choice screen for rewards that may be doubled by a rewarded
    /// ad. The screen is authored as a prefab; the runtime only fills its
    /// contents and never rebuilds a valid prefab layout.
    /// </summary>
    public sealed class RewardedRewardChoiceWindow : MonoBehaviour
    {
        private const string PrefabResourcePath =
            "UI/RewardedRewardChoiceWindow";
        private const string ResourceBundleIconPath =
            "UI/resource_bundle";

        private static readonly HashSet<string> BasicResourceItemIds =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Wood",
                "Plank",
                "Stone",
                "Brick"
            };

        private static readonly Color OverlayColor =
            new Color(0.03f, 0.02f, 0.06f, 0.55f);
        private static readonly Color CollectColor =
            new Color32(52, 190, 80, 255);
        private static readonly Color VideoColor =
            new Color32(38, 152, 224, 255);
        private static readonly Color DisabledColor =
            new Color32(86, 81, 95, 255);

        private static RewardedRewardChoiceWindow instance;
        private static Sprite resourceBundleIcon;

        [Header("Style")]
        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private Sprite videoAdSprite;
        [SerializeField] private Sprite closeSprite;
        [SerializeField] private Sprite rotatingPulseSprite;
        [SerializeField] private Sprite previewRewardSprite;

        [Header("UI")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text rewardsText;
        [SerializeField] private Image rewardAmountIcon;
        [SerializeField] private Button normalButton;
        [SerializeField] private TMP_Text normalButtonText;
        [SerializeField] private Image normalRewardIcon;
        [SerializeField] private TMP_Text normalAmountText;
        [SerializeField] private Button videoButton;
        [SerializeField] private Image videoButtonImage;
        [SerializeField] private TMP_Text videoButtonText;
        [SerializeField] private Image videoRewardIcon;
        [SerializeField] private TMP_Text videoAmountText;
        [SerializeField] private Image centerRewardIcon;
        [SerializeField] private Button closeButton;

        private Color neutralSurfaceColor = DisabledColor;
        private Func<string> rewardTitleProvider;
        private IReadOnlyList<RewardData> rewards;
        private string rewardTag;
        private Func<bool> normalClaim;
        private Func<bool> doubledClaim;
        private bool rewardedRequestInProgress;
        private bool listenersAdded;

        public static bool Show(
            Func<string> titleProvider,
            IReadOnlyList<RewardData> rewardList,
            string tag,
            Func<bool> onNormalClaim,
            Func<bool> onDoubledClaim)
        {
            if (rewardList == null
                || onNormalClaim == null
                || onDoubledClaim == null)
            {
                return false;
            }

            GamePushService service = GamePushService.Instance;
            if (service == null || !service.AreRewardedAdsAvailable())
                return false;

            RewardedRewardChoiceWindow window = EnsureInstance();
            if (window == null)
                return false;

            window.rewardTitleProvider = titleProvider;
            window.rewards = rewardList;
            window.rewardTag = string.IsNullOrWhiteSpace(tag)
                ? "reward_x2"
                : tag;
            window.normalClaim = onNormalClaim;
            window.doubledClaim = onDoubledClaim;
            window.rewardedRequestInProgress = false;
            WindowScaleAnimation.Show(window.gameObject, window.Hide);
            window.GetComponent<Image>().color = OverlayColor;
            window.transform.SetAsLastSibling();
            window.Refresh();
            return true;
        }

        private static RewardedRewardChoiceWindow EnsureInstance()
        {
            if (instance != null)
                return instance;

            Canvas canvas = UIManager.Instance != null
                ? UIManager.Instance.GetComponentInChildren<Canvas>(true)
                : FindFirstObjectByType<Canvas>(
                    FindObjectsInactive.Include);
            if (canvas == null)
            {
                Debug.LogWarning(
                    "Rewarded reward choice needs a UI Canvas.");
                return null;
            }

            GameObject prefab = Resources.Load<GameObject>(
                PrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogError(
                    $"Missing Resources prefab: {PrefabResourcePath}.");
                return null;
            }

            Transform parent =
                LandscapeCanvasAdapter.ResolveContentRoot(canvas);
            GameObject root = Instantiate(prefab, parent, false);
            root.name = nameof(RewardedRewardChoiceWindow);
            instance = root.GetComponent<RewardedRewardChoiceWindow>();

            if (instance == null)
            {
                Destroy(root);
                Debug.LogError(
                    "Rewarded reward choice prefab has no window component.");
                return null;
            }

            root.SetActive(false);
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            if (transform.Find("Panel") == null)
            {
                Debug.LogError(
                    "RewardedRewardChoiceWindow prefab layout is missing. Rebuild it in Edit Mode.",
                    this);
                enabled = false;
                return;
            }

            CacheUiReferences();
            Image divider = FindComponent<Image>(transform, "Panel/Divider");
            if (divider != null)
                neutralSurfaceColor = divider.color;
            AddListeners();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void OnDestroy()
        {
            RemoveListeners();

            if (instance == this)
                instance = null;
        }

        private void AddListeners()
        {
            if (listenersAdded)
                return;

            if (normalButton != null)
                normalButton.onClick.AddListener(HandleNormalClaim);
            if (videoButton != null)
                videoButton.onClick.AddListener(HandleDoubledClaim);
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);

            listenersAdded = true;
        }

        private void RemoveListeners()
        {
            if (!listenersAdded)
                return;

            if (normalButton != null)
                normalButton.onClick.RemoveListener(HandleNormalClaim);
            if (videoButton != null)
                videoButton.onClick.RemoveListener(HandleDoubledClaim);
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);

            listenersAdded = false;
        }

        private void HandleNormalClaim()
        {
            if (rewardedRequestInProgress)
                return;

            if (!RewardService.CanGrant(
                    rewards,
                    rewardMultiplier: 1,
                    showInventoryFullMessage: true))
            {
                return;
            }

            bool claimed = normalClaim != null && normalClaim();
            if (claimed)
                Hide();
        }

        private void HandleDoubledClaim()
        {
            if (rewardedRequestInProgress)
                return;

            if (!RewardService.CanGrant(
                    rewards,
                    rewardMultiplier: 2,
                    showInventoryFullMessage: true))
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

            rewardedRequestInProgress = true;
            Refresh();

            bool rewardReceived = false;
            bool started = gamePushService.TryShowRewarded(
                rewardTag,
                _ =>
                {
                    if (rewardReceived)
                        return;

                    rewardReceived = true;
                    bool claimed = doubledClaim != null && doubledClaim();
                    if (claimed)
                        Hide();
                },
                _ =>
                {
                    rewardedRequestInProgress = false;
                    if (gameObject.activeInHierarchy)
                        Refresh();
                });

            if (started)
                return;

            rewardedRequestInProgress = false;
            UIManager.Instance?.ShowMessage(
                LocalizationManager.Tr(
                    "ui.toast.rewarded_ad_unavailable",
                    "Реклама пока недоступна"));
            Refresh();
        }

        private void Hide()
        {
            rewardedRequestInProgress = false;
            rewardTitleProvider = null;
            normalClaim = null;
            doubledClaim = null;
            WindowScaleAnimation.Hide(gameObject);
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private void Refresh()
        {
            string rewardTitle = rewardTitleProvider?.Invoke();
            if (titleText != null)
            {
                titleText.text = string.IsNullOrWhiteSpace(rewardTitle)
                    ? LocalizationManager.Tr(
                        "ui.reward_choice.title",
                        "НАГРАДА ГОТОВА")
                    : rewardTitle.ToUpperInvariant();
            }

            if (descriptionText != null)
            {
                descriptionText.text = LocalizationManager.Tr(
                    "ui.reward_choice.description",
                    "Выберите, как забрать награду");
            }

            if (normalButtonText != null)
            {
                normalButtonText.text = LocalizationManager.Tr(
                    "ui.reward_choice.collect",
                    "ЗАБРАТЬ");
            }

            if (videoButtonText != null)
            {
                videoButtonText.text = LocalizationManager.Tr(
                    "ui.reward_choice.video_x2",
                    "БОНУС Х2");
            }

            GamePushService service = GamePushService.Instance;
            bool rewardedAvailable = service != null
                && service.AreRewardedAdsAvailable();
            bool canShowVideo = rewardedAvailable
                && service.CanShowRewardedAd();
            if (normalButton != null)
                normalButton.interactable = !rewardedRequestInProgress;
            if (videoButton != null)
            {
                videoButton.gameObject.SetActive(rewardedAvailable);
                videoButton.interactable = !rewardedRequestInProgress
                    && canShowVideo;
            }
            if (closeButton != null)
                closeButton.interactable = !rewardedRequestInProgress;
            if (videoButtonImage != null)
            {
                videoButtonImage.color = !rewardedRequestInProgress
                        && canShowVideo
                    ? VideoColor
                    : neutralSurfaceColor;
            }

            RefreshRewardIcons();
        }

        private void RefreshRewardIcons()
        {
            if (TryGetBasicResourceBundle(out int bundleAmount))
            {
                Sprite bundleIcon = GetResourceBundleIcon();
                SetRewardIcon(centerRewardIcon, bundleIcon);
                SetRewardIcon(rewardAmountIcon, bundleIcon);
                SetRewardIcon(normalRewardIcon, bundleIcon);
                SetRewardIcon(videoRewardIcon, bundleIcon);

                if (rewardsText != null)
                    rewardsText.text = "+" + bundleAmount.ToAbbreviatedString();

                if (normalAmountText != null)
                {
                    normalAmountText.text = bundleAmount
                        .ToAbbreviatedString();
                }

                if (videoAmountText != null)
                {
                    videoAmountText.text = GetMultipliedAmount(
                            bundleAmount,
                            2)
                        .ToAbbreviatedString();
                }

                return;
            }

            RewardData primaryReward = GetPrimaryReward();
            Sprite icon = GetRewardIcon(primaryReward);

            SetRewardIcon(centerRewardIcon, icon);
            SetRewardIcon(rewardAmountIcon, icon);
            SetRewardIcon(normalRewardIcon, icon);
            SetRewardIcon(videoRewardIcon, icon);

            if (rewardsText != null)
            {
                string amount = GetButtonAmount(primaryReward, 1);
                rewardsText.text = primaryReward == null
                    ? string.Empty
                    : "+" + (string.IsNullOrEmpty(amount) ? "1" : amount);
            }

            if (normalAmountText != null)
                normalAmountText.text = GetButtonAmount(primaryReward, 1);
            if (videoAmountText != null)
                videoAmountText.text = GetButtonAmount(primaryReward, 2);
        }

        /// <summary>
        /// The choice screen intentionally treats a reward containing all four
        /// core resources as one resource pack. Their individual amounts do
        /// not have to match: daily rewards, for example, can include more
        /// raw resources than processed ones. The largest contained amount is
        /// a compact, stable label for the pack; the actual list remains
        /// untouched and is later presented as four fly-to-HUD rewards.
        /// </summary>
        private bool TryGetBasicResourceBundle(out int amount)
        {
            amount = 0;
            if (rewards == null || rewards.Count == 0)
                return false;

            var amountsByItemId =
                new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < rewards.Count; i++)
            {
                RewardData reward = rewards[i];
                if (reward == null
                    || !reward.IsValid
                    || reward.Type != RewardType.Item
                    || reward.Item == null
                    || !BasicResourceItemIds.Contains(
                        reward.Item.ItemId))
                {
                    return false;
                }

                string itemId = reward.Item.ItemId;
                long total = reward.Amount;
                if (amountsByItemId.TryGetValue(
                        itemId,
                        out int existingAmount))
                {
                    total += existingAmount;
                }

                amountsByItemId[itemId] = total >= int.MaxValue
                    ? int.MaxValue
                    : (int)total;
            }

            if (amountsByItemId.Count != BasicResourceItemIds.Count)
                return false;

            foreach (string itemId in BasicResourceItemIds)
            {
                if (!amountsByItemId.TryGetValue(
                        itemId,
                        out int itemAmount)
                    || itemAmount <= 0)
                {
                    return false;
                }

                amount = Mathf.Max(amount, itemAmount);
            }

            return amount > 0;
        }

        private static Sprite GetResourceBundleIcon()
        {
            if (resourceBundleIcon != null)
                return resourceBundleIcon;

            resourceBundleIcon = Resources.Load<Sprite>(
                ResourceBundleIconPath);
            if (resourceBundleIcon != null)
                return resourceBundleIcon;

            Texture2D texture = Resources.Load<Texture2D>(
                ResourceBundleIconPath);
            if (texture == null)
                return null;

            resourceBundleIcon = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            resourceBundleIcon.name = "Resource Bundle Icon";
            return resourceBundleIcon;
        }

        private RewardData GetPrimaryReward()
        {
            if (rewards == null)
                return null;

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardData reward = rewards[i];
                if (reward != null && reward.IsValid)
                    return reward;
            }

            return null;
        }

        private static Sprite GetRewardIcon(RewardData reward)
        {
            if (reward == null)
                return null;

            RewardPresentationManager presentation =
                RewardPresentationManager.Instance;
            if (presentation != null)
                return presentation.GetConfiguredIconForReward(reward);

            if (reward.Type == RewardType.Item && reward.Item != null)
                return reward.Item.Icon;

            if (reward.Type == RewardType.CosmeticItem
                && CustomizationManager.Instance != null)
            {
                CustomizationItem item = CustomizationManager.Instance.GetItem(
                    reward.CosmeticItemId);
                return item != null ? item.icon : null;
            }

            return null;
        }

        private static void SetRewardIcon(Image image, Sprite sprite)
        {
            if (image == null)
                return;

            image.sprite = sprite;
            image.color = Color.white;
            image.enabled = sprite != null;
            image.preserveAspect = true;
        }

        private static string GetButtonAmount(
            RewardData reward,
            int multiplier)
        {
            if (reward == null)
                return string.Empty;

            switch (reward.Type)
            {
                case RewardType.Coins:
                case RewardType.Diamonds:
                case RewardType.Item:
                case RewardType.Experience:
                    return GetMultipliedAmount(reward.Amount, multiplier)
                        .ToAbbreviatedString();

                case RewardType.CosmeticItem:
                    return multiplier > 1 ? "x2" : string.Empty;

                default:
                    return string.Empty;
            }
        }

        private static int GetMultipliedAmount(int amount, int multiplier)
        {
            long total = (long)Mathf.Max(0, amount) * Mathf.Max(1, multiplier);
            return total >= int.MaxValue ? int.MaxValue : (int)total;
        }

        private void CacheUiReferences()
        {
            Transform panel = transform.Find("Panel");
            if (panel == null)
                return;

            titleText = FindComponent<TMP_Text>(panel, "Title");
            descriptionText = FindComponent<TMP_Text>(panel, "Description");
            rewardsText = FindComponent<TMP_Text>(panel, "Rewards");
            rewardAmountIcon = FindComponent<Image>(panel, "RewardAmountIcon");

            normalButton = FindComponent<Button>(panel, "CollectButton");
            normalButtonText = FindComponent<TMP_Text>(
                panel, "CollectButton/Label");
            normalRewardIcon = FindComponent<Image>(
                panel, "CollectButton/RewardIcon");
            normalAmountText = FindComponent<TMP_Text>(
                panel, "CollectButton/Amount");

            videoButton = FindComponent<Button>(panel, "VideoX2Button");
            videoButtonImage = videoButton != null
                ? videoButton.GetComponent<Image>()
                : null;
            videoButtonText = FindComponent<TMP_Text>(
                panel, "VideoX2Button/Label");
            videoRewardIcon = FindComponent<Image>(
                panel, "VideoX2Button/RewardIcon");
            videoAmountText = FindComponent<TMP_Text>(
                panel, "VideoX2Button/Amount");

            centerRewardIcon = FindComponent<Image>(panel, "RewardIcon");
            closeButton = FindComponent<Button>(panel, "CloseButton/CloseButton")
                ?? FindComponent<Button>(panel, "CloseButton");
        }

        private void BuildEditorLayout()
        {
            RectTransform root = transform as RectTransform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Image overlay = GetComponent<Image>();
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                new Color32(43, 39, 63, 255),
                new Vector2(1240f, 1340f));
            AddOutline(panel.gameObject, new Color(0f, 0f, 0f, 0.9f),
                new Vector2(4f, -4f));

            TMP_Text title = CreateText(
                "Title",
                panel,
                72f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 552f),
                new Vector2(960f, 100f));
            title.enableAutoSizing = true;
            title.fontSizeMin = 48f;
            title.fontSizeMax = 72f;
            TMP_Text description = CreateText(
                "Description",
                panel,
                38f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 456f),
                new Vector2(1040f, 76f));
            description.color = new Color(1f, 1f, 1f, 0.8f);
            description.enableAutoSizing = true;
            description.fontSizeMin = 28f;
            description.fontSizeMax = 38f;

            RectTransform rewardCard = CreatePanel(
                "RewardCard",
                panel,
                new Color32(69, 62, 85, 255),
                new Vector2(1100f, 710f));
            rewardCard.anchoredPosition = new Vector2(0f, 40f);

            Image rotatingPulse = CreateImage(
                "RotatingPulse",
                panel,
                new Vector2(0f, 145f),
                new Vector2(490f, 490f),
                rotatingPulseSprite);
            rotatingPulse.color = new Color(1f, 0.82f, 0.3f, 0.42f);
            UIFxSpinPulse rotatingEffect =
                rotatingPulse.gameObject.AddComponent<UIFxSpinPulse>();
            rotatingEffect.Configure(true, 28f, 0.08f, 1.8f, false);

            Image rewardIcon = CreateImage(
                "RewardIcon",
                panel,
                new Vector2(0f, 145f),
                new Vector2(270f, 270f),
                previewRewardSprite);
            UIFxSpinPulse rewardEffect =
                rewardIcon.gameObject.AddComponent<UIFxSpinPulse>();
            rewardEffect.Configure(false, 0f, 0.06f, 2f, false);

            CreateImage(
                "RewardAmountIcon",
                panel,
                new Vector2(-115f, -208f),
                new Vector2(90f, 90f),
                previewRewardSprite);
            TMP_Text rewardText = CreateText(
                "Rewards",
                panel,
                58f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(85f, -208f),
                new Vector2(420f, 150f));
            rewardText.color = new Color32(255, 189, 94, 255);
            rewardText.enableAutoSizing = true;
            rewardText.fontSizeMin = 30f;
            rewardText.fontSizeMax = 58f;

            RectTransform divider = CreatePanel(
                "Divider",
                panel,
                new Color32(125, 108, 143, 255),
                new Vector2(1030f, 4f));
            divider.anchoredPosition = new Vector2(0f, -353f);

            Button collect = CreateButton(
                "CollectButton",
                panel,
                new Vector2(-265f, -505f),
                new Vector2(500f, 190f),
                CollectColor,
                out TMP_Text collectLabel);
            SetRect(collectLabel.rectTransform, new Vector2(0f, 47f),
                new Vector2(450f, 68f));
            collectLabel.fontSize = 44f;
            collectLabel.enableAutoSizing = true;
            collectLabel.fontSizeMin = 30f;
            collectLabel.fontSizeMax = 44f;
            CreateImage(
                "RewardIcon",
                collect.GetComponent<RectTransform>(),
                new Vector2(-65f, -50f),
                new Vector2(68f, 68f),
                previewRewardSprite);
            TMP_Text collectAmount = CreateText(
                "Amount",
                collect.GetComponent<RectTransform>(),
                56f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(60f, -50f),
                new Vector2(250f, 80f));

            Button video = CreateButton(
                "VideoX2Button",
                panel,
                new Vector2(265f, -505f),
                new Vector2(500f, 190f),
                VideoColor,
                out TMP_Text videoLabel);
            SetRect(videoLabel.rectTransform, new Vector2(35f, 47f),
                new Vector2(400f, 68f));
            videoLabel.fontSize = 42f;
            videoLabel.enableAutoSizing = true;
            videoLabel.fontSizeMin = 28f;
            videoLabel.fontSizeMax = 42f;
            CreateImage(
                "VideoIcon",
                video.GetComponent<RectTransform>(),
                new Vector2(-190f, 47f),
                new Vector2(56f, 56f),
                videoAdSprite);
            CreateImage(
                "RewardIcon",
                video.GetComponent<RectTransform>(),
                new Vector2(-65f, -50f),
                new Vector2(68f, 68f),
                previewRewardSprite);
            TMP_Text videoAmount = CreateText(
                "Amount",
                video.GetComponent<RectTransform>(),
                56f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(60f, -50f),
                new Vector2(250f, 80f));

            Button close = CreateButton(
                "CloseButton",
                panel,
                new Vector2(548f, 565f),
                new Vector2(132f, 132f),
                new Color32(190, 57, 51, 255),
                out TMP_Text closeLabel);
            if (closeSprite != null)
            {
                closeLabel.gameObject.SetActive(false);
                CreateImage(
                    "Icon",
                    close.GetComponent<RectTransform>(),
                    Vector2.zero,
                    new Vector2(92f, 92f),
                    closeSprite);
            }
            else
            {
                closeLabel.text = "\u00d7";
                closeLabel.fontSize = 88f;
            }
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
            SetRect(rect, Vector2.zero, size);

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
            out TMP_Text label)
        {
            RectTransform rect = CreatePanel(objectName, parent, color, size);
            rect.anchoredPosition = position;
            AddOutline(rect.gameObject, new Color(0f, 0f, 0f, 0.45f),
                Vector2.one);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };

            label = CreateText(
                "Label",
                rect,
                23f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                size - new Vector2(20f, 12f));
            return button;
        }

        private static Image CreateImage(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            Sprite sprite = null)
        {
            GameObject imageObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            imageObject.transform.SetParent(parent, false);

            Image image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            SetRect(image.rectTransform, position, size);
            return image;
        }

        private static TMP_Text CreateText(
            string objectName,
            RectTransform parent,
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
            text.font = ResolveFont();
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            text.outlineWidth = 0.12f;
            text.outlineColor = new Color(0f, 0f, 0f, 0.68f);
            SetRect(text.rectTransform, position, size);
            return text;
        }

        private static TMP_FontAsset ResolveFont()
        {
            if (LocalizationManager.Instance != null)
            {
                TMP_FontAsset localizedFont =
                    LocalizationManager.Instance.GetCurrentTmpFont();
                if (localizedFont != null)
                    return localizedFont;
            }

            TMP_Text existingText = UIManager.Instance != null
                ? UIManager.Instance.GetComponentInChildren<TMP_Text>(true)
                : null;
            return existingText != null && existingText.font != null
                ? existingText.font
                : TMP_Settings.defaultFontAsset;
        }

        private static T FindComponent<T>(Transform parent, string path)
            where T : Component
        {
            Transform child = parent != null ? parent.Find(path) : null;
            return child != null ? child.GetComponent<T>() : null;
        }

        private static void SetRect(
            RectTransform rect,
            Vector2 position,
            Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
        }

#if UNITY_EDITOR
        public void SetStyleSprites(
            Sprite rounded,
            Sprite videoAd,
            Sprite close,
            Sprite pulse,
            Sprite rewardPreview)
        {
            roundedSprite = rounded;
            videoAdSprite = videoAd;
            closeSprite = close;
            rotatingPulseSprite = pulse;
            previewRewardSprite = rewardPreview;
        }

        [ContextMenu("Rebuild Rewarded Reward Choice Layout")]
        public void RebuildEditorLayout()
        {
            ClearChildren(true);
            BuildEditorLayout();
            CacheUiReferences();
        }

        private void ClearChildren(bool immediate)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (immediate)
                    DestroyImmediate(child);
                else
                    Destroy(child);
            }
        }
#endif
    }
}
