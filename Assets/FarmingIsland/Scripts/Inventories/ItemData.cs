using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu()]
    public class ItemData : ScriptableObject
    {
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField] private LocalizedString localizedDisplayName;
        [SerializeField] private int price;
        [SerializeField] private Sprite icon;
        [SerializeField, Tooltip("Maximum amount in one inventory slot. 0 means unlimited.")]
        private int maxStackSize = 64;
        [SerializeField, Tooltip("Prevents this item from being sold even if a price is assigned later.")]
        private bool notSellable;

        public string ItemId => itemId;
        public string DisplayName => GetDisplayName();
        public int Price => price;
        public Sprite Icon => icon;
        public int MaxStackSize => maxStackSize > 0 ? maxStackSize : int.MaxValue;
        public bool CanBeSold => !notSellable;

        private string GetFallbackDisplayName()
        {
            if (!string.IsNullOrWhiteSpace(displayName))
                return displayName;

            return string.IsNullOrWhiteSpace(itemId)
                ? name
                : QuestStep.FormatItemName(itemId);
        }

        private string GetDisplayName()
        {
            string fallback = GetFallbackDisplayName();
            if (localizedDisplayName.HasValue())
                return localizedDisplayName.Get(fallback);

            string key = GetDefaultLocalizationKey();
            return string.IsNullOrEmpty(key)
                ? fallback
                : LocalizationManager.Tr(key, fallback);
        }

        private string GetDefaultLocalizationKey()
        {
            string source = string.IsNullOrWhiteSpace(itemId) ? name : itemId;
            if (string.IsNullOrWhiteSpace(source))
                return string.Empty;

            return "item." + LocalizationManager.NormalizeKey(QuestStep.FormatItemName(source));
        }
    }
}
