import sys
sys.path.insert(0,'tmp')
from save_refactor_tools import edit
edit('Assets/FarmingIsland/Scripts/Integrations/GamePush/SpecialGoodsPurchaseRecovery.cs',[(
'''            string receiptKey = GamePushService.Instance?.GetPurchaseReceiptKey(offer.GamePushProductTag) ?? string.Empty;
#if !UNITY_EDITOR && UNITY_WEBGL''',
'''            GamePushService service = GamePushService.Instance;
            if (service != null && service.GetUnconsumedPurchaseCount(offer.GamePushProductTag) > 1)
                return false;
            string receiptKey = service?.GetPurchaseReceiptKey(offer.GamePushProductTag) ?? string.Empty;
#if !UNITY_EDITOR && UNITY_WEBGL''')])
edit('Assets/FarmingIsland/Scripts/Data/GameData.cs',[(
'''        public long CreatedUtcTicks;
        public string ReceiptKey;''',
'''        public long CreatedUtcTicks;
        // Fingerprint of available SDK fields; not a guaranteed transaction ID.
        public string ReceiptKey;''')])
