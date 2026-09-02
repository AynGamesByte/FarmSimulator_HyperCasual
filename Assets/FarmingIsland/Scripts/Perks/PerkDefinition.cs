using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum PerkId
    {
        WithTheWind,
        BigGardenBed,
        FullPressure,
        AppleOfTheTree,
        StrongWorkers,
        Resourceful,
        OneMoreWontHurt,
        BitingLikeCrazy,
        ExtraServing,
        BuildSmart,
        GoldenHands,
        GoodDeal
    }

    public enum PerkEffectType
    {
        MovementSpeedMultiplier,
        PlayerPlantingRadiusMultiplier,
        WateringSpeedMultiplier,
        FruitShakeSpeedMultiplier,
        FruitRegrowthSpeedMultiplier,
        WorkerCarryCapacityMultiplier,
        GatherExtraResourceChance,
        AnimalExtraProductChance,
        FishExtraCatchChance,
        FishRespawnSpeedMultiplier,
        KitchenExtraPortionChance,
        BuildingUpgradeDiscount,
        ToolUpgradeDiscount,
        MerchantSaleMultiplier,
        OrderCoinRewardMultiplier
    }

    [Serializable]
    public class PerkEffectValue
    {
        [SerializeField] private PerkEffectType effect;
        [SerializeField] private float value;

        public PerkEffectType Effect => effect;
        public float Value => value;
    }

    [Serializable]
    public class PerkLevelDefinition
    {
        private static readonly IReadOnlyList<PerkEffectValue> EmptyEffects =
            new List<PerkEffectValue>(0);

        [SerializeField, Min(1)] private int cost = 1;
        [SerializeField] private List<PerkEffectValue> effects =
            new List<PerkEffectValue>();

        public int Cost => Mathf.Max(1, cost);
        public IReadOnlyList<PerkEffectValue> Effects =>
            effects ?? EmptyEffects;

        public bool TryGetEffect(
            PerkEffectType effectType,
            out float value)
        {
            if (effects != null)
            {
                for (int i = 0; i < effects.Count; i++)
                {
                    PerkEffectValue effect = effects[i];
                    if (effect == null || effect.Effect != effectType)
                        continue;

                    value = effect.Value;
                    return true;
                }
            }

            value = 0f;
            return false;
        }
    }

    [Serializable]
    public class PerkDefinition
    {
        private static readonly IReadOnlyList<PerkLevelDefinition> EmptyLevels =
            new List<PerkLevelDefinition>(0);

        [SerializeField] private PerkId id;
        [SerializeField] private LocalizedString displayName;
        [SerializeField] private LocalizedString description;
        [SerializeField] private Sprite icon;
        [SerializeField] private List<PerkLevelDefinition> levels =
            new List<PerkLevelDefinition>();

        public PerkId Id => id;
        public string DisplayName => displayName.Get(id.ToString());
        public string Description => description.Get(string.Empty);
        public Sprite Icon => icon;
        public IReadOnlyList<PerkLevelDefinition> Levels =>
            levels ?? EmptyLevels;
        public int MaxLevel => levels != null ? levels.Count : 0;

        public PerkLevelDefinition GetLevel(int level)
        {
            if (levels == null || level <= 0 || level > levels.Count)
                return null;

            return levels[level - 1];
        }

        public bool TryGetEffect(
            int level,
            PerkEffectType effectType,
            out float value)
        {
            PerkLevelDefinition levelDefinition = GetLevel(level);
            if (levelDefinition != null)
                return levelDefinition.TryGetEffect(effectType, out value);

            value = 0f;
            return false;
        }
    }

}
