using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu(menuName = "Farming Island/Daily Quest Config")]
    public class DailyQuestConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int activeQuestCount = 3;
        [SerializeField] private List<DailyQuestDefinition> definitions = new List<DailyQuestDefinition>();
        [SerializeField] private List<RewardData> completionRewards = new List<RewardData>();

        public int ActiveQuestCount => activeQuestCount;
        public IReadOnlyList<RewardData> CompletionRewards => completionRewards;
        public bool HasCompletionRewards => completionRewards != null && completionRewards.Count > 0;

        public DailyQuestDefinition FindDefinition(string definitionId)
        {
            if (string.IsNullOrEmpty(definitionId) || definitions == null) return null;

            for (int i = 0; i < definitions.Count; i++)
            {
                DailyQuestDefinition definition = definitions[i];
                if (definition != null && definition.Id == definitionId)
                    return definition;
            }

            return null;
        }

        public void GetValidDefinitions(List<DailyQuestDefinition> results)
        {
            if (results == null) return;

            results.Clear();
            if (definitions == null) return;

            for (int i = 0; i < definitions.Count; i++)
            {
                DailyQuestDefinition definition = definitions[i];
                if (definition != null && definition.IsValid)
                    results.Add(definition);
            }
        }
    }
}
