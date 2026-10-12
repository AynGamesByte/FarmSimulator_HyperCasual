from pathlib import Path
import sys
sys.path.insert(0,'tmp')
from save_refactor_tools import edit
edit('Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushService.cs',[(
'''                    SpecialGoodsPurchaseRecovery.CompleteConsumedPurchase(
                        productTag, receiptKey, cleaned => Complete(cleaned));''',
'''                    SpecialGoodsPurchaseRecovery.CompleteConsumedPurchase(
                        productTag, receiptKey, cleaned =>
                        {
                            if (!cleaned)
                                Debug.LogWarning($"[GamePush IAP] Reward saved and {productTag} consumed; journal cleanup was not acknowledged. Next checkout still requires a clean boundary.");
                            Complete(true); // The paid goods were saved before Consume, even if cleanup failed.
                        });''')])
for name in ['tmp/ReceiptAuditValidationTask.cs','Assets/FarmingIsland/Scripts/Editor/ReceiptAuditValidationTask.cs']:
    p=Path(name);s=p.read_text(encoding='utf-8-sig');s=s.replace('Check(completed&&!result&&!service.IsPurchaseInProgress&&purchaseCount==0,"Cleanup failure releases UI without declaring a completed transaction or new payment");','Check(completed&&result&&!service.IsPurchaseInProgress&&purchaseCount==0,"Cleanup failure preserves paid success after durable grant and Consume; no new payment");');p.write_text(s,encoding='utf-8')
edit('.agent/SAVE_REFACTOR.md',[(
'''При отказе Fetch, выдачи или Sync оплаченный чек остаётся для восстановления.''',
'''При отказе Fetch, выдачи или Sync доставки оплаченный чек остаётся для восстановления. При отказе Sync очистки товар уже сохранён, чек потреблён; игра сообщает успех оплаченной покупки и предупреждает об очистке только в диагностике.''')])
