using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class PerkUiFormatting
    {
        private static readonly StringBuilder Builder = new StringBuilder(96);

        public static string Roman(int level)
        {
            switch (level)
            {
                case 1: return "I";
                case 2: return "II";
                case 3: return "III";
                default: return "—";
            }
        }

        public static string FormatLevel(
            PerkLevelDefinition level,
            bool compact = false)
        {
            if (level == null)
                return Localized("НЕТ", "NONE");

            Builder.Clear();
            IReadOnlyList<PerkEffectValue> effects = level.Effects;
            for (int i = 0; i < effects.Count; i++)
            {
                PerkEffectValue effect = effects[i];
                if (effect == null) continue;

                if (Builder.Length > 0)
                    Builder.Append(compact ? " / " : "\n");

                Builder.Append(FormatValue(effect.Effect, effect.Value));
                Builder.Append(' ');
                Builder.Append(GetEffectLabel(effect.Effect, compact));
            }

            return Builder.Length > 0
                ? Builder.ToString()
                : Localized("НЕТ", "NONE");
        }

        private static string FormatValue(PerkEffectType effect, float value)
        {
            bool isMultiplier = effect == PerkEffectType.MovementSpeedMultiplier
                || effect == PerkEffectType.PlayerPlantingRadiusMultiplier
                || effect == PerkEffectType.WateringSpeedMultiplier
                || effect == PerkEffectType.FruitShakeSpeedMultiplier
                || effect == PerkEffectType.FruitRegrowthSpeedMultiplier
                || effect == PerkEffectType.WorkerCarryCapacityMultiplier
                || effect == PerkEffectType.FishRespawnSpeedMultiplier
                || effect == PerkEffectType.MerchantSaleMultiplier
                || effect == PerkEffectType.OrderCoinRewardMultiplier;
            bool isDiscount = effect == PerkEffectType.BuildingUpgradeDiscount
                || effect == PerkEffectType.ToolUpgradeDiscount;

            float normalized = isMultiplier ? value - 1f : value;
            int percent = Mathf.RoundToInt(Mathf.Abs(normalized) * 100f);
            return isDiscount
                ? $"-{percent}%"
                : $"+{percent}%";
        }

        private static string GetEffectLabel(
            PerkEffectType effect,
            bool compact)
        {
            switch (effect)
            {
                case PerkEffectType.MovementSpeedMultiplier:
                    return Localized("СКОРОСТИ", "SPEED");
                case PerkEffectType.PlayerPlantingRadiusMultiplier:
                    return Localized("РАДИУСА ПОСАДКИ", "PLANTING RADIUS");
                case PerkEffectType.WateringSpeedMultiplier:
                    return Localized("СКОРОСТИ ПОЛИВА", "WATERING SPEED");
                case PerkEffectType.FruitShakeSpeedMultiplier:
                    return compact
                        ? Localized("СБОРА", "HARVEST")
                        : Localized("СКОРОСТИ СБОРА", "HARVEST SPEED");
                case PerkEffectType.FruitRegrowthSpeedMultiplier:
                    return compact
                        ? Localized("РОСТА", "REGROWTH")
                        : Localized("ВОССТАНОВЛЕНИЯ", "REGROWTH");
                case PerkEffectType.WorkerCarryCapacityMultiplier:
                    return compact
                        ? Localized("ПЕРЕНОСА", "CARRY")
                        : Localized("ВМЕСТИМОСТИ", "CARRY CAPACITY");
                case PerkEffectType.GatherExtraResourceChance:
                    return Localized("ШАНС +1 РЕСУРСА", "CHANCE FOR +1 RESOURCE");
                case PerkEffectType.AnimalExtraProductChance:
                    return Localized("ШАНС +1 ПРОДУКТА", "CHANCE FOR +1 PRODUCT");
                case PerkEffectType.FishExtraCatchChance:
                    return Localized("ШАНС +1 РЫБЫ", "CHANCE FOR +1 FISH");
                case PerkEffectType.FishRespawnSpeedMultiplier:
                    return compact
                        ? Localized("ПОЯВЛЕНИЯ", "RESPAWN")
                        : Localized("СКОРОСТИ ПОЯВЛЕНИЯ", "RESPAWN SPEED");
                case PerkEffectType.KitchenExtraPortionChance:
                    return Localized("ШАНС +1 ПОРЦИИ", "CHANCE FOR +1 PORTION");
                case PerkEffectType.BuildingUpgradeDiscount:
                    return Localized("ЦЕНЫ ЗДАНИЙ", "BUILDING COST");
                case PerkEffectType.ToolUpgradeDiscount:
                    return Localized("ЦЕНЫ ИНСТРУМЕНТОВ", "TOOL COST");
                case PerkEffectType.MerchantSaleMultiplier:
                    return compact
                        ? Localized("ПРОДАЖА", "SALES")
                        : Localized("МОНЕТ ЗА ПРОДАЖУ", "SALE COINS");
                case PerkEffectType.OrderCoinRewardMultiplier:
                    return Localized("МОНЕТ ЗА ЗАКАЗЫ", "ORDER COINS");
                default:
                    return string.Empty;
            }
        }

        public static string Localized(string russian, string english)
        {
            return LocalizationManager.CurrentLanguage == GameLanguage.Russian
                ? russian
                : english;
        }
    }
}
