using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class CustomizationItem
    {
        public string id;
        public string name;
        public LocalizedString localizedName;
        public int price;
        public string category;
        [Tooltip("Model asset from Cute_Characters/Meshes. Legacy prefab references can still be used as renderer sources.")]
        public GameObject prefab;
        public Sprite icon;
        public bool unlockedByDefault;

        public string DisplayName => localizedName.Get(string.IsNullOrWhiteSpace(name) ? id : name.Replace('_', ' '));
    }

    [CreateAssetMenu(fileName = "CustomizationDatabase", menuName = "FarmingIsland/Customization Database")]
    public class CustomizationDatabase : ScriptableObject
    {
        private static readonly string[] categoryOrder =
        {
            "Hair",
            "Face",
            "Head",
            "Face Accessories",
            "Clothes",
            "Bottoms",
            "Shoes",
            "Gloves",
            "Socks"
        };

        private static readonly string[] excludedSourceCategories =
        {
            "Body",
            "Costumes",
            "Ears",
            "Outfit"
        };

        public List<CustomizationItem> items = new List<CustomizationItem>();

        public List<string> GetCategories()
        {
            List<string> categories = new List<string>();

            foreach (string category in categoryOrder)
            {
                if (HasItemsInCategory(category))
                    categories.Add(category);
            }

            foreach (var item in items)
            {
                if (!IsValidCategory(item)) continue;

                string displayCategory = GetDisplayCategory(item);
                if (!categories.Contains(displayCategory))
                    categories.Add(displayCategory);
            }

            return categories;
        }

        public List<CustomizationItem> GetItemsByCategory(string category)
        {
            return items.FindAll(item => IsValidCategory(item) && GetDisplayCategory(item) == category);
        }

        public CustomizationItem GetItemById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return items.Find(item => item != null && IsValidCategory(item) && item.id == id);
        }

        public static bool IsValidCategory(CustomizationItem item)
        {
            return item != null && IsValidCategory(item.category);
        }

        public static bool IsValidCategory(string sourceCategory)
        {
            for (int i = 0; i < excludedSourceCategories.Length; i++)
            {
                if (sourceCategory == excludedSourceCategories[i])
                    return false;
            }

            return true;
        }

        public static string GetDisplayCategory(CustomizationItem item)
        {
            return item == null ? string.Empty : GetDisplayCategory(item.category);
        }

        public static string GetDisplayCategory(string sourceCategory)
        {
            switch (sourceCategory)
            {
                case "Hairstyle":
                    return "Hair";
                case "Hat":
                    return "Head";
                case "Faces":
                    return "Face";
                case "Face Accessories":
                case "Glasses":
                    return "Face Accessories";
                case "Outwear":
                    return "Clothes";
                case "Pants":
                case "Shorts":
                    return "Bottoms";
                default:
                    return string.IsNullOrEmpty(sourceCategory) ? "Other" : sourceCategory;
            }
        }

        public static string GetLocalizedDisplayCategory(string sourceCategory)
        {
            string displayCategory = GetDisplayCategory(sourceCategory);
            string key = "customization.category." + LocalizationManager.NormalizeKey(displayCategory);
            return LocalizationManager.Tr(key, displayCategory);
        }

        public static string GetEquipGroup(CustomizationItem item)
        {
            return item == null ? string.Empty : GetEquipGroup(item.category);
        }

        public static string GetEquipGroup(string sourceCategory)
        {
            switch (sourceCategory)
            {
                case "Hairstyle":
                case "Hat":
                    return "Head";
                case "Face Accessories":
                case "Glasses":
                    return "FaceAccessories";
                case "Pants":
                case "Shorts":
                    return "Bottoms";
                default:
                    return string.IsNullOrEmpty(sourceCategory) ? "Other" : sourceCategory.Replace(" ", string.Empty);
            }
        }

        public static string GetAttachmentSlot(CustomizationItem item)
        {
            return item == null ? string.Empty : GetAttachmentSlot(item.category);
        }

        public static string GetAttachmentSlot(string sourceCategory)
        {
            return sourceCategory == "Face Accessories" ? "Face_Accessories" : sourceCategory;
        }

        public static string[] GetAttachmentSlotsForGroup(string equipGroup)
        {
            switch (equipGroup)
            {
                case "Head":
                    return new[] { "Hat", "Hairstyle" };
                case "FaceAccessories":
                    return new[] { "Face_Accessories", "Glasses" };
                case "Bottoms":
                    return new[] { "Pants", "Shorts" };
                default:
                    return new[] { equipGroup };
            }
        }

        private bool HasItemsInCategory(string category)
        {
            foreach (var item in items)
            {
                if (IsValidCategory(item) && GetDisplayCategory(item) == category)
                    return true;
            }

            return false;
        }
    }
}
