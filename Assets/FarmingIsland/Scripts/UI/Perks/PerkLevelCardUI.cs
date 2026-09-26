using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public sealed class PerkLevelCardUI : MonoBehaviour
    {
        private static readonly Color PurchasedColor =
            new Color32(70, 180, 39, 255);
        private static readonly Color NextColor =
            new Color32(244, 142, 24, 255);
        private static readonly Color LockedColor =
            new Color32(82, 80, 88, 255);
        private static readonly Color BodyColor =
            new Color32(45, 42, 53, 255);

        [SerializeField] private Image background;
        [SerializeField] private Outline outline;
        [SerializeField] private Image header;
        [SerializeField] private TMP_Text romanText;
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private Image checkmark;
        [SerializeField] private Image lockIcon;

        private Color neutralBodyColor = BodyColor;

        public Color SurfaceColor => background != null
            ? background.color
            : neutralBodyColor;

        private void Awake()
        {
            if (background != null)
                neutralBodyColor = background.color;
        }

        public void Bind(
            PerkLevelDefinition levelData,
            int level,
            int currentLevel)
        {
            bool purchased = level <= currentLevel;
            bool next = level == Mathf.Min(3, currentLevel + 1)
                && level > currentLevel;
            bool maxSelected = currentLevel >= 3 && level == 3;
            bool highlighted = next || maxSelected;
            bool locked = level > currentLevel + 1;

            if (romanText != null)
                romanText.text = PerkUiFormatting.Roman(level);
            if (valueText != null)
            {
                valueText.text = PerkUiFormatting.FormatLevel(levelData);
                valueText.color = locked
                    ? new Color(1f, 1f, 1f, 0.58f)
                    : Color.white;
            }

            if (background != null)
                background.color = locked
                    ? WithAlpha(neutralBodyColor, 0.78f)
                    : neutralBodyColor;
            if (header != null)
            {
                header.color = purchased
                    ? PurchasedColor
                    : next
                        ? NextColor
                        : LockedColor;
            }

            if (outline != null)
            {
                outline.enabled = highlighted;
                outline.effectColor = NextColor;
            }

            if (checkmark != null)
                checkmark.gameObject.SetActive(purchased);
            if (lockIcon != null)
                lockIcon.gameObject.SetActive(locked);
        }

        public void Configure(
            Image configuredBackground,
            Outline configuredOutline,
            Image configuredHeader,
            TMP_Text configuredRoman,
            TMP_Text configuredValue,
            Image configuredCheckmark,
            Image configuredLock)
        {
            background = configuredBackground;
            outline = configuredOutline;
            header = configuredHeader;
            romanText = configuredRoman;
            valueText = configuredValue;
            checkmark = configuredCheckmark;
            lockIcon = configuredLock;
            if (background != null)
                neutralBodyColor = background.color;
        }

        private static Color WithAlpha(Color color, float alphaMultiplier)
        {
            color.a *= alphaMultiplier;
            return color;
        }
    }
}
