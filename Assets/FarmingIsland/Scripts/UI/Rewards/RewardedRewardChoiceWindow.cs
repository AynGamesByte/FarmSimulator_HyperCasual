using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// A single, reusable choice screen for rewards that may be doubled by a
    /// rewarded ad. The reward itself is only granted from the ad-reward
    /// callback, never from the ad-close callback.
    /// </summary>
    public sealed class RewardedRewardChoiceWindow : MonoBehaviour
    {
        private static readonly Color OverlayColor =
            new Color(0.035f, 0.04f, 0.055f, 0.76f);
        private static readonly Color PanelColor =
            new Color32(33, 31, 41, 255);
        private static readonly Color CollectColor =
            new Color32(52, 190, 80, 255);
        private static readonly Color VideoColor =
            new Color32(38, 167, 220, 255);
        private static readonly Color CloseColor =
            new Color32(190, 57, 51, 255);
        private static readonly Color DisabledColor =
            new Color32(86, 81, 95, 255);

        private static RewardedRewardChoiceWindow instance;

        private readonly StringBuilder rewardsBuilder =
            new StringBuilder(128);

        private TMP_Text titleText;
        private TMP_Text descriptionText;
        private TMP_Text rewardsText;
        private TMP_Text normalButtonText;
        private TMP_Text videoButtonText;
        private Button normalButton;
        private Button videoButton;
        private Button closeButton;
        private Image videoButtonImage;

        private string rewardTitle;
        private IReadOnlyList<RewardData> rewards;
        private string rewardTag;
        private Func<bool> normalClaim;
        private Func<bool> doubledClaim;
        private bool rewardedRequestInProgress;

        public static bool Show(
            string title,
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

            RewardedRewardChoiceWindow window = EnsureInstance();
            if (window == null)
                return false;

            window.rewardTitle = title;
            window.rewards = rewardList;
            window.rewardTag = string.IsNullOrWhiteSpace(tag)
                ? "reward_x2"
                : tag;
            window.normalClaim = onNormalClaim;
            window.doubledClaim = onDoubledClaim;
            window.rewardedRequestInProgress = false;
            window.gameObject.SetActive(true);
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

            GameObject root = new GameObject(
                nameof(RewardedRewardChoiceWindow),
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            root.transform.SetParent(canvas.transform, false);
            instance = root.AddComponent<RewardedRewardChoiceWindow>();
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
            BuildRuntimeUi();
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
            if (instance == this)
                instance = null;
        }

        private void HandleNormalClaim()
        {
            if (rewardedRequestInProgress)
                return;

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
            normalClaim = null;
            doubledClaim = null;
            gameObject.SetActive(false);
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private void Refresh()
        {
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

            if (rewardsText != null)
                rewardsText.text = GetRewardsText();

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
                    "ВИДЕО ×2");
            }

            bool canShowVideo = GamePushService.Instance != null
                && GamePushService.Instance.CanShowRewardedAd();
            if (normalButton != null)
                normalButton.interactable = !rewardedRequestInProgress;
            if (videoButton != null)
                videoButton.interactable = !rewardedRequestInProgress
                    && canShowVideo;
            if (closeButton != null)
                closeButton.interactable = !rewardedRequestInProgress;
            if (videoButtonImage != null)
            {
                videoButtonImage.color = !rewardedRequestInProgress
                        && canShowVideo
                    ? VideoColor
                    : DisabledColor;
            }
        }

        private string GetRewardsText()
        {
            rewardsBuilder.Clear();
            if (rewards == null)
            {
                return LocalizationManager.Tr(
                    "ui.status.no_reward",
                    "Нет награды");
            }

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardData reward = rewards[i];
                if (reward == null || !reward.IsValid)
                    continue;

                string text = RewardText.Format(reward);
                if (string.IsNullOrWhiteSpace(text))
                    continue;

                if (rewardsBuilder.Length > 0)
                    rewardsBuilder.AppendLine();
                rewardsBuilder.Append(text);
            }

            return rewardsBuilder.Length > 0
                ? rewardsBuilder.ToString()
                : LocalizationManager.Tr(
                    "ui.status.no_reward",
                    "Нет награды");
        }

        private void BuildRuntimeUi()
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
                PanelColor,
                new Vector2(720f, 560f));
            AddOutline(panel.gameObject, Color.black, new Vector2(2f, -2f));

            titleText = CreateText(
                "Title",
                panel,
                31f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 210f),
                new Vector2(560f, 46f));
            descriptionText = CreateText(
                "Description",
                panel,
                20f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                new Vector2(0f, 158f),
                new Vector2(600f, 36f));
            descriptionText.color = new Color(1f, 1f, 1f, 0.74f);
            rewardsText = CreateText(
                "Rewards",
                panel,
                28f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 52f),
                new Vector2(600f, 165f));

            normalButton = CreateButton(
                "CollectButton",
                panel,
                new Vector2(-178f, -178f),
                new Vector2(300f, 92f),
                CollectColor,
                out normalButtonText);
            normalButton.onClick.AddListener(HandleNormalClaim);

            videoButton = CreateButton(
                "VideoX2Button",
                panel,
                new Vector2(178f, -178f),
                new Vector2(300f, 92f),
                VideoColor,
                out videoButtonText);
            videoButtonImage = videoButton.GetComponent<Image>();
            videoButton.onClick.AddListener(HandleDoubledClaim);

            closeButton = CreateButton(
                "CloseButton",
                panel,
                new Vector2(315f, 218f),
                new Vector2(54f, 54f),
                CloseColor,
                out TMP_Text closeText);
            closeText.text = "×";
            closeText.fontSize = 34f;
            closeButton.onClick.AddListener(Hide);
        }

        private static RectTransform CreatePanel(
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
            return rect;
        }

        private static Button CreateButton(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            out TMP_Text label)
        {
            RectTransform rect = CreatePanel(
                objectName,
                parent,
                color,
                size);
            rect.anchoredPosition = position;
            AddOutline(rect.gameObject, new Color(0f, 0f, 0f, 0.45f), Vector2.one);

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

            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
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

        private static void AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }
    }
}
