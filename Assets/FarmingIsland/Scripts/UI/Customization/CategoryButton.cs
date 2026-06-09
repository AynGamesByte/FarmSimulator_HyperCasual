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
        [SerializeField] private Image iconImage; // To be set later

        public void Setup(string name, Action onClick)
        {
            if (categoryNameText != null) categoryNameText.text = CustomizationDatabase.GetLocalizedDisplayCategory(name);
            if (button == null) return;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}
