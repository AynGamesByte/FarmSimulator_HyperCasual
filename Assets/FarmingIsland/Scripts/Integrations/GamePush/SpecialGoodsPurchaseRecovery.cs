using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Restores permanent entitlements and finishes interrupted consumable
    /// deliveries. A consumable receipt is only consumed after its reward and
    /// delivery marker have reached the acknowledged GamePush snapshot.
    /// </summary>
    public static class SpecialGoodsPurchaseRecovery
    {
        private const string CatalogResourcePath = "Data/SpecialGoodsCatalog";

        private const float RecoveryRetryDelay = 10f;
        private static readonly Dictionary<string, float> automaticRecoveryAttempts =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        private static SpecialGoodsCatalog catalog;
        private static bool restoringPermanent;

        public static void RestorePermanentPurchases(GamePushService service)
        {
            IslandManager manager = IslandManager.Instance;
            if (restoringPermanent
                || service == null
                || manager == null
                || !manager.IsGameDataLoaded)
            {
                return;
            }

            EnsureCatalog();
            if (catalog == null)
                return;

            restoringPermanent = true;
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
                restoringPermanent = false;
            }
        }

        public static bool BeginConsumableDelivery(
            SpecialGoodsOffer offer,
            Inventory inventory,
            Action<bool> onSaved)
        {
            IslandManager manager = IslandManager.Instance;
            if (offer == null
                || offer.IsOneTimePurchase
                || !offer.RealMoneyPurchaseEnabled
                || manager == null
                || !manager.IsGameDataLoaded
                || onSaved == null)
            {
                return false;
            }

            MonetizationProgressData progress =
                manager.LoadMonetizationProgressData();
            GamePushService service = GamePushService.Instance;
            if (service != null && service.GetUnconsumedPurchaseCount(offer.GamePushProductTag) > 1)
                return false;
            string receiptKey = service?.GetPurchaseReceiptKey(offer.GamePushProductTag) ?? string.Empty;
#if !UNITY_EDITOR && UNITY_WEBGL
            if (string.IsNullOrEmpty(receiptKey)) return false;
#endif
            PendingConsumablePurchaseData pending =
                FindPending(progress, offer.GamePushProductTag);
            if (pending != null && pending.RewardGranted
                && (string.IsNullOrEmpty(pending.ReceiptKey) || pending.ReceiptKey != receiptKey))
            {
                // The SDK exposes no guaranteed transaction ID. Do not interpret a
                // changed fingerprint or a legacy tag-only grant as a new payment.
                Debug.LogWarning($"[GamePush IAP] Ambiguous granted journal for {offer.GamePushProductTag}; keeping receipt unconsumed.");
                return false;
            }

            bool journalChanged = pending == null || pending.ReceiptKey != receiptKey;
            if (pending == null)
            {
                pending = new PendingConsumablePurchaseData(
                    offer.GamePushProductTag,
                    offer.OfferId);
                progress.PendingConsumablePurchases.Add(pending);
            }

            pending.ReceiptKey = receiptKey; // Bind only an ungranted journal to the available receipt.

            if (!pending.RewardGranted)
            {
                if (!SpecialGoodsProgression.CanGrant(offer, inventory))
                {
                    // Keep a durable marker and the platform receipt. Delivery
                    // can resume after the player frees inventory capacity.
                    if (journalChanged) manager.SaveGameNow();
                    return false;
                }

                if (!SpecialGoodsProgression.TryGrant(offer, inventory))
                    return false;

                pending.RewardGranted = true;
            }

            // Only successful Sync of the snapshot containing this grant acknowledges delivery.
            return manager.SaveGameNow(onSaved);
        }

        public static bool HasPendingConsumablePurchase(string productTag)
        {
            IslandManager manager = IslandManager.Instance;
            if (manager == null || !manager.IsGameDataLoaded)
                return false;

            return FindPending(
                manager.LoadMonetizationProgressData(),
                productTag) != null;
        }

        public static void CompleteConsumedPurchase(
            string productTag,
            string receiptKey = null,
            Action<bool> onSaved = null)
        {
            IslandManager manager = IslandManager.Instance;
            if (manager == null || !manager.IsGameDataLoaded)
            {
                onSaved?.Invoke(false);
                return;
            }

            MonetizationProgressData progress = manager.LoadMonetizationProgressData();
            PendingConsumablePurchaseData pending = FindPending(progress, productTag);
            if (receiptKey != null && (pending == null || pending.ReceiptKey != receiptKey))
            {
                onSaved?.Invoke(false);
                return;
            }
            RemovePending(progress, productTag);
            // Also commits a previously removed but not yet acknowledged marker.
            // The caller has either consumed the receipt or freshly verified its absence.
            manager.SaveGameNow(onSaved);
        }

        public static void RestoreConsumablePurchases(
            GamePushService service,
            Inventory inventory)
        {
            IslandManager manager = IslandManager.Instance;
            if (service == null
                || service.IsPurchaseInProgress
                || manager == null
                || !manager.IsGameDataLoaded
                || inventory == null
                || !inventory.IsInitialized)
            {
                return;
            }

            EnsureCatalog();
            if (catalog == null)
                return;

            MonetizationProgressData progress =
                manager.LoadMonetizationProgressData();
            bool removedStalePending = false;
            for (int i = progress.PendingConsumablePurchases.Count - 1;
                 i >= 0;
                 i--)
            {
                PendingConsumablePurchaseData pending =
                    progress.PendingConsumablePurchases[i];
                if (pending == null
                    || string.IsNullOrWhiteSpace(pending.ProductTag)
                    || !service.HasUnconsumedPurchase(pending.ProductTag))
                {
                    progress.PendingConsumablePurchases.RemoveAt(i);
                    removedStalePending = true;
                }
            }

            if (removedStalePending)
                manager.SaveGameNow();

            for (int i = 0; i < catalog.Offers.Count; i++)
            {
                SpecialGoodsOffer offer = catalog.Offers[i];
                if (offer == null
                    || !offer.IsValid
                    || offer.IsOneTimePurchase
                    || !offer.RealMoneyPurchaseEnabled
                    || !service.HasUnconsumedPurchase(offer.GamePushProductTag)
                    || (automaticRecoveryAttempts.TryGetValue(offer.GamePushProductTag, out float retryAt)
                        && Time.unscaledTime < retryAt))
                {
                    continue;
                }

                // A failed Fetch/Sync/Consume must not suppress this paid receipt for the whole session.
                automaticRecoveryAttempts[offer.GamePushProductTag] = Time.unscaledTime + RecoveryRetryDelay;
                bool started = service.TryResumeConsumablePurchase(
                    offer.GamePushProductTag,
                    deliveryCompleted => BeginConsumableDelivery(
                        offer,
                        inventory,
                        deliveryCompleted));
                if (!started)
                    automaticRecoveryAttempts.Remove(offer.GamePushProductTag);

                // GP_Payments stores one set of callbacks, so transactions
                // must be completed serially.
                return;
            }
        }

        internal static bool HasUnconsumedConsumables(GamePushService service)
        {
            EnsureCatalog();
            if (catalog == null || service == null) return false;
            for (int i = 0; i < catalog.Offers.Count; i++)
            {
                SpecialGoodsOffer offer = catalog.Offers[i];
                if (offer != null && offer.IsValid && !offer.IsOneTimePurchase
                    && offer.RealMoneyPurchaseEnabled
                    && service.HasUnconsumedPurchase(offer.GamePushProductTag))
                    return true;
            }
            return false;
        }

        private static PendingConsumablePurchaseData FindPending(
            MonetizationProgressData progress,
            string productTag)
        {
            if (progress == null || progress.PendingConsumablePurchases == null)
                return null;

            for (int i = 0; i < progress.PendingConsumablePurchases.Count; i++)
            {
                PendingConsumablePurchaseData pending =
                    progress.PendingConsumablePurchases[i];
                if (pending != null
                    && string.Equals(
                        pending.ProductTag,
                        productTag,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return pending;
                }
            }

            return null;
        }

        private static bool RemovePending(
            MonetizationProgressData progress,
            string productTag)
        {
            if (progress == null
                || progress.PendingConsumablePurchases == null
                || string.IsNullOrWhiteSpace(productTag))
            {
                return false;
            }

            bool removed = false;
            for (int i = progress.PendingConsumablePurchases.Count - 1;
                 i >= 0;
                 i--)
            {
                PendingConsumablePurchaseData pending =
                    progress.PendingConsumablePurchases[i];
                if (pending == null
                    || string.Equals(
                        pending.ProductTag,
                        productTag,
                        StringComparison.OrdinalIgnoreCase))
                {
                    progress.PendingConsumablePurchases.RemoveAt(i);
                    removed = true;
                }
            }

            return removed;
        }

        public static void ResetRecoveryAttempts()
        {
            automaticRecoveryAttempts.Clear();
        }

        private static void EnsureCatalog()
        {
            if (catalog == null)
            {
                catalog = Resources.Load<SpecialGoodsCatalog>(
                    CatalogResourcePath);
            }
        }
    }
}
