using System;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum SpecialGoodsToolStyle
    {
        Default,
        Rare,
        Premium
    }

    /// <summary>
    /// Grants validated shop rewards into the current save. Diamond purchases
    /// debit and grant together; the caller then persists them in one snapshot.
    /// No GameData is cached across scene loads or cloud-save replacement.
    /// </summary>
    public static class SpecialGoodsProgression
    {
        public static event Action Changed;
        private static bool buyingWithDiamonds;

        public static int ExtraBackpackSlots => GetProgressData()?.BonusBackpackSlots ?? 0;
        public static float MovementSpeedMultiplier =>
            1f + (GetProgressData()?.SpecialGoodsMoveSpeedBonus ?? 0f);
        public static float HarvestSpeedMultiplier =>
            1f + (GetProgressData()?.SpecialGoodsHarvestSpeedBonus ?? 0f);

        public static SpecialGoodsToolStyle ToolStyle
        {
            get
            {
                MonetizationProgressData progress = GetProgressData();
                if (progress == null) return SpecialGoodsToolStyle.Default;
                if (progress.PremiumToolSetUnlocked) return SpecialGoodsToolStyle.Premium;
                return progress.RareToolSetUnlocked
                    ? SpecialGoodsToolStyle.Rare
                    : SpecialGoodsToolStyle.Default;
            }
        }

        public static bool IsOwned(SpecialGoodsOffer offer)
        {
            if (offer == null || !offer.IsOneTimePurchase) return false;

            MonetizationProgressData progress = GetProgressData();
            if (progress == null) return false;
            if (progress.OwnedSpecialGoodsOfferIds.Contains(offer.OfferId)) return true;

            switch (offer.RewardType)
            {
                case SpecialGoodsRewardType.RareToolSet:
                    return progress.RareToolSetUnlocked;
                case SpecialGoodsRewardType.SpeedPotion:
                    return progress.SpeedPotionUnlocked;
                case SpecialGoodsRewardType.PremiumToolSet:
                    return progress.PremiumToolSetUnlocked;
                default:
                    return false;
            }
        }

        public static bool CanGrant(SpecialGoodsOffer offer, Inventory inventory)
        {
            IslandManager manager = IslandManager.Instance;
            if (offer == null || !offer.IsValid
                || manager == null || !manager.IsGameDataLoaded)
            {
                return false;
            }

            // Restore callbacks are idempotent and must work without a player.
            if (IsOwned(offer)) return true;

            switch (offer.RewardType)
            {
                case SpecialGoodsRewardType.Item:
                    return IsPlayerInventory(inventory)
                        && inventory.CanAddItem(offer.Item.ItemId, offer.Amount)
                        && (!CoreResourceCatalog.Contains(offer.Item.ItemId)
                            || CanAddCoreResource(manager, offer.Item.ItemId, offer.Amount));

                case SpecialGoodsRewardType.CoreResourceBundle:
                    for (int i = 0; i < CoreResourceCatalog.OrderedItemIds.Count; i++)
                    {
                        if (!CanAddCoreResource(manager,
                                CoreResourceCatalog.OrderedItemIds[i], offer.Amount))
                        {
                            return false;
                        }
                    }
                    return true;

                case SpecialGoodsRewardType.BackpackSlots:
                    return IsPlayerInventory(inventory)
                        && offer.Amount <= int.MaxValue - inventory.MaxSlots
                        && offer.Amount <= int.MaxValue - ExtraBackpackSlots;

                case SpecialGoodsRewardType.RareToolSet:
                case SpecialGoodsRewardType.SpeedPotion:
                case SpecialGoodsRewardType.PremiumToolSet:
                    return true;

                default:
                    return false;
            }
        }

        public static bool TryBuyWithDiamonds(SpecialGoodsOffer offer, Inventory inventory)
        {
            return TryBuyWithDiamonds(
                offer,
                inventory,
                usePaymentFallbackPrice: false);
        }

        public static bool TryBuyWithDiamonds(
            SpecialGoodsOffer offer,
            Inventory inventory,
            bool usePaymentFallbackPrice)
        {
            bool purchaseEnabled = offer != null
                && (usePaymentFallbackPrice
                    ? offer.PaymentFallbackDiamondPurchaseEnabled
                    : offer.DiamondPurchaseEnabled);
            if (buyingWithDiamonds || !purchaseEnabled
                || IsOwned(offer) || !CanGrant(offer, inventory))
            {
                return false;
            }

            IslandManager manager = IslandManager.Instance;
            if (manager == null)
                return false;

            int price = usePaymentFallbackPrice
                ? offer.PaymentFallbackDiamondPrice
                : offer.DiamondPrice;
            buyingWithDiamonds = true;
            try
            {
                if (!manager.SpendDiamonds(price))
                    return false;

                if (TryGrant(offer, inventory))
                    return true;

                manager.AddDiamonds(price);
                return false;
            }
            finally
            {
                buyingWithDiamonds = false;
            }
        }

        public static bool TryGrant(SpecialGoodsOffer offer, Inventory inventory)
        {
            if (!CanGrant(offer, inventory)) return false;
            if (IsOwned(offer)) return true;

            MonetizationProgressData progress = GetProgressData();
            IslandManager manager = IslandManager.Instance;

            switch (offer.RewardType)
            {
                case SpecialGoodsRewardType.Item:
                    if (!inventory.TryAddRewardItem(offer.Item.ItemId, offer.Amount))
                        return false;
                    break;

                case SpecialGoodsRewardType.CoreResourceBundle:
                    // Validate every balance before changing any of them. These
                    // resources already have their own wallet and HUD events.
                    for (int i = 0; i < CoreResourceCatalog.OrderedItemIds.Count; i++)
                        manager.AddCoreResource(CoreResourceCatalog.OrderedItemIds[i], offer.Amount);
                    break;

                case SpecialGoodsRewardType.BackpackSlots:
                    progress.BonusBackpackSlots += offer.Amount;
                    break;

                case SpecialGoodsRewardType.RareToolSet:
                    progress.RareToolSetUnlocked = true;
                    break;

                case SpecialGoodsRewardType.SpeedPotion:
                    progress.SpeedPotionUnlocked = true;
                    progress.SpecialGoodsMoveSpeedBonus = offer.MoveSpeedBonus;
                    break;

                case SpecialGoodsRewardType.PremiumToolSet:
                    progress.PremiumToolSetUnlocked = true;
                    progress.SpecialGoodsHarvestSpeedBonus = offer.HarvestSpeedBonus;
                    break;

                default:
                    return false;
            }

            if (offer.IsOneTimePurchase)
                progress.OwnedSpecialGoodsOfferIds.Add(offer.OfferId);

            Changed?.Invoke();
            return true;
        }

        private static bool CanAddCoreResource(IslandManager manager, string itemId, int amount)
        {
            return amount > 0 && amount <= int.MaxValue - manager.GetCoreResourceAmount(itemId);
        }

        private static bool IsPlayerInventory(Inventory inventory)
        {
            return inventory != null && inventory.CompareTag("Player");
        }

        private static MonetizationProgressData GetProgressData()
        {
            IslandManager manager = IslandManager.Instance;
            return manager != null && manager.IsGameDataLoaded
                ? manager.LoadMonetizationProgressData()
                : null;
        }
    }
}
