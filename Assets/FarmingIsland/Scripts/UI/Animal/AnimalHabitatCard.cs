using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class AnimalHabitatCard : MonoBehaviour
    {
        private static readonly Color NormalColor =
            new Color(0.26f, 0.23f, 0.29f, 1f);
        private static readonly Color SelectedColor =
            new Color(0.88f, 0.55f, 0.16f, 1f);
        private static readonly Color LockedColor =
            new Color(0.19f, 0.19f, 0.22f, 1f);
        private static readonly Color OwnedColor =
            new Color(0.23f, 0.38f, 0.26f, 1f);

        private Image background;
        private Image icon;
        private TMP_Text nameText;
        private TMP_Text statusText;
        private Button button;

        private AnimalHabitat habitat;
        private AnimalDefinition definition;
        private System.Action<AnimalDefinition> onSelected;
        private bool selected;

        public AnimalDefinition Definition => definition;

        private void Awake()
        {
            CacheReferences();
        }

        public void Setup(
            AnimalHabitat newHabitat,
            AnimalDefinition newDefinition,
            System.Action<AnimalDefinition> selectedCallback)
        {
            CacheReferences();

            habitat = newHabitat;
            definition = newDefinition;
            onSelected = selectedCallback;

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(HandleClick);
                button.interactable = true;
            }

            Refresh();
        }

        public void SetSelected(bool value)
        {
            selected = value;
            RefreshBackground();
        }

        public void Refresh()
        {
            if (definition == null || habitat == null)
                return;

            Sprite portrait = definition.Portrait;
            if (portrait == null && definition.Product != null)
                portrait = definition.Product.Icon;

            if (icon != null)
            {
                icon.sprite = portrait;
                icon.enabled = portrait != null;
            }

            if (nameText != null)
                nameText.text = definition.DisplayName;

            bool unlocked = habitat.IsAnimalUnlocked(definition);
            bool owned = habitat.IsAnimalOwned(definition);

            if (statusText != null)
            {
                if (!unlocked)
                {
                    statusText.text = LocalizationManager.TrFormat(
                        "ui.animal_habitat.unlock_level_format",
                        definition.RequiredHabitatLevel);
                }
                else if (!owned)
                {
                    statusText.text = LocalizationManager.Tr(
                        "ui.animal_habitat.available",
                        "Можно купить");
                }
                else
                {
                    statusText.text = LocalizationManager.TrFormat(
                        "ui.animal_habitat.animal_level_format",
                        habitat.GetAnimalLevel(definition),
                        definition.MaxLevel);
                }
            }

            RefreshBackground();
        }

        private void RefreshBackground()
        {
            if (background == null || habitat == null || definition == null)
                return;

            if (selected)
                background.color = SelectedColor;
            else if (!habitat.IsAnimalUnlocked(definition))
                background.color = LockedColor;
            else if (habitat.IsAnimalOwned(definition))
                background.color = OwnedColor;
            else
                background.color = NormalColor;
        }

        private void CacheReferences()
        {
            background = GetComponent<Image>();
            button = GetComponent<Button>();
            icon = FindComponent<Image>("Icon");
            nameText = FindComponent<TMP_Text>("Name");
            statusText = FindComponent<TMP_Text>("Status");
        }

        private T FindComponent<T>(string childPath) where T : Component
        {
            Transform child = transform.Find(childPath);
            return child != null ? child.GetComponent<T>() : null;
        }

        private void HandleClick()
        {
            onSelected?.Invoke(definition);
        }
    }
}
