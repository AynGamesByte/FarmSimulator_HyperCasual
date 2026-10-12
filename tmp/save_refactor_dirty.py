from save_refactor_tools import *
b='Assets/FarmingIsland/Scripts/'
p=b+'Inventories/Inventory.cs';s=read(p)
s=s.replace('            if (!gameObject.CompareTag("Player")) return;\n\n            if (UIManager.Instance != null)\n                UIManager.Instance.UpdateInventory(this);','            SaveManager.Instance?.MarkDirty();\n            if (!gameObject.CompareTag("Player")) return;\n\n            if (UIManager.Instance != null)\n                UIManager.Instance.UpdateInventory(this);',1)
s=s.replace('            // Update UI if this inventory belongs to a player\n            if (gameObject.CompareTag("Player") && UIManager.Instance != null)\n                UIManager.Instance.UpdateInventory(this);','            if (remainingAmount != amount) SaveManager.Instance?.MarkDirty();\n            // Update UI if this inventory belongs to a player\n            if (gameObject.CompareTag("Player") && UIManager.Instance != null)\n                UIManager.Instance.UpdateInventory(this);',1)
write(p,s)
p=b+'Production/ProductionBuilding.cs';edit(p,[('            progressData.CurrentBatchRemainingSeconds -= deltaTime;','            progressData.CurrentBatchRemainingSeconds -= deltaTime;\n            if (deltaTime > 0f) SaveManager.Instance?.MarkDirty();')])
p=b+'Farming/FarmWorkerHouse.cs';edit(p,[('            progressData.StoredAmount += acceptedAmount;','            progressData.StoredAmount += acceptedAmount;\n            SaveManager.Instance?.MarkDirty();'),('            progressData.AutoSellEnabled = enabled;','            progressData.AutoSellEnabled = enabled;\n            SaveManager.Instance?.MarkDirty();')])
p=b+'Farming/Silo.cs';edit(p,[('            data.SiloLevel++;','            data.SiloLevel++;\n            SaveManager.Instance?.SaveNow(reason: "silo upgraded");'),('            data.FarmerLevels[index]++;','            data.FarmerLevels[index]++;\n            SaveManager.Instance?.SaveNow(reason: "farmer upgraded");')])
p=b+'Orders/OrderBoard.cs';s=read(p);old=method(s,'        private bool TryLoadProgress()');new=old.replace('if (IslandManager.Instance == null)','if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)',1);s=s.replace(old,new,1);write(p,s)
p=b+'Tools/ToolProgression.cs';s=read(p);old=method(s,'        private static ToolProgressData GetProgressData()');s=s.replace(old,old.replace('IslandManager.Instance != null','IslandManager.Instance != null && IslandManager.Instance.IsGameDataLoaded'),1);write(p,s)
p=b+'Debug/EconomyTelemetryRecorder.cs';edit(p,[('if (currentManager == null || currentManager == boundIslandManager)','if (currentManager == null || !currentManager.IsGameDataLoaded || currentManager == boundIslandManager)')])
p=b+'Island/Props/PassiveResourceProducer.cs';s=read(p)
old=method(s,'        private void Start()');s=s.replace(old,old.replace('private void Start()','private System.Collections.IEnumerator Start()').replace('{','{\n            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)\n                yield return null;',1),1)
for d in ['        private void LoadProgress()','        private void EnsureProgress()']:
 old=method(s,d);s=s.replace(old,old.replace('{','{\n            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;',1),1)
write(p,s)
p=b+'Integrations/GamePush/GamePushService.cs';s=read(p)
s=s.replace('            return manageGamePause && !ProjectData.AUTO_PAUSE_ON_ADS;','            return (SaveManager.Instance != null && !SaveManager.Instance.CanPlay)\n                || (manageGamePause && !ProjectData.AUTO_PAUSE_ON_ADS);')
s=s.replace('            if (!ShouldManagePause() || !pausedByService) return;','            if (!pausedByService) return;')
s=s.replace('        internal void ResetPlayerPurchases()', '''        internal void RetryPurchaseRecoveryAfterSave()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (IsPurchaseInProgress || !playerPurchasesReady) return;
            SpecialGoodsPurchaseRecovery.ResetRecoveryAttempts();
            ScheduleConsumablePurchaseRecovery();
#endif
        }

        internal void ResetPlayerPurchases()''')
write(p,s)
p=b+'Data/SaveManager.cs';edit(p,[('            SyncCompleted?.Invoke(success);','            SyncCompleted?.Invoke(success);\n            if (success) GamePushService.Instance?.RetryPurchaseRecoveryAfterSave();')])
