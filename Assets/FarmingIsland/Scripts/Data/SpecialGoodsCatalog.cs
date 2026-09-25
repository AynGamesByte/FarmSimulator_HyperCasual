using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    // Keep Item at zero so existing serialized construction offers stay valid.
    public enum SpecialGoodsRewardType
    {
        Item = 0,
        CoreResourceBundle = 1,
        BackpackSlots = 2,
        RareToolSet = 3,
        SpeedPotion = 4,
        PremiumToolSet = 5
    }

    [Serializable]
    public sealed class SpecialGoodsOffer
    {
        [SerializeField] private string offerId;
        [SerializeField] private SpecialGoodsRewardType rewardType;
        [SerializeField] private ItemData item;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private Sprite icon;
        [SerializeField] private LocalizedString displayName;
        [SerializeField] private LocalizedString description;

        [Header("Permanent bonuses (fraction: 0.15 = 15%)")]
        [SerializeField, Range(0f, 1f)] private float moveSpeedBonus = 0.15f;
        [SerializeField, Range(0f, 1f)] private float harvestSpeedBonus = 0.1f;

        [Header("Diamond purchase")]
        [SerializeField] private bool diamondPurchaseEnabled = true;
        [SerializeField, Min(1)] private int diamondPrice = 1;

        [Header("GamePush purchase")]
        [SerializeField] private bool realMoneyPurchaseEnabled = true;
        [SerializeField] private string gamePushProductTag;
        [SerializeField, Min(1), Tooltip(
            "Diamond price used instead of the GamePush payment when the active platform does not support payments.")]
        private int paymentFallbackDiamondPrice = 400;

        public string OfferId => offerId ?? string.Empty;
        public SpecialGoodsRewardType RewardType => rewardType;
        public ItemData Item => item;
        public int Amount => Mathf.Max(1, amount);
        public Sprite Icon => icon != null ? icon : item != null ? item.Icon : null;
        public string DisplayName => displayName.Get(item != null ? item.DisplayName : OfferId);
        public float MoveSpeedBonus => Mathf.Clamp01(moveSpeedBonus);
        public float HarvestSpeedBonus => Mathf.Clamp01(harvestSpeedBonus);
        public bool IsOneTimePurchase => rewardType == SpecialGoodsRewardType.RareToolSet
            || rewardType == SpecialGoodsRewardType.SpeedPotion
            || rewardType == SpecialGoodsRewardType.PremiumToolSet;

        public string Description
        {
            get
            {
                string format = description.Get();
                if (string.IsNullOrEmpty(format))
                    return rewardType == SpecialGoodsRewardType.Item ? $"x{Amount}" : string.Empty;

                int value = rewardType == SpecialGoodsRewardType.SpeedPotion
                    ? Mathf.RoundToInt(MoveSpeedBonus * 100f)
                    : rewardType == SpecialGoodsRewardType.PremiumToolSet
                        ? Mathf.RoundToInt(HarvestSpeedBonus * 100f)
                        : Amount;
                try
                {
                    return string.Format(format, value);
                }
                catch (FormatException)
                {
                    return format;
                }
            }
        }
        public bool DiamondPurchaseEnabled => diamondPurchaseEnabled
            && diamondPrice > 0;
        public int DiamondPrice => Mathf.Max(1, diamondPrice);
        public bool RealMoneyPurchaseEnabled => realMoneyPurchaseEnabled
            && !string.IsNullOrWhiteSpace(gamePushProductTag);
        public string GamePushProductTag => gamePushProductTag ?? string.Empty;
        public bool PaymentFallbackDiamondPurchaseEnabled =>
            RealMoneyPurchaseEnabled && paymentFallbackDiamondPrice > 0;
        public int PaymentFallbackDiamondPrice =>
            Mathf.Max(1, paymentFallbackDiamondPrice);
        public bool IsValid => !string.IsNullOrWhiteSpace(offerId)
            && rewardType >= SpecialGoodsRewardType.Item
            && rewardType <= SpecialGoodsRewardType.PremiumToolSet
            && (rewardType != SpecialGoodsRewardType.Item
                || (item != null && !string.IsNullOrWhiteSpace(item.ItemId)))
            && (DiamondPurchaseEnabled || RealMoneyPurchaseEnabled);
    }

    [CreateAssetMenu(
        fileName = "SpecialGoodsCatalog",
        menuName = "Farming Island/Monetization/Special Goods Catalog")]
    public sealed class SpecialGoodsCatalog : ScriptableObject
    {
        [SerializeField] private List<SpecialGoodsOffer> offers =
            new List<SpecialGoodsOffer>();

        public IReadOnlyList<SpecialGoodsOffer> Offers => offers;
    }
}
