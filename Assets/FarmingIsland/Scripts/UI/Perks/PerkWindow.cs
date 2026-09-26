using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// View/controller for the editable perk window prefab. The hierarchy and
    /// geometry are authored in the prefab; this component only binds perk data.
    /// </summary>
    public sealed class PerkWindow : MonoBehaviour
    {
        private static readonly Color EnabledButtonColor =
            new Color32(55, 187, 47, 255);
        private static readonly Color DisabledButtonColor =
            new Color32(79, 76, 88, 255);

        [Header("Header")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text availablePointsText;
        [SerializeField] private TMP_Text availablePointsLabel;
        [SerializeField] private Button closeButton;

        [Header("Perk List")]
        [SerializeField] private PerkListItemUI[] listItems;

        [Header("Selected Perk")]
        [SerializeField] private Image selectedIcon;
        [SerializeField] private TMP_Text selectedNameText;
        [SerializeField] private TMP_Text selectedDescriptionText;
        [SerializeField] private TMP_Text levelSectionText;
        [SerializeField] private PerkLevelCardUI[] levelCards;
        [SerializeField] private TMP_Text currentBonusLabel;
        [SerializeField] private TMP_Text currentBonusText;
        [SerializeField] private TMP_Text nextBonusLabel;
        [SerializeField] private TMP_Text nextBonusText;

        [Header("Upgrade")]
        [SerializeField] private TMP_Text upgradeCostLabel;
        [SerializeField] private TMP_Text upgradeCostText;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Image upgradeButtonImage;
        [SerializeField] private TMP_Text upgradeButtonText;
        [SerializeField] private TMP_Text infoText;

        private PerkId selectedPerk = PerkId.WithTheWind;
        private PerkManager subscribedManager;
        private Coroutine waitForManagerRoutine;
        private Color neutralSurfaceColor = DisabledButtonColor;


        private void Awake()
        {
            TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null)
                    texts[i].overflowMode = TextOverflowModes.Truncate;
            }

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(UpgradeSelectedPerk);

            if (levelCards != null)
            {
                for (int i = 0; i < levelCards.Length; i++)
                {
                    if (levelCards[i] == null)
                        continue;

                    neutralSurfaceColor = levelCards[i].SurfaceColor;
                    break;
                }
            }

            BindListClickHandlers();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += HandleLanguageChanged;
            SubscribeToManager();
            RefreshAll();

            if (waitForManagerRoutine == null
                && (PerkManager.Instance == null
                    || !PerkManager.Instance.IsInitialized))
            {
                waitForManagerRoutine = StartCoroutine(WaitForManager());
            }
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            UnsubscribeFromManager();

            if (waitForManagerRoutine != null)
            {
                StopCoroutine(waitForManagerRoutine);
                waitForManagerRoutine = null;
            }
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);
            if (upgradeButton != null)
                upgradeButton.onClick.RemoveListener(UpgradeSelectedPerk);
        }

        public void Show()
        {
            WindowScaleAnimation.Show(gameObject, Hide);
            transform.SetAsLastSibling();
            RefreshAll();
        }

        public void Show(PerkId perkId)
        {
            selectedPerk = perkId;
            Show();
        }

        public void Hide()
        {
            WindowScaleAnimation.Hide(gameObject);
        }

        public void Configure(
            TMP_Text configuredTitle,
            TMP_Text configuredPoints,
            TMP_Text configuredPointsLabel,
            Button configuredClose,
            PerkListItemUI[] configuredListItems,
            Image configuredSelectedIcon,
            TMP_Text configuredSelectedName,
            TMP_Text configuredSelectedDescription,
            TMP_Text configuredLevelSection,
            PerkLevelCardUI[] configuredLevelCards,
            TMP_Text configuredCurrentLabel,
            TMP_Text configuredCurrentValue,
            TMP_Text configuredNextLabel,
            TMP_Text configuredNextValue,
            TMP_Text configuredCostLabel,
            TMP_Text configuredCostValue,
            Button configuredUpgradeButton,
            TMP_Text configuredUpgradeButtonText,
            TMP_Text configuredInfoText)
        {
            titleText = configuredTitle;
            availablePointsText = configuredPoints;
            availablePointsLabel = configuredPointsLabel;
            closeButton = configuredClose;
            listItems = configuredListItems;
            selectedIcon = configuredSelectedIcon;
            selectedNameText = configuredSelectedName;
            selectedDescriptionText = configuredSelectedDescription;
            levelSectionText = configuredLevelSection;
            levelCards = configuredLevelCards;
            currentBonusLabel = configuredCurrentLabel;
            currentBonusText = configuredCurrentValue;
            nextBonusLabel = configuredNextLabel;
            nextBonusText = configuredNextValue;
            upgradeCostLabel = configuredCostLabel;
            upgradeCostText = configuredCostValue;
            upgradeButton = configuredUpgradeButton;
            upgradeButtonImage = configuredUpgradeButton != null
                ? configuredUpgradeButton.GetComponent<Image>()
                : null;
            upgradeButtonText = configuredUpgradeButtonText;
            infoText = configuredInfoText;
        }

        private IEnumerator WaitForManager()
        {
            while (PerkManager.Instance == null
                   || !PerkManager.Instance.IsInitialized)
            {
                yield return null;
            }

            waitForManagerRoutine = null;
            SubscribeToManager();
            RefreshAll();
        }

        private void SubscribeToManager()
        {
            PerkManager manager = PerkManager.Instance;
            if (subscribedManager == manager)
                return;

            UnsubscribeFromManager();
            subscribedManager = manager;
            if (subscribedManager == null)
                return;

            subscribedManager.PerkPointsChanged += HandlePointsChanged;
            subscribedManager.PerkUpgraded += HandlePerkUpgraded;
        }

        private void UnsubscribeFromManager()
        {
            if (subscribedManager == null)
                return;

            subscribedManager.PerkPointsChanged -= HandlePointsChanged;
            subscribedManager.PerkUpgraded -= HandlePerkUpgraded;
            subscribedManager = null;
        }

        private void BindListClickHandlers()
        {
            if (listItems == null) return;

            for (int i = 0; i < listItems.Length; i++)
            {
                if (listItems[i] != null)
                    listItems[i].SetClickHandler(SelectPerk);
            }
        }

        private void SelectPerk(PerkId perkId)
        {
            selectedPerk = perkId;
            RefreshAll();
        }

        private void UpgradeSelectedPerk()
        {
            PerkManager manager = PerkManager.Instance;
            if (manager == null || !manager.TryUpgrade(selectedPerk))
                return;

            RefreshAll();
        }

        private void RefreshAll()
        {
            RefreshStaticText();

            PerkManager manager = PerkManager.Instance;
            if (availablePointsText != null)
            {
                availablePointsText.text = manager != null
                    ? manager.AvailablePoints.ToString()
                    : "0";
            }

            if (manager == null || manager.Database == null)
            {
                SetUpgradeButtonState(false);
                return;
            }

            RefreshList(manager);
            RefreshSelectedPerk(manager);
        }

        private void RefreshList(PerkManager manager)
        {
            IReadOnlyList<PerkDefinition> definitions = manager.Definitions;
            for (int i = 0; listItems != null && i < listItems.Length; i++)
            {
                PerkListItemUI item = listItems[i];
                bool hasDefinition = i < definitions.Count
                    && definitions[i] != null;
                if (item == null) continue;

                item.gameObject.SetActive(hasDefinition);
                if (!hasDefinition) continue;

                PerkDefinition definition = definitions[i];
                int currentLevel = manager.GetCurrentLevel(definition.Id);
                item.Bind(
                    definition,
                    currentLevel,
                    manager.GetNextLevelCost(definition.Id),
                    definition.Id == selectedPerk);
            }
        }

        private void RefreshSelectedPerk(PerkManager manager)
        {
            PerkDefinition definition = manager.GetDefinition(selectedPerk);
            if (definition == null && manager.Definitions.Count > 0)
            {
                definition = manager.Definitions[0];
                selectedPerk = definition.Id;
            }

            if (definition == null)
                return;

            int currentLevel = manager.GetCurrentLevel(selectedPerk);
            int nextLevel = manager.GetNextLevel(selectedPerk);
            bool isMaxed = manager.IsMaxed(selectedPerk);

            if (selectedNameText != null)
                selectedNameText.text = definition.DisplayName;
            if (selectedDescriptionText != null)
                selectedDescriptionText.text = definition.Description;
            if (selectedIcon != null)
            {
                selectedIcon.sprite = definition.Icon;
                selectedIcon.preserveAspect = true;
                selectedIcon.color = definition.Icon != null
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.12f);
            }

            for (int i = 0; levelCards != null && i < levelCards.Length; i++)
            {
                if (levelCards[i] != null)
                {
                    levelCards[i].Bind(
                        definition.GetLevel(i + 1),
                        i + 1,
                        currentLevel);
                }
            }

            if (currentBonusText != null)
            {
                currentBonusText.text = currentLevel > 0
                    ? PerkUiFormatting.FormatLevel(
                        definition.GetLevel(currentLevel), true)
                    : PerkUiFormatting.Localized("НЕТ", "NONE");
            }

            if (nextBonusText != null)
            {
                nextBonusText.text = !isMaxed && nextLevel > 0
                    ? PerkUiFormatting.FormatLevel(
                        definition.GetLevel(nextLevel), true)
                    : PerkUiFormatting.Localized(
                        "МАКС. УРОВЕНЬ",
                        "MAX LEVEL");
            }

            if (upgradeCostText != null)
            {
                upgradeCostText.text = isMaxed
                    ? "—"
                    : manager.GetNextLevelCost(selectedPerk).ToString();
            }

            bool canUpgrade = manager.IsInitialized
                && manager.CanUpgrade(selectedPerk);
            SetUpgradeButtonState(canUpgrade);
            RefreshInfoText(manager, isMaxed);
        }

        private void RefreshStaticText()
        {
            if (titleText != null)
                titleText.text = PerkUiFormatting.Localized("ПЕРКИ", "PERKS");
            if (availablePointsLabel != null)
            {
                availablePointsLabel.text = PerkUiFormatting.Localized(
                    "ДОСТУПНО\nОЧКОВ",
                    "AVAILABLE\nPOINTS");
            }
            if (levelSectionText != null)
            {
                levelSectionText.text = PerkUiFormatting.Localized(
                    "УРОВЕНЬ ПЕРКА",
                    "PERK LEVEL");
            }
            if (currentBonusLabel != null)
            {
                currentBonusLabel.text = PerkUiFormatting.Localized(
                    "ТЕКУЩИЙ БОНУС:",
                    "CURRENT BONUS:");
            }
            if (nextBonusLabel != null)
            {
                nextBonusLabel.text = PerkUiFormatting.Localized(
                    "ПОСЛЕ УЛУЧШЕНИЯ:",
                    "AFTER UPGRADE:");
            }
            if (upgradeCostLabel != null)
            {
                upgradeCostLabel.text = PerkUiFormatting.Localized(
                    "СТОИМОСТЬ УЛУЧШЕНИЯ",
                    "UPGRADE COST");
            }
            if (upgradeButtonText != null)
            {
                upgradeButtonText.text = PerkUiFormatting.Localized(
                    "УЛУЧШИТЬ",
                    "UPGRADE");
            }
        }

        private void RefreshInfoText(PerkManager manager, bool isMaxed)
        {
            if (infoText == null) return;

            if (!manager.IsInitialized)
            {
                infoText.text = PerkUiFormatting.Localized(
                    "Загрузка прогресса перков...",
                    "Loading perk progress...");
            }
            else if (isMaxed)
            {
                infoText.text = PerkUiFormatting.Localized(
                    "Перк улучшен до максимального уровня.",
                    "This perk is at maximum level.");
            }
            else if (!manager.CanUpgrade(selectedPerk))
            {
                infoText.text = PerkUiFormatting.Localized(
                    "Не хватает очков перков для следующего уровня.",
                    "Not enough perk points for the next level.");
            }
            else
            {
                infoText.text = PerkUiFormatting.Localized(
                    "Нельзя пропустить уровни. Сначала нужно открыть предыдущий уровень перка.",
                    "Levels cannot be skipped. Unlock the previous perk level first.");
            }
        }

        private void SetUpgradeButtonState(bool interactable)
        {
            if (upgradeButton != null)
                upgradeButton.interactable = interactable;
            if (upgradeButtonImage != null)
                upgradeButtonImage.color = interactable
                    ? EnabledButtonColor
                    : neutralSurfaceColor;
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshAll();
        }

        private void HandlePointsChanged(int _)
        {
            RefreshAll();
        }

        private void HandlePerkUpgraded(PerkId _, int __)
        {
            RefreshAll();
        }
    }
}
