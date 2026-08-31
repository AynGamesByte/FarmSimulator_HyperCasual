using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class RewardHubWindow : MonoBehaviour
    {
        private static readonly Color OverlayColor =
            new Color(0.035f, 0.04f, 0.055f, 0.58f);
        private static readonly Color PanelColor =
            new Color32(33, 31, 41, 254);
        private static readonly Color CardColor =
            new Color32(51, 46, 59, 255);
        private static readonly Color BorderColor =
            new Color32(74, 69, 82, 255);
        private static readonly Color DarkColor =
            new Color32(22, 20, 28, 255);
        private static readonly Color SelectedTabColor =
            new Color32(74, 69, 82, 255);
        private static readonly Color OrangeColor =
            new Color32(241, 143, 25, 255);
        private static readonly Color GreenColor =
            new Color32(52, 190, 80, 255);
        private static readonly Color CloseColor =
            new Color32(190, 57, 51, 255);
        private static readonly Color OutlineColor =
            new Color(0f, 0f, 0f, 0.78f);

        [Header("Managers")]
        [SerializeField] private PlaytimeRewardManager playtimeRewardManager;
        [SerializeField] private DailyLoginManager dailyLoginManager;
        [SerializeField] private DailyQuestManager dailyQuestManager;

        [Header("Window")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private Button closeButton;
        [SerializeField] private RewardHubTab defaultTab = RewardHubTab.Playtime;

        [Header("Panels")]
        [SerializeField] private PlaytimeRewardWindow playtimePanel;
        [SerializeField] private DailyLoginWindow dailyPanel;
        [SerializeField] private DailyQuestWindow questsPanel;

        [Header("Tabs")]
        [SerializeField] private RewardHubTabButton playtimeTabButton;
        [SerializeField] private RewardHubTabButton dailyTabButton;
        [SerializeField] private RewardHubTabButton questsTabButton;

        [Header("Style")]
        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private Sprite giftSprite;
        [SerializeField] private Sprite[] giftVariants;
        [SerializeField] private Sprite lockSprite;
        [SerializeField] private Sprite checkmarkSprite;
        [SerializeField] private Sprite closeSprite;
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite diamondSprite;

        private RewardHubTab currentTab;
        private TMP_FontAsset font;
        private Sprite[] cachedGiftVariants;
        private bool openRequested;

        private void Awake()
        {
            EnsureCurrentLayout();
            CacheUiReferences();

            AddButtonListener(closeButton, Hide);
            AddButtonListener(
                playtimeTabButton != null ? playtimeTabButton.Button : null,
                ShowPlaytime);
            AddButtonListener(
                dailyTabButton != null ? dailyTabButton.Button : null,
                ShowDaily);
            AddButtonListener(
                questsTabButton != null ? questsTabButton.Button : null,
                ShowQuests);

            RefreshTabLabels();
        }

        private void Start()
        {
            EnsureManagers();
            Subscribe();
            RefreshNotifications();

            if (openRequested)
                SelectTab(currentTab);
            else
            {
                SelectTab(defaultTab);
                Hide();
            }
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
            RemoveButtonListener(closeButton, Hide);
            RemoveButtonListener(
                playtimeTabButton != null ? playtimeTabButton.Button : null,
                ShowPlaytime);
            RemoveButtonListener(
                dailyTabButton != null ? dailyTabButton.Button : null,
                ShowDaily);
            RemoveButtonListener(
                questsTabButton != null ? questsTabButton.Button : null,
                ShowQuests);
            Unsubscribe();
        }

        public void Show()
        {
            Show(defaultTab);
        }

        public void Show(RewardHubTab tab)
        {
            openRequested = true;
            currentTab = tab;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            EnsureManagers();
            SelectTab(tab);
            RefreshNotifications();
            RefreshTitle();
        }

        public void ShowPlaytime()
        {
            Show(RewardHubTab.Playtime);
        }

        public void ShowDaily()
        {
            Show(RewardHubTab.Daily);
        }

        public void ShowQuests()
        {
            Show(RewardHubTab.Quests);
        }

        public void Hide()
        {
            openRequested = false;
            gameObject.SetActive(false);
        }

        private void SelectTab(RewardHubTab tab)
        {
            currentTab = tab;
            HidePanels();

            switch (currentTab)
            {
                case RewardHubTab.Playtime:
                    if (playtimePanel != null)
                        playtimePanel.Show();
                    break;

                case RewardHubTab.Daily:
                    if (dailyPanel != null)
                        dailyPanel.Show();
                    break;

                case RewardHubTab.Quests:
                    if (questsPanel != null)
                        questsPanel.Show();
                    break;
            }

            RefreshTabSelection();
            RefreshTitle();
            RefreshSubtitle();
        }

        private void HidePanels()
        {
            if (playtimePanel != null)
                playtimePanel.Hide();
            if (dailyPanel != null)
                dailyPanel.Hide();
            if (questsPanel != null)
                questsPanel.Hide();
        }

        private void RefreshTabSelection()
        {
            if (playtimeTabButton != null)
                playtimeTabButton.SetSelected(
                    currentTab == RewardHubTab.Playtime);

            if (dailyTabButton != null)
                dailyTabButton.SetSelected(
                    currentTab == RewardHubTab.Daily);

            if (questsTabButton != null)
                questsTabButton.SetSelected(
                    currentTab == RewardHubTab.Quests);
        }

        private void RefreshNotifications()
        {
            if (playtimeTabButton != null)
            {
                playtimeTabButton.SetNotification(
                    playtimeRewardManager != null
                    && playtimeRewardManager.CanClaimNext);
            }

            if (dailyTabButton != null)
            {
                dailyTabButton.SetNotification(
                    dailyLoginManager != null
                    && dailyLoginManager.CanClaimToday);
            }

            if (questsTabButton != null)
                questsTabButton.SetNotification(HasClaimableDailyQuestReward());
        }

        private bool HasClaimableDailyQuestReward()
        {
            if (dailyQuestManager == null || !dailyQuestManager.IsInitialized)
                return false;

            if (dailyQuestManager.CanClaimCompletionReward)
                return true;

            for (int i = 0; i < dailyQuestManager.ActiveQuestCount; i++)
            {
                if (dailyQuestManager.CanClaimQuestReward(i))
                    return true;
            }

            return false;
        }

        private void RefreshTitle()
        {
            if (titleText == null)
                return;

            titleText.text = currentTab == RewardHubTab.Quests
                ? LocalizedFallback(
                    "ui.daily_quests.title",
                    "\u0415\u0436\u0435\u0434\u043d\u0435\u0432\u043d\u044b\u0435 \u0437\u0430\u0434\u0430\u043d\u0438\u044f",
                    "Daily quests").ToUpperInvariant()
                : LocalizedFallback(
                    "ui.rewards_hub.title",
                    "\u041d\u0430\u0433\u0440\u0430\u0434\u044b",
                    "Rewards").ToUpperInvariant();
        }

        private void RefreshSubtitle()
        {
            if (subtitleText == null)
                return;

            switch (currentTab)
            {
                case RewardHubTab.Daily:
                    subtitleText.text = LocalizedFallback(
                        "ui.rewards_hub.subtitle_daily",
                        "\u0415\u0436\u0435\u0434\u043d\u0435\u0432\u043d\u044b\u0439 \u0432\u0445\u043e\u0434",
                        "Daily login");
                    break;

                case RewardHubTab.Quests:
                    subtitleText.text = LocalizedFallback(
                        "ui.rewards_hub.subtitle_quests",
                        "\u0412\u044b\u043f\u043e\u043b\u043d\u0438 \u0437\u0430\u0434\u0430\u043d\u0438\u044f \u0438 \u0437\u0430\u0431\u0435\u0440\u0438 \u043d\u0430\u0433\u0440\u0430\u0434\u044b",
                        "Complete tasks and claim rewards");
                    break;

                default:
                    subtitleText.text = LocalizedFallback(
                        "ui.rewards_hub.subtitle_playtime",
                        "\u0418\u0433\u0440\u0430\u0439 \u0438 \u043f\u043e\u043b\u0443\u0447\u0430\u0439 \u043f\u043e\u0434\u0430\u0440\u043a\u0438",
                        "Play and earn gifts");
                    break;
            }
        }

        private void RefreshTabLabels()
        {
            if (playtimeTabButton != null)
            {
                playtimeTabButton.SetLabel(
                    LocalizationManager.Tr(
                            "ui.rewards_hub.tab_playtime",
                            "PLAYTIME")
                        .ToUpperInvariant());
            }

            if (dailyTabButton != null)
            {
                dailyTabButton.SetLabel(
                    LocalizationManager.Tr(
                            "ui.rewards_hub.tab_daily",
                            "DAILY")
                        .ToUpperInvariant());
            }

            if (questsTabButton != null)
            {
                questsTabButton.SetLabel(
                    LocalizationManager.Tr(
                            "ui.rewards_hub.tab_quests",
                            "QUESTS")
                        .ToUpperInvariant());
            }
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshTabLabels();
            RefreshTitle();
            RefreshSubtitle();
        }

        private static string LocalizedFallback(
            string key,
            string russian,
            string english)
        {
            return LocalizationManager.Tr(
                key,
                LocalizationManager.CurrentLanguage == GameLanguage.Russian
                    ? russian
                    : english);
        }

        private void EnsureManagers()
        {
            if (playtimeRewardManager == null)
                playtimeRewardManager = FindFirstObjectByType<PlaytimeRewardManager>();

            if (dailyLoginManager == null)
                dailyLoginManager = FindFirstObjectByType<DailyLoginManager>();

            if (dailyQuestManager == null)
                dailyQuestManager = FindFirstObjectByType<DailyQuestManager>();
        }

        private void Subscribe()
        {
            if (playtimeRewardManager != null)
                playtimeRewardManager.OnStateChanged += RefreshNotifications;

            if (dailyLoginManager != null)
                dailyLoginManager.OnStateChanged += RefreshNotifications;

            if (dailyQuestManager != null)
                dailyQuestManager.OnStateChanged += RefreshNotifications;
        }

        private void Unsubscribe()
        {
            if (playtimeRewardManager != null)
                playtimeRewardManager.OnStateChanged -= RefreshNotifications;

            if (dailyLoginManager != null)
                dailyLoginManager.OnStateChanged -= RefreshNotifications;

            if (dailyQuestManager != null)
                dailyQuestManager.OnStateChanged -= RefreshNotifications;
        }

        private void EnsureCurrentLayout()
        {
            Transform panel = transform.Find("Panel");
            bool current = panel != null
                && panel.Find("LayoutV7") != null
                && panel.Find("Header/Title") != null
                && panel.Find("Tabs/PlaytimeTab") != null
                && transform.childCount == 1;
            if (current)
                return;

            ClearChildren(!Application.isPlaying);
            BuildRuntimeUi();
        }

        private void CacheUiReferences()
        {
            Transform panel = transform.Find("Panel");
            if (panel == null)
                return;

            font = ResolveFont();
            titleText = FindComponent<TextMeshProUGUI>(panel, "Header/Title");
            subtitleText = FindComponent<TextMeshProUGUI>(panel, "Header/Subtitle");
            closeButton = FindComponent<Button>(panel, "Header/CloseButton");
            playtimePanel = FindComponent<PlaytimeRewardWindow>(
                panel,
                "Content/PlaytimePanel");
            dailyPanel = FindComponent<DailyLoginWindow>(
                panel,
                "Content/DailyPanel");
            questsPanel = FindComponent<DailyQuestWindow>(
                panel,
                "Content/QuestsPanel");
            playtimeTabButton = FindComponent<RewardHubTabButton>(
                panel,
                "Tabs/PlaytimeTab");
            dailyTabButton = FindComponent<RewardHubTabButton>(
                panel,
                "Tabs/DailyTab");
            questsTabButton = FindComponent<RewardHubTabButton>(
                panel,
                "Tabs/QuestsTab");

            ApplyGiftVariantsToExistingSlots(playtimePanel, 0);
            ApplyGiftVariantsToExistingSlots(dailyPanel, 2);
        }

        private void BuildRuntimeUi()
        {
            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.localScale = Vector3.one;

            if (GetComponent<CanvasRenderer>() == null)
                gameObject.AddComponent<CanvasRenderer>();

            Image overlay = GetComponent<Image>();
            if (overlay == null)
                overlay = gameObject.AddComponent<Image>();
            overlay.sprite = null;
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            font = ResolveFont();

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                PanelColor,
                new Vector2(1150f, 1460f));
            AddOutline(panel.gameObject, OutlineColor, new Vector2(4f, -4f));

            RectTransform marker = new GameObject(
                "LayoutV7",
                    typeof(RectTransform))
                .GetComponent<RectTransform>();
            marker.SetParent(panel, false);

            CreateHeader(panel);

            RectTransform content = new GameObject(
                    "Content",
                    typeof(RectTransform))
                .GetComponent<RectTransform>();
            content.SetParent(panel, false);
            SetRect(content, new Vector2(0f, -18f), new Vector2(1060f, 1035f));

            BuildPlaytimePanel(content);
            BuildDailyPanel(content);
            BuildQuestsPanel(content);
            BuildTabs(panel);
        }

        private void CreateHeader(RectTransform panel)
        {
            RectTransform header = new GameObject(
                    "Header",
                    typeof(RectTransform))
                .GetComponent<RectTransform>();
            header.SetParent(panel, false);
            SetRect(header, new Vector2(0f, 608f), new Vector2(1080f, 190f));

            titleText = CreateText(
                "Title",
                header,
                "\u041d\u0410\u0413\u0420\u0410\u0414\u042b",
                62f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(-18f, 38f),
                new Vector2(880f, 84f));

            closeButton = CreateIconButton(
                "CloseButton",
                header,
                new Vector2(490f, 39f),
                new Vector2(92f, 92f),
                CloseColor,
                closeSprite,
                new Vector2(52f, 52f));

            subtitleText = CreateText(
                "Subtitle",
                header,
                "",
                35f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(-18f, -50f),
                new Vector2(960f, 54f));
            subtitleText.color = new Color32(229, 226, 234, 255);
        }

        private void BuildPlaytimePanel(RectTransform parent)
        {
            RectTransform panelRect = new GameObject(
                    "PlaytimePanel",
                    typeof(RectTransform),
                    typeof(PlaytimeRewardWindow))
                .GetComponent<RectTransform>();
            panelRect.SetParent(parent, false);
            Stretch(panelRect, Vector2.zero);

            RectTransform slotsRoot = CreateGridScrollView(
                panelRect,
                "RewardGrid",
                out TextMeshProUGUI emptyText);
            PlaytimeRewardSlotUI[] staticSlots =
                new PlaytimeRewardSlotUI[12];
            for (int i = 0; i < staticSlots.Length; i++)
                staticSlots[i] = CreatePlaytimeSlot(slotsRoot, i);

            playtimePanel = panelRect.GetComponent<PlaytimeRewardWindow>();
            playtimePanel.SetUiReferences(
                playtimeRewardManager,
                slotsRoot,
                staticSlots,
                emptyText);
            panelRect.gameObject.SetActive(true);
        }

        private void BuildDailyPanel(RectTransform parent)
        {
            RectTransform panelRect = new GameObject(
                    "DailyPanel",
                    typeof(RectTransform),
                    typeof(DailyLoginWindow))
                .GetComponent<RectTransform>();
            panelRect.SetParent(parent, false);
            Stretch(panelRect, Vector2.zero);

            RectTransform slotsRoot = CreateGridScrollView(
                panelRect,
                "DailyGrid",
                out TextMeshProUGUI emptyText);
            DailyLoginRewardSlotUI[] staticSlots =
                new DailyLoginRewardSlotUI[9];
            for (int i = 0; i < staticSlots.Length; i++)
                staticSlots[i] = CreateDailySlot(slotsRoot, i);

            dailyPanel = panelRect.GetComponent<DailyLoginWindow>();
            dailyPanel.SetUiReferences(
                dailyLoginManager,
                slotsRoot,
                staticSlots,
                emptyText);
            panelRect.gameObject.SetActive(false);
        }

        private void BuildQuestsPanel(RectTransform parent)
        {
            RectTransform panelRect = new GameObject(
                    "QuestsPanel",
                    typeof(RectTransform),
                    typeof(DailyQuestWindow))
                .GetComponent<RectTransform>();
            panelRect.SetParent(parent, false);
            Stretch(panelRect, Vector2.zero);

            DailyQuestSlotUI[] slots = new DailyQuestSlotUI[4];
            float[] yPositions = { 420f, 230f, 40f, -150f };
            for (int i = 0; i < slots.Length; i++)
                slots[i] = CreateQuestSlot(panelRect, i, yPositions[i]);

            RectTransform completion = CreatePanel(
                "CompletionReward",
                panelRect,
                CardColor,
                new Vector2(1040f, 235f));
            completion.anchoredPosition = new Vector2(0f, -390f);
            AddOutline(completion.gameObject, BorderColor, Vector2.one);

            Image completionIcon = CreateImage(
                "CompletionRewardIcon",
                completion,
                new Vector2(-450f, -2f),
                new Vector2(110f, 110f),
                giftSprite);

            TextMeshProUGUI completionText = CreateText(
                "Title",
                completion,
                "",
                29f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(-95f, 52f),
                new Vector2(520f, 42f));

            Image[] dayIndicators = new Image[3];
            float[] dayX = { -225f, -125f, -25f };
            for (int i = 0; i < dayIndicators.Length; i++)
            {
                if (i > 0)
                {
                    RectTransform connector = CreatePanel(
                        $"Connector{i}",
                        completion,
                        DarkColor,
                        new Vector2(46f, 8f));
                    connector.anchoredPosition = new Vector2(dayX[i] - 50f, -34f);
                }

                RectTransform day = CreatePanel(
                    $"Day{i + 1}",
                    completion,
                    BorderColor,
                    new Vector2(58f, 58f));
                day.anchoredPosition = new Vector2(dayX[i], -34f);
                AddOutline(day.gameObject, DarkColor, Vector2.one);
                dayIndicators[i] = day.GetComponent<Image>();
                CreateText(
                    "Number",
                    day,
                    (i + 1).ToString(),
                    25f,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center,
                    Vector2.zero,
                    new Vector2(54f, 48f));
            }

            TextMeshProUGUI completionProgress = CreateText(
                "Progress",
                completion,
                "0/3",
                27f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(82f, -34f),
                new Vector2(90f, 48f));

            Button completionButton = CreateTextButton(
                "ClaimButton",
                completion,
                new Vector2(380f, -8f),
                new Vector2(265f, 116f),
                new Color32(91, 87, 101, 255),
                "",
                22f,
                out TextMeshProUGUI completionButtonText);

            questsPanel = panelRect.GetComponent<DailyQuestWindow>();
            questsPanel.SetUiReferences(
                dailyQuestManager,
                slots,
                completionText,
                completionIcon,
                completionButton,
                completionProgress,
                completionButtonText,
                completionButton.targetGraphic as Image,
                dayIndicators);
            panelRect.gameObject.SetActive(false);
        }

        private void BuildTabs(RectTransform panel)
        {
            RectTransform tabs = new GameObject(
                    "Tabs",
                    typeof(RectTransform))
                .GetComponent<RectTransform>();
            tabs.SetParent(panel, false);
            SetRect(tabs, new Vector2(0f, -665f), new Vector2(1070f, 108f));

            playtimeTabButton = CreateTab(
                "PlaytimeTab",
                tabs,
                new Vector2(-355f, 0f),
                "\u0412\u0420\u0415\u041c\u042f");
            dailyTabButton = CreateTab(
                "DailyTab",
                tabs,
                Vector2.zero,
                "\u0414\u0415\u041d\u042c");
            questsTabButton = CreateTab(
                "QuestsTab",
                tabs,
                new Vector2(355f, 0f),
                "\u0417\u0410\u0414\u0410\u041d\u0418\u042f");
        }

        private RewardHubTabButton CreateTab(
            string objectName,
            RectTransform parent,
            Vector2 position,
            string label)
        {
            Button button = CreateTextButton(
                objectName,
                parent,
                position,
                new Vector2(340f, 104f),
                DarkColor,
                label,
                31f,
                out TextMeshProUGUI labelText);

            RectTransform dotRect = CreatePanel(
                "Notification",
                button.GetComponent<RectTransform>(),
                new Color32(235, 48, 48, 255),
                new Vector2(22f, 22f));
            dotRect.anchoredPosition = new Vector2(147f, 39f);
            dotRect.gameObject.SetActive(false);

            RewardHubTabButton tab =
                button.gameObject.AddComponent<RewardHubTabButton>();
            tab.SetUiReferences(
                button,
                labelText,
                button.targetGraphic as Image,
                dotRect.gameObject,
                SelectedTabColor,
                DarkColor);
            return tab;
        }

        private RectTransform CreateGridScrollView(
            RectTransform parent,
            string objectName,
            out TextMeshProUGUI emptyText)
        {
            RectTransform scrollRoot = new GameObject(
                    objectName,
                    typeof(RectTransform),
                    typeof(ScrollRect))
                .GetComponent<RectTransform>();
            scrollRoot.SetParent(parent, false);
            Stretch(scrollRoot, Vector2.zero);

            RectTransform viewport = CreatePanel(
                "Viewport",
                scrollRoot,
                new Color(0f, 0f, 0f, 0f),
                new Vector2(1025f, 1035f));
            viewport.anchoredPosition = new Vector2(-12f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.GetComponent<Image>().raycastTarget = true;

            RectTransform content = new GameObject(
                    "Content",
                    typeof(RectTransform),
                    typeof(GridLayoutGroup),
                    typeof(ContentSizeFitter))
                .GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(8, 8, 8, 12);
            grid.cellSize = new Vector2(320f, 300f);
            grid.spacing = new Vector2(16f, 18f);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform scrollbarRect = CreatePanel(
                "Scrollbar",
                scrollRoot,
                BorderColor,
                new Vector2(14f, 1015f));
            scrollbarRect.anchoredPosition = new Vector2(521f, 0f);

            RectTransform slidingArea = new GameObject(
                    "SlidingArea",
                    typeof(RectTransform))
                .GetComponent<RectTransform>();
            slidingArea.SetParent(scrollbarRect, false);
            Stretch(slidingArea, new Vector2(2f, 2f));

            RectTransform handle = CreatePanel(
                "Handle",
                slidingArea,
                OrangeColor,
                Vector2.zero);
            Stretch(handle, Vector2.zero);

            Scrollbar scrollbar =
                scrollbarRect.gameObject.AddComponent<Scrollbar>();
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scrollbar.handleRect = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };

            ScrollRect scrollRect = scrollRoot.GetComponent<ScrollRect>();
            scrollRect.content = content;
            scrollRect.viewport = viewport;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;
            scrollRect.scrollSensitivity = 45f;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.AutoHide;

            emptyText = CreateText(
                "EmptyText",
                viewport,
                "",
                34f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(850f, 120f));
            emptyText.transform.SetAsLastSibling();
            return content;
        }

        private PlaytimeRewardSlotUI CreatePlaytimeSlot(
            RectTransform parent,
            int index)
        {
            RectTransform card = CreatePanel(
                $"Reward{index + 1}",
                parent,
                CardColor,
                new Vector2(320f, 300f));
            AddOutline(card.gameObject, BorderColor, Vector2.one);

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            ConfigureButton(button);

            RectTransform ready = CreatePanel(
                "ReadyMarker",
                card,
                new Color(1f, 0.56f, 0.08f, 0.18f),
                new Vector2(310f, 290f));
            AddOutline(ready.gameObject, OrangeColor, new Vector2(3f, -3f));
            ready.GetComponent<Image>().raycastTarget = false;

            Image gift = CreateImage(
                "Gift",
                card,
                new Vector2(0f, 8f),
                new Vector2(185f, 185f),
                GetGiftSprite(index));
            Image lockIcon = CreateImage(
                "Lock",
                card,
                new Vector2(0f, 8f),
                new Vector2(112f, 112f),
                lockSprite);
            lockIcon.color = Color.white;
            Image claimed = CreateImage(
                "Claimed",
                card,
                new Vector2(0f, 8f),
                new Vector2(142f, 142f),
                checkmarkSprite);
            claimed.color = new Color32(80, 235, 38, 255);

            TextMeshProUGUI time = CreateText(
                "Time",
                card,
                "",
                38f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -94f),
                new Vector2(280f, 52f));
            TextMeshProUGUI reward = CreateText(
                "Reward",
                card,
                "",
                22f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 115f),
                new Vector2(270f, 34f));
            reward.gameObject.SetActive(false);

            PlaytimeRewardSlotUI slot =
                card.gameObject.AddComponent<PlaytimeRewardSlotUI>();
            slot.SetUiReferences(
                button,
                card.GetComponent<Image>(),
                gift,
                lockIcon.gameObject,
                claimed.gameObject,
                ready.gameObject,
                time,
                reward);
            return slot;
        }

        private DailyLoginRewardSlotUI CreateDailySlot(
            RectTransform parent,
            int index)
        {
            RectTransform card = CreatePanel(
                $"Day{index + 1}",
                parent,
                CardColor,
                new Vector2(320f, 300f));
            AddOutline(card.gameObject, BorderColor, Vector2.one);

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            ConfigureButton(button);

            RectTransform ready = CreatePanel(
                "ReadyMarker",
                card,
                new Color(1f, 0.56f, 0.08f, 0.16f),
                new Vector2(310f, 290f));
            AddOutline(ready.gameObject, OrangeColor, new Vector2(3f, -3f));
            ready.GetComponent<Image>().raycastTarget = false;

            TextMeshProUGUI day = CreateText(
                "Day",
                card,
                $"\u0414\u0435\u043d\u044c {index + 1}",
                30f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 119f),
                new Vector2(285f, 40f));
            Image gift = CreateImage(
                "Gift",
                card,
                new Vector2(0f, 9f),
                new Vector2(166f, 166f),
                GetGiftSprite(index + 2));
            Image lockIcon = CreateImage(
                "Lock",
                card,
                new Vector2(0f, 6f),
                new Vector2(104f, 104f),
                lockSprite);
            lockIcon.color = Color.white;
            Image claimed = CreateImage(
                "Claimed",
                card,
                new Vector2(0f, 6f),
                new Vector2(138f, 138f),
                checkmarkSprite);
            claimed.color = new Color32(80, 235, 38, 255);

            TextMeshProUGUI status = CreateText(
                "Status",
                card,
                "",
                25f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -119f),
                new Vector2(290f, 38f));
            status.color = new Color32(222, 219, 227, 255);
            DailyLoginRewardSlotUI slot =
                card.gameObject.AddComponent<DailyLoginRewardSlotUI>();
            slot.SetUiReferences(
                button,
                card.GetComponent<Image>(),
                gift,
                lockIcon.gameObject,
                claimed.gameObject,
                ready.gameObject,
                day,
                status,
                null);
            return slot;
        }

        private DailyQuestSlotUI CreateQuestSlot(
            RectTransform parent,
            int index,
            float y)
        {
            RectTransform card = CreatePanel(
                $"Quest{index + 1}",
                parent,
                CardColor,
                new Vector2(1040f, 172f));
            card.anchoredPosition = new Vector2(0f, y);
            AddOutline(card.gameObject, BorderColor, Vector2.one);

            Image actionIcon = CreateImage(
                "ActionIcon",
                card,
                new Vector2(-450f, -4f),
                new Vector2(92f, 92f),
                giftSprite);

            TextMeshProUGUI title = CreateText(
                "Title",
                card,
                "",
                30f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-140f, 42f),
                new Vector2(450f, 46f));
            TextMeshProUGUI progress = CreateText(
                "Progress",
                card,
                "0/0",
                24f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineRight,
                new Vector2(175f, 42f),
                new Vector2(150f, 40f));

            Slider slider = CreateProgressSlider(
                card,
                new Vector2(-70f, -35f),
                new Vector2(600f, 23f));

            Button claimButton = CreateTextButton(
                "ClaimButton",
                card,
                new Vector2(395f, -10f),
                new Vector2(210f, 104f),
                GreenColor,
                "\u0412 \u041f\u0420\u041e\u0426\u0415\u0421\u0421\u0415",
                24f,
                out TextMeshProUGUI status);

            DailyQuestSlotUI slot =
                card.gameObject.AddComponent<DailyQuestSlotUI>();
            slot.SetUiReferences(
                title,
                progress,
                null,
                status,
                slider,
                claimButton,
                actionIcon,
                null,
                claimButton.targetGraphic as Image,
                coinSprite,
                diamondSprite,
                giftSprite);
            return slot;
        }

        private Slider CreateProgressSlider(
            RectTransform parent,
            Vector2 position,
            Vector2 size)
        {
            RectTransform root = new GameObject(
                    "Progress",
                    typeof(RectTransform),
                    typeof(Slider))
                .GetComponent<RectTransform>();
            root.SetParent(parent, false);
            SetRect(root, position, size);

            RectTransform background = CreatePanel(
                "Background",
                root,
                DarkColor,
                size);
            Stretch(background, Vector2.zero);

            RectTransform fillArea = new GameObject(
                    "FillArea",
                    typeof(RectTransform))
                .GetComponent<RectTransform>();
            fillArea.SetParent(root, false);
            Stretch(fillArea, new Vector2(3f, 3f));

            RectTransform fill = CreatePanel(
                "Fill",
                fillArea,
                new Color32(106, 205, 71, 255),
                Vector2.zero);
            Stretch(fill, Vector2.zero);

            Slider slider = root.GetComponent<Slider>();
            slider.fillRect = fill;
            slider.targetGraphic = fill.GetComponent<Image>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.interactable = false;
            return slider;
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

        private Button CreateTextButton(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            string label,
            float fontSize,
            out TextMeshProUGUI labelText)
        {
            RectTransform rect = CreatePanel(
                objectName,
                parent,
                color,
                size);
            rect.anchoredPosition = position;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            ConfigureButton(button);

            labelText = CreateText(
                "Label",
                rect,
                label,
                fontSize,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                size - new Vector2(18f, 12f));
            return button;
        }

        private Button CreateIconButton(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            Sprite icon,
            Vector2 iconSize)
        {
            RectTransform rect = CreatePanel(
                objectName,
                parent,
                color,
                size);
            rect.anchoredPosition = position;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            ConfigureButton(button);

            if (icon != null)
                CreateImage("Icon", rect, Vector2.zero, iconSize, icon);
            else
            {
                CreateText(
                    "Label",
                    rect,
                    "X",
                    48f,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center,
                    Vector2.zero,
                    size - new Vector2(12f, 12f));
            }

            return button;
        }

        private static void ConfigureButton(Button button)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.56f, 0.54f, 0.59f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        private Image CreateImage(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            Sprite sprite)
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
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private TextMeshProUGUI CreateText(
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
            text.outlineWidth = 0.11f;
            text.outlineColor = new Color32(0, 0, 0, 210);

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
                TMP_Text existingText = UIManager.Instance
                    .GetComponentInChildren<TMP_Text>(true);
                if (existingText != null && existingText.font != null)
                    return existingText.font;
            }

            return TMP_Settings.defaultFontAsset;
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

        private static void Stretch(RectTransform rect, Vector2 inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = inset;
            rect.offsetMax = -inset;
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

        private static void AddButtonListener(
            Button button,
            UnityEngine.Events.UnityAction action)
        {
            if (button != null)
                button.onClick.AddListener(action);
        }

        private static void RemoveButtonListener(
            Button button,
            UnityEngine.Events.UnityAction action)
        {
            if (button != null)
                button.onClick.RemoveListener(action);
        }

        private Sprite GetGiftSprite(int index)
        {
            Sprite[] variants = giftVariants;
            if (variants == null || variants.Length == 0)
            {
                if (cachedGiftVariants == null)
                {
                    cachedGiftVariants = Resources.LoadAll<Sprite>(
                        "UI/RewardGiftIcons");
                    System.Array.Sort(
                        cachedGiftVariants,
                        (left, right) => string.CompareOrdinal(
                            left.name,
                            right.name));
                }

                variants = cachedGiftVariants;
            }

            if (variants == null || variants.Length == 0)
                return giftSprite;

            int safeIndex = ((index % variants.Length) + variants.Length)
                % variants.Length;
            return variants[safeIndex] != null
                ? variants[safeIndex]
                : giftSprite;
        }

        private void ApplyGiftVariantsToExistingSlots(
            Component rewardsPanel,
            int variantOffset)
        {
            if (rewardsPanel == null)
                return;

            Image[] giftImages = rewardsPanel.GetComponentsInChildren<Image>(
                true);
            int slotIndex = 0;
            for (int i = 0; i < giftImages.Length; i++)
            {
                Image giftImage = giftImages[i];
                if (giftImage == null || giftImage.name != "Gift")
                    continue;

                giftImage.sprite = GetGiftSprite(variantOffset + slotIndex);
                slotIndex++;
            }
        }

#if UNITY_EDITOR
        public void SetStyleAssets(
            Sprite rounded,
            Sprite gift,
            Sprite lockIcon,
            Sprite checkmark,
            Sprite close,
            Sprite coin,
            Sprite diamond)
        {
            roundedSprite = rounded;
            giftSprite = gift;
            lockSprite = lockIcon;
            checkmarkSprite = checkmark;
            closeSprite = close;
            coinSprite = coin;
            diamondSprite = diamond;
        }

        [ContextMenu("Rebuild Reward Hub UI Layout")]
        public void RebuildEditorLayout()
        {
            ClearChildren(true);
            BuildRuntimeUi();
            CacheUiReferences();
        }
#endif
    }
}
