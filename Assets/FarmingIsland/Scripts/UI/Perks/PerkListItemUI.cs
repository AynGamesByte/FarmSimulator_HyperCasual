using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public sealed class PerkListItemUI : MonoBehaviour
    {
        private static readonly Color NormalColor =
            new Color32(48, 45, 56, 255);
        private static readonly Color SelectedColor =
            new Color32(61, 57, 70, 255);
        private static readonly Color OrangeColor =
            new Color32(244, 142, 24, 255);
        private static readonly Color FilledDotColor =
            new Color32(90, 221, 55, 255);
        private static readonly Color EmptyDotColor =
            new Color32(92, 89, 101, 255);

        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Outline selectionOutline;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image[] levelDots;
        [SerializeField] private GameObject costGroup;
        [SerializeField] private TMP_Text costText;

        private PerkId perkId;
        private Action<PerkId> clicked;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();

            if (button != null)
                button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClick);
        }

        public void SetClickHandler(Action<PerkId> handler)
        {
            clicked = handler;
        }

        public void Bind(
            PerkDefinition definition,
            int currentLevel,
            int nextCost,
            bool selected)
        {
            if (definition == null) return;

            perkId = definition.Id;
            if (nameText != null)
                nameText.text = definition.DisplayName;
            if (levelText != null)
                levelText.text = PerkUiFormatting.Roman(currentLevel);

            if (icon != null)
            {
                icon.sprite = definition.Icon;
                icon.preserveAspect = true;
                icon.color = definition.Icon != null
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.12f);
            }

            if (background != null)
                background.color = selected ? SelectedColor : NormalColor;
            if (selectionOutline != null)
            {
                selectionOutline.enabled = selected;
                selectionOutline.effectColor = OrangeColor;
            }

            for (int i = 0; levelDots != null && i < levelDots.Length; i++)
            {
                if (levelDots[i] != null)
                    levelDots[i].color = i < currentLevel
                        ? FilledDotColor
                        : EmptyDotColor;
            }

            bool isMaxed = currentLevel >= definition.MaxLevel;
            if (costGroup != null)
                costGroup.SetActive(!isMaxed);
            if (costText != null)
                costText.text = nextCost.ToString();
        }

        public void Configure(
            Button configuredButton,
            Image configuredBackground,
            Outline configuredOutline,
            Image configuredIcon,
            TMP_Text configuredName,
            TMP_Text configuredLevel,
            Image[] configuredDots,
            GameObject configuredCostGroup,
            TMP_Text configuredCost)
        {
            button = configuredButton;
            background = configuredBackground;
            selectionOutline = configuredOutline;
            icon = configuredIcon;
            nameText = configuredName;
            levelText = configuredLevel;
            levelDots = configuredDots;
            costGroup = configuredCostGroup;
            costText = configuredCost;
        }

        private void HandleClick()
        {
            clicked?.Invoke(perkId);
        }
    }
}
