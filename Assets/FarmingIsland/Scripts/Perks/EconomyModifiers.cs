using System;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class EconomyModifiers
    {
        public static int GetMerchantSaleValue(ItemData item, int amount)
        {
            if (item == null
                || !item.CanBeSold
                || item.Price <= 0
                || amount <= 0)
                return 0;

            long baseValue = (long)item.Price * amount;
            return ApplyCoinMultiplier(
                baseValue,
                PerkEffects.GetMultiplier(
                    PerkEffectType.MerchantSaleMultiplier));
        }

        public static int GetOrderCoinReward(int baseReward)
        {
            if (baseReward <= 0) return 0;

            return ApplyCoinMultiplier(
                baseReward,
                PerkEffects.GetMultiplier(
                    PerkEffectType.OrderCoinRewardMultiplier));
        }

        private static int ApplyCoinMultiplier(
            long baseValue,
            float multiplier)
        {
            if (baseValue <= 0) return 0;

            double modified = baseValue * Math.Max(0d, multiplier);
            double rounded = Math.Floor(modified + 0.5d);
            return rounded >= int.MaxValue
                ? int.MaxValue
                : Mathf.Max(0, (int)rounded);
        }
    }
}
