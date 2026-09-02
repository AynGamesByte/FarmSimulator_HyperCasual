using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class PerkEffects
    {
        public static float GetMultiplier(PerkEffectType effectType)
        {
            float value = PerkManager.Instance != null
                ? PerkManager.Instance.GetEffectValue(effectType, 1f)
                : 1f;
            return Mathf.Max(0.01f, value);
        }

        public static float GetChance(PerkEffectType effectType)
        {
            float value = PerkManager.Instance != null
                ? PerkManager.Instance.GetEffectValue(effectType, 0f)
                : 0f;
            return Mathf.Clamp01(value);
        }

        public static float GetDiscount(PerkEffectType effectType)
        {
            float value = PerkManager.Instance != null
                ? PerkManager.Instance.GetEffectValue(effectType, 0f)
                : 0f;
            return Mathf.Clamp(value, 0f, 0.95f);
        }

        public static bool Roll(PerkEffectType effectType)
        {
            float chance = GetChance(effectType);
            return chance > 0f && Random.value < chance;
        }

        public static int ApplyRoundedMultiplier(int baseValue, float multiplier)
        {
            if (baseValue <= 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(baseValue * Mathf.Max(0f, multiplier)));
        }

        public static int ApplyDiscount(int baseCost, float discount)
        {
            if (baseCost <= 0) return 0;

            int discounted = Mathf.CeilToInt(
                baseCost * (1f - Mathf.Clamp(discount, 0f, 0.95f)));
            return Mathf.Max(1, discounted);
        }
    }
}
