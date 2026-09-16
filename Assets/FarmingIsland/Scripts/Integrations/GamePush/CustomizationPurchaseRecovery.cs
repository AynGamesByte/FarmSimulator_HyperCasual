namespace CryingSnow.FarmingIsland
{
    /// <summary>Restores permanent costume purchases from platform receipts.</summary>
    public static class CustomizationPurchaseRecovery
    {
        private static bool restoring;

        public static void RestorePermanentPurchases(GamePushService service)
        {
            IslandManager islandManager = IslandManager.Instance;
            CustomizationManager customizationManager = CustomizationManager.Instance;
            CustomizationDatabase database = customizationManager != null
                ? customizationManager.Database
                : null;

            if (restoring
                || service == null
                || islandManager == null
                || !islandManager.IsGameDataLoaded
                || customizationManager == null
                || database == null)
            {
                return;
            }

            restoring = true;
            try
            {
                bool changed = false;
                for (int i = 0; i < database.items.Count; i++)
                {
                    CustomizationItem item = database.items[i];
                    if (item == null
                        || !item.IsRealMoneyPurchase
                        || string.IsNullOrWhiteSpace(item.gamePushProductTag)
                        || customizationManager.IsOwned(item)
                        || !service.HasVerifiedPermanentPurchase(item.gamePushProductTag))
                    {
                        continue;
                    }

                    changed |= customizationManager.GrantItem(item.id);
                }

                if (changed)
                    islandManager.SaveGameNow();
            }
            finally
            {
                restoring = false;
            }
        }
    }
}
