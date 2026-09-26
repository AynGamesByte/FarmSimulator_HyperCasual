using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

namespace CryingSnow.FarmingIsland
{
    public class CategoryButton : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI categoryNameText;
        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image background;
        [SerializeField] private Image border;

        [Header("Appearance")]
        [SerializeField] private Color normalColor = new Color(0.2f, 0.18f, 0.23f);
        [SerializeField] private Color selectedColor = new Color32(255, 193, 24, 255);
        [SerializeField] private Color normalBorderColor = new Color(0.3f, 0.28f, 0.33f);
        [SerializeField] private Color selectedBorderColor = new Color32(255, 226, 100, 255);

        public string Category { get; private set; }

        private void Awake()
        {
            if (background != null)
                normalColor = background.color;
            if (border != null)
                normalBorderColor = border.color;
        }

        public void Setup(string name, Action onClick, Sprite icon = null)
        {
            Category = name;
            if (categoryNameText != null) categoryNameText.text = CustomizationDatabase.GetLocalizedDisplayCategory(name);
            if (iconImage != null)
            {
                if (icon != null) iconImage.sprite = icon;
                iconImage.enabled = iconImage.sprite != null;
            }
            SetSelected(false);
            if (button == null) return;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick?.Invoke());
        }

        public void SetSelected(bool selected)
        {
            if (background != null) background.color = selected ? selectedColor : normalColor;
            if (border != null) border.color = selected ? selectedBorderColor : normalBorderColor;
            if (categoryNameText != null) categoryNameText.color = Color.white;
            if (iconImage != null) iconImage.color = Color.white;
        }
    }
}
