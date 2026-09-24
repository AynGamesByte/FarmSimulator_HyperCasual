namespace CryingSnow.FarmingIsland
{
    public static class QuestEvents
    {
        public static event System.Action<QuestType, int> OnProgress;
        public static event System.Action<string, int> OnItemCollected;
        public static event System.Action<string, int> OnManualItemCollected;
        public static event System.Action<QuestType, int> OnPlayerProgress;
        public static event System.Action<QuestType, string, int> OnPlayerItemProgress;
        public static event System.Action<QuestStep> OnContentUnlocked;

        public static void Report(QuestType type, int amount = 1)
        {
            if (amount <= 0) return;
            OnProgress?.Invoke(type, amount);
        }

        public static void ReportItemCollected(string itemId, int amount = 1)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return;
            OnItemCollected?.Invoke(itemId, amount);
        }

        public static void ReportManualItemCollected(
            string itemId,
            int amount = 1)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return;
            OnManualItemCollected?.Invoke(itemId, amount);
        }

        public static void ReportPlayerAction(QuestType type, int amount = 1)
        {
            if (amount <= 0) return;

            OnProgress?.Invoke(type, amount);
            OnPlayerProgress?.Invoke(type, amount);
        }

        public static void ReportPlayerItemProgress(
            QuestType type,
            string itemId,
            int amount = 1)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return;

            OnPlayerItemProgress?.Invoke(type, itemId, amount);
        }

        public static void ReportContentUnlocked(QuestStep questStep)
        {
            if (questStep == null) return;
            OnContentUnlocked?.Invoke(questStep);
        }
    }

    public interface IQuestContentSource
    {
        bool TryCreateQuestStep(out QuestStep questStep);
    }
}
