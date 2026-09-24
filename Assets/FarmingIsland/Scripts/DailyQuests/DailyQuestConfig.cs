using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum DailyQuestEconomicStage
    {
        Starting,
        BasicProduction,
        AnimalEconomy,
        Windmill,
        Kitchen
    }

    [CreateAssetMenu(menuName = "Farming Island/Daily Quest Config")]
    public class DailyQuestConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int activeQuestCount = 3;
        [SerializeField] private bool useBuiltInCatalog = true;
        [SerializeField] private List<DailyQuestDefinition> definitions = new List<DailyQuestDefinition>();

        [Header("Generated quest rewards")]
        [SerializeField, Min(1)] private int diamondRewardMin = 5;
        [SerializeField, Min(1)] private int diamondRewardMax = 8;
        [SerializeField, Min(1)] private int baseCoinReward = 600;
        [SerializeField, Min(1)] private int basicProductionCoinReward = 1500;
        [SerializeField, Min(1)] private int animalEconomyCoinReward = 4000;
        [SerializeField, Min(1)] private int windmillCoinReward = 8000;
        [SerializeField, Min(1)] private int kitchenCoinReward = 20000;
        [SerializeField, Range(0.5f, 1f)] private float coinRewardVarianceMin = 0.9f;
        [SerializeField, Range(1f, 1.5f)] private float coinRewardVarianceMax = 1.1f;
        [SerializeField, Min(1)] private int coinRewardRounding = 50;
        [SerializeField, Min(1)] private int maximumCoinReward = 40000;

        [Header("Completion reward")]
        [SerializeField, Min(1)] private int completionCycleLength = 3;
        [SerializeField] private List<RewardData> completionRewards = new List<RewardData>();

        public int ActiveQuestCount => activeQuestCount;
        public int DiamondRewardMin => Mathf.Max(1, diamondRewardMin);
        public int DiamondRewardMax => Mathf.Max(DiamondRewardMin, diamondRewardMax);
        public int BaseCoinReward => Mathf.Max(1, baseCoinReward);
        public float CoinRewardVarianceMin => Mathf.Clamp(coinRewardVarianceMin, 0.5f, 1f);
        public float CoinRewardVarianceMax => Mathf.Max(1f, coinRewardVarianceMax);
        public int CoinRewardRounding => Mathf.Max(1, coinRewardRounding);
        public int MaximumCoinReward => Mathf.Max(BaseCoinReward, maximumCoinReward);
        public int CompletionCycleLength => Mathf.Max(1, completionCycleLength);
        public IReadOnlyList<RewardData> CompletionRewards => completionRewards;
        public bool HasCompletionRewards => completionRewards != null && completionRewards.Count > 0;

        public int GetCoinRewardForStage(
            DailyQuestEconomicStage stage)
        {
            switch (stage)
            {
                case DailyQuestEconomicStage.Kitchen:
                    return Mathf.Max(
                        GetCoinRewardForStage(
                            DailyQuestEconomicStage.Windmill),
                        kitchenCoinReward);
                case DailyQuestEconomicStage.Windmill:
                    return Mathf.Max(
                        GetCoinRewardForStage(
                            DailyQuestEconomicStage.AnimalEconomy),
                        windmillCoinReward);
                case DailyQuestEconomicStage.AnimalEconomy:
                    return Mathf.Max(
                        GetCoinRewardForStage(
                            DailyQuestEconomicStage.BasicProduction),
                        animalEconomyCoinReward);
                case DailyQuestEconomicStage.BasicProduction:
                    return Mathf.Max(
                        BaseCoinReward,
                        basicProductionCoinReward);
                default:
                    return BaseCoinReward;
            }
        }

        public DailyQuestDefinition FindDefinition(string definitionId)
        {
            if (string.IsNullOrEmpty(definitionId)) return null;

            if (useBuiltInCatalog)
            {
                IReadOnlyList<DailyQuestDefinition> catalog = DailyQuestCatalog.Definitions;
                for (int i = 0; i < catalog.Count; i++)
                {
                    DailyQuestDefinition definition = catalog[i];
                    if (definition != null && definition.Id == definitionId)
                        return definition;
                }

                return null;
            }

            if (definitions == null) return null;

            for (int i = 0; i < definitions.Count; i++)
            {
                DailyQuestDefinition definition = definitions[i];
                if (definition != null && definition.Id == definitionId)
                    return definition;
            }

            return null;
        }

        public void GetValidDefinitions(
            List<DailyQuestDefinition> results,
            int playerLevel,
            HashSet<string> discoveredItemIds)
        {
            if (results == null) return;

            results.Clear();

            if (useBuiltInCatalog)
            {
                IReadOnlyList<DailyQuestDefinition> catalog = DailyQuestCatalog.Definitions;
                for (int i = 0; i < catalog.Count; i++)
                {
                    DailyQuestDefinition definition = catalog[i];
                    if (definition != null && definition.IsAvailable(playerLevel, discoveredItemIds))
                        results.Add(definition);
                }

                return;
            }

            if (definitions == null) return;

            for (int i = 0; i < definitions.Count; i++)
            {
                DailyQuestDefinition definition = definitions[i];
                if (definition != null && definition.IsAvailable(playerLevel, discoveredItemIds))
                    results.Add(definition);
            }
        }
    }
}
