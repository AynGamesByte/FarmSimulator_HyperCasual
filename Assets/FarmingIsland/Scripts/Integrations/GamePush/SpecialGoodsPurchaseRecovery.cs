using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>Restores permanent shop entitlements even if the shop is never opened.</summary>
    public static class SpecialGoodsPurchaseRecovery
    {
        private static SpecialGoodsCatalog catalog;
        private static bool restoring;

        public static void RestorePermanentPurchases(GamePushService service)
        {
            IslandManager manager = IslandManager.Instance;
            if (restoring || service == null || manager == null || !manager.IsGameDataLoaded)
                return;

            if (catalog == null)
                catalog = Resources.Load<SpecialGoodsCatalog>("Data/SpecialGoodsCatalog");
            if (catalog == null)
                return;

            restoring = true;
            try
            {
                bool changed = false;
                for (int i = 0; i < catalog.Offers.Count; i++)
                {
                    SpecialGoodsOffer offer = catalog.Offers[i];
                    if (offer == null || !offer.IsValid || !offer.IsOneTimePurchase
                        || !offer.RealMoneyPurchaseEnabled
                        || SpecialGoodsProgression.IsOwned(offer)
                        || !service.HasVerifiedPermanentPurchase(offer.GamePushProductTag))
                    {
                        continue;
                    }

                    changed |= SpecialGoodsProgression.TryGrant(offer, null);
                }

                if (changed)
                    manager.SaveGameNow();
            }
            finally
            {
                restoring = false;
            }
        }
    }
}
