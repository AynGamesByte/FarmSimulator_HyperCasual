using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [Serializable]
    public sealed class SpecialGoodsOffer
    {
        [SerializeField] private string offerId;
        [SerializeField] private ItemData item;
        [SerializeField, Min(1)] private int amount = 1;

        [Header("Diamond purchase")]
        [SerializeField] private bool diamondPurchaseEnabled = true;
        [SerializeField, Min(1)] private int diamondPrice = 1;

        [Header("GamePush purchase")]
        [SerializeField] private bool realMoneyPurchaseEnabled = true;
        [SerializeField] private string gamePushProductTag;

        public string OfferId => offerId ?? string.Empty;
        public ItemData Item => item;
        public int Amount => Mathf.Max(1, amount);
        public bool DiamondPurchaseEnabled => diamondPurchaseEnabled
            && diamondPrice > 0;
        public int DiamondPrice => Mathf.Max(1, diamondPrice);
        public bool RealMoneyPurchaseEnabled => realMoneyPurchaseEnabled
            && !string.IsNullOrWhiteSpace(gamePushProductTag);
        public string GamePushProductTag => gamePushProductTag ?? string.Empty;
        public bool IsValid => item != null
            && !string.IsNullOrWhiteSpace(item.ItemId)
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
