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
            if (categoryNameText != null) categoryNameText.text = name;
            button.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}