from save_refactor_tools import *
b='Assets/FarmingIsland/Scripts/'
p=b+'Integrations/GamePush/GamePushService.cs';s=read(p)
s=s.replace('        private bool playerPurchasesReady;','        private bool playerPurchasesReady;\n        private Action receiptsFetched;\n        private Coroutine receiptFetchTimeout;')
# Check same player/data both before granting and before consuming a saved delivery.
for d in ['        public bool TryPurchaseConsumable(', '        public bool TryResumeConsumablePurchase(', '        public bool TryPurchasePermanent(']:
 old=method(s,d);new=old.replace('#if UNITY_WEBGL || UNITY_EDITOR','#if UNITY_WEBGL || UNITY_EDITOR\n            SaveManager saves = SaveManager.Instance;\n            if (saves == null || !saves.CanPlay || saves.IsSyncing) return false;\n            GameData purchaseData = saves.Data;\n            bool SameProfile() => ReferenceEquals(saves.Data, purchaseData) && saves.IsProfileCurrent(saves.PlayerId);',1)
 new=new.replace('                completed = true;','                success = success && SameProfile();\n                completed = true;',1)
 if 'ConsumeAfterDelivery' in new:
  new=new.replace('if (completed || !deliverySaved)','if (completed || !deliverySaved || !SameProfile())')
  new=new.replace('                            SpecialGoodsPurchaseRecovery\n                                .CompleteConsumedPurchase(productTag);','                            if (SameProfile())\n                                SpecialGoodsPurchaseRecovery.CompleteConsumedPurchase(productTag, receiptKey);')
  new=new.replace('            bool completed = false;','            string receiptKey = GetPurchaseReceiptKey(productTag);\n            bool completed = false;',1)
  new=new.replace('RemoveConsumedPurchase(productTag);','RemoveConsumedPurchase(productTag);',1)
  if 'void Deliver()' in new:
   new=new.replace('                if (completed || deliveryStarted)','                if (!SameProfile()) { Complete(false); return; }\n                if (completed || deliveryStarted)')
   new=new.replace('                    Deliver();\n                },','''                    // The C# purchase callback contains only a tag. Fetch the actual
                    // unconsumed receipt before binding the delivery journal to it.
#if UNITY_EDITOR
                    Deliver();
#else
                    receiptsFetched = () =>
                    {
                        receiptKey = GetPurchaseReceiptKey(productTag);
                        if (string.IsNullOrEmpty(receiptKey)) Complete(false);
                        else Deliver();
                    };
                    receiptFetchTimeout = StartCoroutine(WaitForPurchaseReceipt(() => Complete(false)));
                    RefreshPayments();
#endif
                },''',1)
 s=s.replace(old,new,1)
# Methods use actual receipt fields exposed by this installed SDK.
insert='''        public string GetPurchaseReceiptKey(string productTag)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            int productId = GetPaymentProductId(productTag);
            for (int i = 0; i < playerPurchases.Count; i++)
            {
                FetchPlayerPurchases receipt = playerPurchases[i];
                if (!PurchaseMatches(receipt, productTag, productId)) continue;
                string identity = receipt.productId + "|" + receipt.tag + "|"
                    + receipt.createdAt + "|" + receipt.payload;
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(identity)));
            }
#endif
            return string.Empty;
        }

#if UNITY_WEBGL || UNITY_EDITOR
        private IEnumerator WaitForPurchaseReceipt(Action failed)
        {
            yield return new WaitForSecondsRealtime(20f);
            receiptFetchTimeout = null;
            if (receiptsFetched == null) yield break;
            receiptsFetched = null;
            failed?.Invoke(); // Receipt stays unconsumed; recovery can retry a failed fetch.
        }
#endif

'''
s=s.replace('        public void RefreshPayments()',insert+'        public void RefreshPayments()',1)
s=s.replace('            playerPurchasesReady = true;\n            RestoreKnownPurchases();','''            playerPurchasesReady = true;
            Action fetched = receiptsFetched;
            receiptsFetched = null;
            if (receiptFetchTimeout != null)
            {
                StopCoroutine(receiptFetchTimeout);
                receiptFetchTimeout = null;
            }
            fetched?.Invoke();
            RestoreKnownPurchases();''',1)
# A recovery attempt can finish after the scene/profile has changed, without modifying the new player.
write(p,s)
p=b+'Data/GameData.cs';edit(p,[('        public long CreatedUtcTicks;','        public long CreatedUtcTicks;\n        public string ReceiptKey;')])
p=b+'Integrations/GamePush/SpecialGoodsPurchaseRecovery.cs';s=read(p)
s=s.replace('delivery marker have reached the local and GamePush saves.','delivery marker have reached the acknowledged GamePush snapshot.')
s=s.replace('            PendingConsumablePurchaseData pending =\n                FindPending(progress, offer.GamePushProductTag);','''            string receiptKey = GamePushService.Instance?.GetPurchaseReceiptKey(offer.GamePushProductTag) ?? string.Empty;
#if !UNITY_EDITOR && UNITY_WEBGL
            if (string.IsNullOrEmpty(receiptKey)) return false;
#endif
            PendingConsumablePurchaseData pending =
                FindPending(progress, offer.GamePushProductTag);
            if (pending != null && !string.IsNullOrEmpty(pending.ReceiptKey)
                && pending.ReceiptKey != receiptKey)
            {
                // A consumed old receipt's cleanup may not have synced. This is a new paid delivery.
                progress.PendingConsumablePurchases.Remove(pending);
                pending = null;
            }''')
s=s.replace('            if (!pending.RewardGranted)','            pending.ReceiptKey = receiptKey; // Bind legacy tag-only journal to the existing receipt.\n\n            if (!pending.RewardGranted)',1)
s=s.replace('            // SaveGameNow writes the local snapshot first. Its callback fires\n            // only after the same snapshot has completed GamePush sync.','            // Only successful Sync of the snapshot containing this grant acknowledges delivery.')
s=s.replace('public static void CompleteConsumedPurchase(string productTag)','public static void CompleteConsumedPurchase(string productTag, string receiptKey = null)')
s=s.replace('            if (!RemovePending(progress, productTag))','            PendingConsumablePurchaseData pending = FindPending(progress, productTag);\n            if (pending == null || (receiptKey != null && pending.ReceiptKey != receiptKey)) return;\n            if (!RemovePending(progress, productTag))',1)
s=s.replace('        private static void EnsureCatalog()', '''        public static void ResetRecoveryAttempts()
        {
            automaticRecoveryAttempts.Clear();
        }

        private static void EnsureCatalog()''')
# Failed attempts retry after a later fetch/reopen; do not start a hot retry loop on every failure.
# Keep automatic attempt throttling for the session; manual shop action always retries. A successful
# sync later re-enables recovery once, so a transient failure is recoverable without a reload.
s=s.replace('                if (!started)\n                    automaticRecoveryAttempts.Remove(offer.GamePushProductTag);','                if (!started)\n                    automaticRecoveryAttempts.Remove(offer.GamePushProductTag);')
write(p,s)
