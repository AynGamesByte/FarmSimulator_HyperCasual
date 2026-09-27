using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum CustomizationPurchaseType
    {
        Coins,
        RealMoney
    }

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
        [Header("Purchase")]
        public CustomizationPurchaseType purchaseType;
        [Tooltip("Permanent GamePush product tag used for real-money purchases.")]
        public string gamePushProductTag;
        [Tooltip("Shown until the platform returns the localized IAP price.")]
        public string realMoneyPriceFallback = "IAP";
        [Min(1), Tooltip(
            "Diamond price used for this premium item when GamePush payments are unavailable on the active platform.")]
        public int paymentFallbackDiamondPrice = 450;
        [Tooltip("Equipping this catalog item clears the visual slot instead of adding a model.")]
        public bool unequipSlot;

        public string DisplayName
        {
            get
            {
                string sourceName = string.IsNullOrWhiteSpace(name) ? id : name;
                if (localizedName.HasValue())
                    return localizedName.Get(sourceName.Replace('_', ' '));

                return CustomizationDatabase.GetGeneratedItemName(
                    sourceName,
                    category);
            }
        }
        public bool IsRealMoneyPurchase => purchaseType == CustomizationPurchaseType.RealMoney;
        public int PaymentFallbackDiamondPrice =>
            Mathf.Max(1, paymentFallbackDiamondPrice);
        public bool IsUnequipItem => unequipSlot;
    }

    [CreateAssetMenu(fileName = "CustomizationDatabase", menuName = "FarmingIsland/Customization Database")]
    public class CustomizationDatabase : ScriptableObject
    {
        private static readonly string[] categoryOrder =
        {
            "Hair",
            "Face",
            "Hats",
            "Head Accessories",
            "Beards",
            "Glasses",
            "Face Accessories",
            "Clothes",
            "Costumes",
            "Bottoms",
            "Shoes",
            "Gloves",
            "Socks"
        };

        private static readonly string[] excludedSourceCategories =
        {
            "Body",
            "Ears",
            "Outfit"
        };

        private static readonly string[] costumeExclusiveGroups =
        {
            "Hair",
            "Hat",
            "HeadAccessory",
            "Beard",
            "FaceAccessories",
            "Glasses",
            "Outwear",
            "Clothes",
            "Bottoms",
            "Shoes",
            "Gloves",
            "Socks",
            "Outfit",
            "Ears"
        };

        [Tooltip("Catalog item IDs equipped when customization progress is first created.")]
        public List<string> defaultEquippedItemIds = new List<string>();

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

        public CustomizationItem GetUnequipItemForGroup(string equipGroup)
        {
            if (string.IsNullOrEmpty(equipGroup)) return null;

            return items.Find(item => item != null
                && item.IsUnequipItem
                && GetEquipGroup(item) == equipGroup);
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
            if (item == null) return string.Empty;
            if (IsFacialHair(item)) return "Beards";
            if (IsHeadAccessory(item)) return "Head Accessories";

            return GetDisplayCategory(item.category);
        }

        public static string GetDisplayCategory(string sourceCategory)
        {
            switch (sourceCategory)
            {
                case "Hairstyle":
                    return "Hair";
                case "Hat":
                    return "Hats";
                case "Faces":
                    return "Face";
                case "Glasses":
                    return "Glasses";
                case "Outwear":
                    return "Clothes";
                case "Pants":
                case "Shorts":
                    return "Bottoms";
                case "Costumes":
                    return "Costumes";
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

        public static string GetGeneratedItemName(
            string sourceName,
            string sourceCategory)
        {
            if (string.IsNullOrWhiteSpace(sourceName))
                return LocalizationManager.Tr("ui.item.generic", "Item");

            bool russian = LocalizationManager.CurrentLanguage == GameLanguage.Russian;
            string number = GetTrailingNumber(sourceName);
            string label;

            switch (sourceCategory)
            {
                case "Faces":
                    label = GetFaceLabel(sourceName, russian);
                    break;
                case "Glasses":
                    label = russian ? "Очки" : "Glasses";
                    break;
                case "Gloves":
                    label = russian ? "Перчатки" : "Gloves";
                    break;
                case "Hairstyle":
                    label = russian ? "Причёска" : "Hairstyle";
                    break;
                case "Hat":
                    label = russian ? "Головной убор" : "Hat";
                    break;
                case "Outwear":
                    label = russian ? "Одежда" : "Clothes";
                    break;
                case "Pants":
                case "Shorts":
                    label = russian ? "Брюки" : "Pants";
                    break;
                case "Shoes":
                    bool slippers = sourceName.IndexOf(
                        "Slippers",
                        System.StringComparison.OrdinalIgnoreCase) >= 0;
                    label = slippers
                        ? russian ? "Тапочки" : "Slippers"
                        : russian ? "Кроссовки" : "Sneakers";
                    break;
                case "Costumes":
                    label = russian ? "Костюм" : "Costume";
                    break;
                default:
                    label = GetLocalizedDisplayCategory(sourceCategory);
                    break;
            }

            return string.IsNullOrEmpty(number)
                ? label
                : $"{label} {number}";
        }

        private static string GetFaceLabel(string sourceName, bool russian)
        {
            const string prefix = "Male_Emotion_";
            string mood = sourceName;
            if (sourceName.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
            {
                int suffixIndex = sourceName.LastIndexOf('_');
                int length = suffixIndex > prefix.Length
                    ? suffixIndex - prefix.Length
                    : sourceName.Length - prefix.Length;
                mood = sourceName.Substring(prefix.Length, length);
            }

            switch (mood)
            {
                case "Anger": return russian ? "Гнев" : "Anger";
                case "Angry": return russian ? "Злость" : "Angry";
                case "Confuse": return russian ? "Смущение" : "Confused";
                case "Cry": return russian ? "Плач" : "Crying";
                case "Evil": return russian ? "Злой" : "Evil";
                case "Happy": return russian ? "Радость" : "Happy";
                case "Love": return russian ? "Влюблённость" : "In love";
                case "Neutral": return russian ? "Нейтральный" : "Neutral";
                case "Sad": return russian ? "Грусть" : "Sad";
                case "Shout": return russian ? "Крик" : "Shouting";
                case "Surpriced": return russian ? "Удивление" : "Surprised";
                case "Tongue": return russian ? "Дразнится" : "Tongue out";
                case "Usual": return russian ? "Обычный" : "Regular";
                default: return russian ? "Лицо" : "Face";
            }
        }

        private static string GetTrailingNumber(string sourceName)
        {
            int separatorIndex = sourceName.LastIndexOf('_');
            if (separatorIndex < 0 || separatorIndex >= sourceName.Length - 1)
                return string.Empty;

            string suffix = sourceName.Substring(separatorIndex + 1);
            if (!int.TryParse(suffix, out int number))
                return string.Empty;

            return number.ToString();
        }

        public static string GetEquipGroup(CustomizationItem item)
        {
            if (item == null) return string.Empty;
            if (IsFacialHair(item)) return "Beard";
            if (IsHeadAccessory(item)) return "HeadAccessory";

            return GetEquipGroup(item.category);
        }

        public static string GetEquipGroup(string sourceCategory)
        {
            switch (sourceCategory)
            {
                case "Hairstyle":
                    return "Hair";
                case "Hat":
                    return "Hat";
                case "Face Accessories":
                    return "FaceAccessories";
                case "Glasses":
                    return "Glasses";
                case "Costumes":
                    return "Costume";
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

        public static string[] GetConflictingEquipGroups(string equipGroup)
        {
            switch (equipGroup)
            {
                case "Costume":
                    return costumeExclusiveGroups;
                case "Hat":
                    return new[] { "Hair", "HeadAccessory" };
                case "Hair":
                case "HeadAccessory":
                    return new[] { "Hat" };
                default:
                    return System.Array.Empty<string>();
            }
        }

        public static bool CanEquipAlongsideCostume(string equipGroup)
        {
            return equipGroup == "Costume"
                || equipGroup == "Face"
                || equipGroup == "Faces"
                || equipGroup == "Body";
        }

        public static string[] GetAttachmentSlotsForGroup(string equipGroup)
        {
            switch (equipGroup)
            {
                case "Hair":
                    return new[] { "Hairstyle" };
                case "Hat":
                    return new[] { "Hat" };
                case "HeadAccessory":
                case "Beard":
                case "FaceAccessories":
                    return new[] { "Face_Accessories" };
                case "Glasses":
                    return new[] { "Glasses" };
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

        private static bool IsFacialHair(CustomizationItem item)
        {
            return StartsWith(item.id, "Beard")
                || StartsWith(item.name, "Beard")
                || StartsWith(item.id, "Mustache")
                || StartsWith(item.name, "Mustache");
        }

        private static bool IsHeadAccessory(CustomizationItem item)
        {
            return StartsWith(item.id, "Headphones")
                || StartsWith(item.name, "Headphones");
        }

        private static bool StartsWith(string value, string prefix)
        {
            return !string.IsNullOrEmpty(value)
                && value.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
