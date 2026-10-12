from pathlib import Path
import sys, shutil
sys.path.insert(0,'tmp')
from save_refactor_tools import read, write, edit
paths=['Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushService.cs','Assets/FarmingIsland/Scripts/Integrations/GamePush/SpecialGoodsPurchaseRecovery.cs','Assets/FarmingIsland/Scripts/Data/SaveManager.cs']
for rel in paths:
    target=Path('tmp/receipt-audit-before')/rel
    target.parent.mkdir(parents=True,exist_ok=True)
    if not target.exists(): shutil.copy2(rel,target)
p=paths[0]
s=read(p)
a=s.index('        public bool TryPurchaseConsumable(')
b=s.index('        public string GetPurchaseReceiptKey(',a)
s=s[:a]+'''        public bool TryPurchaseConsumable(
            string productTag,
            Func<Action<bool>, bool> beginDelivery,
            Action<bool> onCompleted = null)
        {
            return BeginConsumableTransaction(productTag, beginDelivery, onCompleted, allowCheckout: true);
        }

        public bool TryResumeConsumablePurchase(
            string productTag,
            Func<Action<bool>, bool> beginDelivery,
            Action<bool> onCompleted = null)
        {
            return BeginConsumableTransaction(productTag, beginDelivery, onCompleted, allowCheckout: false);
        }

        private bool BeginConsumableTransaction(
            string productTag,
            Func<Action<bool>, bool> beginDelivery,
            Action<bool> onCompleted,
            bool allowCheckout)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            SaveManager saves = SaveManager.Instance;
            if (saves == null || !saves.CanPlay || saves.IsSyncing) return false;
            GameData purchaseData = saves.Data;
            bool SameProfile() => ReferenceEquals(saves.Data, purchaseData) && saves.IsProfileCurrent(saves.PlayerId);
            if (string.IsNullOrWhiteSpace(productTag)
                || beginDelivery == null
                || !ArePaymentsAvailable()
                || IsPurchaseInProgress
                || (allowCheckout && !TryGetPaymentProduct(productTag, out _)))
                return false;

            IsPurchaseInProgress = true;
            PaymentsChanged?.Invoke();
            string receiptKey = string.Empty;
            bool completed = false;
            bool deliveryStarted = false;
            bool consumptionStarted = false;
            void Complete(bool success)
            {
                if (completed) return;
                completed = true;
                CompletePurchase(success && SameProfile(), onCompleted);
            }

            void ConsumeAfterDelivery(bool deliverySaved)
            {
                if (completed) return;
                IsSavingConsumableProgress = false;
                if (!deliverySaved || !SameProfile()) { Complete(false); return; }
                if (consumptionStarted) return;
                consumptionStarted = true;
                GP_Payments.Consume(productTag, _ =>
                {
                    if (!SameProfile()) { Complete(false); return; }
                    // The transaction stays locked through the acknowledged journal cleanup.
                    RemoveConsumedPurchase(productTag);
                    IsSavingConsumableProgress = true;
                    SpecialGoodsPurchaseRecovery.CompleteConsumedPurchase(
                        productTag, receiptKey, cleaned => Complete(cleaned));
                }, () => Complete(false));
            }

            void Deliver()
            {
                if (completed || deliveryStarted) return;
                if (!SameProfile()) { Complete(false); return; }
                deliveryStarted = true;
                IsSavingConsumableProgress = true;
                try
                {
                    if (!beginDelivery(ConsumeAfterDelivery)) Complete(false);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    Complete(false);
                }
            }

            void ReadPaidReceipt(bool fetched)
            {
                if (completed) return;
                if (!fetched || !SameProfile()) { Complete(false); return; }
                receiptKey = GetPurchaseReceiptKey(productTag);
                if (string.IsNullOrEmpty(receiptKey))
                {
                    Debug.LogWarning($"[GamePush IAP] Cannot identify a single outstanding receipt for {productTag}; no grant or Consume.");
                    Complete(false);
                    return;
                }
                Deliver();
            }

            void Checkout()
            {
                IsSavingConsumableProgress = false;
                SetPaymentOverlayActive(true);
                GP_Payments.Purchase(productTag, _ =>
                {
                    SetPaymentOverlayActive(false);
#if UNITY_EDITOR
                    // The installed Editor emulator does not create a receipt on Purchase.
                    Deliver();
#else
                    FetchPurchaseReceipts(ReadPaidReceipt);
#endif
                }, () => Complete(false));
            }

            // Fresh absence of a receipt plus an acknowledged empty journal forms
            // the boundary between two purchases, even if their fingerprints match.
            FetchPurchaseReceipts(fetched =>
            {
                if (completed) return;
                if (!fetched || !SameProfile()) { Complete(false); return; }
                int count = GetUnconsumedPurchaseCount(productTag);
                if (count > 1)
                {
                    Debug.LogWarning($"[GamePush IAP] Multiple outstanding receipts for {productTag}; tag-based Consume is ambiguous.");
                    Complete(false);
                    return;
                }
                if (count == 1) { ReadPaidReceipt(true); return; }
                IsSavingConsumableProgress = true;
                SpecialGoodsPurchaseRecovery.CompleteConsumedPurchase(productTag, null, cleaned =>
                {
                    if (completed) return;
                    if (!cleaned || !SameProfile()) { Complete(false); return; }
                    if (allowCheckout) Checkout();
                    else Complete(true); // Recovery never starts a new paid checkout.
                });
            });
            return true;
#else
            return false;
#endif
        }

''' + s[b:]
s=s.replace('IsSavingConsumableDelivery','IsSavingConsumableProgress')
s=s.replace('        private Action receiptsFetched;','        private Action<bool> receiptsFetched;\n        private bool paymentFetchInProgress;\n        private int paymentFetchPlayerId;')
s=s.replace('''            int productId = GetPaymentProductId(productTag);
            for (int i = 0; i < playerPurchases.Count; i++)
            {
                FetchPlayerPurchases receipt = playerPurchases[i];''','''            // This is a fingerprint of available SDK fields, NOT a guaranteed transaction ID.
            // Keep its format for existing journals; never select the first of several receipts.
            if (GetUnconsumedPurchaseCount(productTag) != 1) return string.Empty;
            int productId = GetPaymentProductId(productTag);
            for (int i = 0; i < playerPurchases.Count; i++)
            {
                FetchPlayerPurchases receipt = playerPurchases[i];''',1)
a=s.index('#if UNITY_WEBGL || UNITY_EDITOR\n        private IEnumerator WaitForPurchaseReceipt(')
b=s.index('        /// <summary>\n        /// Returns platform-confirmed ownership',a)
s=s[:a]+'''        internal int GetUnconsumedPurchaseCount(string productTag)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            int count = 0;
            int productId = GetPaymentProductId(productTag);
            for (int i = 0; i < playerPurchases.Count; i++)
                if (PurchaseMatches(playerPurchases[i], productTag, productId)) count++;
            return count;
#else
            return 0;
#endif
        }

#if UNITY_WEBGL || UNITY_EDITOR
        private void FetchPurchaseReceipts(Action<bool> completed)
        {
            receiptsFetched = completed;
            receiptFetchTimeout = StartCoroutine(WaitForPurchaseReceipt());
            RefreshPayments();
        }

        private IEnumerator WaitForPurchaseReceipt()
        {
            yield return new WaitForSecondsRealtime(20f);
            receiptFetchTimeout = null;
            Action<bool> failed = receiptsFetched;
            receiptsFetched = null;
            failed?.Invoke(false); // No receipt is consumed after a failed/unknown fetch.
        }
#endif

        public void RefreshPayments()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady || paymentFetchInProgress
                || (IsPurchaseInProgress && receiptsFetched == null)) return;
            paymentFetchInProgress = true;
            paymentFetchPlayerId = GP_Player.GetID();
            playerPurchasesReady = false;
            GP_Payments.Fetch();
#endif
        }

''' + s[b:]
s=s.replace('''                SetPaymentOverlayActive(false);
                IsSavingConsumableProgress = false;
                IsPurchaseInProgress = false;''','''                SetPaymentOverlayActive(false);
                receiptsFetched = null;
                if (receiptFetchTimeout != null)
                {
                    StopCoroutine(receiptFetchTimeout);
                    receiptFetchTimeout = null;
                }
                IsSavingConsumableProgress = false;
                IsPurchaseInProgress = false;''',1)
s=s.replace('''            // Do not reuse a stale owned entry for an immediate repeat click
            // while the asynchronous post-purchase Fetch is still in flight.''','''            // Only one outstanding receipt was allowed into this transaction.
            // Do not silently discard additional payments from the cache.''',1)
s=s.replace('''                if (PurchaseMatches(playerPurchases[i], productTag, productId))
                    playerPurchases.RemoveAt(i);''','''                if (PurchaseMatches(playerPurchases[i], productTag, productId))
                {
                    playerPurchases.RemoveAt(i);
                    break;
                }''',1)
s=s.replace('''        private void HandlePaymentProductsError()
        {
            IsPaymentCatalogReady = true;''','''        private void HandlePaymentProductsError()
        {
            paymentFetchInProgress = false;
            Action<bool> failed = receiptsFetched;
            receiptsFetched = null;
            if (receiptFetchTimeout != null)
            {
                StopCoroutine(receiptFetchTimeout);
                receiptFetchTimeout = null;
            }
            failed?.Invoke(false);
            IsPaymentCatalogReady = true;''',1)
s=s.replace('''        private void HandlePlayerPurchases(
            List<FetchPlayerPurchases> purchases)
        {
            playerPurchases.Clear();''','''        private void HandlePlayerPurchases(
            List<FetchPlayerPurchases> purchases)
        {
            bool previousProfile = paymentFetchInProgress && paymentFetchPlayerId != GP_Player.GetID();
            paymentFetchInProgress = false;
            if (previousProfile)
            {
                Action<bool> cancelled = receiptsFetched;
                receiptsFetched = null;
                cancelled?.Invoke(false);
                RefreshPayments();
                return;
            }
            playerPurchases.Clear();''',1)
s=s.replace('''            Action fetched = receiptsFetched;''','''            Action<bool> fetched = receiptsFetched;''',1).replace('''            fetched?.Invoke();''','''            fetched?.Invoke(true);''',1)
write(p,s)
p=paths[1];s=read(p)
a=s.index('            if (pending != null && !string.IsNullOrEmpty(pending.ReceiptKey)')
b=s.index('            bool journalChanged',a)
s=s[:a]+'''            if (pending != null && pending.RewardGranted
                && (string.IsNullOrEmpty(pending.ReceiptKey) || pending.ReceiptKey != receiptKey))
            {
                // The SDK exposes no guaranteed transaction ID. Do not interpret a
                // changed fingerprint or a legacy tag-only grant as a new payment.
                Debug.LogWarning($"[GamePush IAP] Ambiguous granted journal for {offer.GamePushProductTag}; keeping receipt unconsumed.");
                return false;
            }

''' +s[b:]
s=s.replace('pending.ReceiptKey = receiptKey; // Bind legacy tag-only journal to the existing receipt.','pending.ReceiptKey = receiptKey; // Bind only an ungranted journal to the available receipt.')
a=s.index('        public static void CompleteConsumedPurchase(');b=s.index('        public static void RestoreConsumablePurchases(',a)
s=s[:a]+'''        public static void CompleteConsumedPurchase(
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

''' +s[b:]
s=s.replace('''                || service == null''','''                || service == null''',1) # no-op
old='''            if (service == null
                || manager == null
                || !manager.IsGameDataLoaded
                || inventory == null'''
assert s.count(old)==1
s=s.replace(old,'''            if (service == null
                || service.IsPurchaseInProgress
                || manager == null
                || !manager.IsGameDataLoaded
                || inventory == null''',1)
s=s.replace('''            if (service.IsPurchaseInProgress)
                return;

            for (int i = 0; i < catalog.Offers.Count; i++)''','''            for (int i = 0; i < catalog.Offers.Count; i++)''',1)
write(p,s)
p=paths[2];s=read(p).replace('IsSavingConsumableDelivery','IsSavingConsumableProgress')
s=s.replace('''            // that transaction is specifically waiting for durable delivery.''','''            // that transaction is waiting for a durable boundary, delivery, or cleanup.''')
write(p,s)
print('Updated purchase boundary, grant/cleanup acknowledgements, receipt ambiguity and serialized fetch.')
