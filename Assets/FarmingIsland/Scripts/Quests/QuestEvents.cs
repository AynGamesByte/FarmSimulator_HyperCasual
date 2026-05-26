namespace CryingSnow.FarmingIsland
{
    public static class QuestEvents
    {
        public static event System.Action<QuestType, int> OnProgress;

        public static void Report(QuestType type, int amount = 1)
        {
            if (amount <= 0) return;
            OnProgress?.Invoke(type, amount);
        }
    }
}
