using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CryingSnow.FarmingIsland;
using GamePush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class ReceiptAuditValidationTask
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly List<string> checks = new List<string>();
    static ReceiptAuditValidationTask() { EditorApplication.update += Tick; }
    static void Check(bool value, string description)
    { if (!value) throw new Exception(description); checks.Add("PASS: " + description); }
    static void Set(object o, string f, object v) => o.GetType().GetField(f, Private).SetValue(o,v);
    static T Get<T>(object o,string f) => (T)o.GetType().GetField(f,Private).GetValue(o);
    static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name,Private).Invoke(o,args);
    static void Singleton(Type t,object v) => t.GetField("<Instance>k__BackingField",StaticPrivate).SetValue(null,v);
    static void Sync(SaveManager saves, GameData data, bool success)
    {
        Set(saves,"activeVersion",Get<long>(saves,"changeVersion"));
        Set(saves,"activePlayerId",0);
        Set(saves,"activeProfileGeneration",Get<int>(saves,"profileGeneration"));
        string json=JsonUtility.ToJson(data);
        Set(saves,"activeJson",json);Set(saves,"<IsSyncing>k__BackingField",true);
        Call(saves,"CompleteSync",success,success?json:null,0);
    }
    static void Tick()
    {
        string root=Directory.GetParent(Application.dataPath).FullName;
        string request=Path.Combine(root,"tmp/receipt-audit-request.txt");
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);checks.Clear();
        GameObject go=null;GP_PaymentsStub stub=null;GP_PlatformSettings platform=null;
        GP_Settings original=GP_Settings.instance;
        var originalLogger=GamePush.ConsoleController.GP_ConsoleController.Instance;
        float previousTimeScale=Time.timeScale;bool previousAudioPause=AudioListener.pause;
        Action<string> consume=null,purchase=null;
        UnityEngine.Events.UnityAction<List<FetchProducts>> productsHandler=null;
        UnityEngine.Events.UnityAction<List<FetchPlayerPurchases>> receiptsHandler=null;
        Scene scene=SceneManager.GetActiveScene();bool dirty=scene.isDirty;
        try
        {
            Check(SaveManager.Instance==null&&GamePushService.Instance==null,"Isolated Edit Mode; no running game or real transaction");
            go=new GameObject("ReceiptAuditValidation");go.hideFlags=HideFlags.HideAndDontSave;
            GamePush.ConsoleController.GP_ConsoleController.Instance=go.AddComponent<GamePush.ConsoleController.GP_ConsoleController>();
            var saves=go.AddComponent<SaveManager>();var owner=go.AddComponent<IslandManager>();var service=go.AddComponent<GamePushService>();
            Singleton(typeof(SaveManager),saves);Singleton(typeof(IslandManager),owner);Singleton(typeof(GamePushService),service);
            Set(owner,"islands",new List<Island>());Set(owner,"gameDataInitialized",true);
            var data=new GameData();data.EnsureDefaults();
            Set(owner,"data",data);Set(saves,"owner",owner);Set(saves,"<Data>k__BackingField",data);
            Set(saves,"<LoadState>k__BackingField",ProgressLoadState.Loaded);Set(saves,"gameplayInitialized",true);
            stub=ScriptableObject.CreateInstance<GP_PaymentsStub>();platform=ScriptableObject.CreateInstance<GP_PlatformSettings>();
            platform.Settings.Add(new PlatformSettings { Platform=Platform.NONE, IsPaymentsAvailable=true });
            GP_Settings.instance=new GP_Settings {viewLogs=false,paymentsStub=stub,platformSettings=platform};
            var products=Get<List<FetchProducts>>(stub,"products");var receipts=Get<List<FetchPlayerPurchases>>(stub,"purchases");
            const string tag="audit-resource-pack";
            products.Add(new FetchProducts {id=88,tag=tag});
            Set(service,"<IsReady>k__BackingField",true);
            Set(service,"<IsPaymentCatalogReady>k__BackingField",true);
            productsHandler=list=>Call(service,"HandlePaymentProducts",list);
            receiptsHandler=list=>Call(service,"HandlePlayerPurchases",list);
            GP_Payments.OnFetchProducts+=productsHandler;GP_Payments.OnFetchPlayerPurchases+=receiptsHandler;
            var receipt=new FetchPlayerPurchases {productId=88,tag=tag,createdAt="2026-10-12T10:00:00Z",payload=""};
            receipts.Add(receipt);service.RefreshPayments();string firstKey=service.GetPurchaseReceiptKey(tag);
            Check(!string.IsNullOrEmpty(firstKey),"Available SDK fields generate a fingerprint");
            receipts[0]=new FetchPlayerPurchases {productId=88,tag=tag,createdAt=receipt.createdAt,payload=receipt.payload};service.RefreshPayments();
            Check(firstKey==service.GetPurchaseReceiptKey(tag),"Two distinct receipt objects with identical fields collide (no uniqueness guarantee)");
            int consumeCount=0,purchaseCount=0;
            consume=_=>{consumeCount++;receipts.Clear();};
            purchase=_=>purchaseCount++;
            GP_Payments.OnConsumeSuccess+=consume.Invoke;GP_Payments.OnPurchaseSuccess+=purchase.Invoke;
            var offer=new SpecialGoodsOffer();Set(offer,"offerId","audit-pack");Set(offer,"rewardType",SpecialGoodsRewardType.CoreResourceBundle);Set(offer,"gamePushProductTag",tag);Set(offer,"amount",10);
            bool completed=false,result=false;
            Check(service.TryResumeConsumablePurchase(tag,ack=>SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,ack),ok=>{completed=true;result=ok;}),"Existing receipt starts a delivery, not a checkout");
            Check(data.CoreResources.Wood==10&&consumeCount==0&&!completed,"Grant before Sync retains receipt; no early Consume");
            string grantedSnapshot=JsonUtility.ToJson(data);
            Sync(saves,data,false);
            Check(completed&&!result&&consumeCount==0&&receipts.Count==1,"Failed delivery Sync never consumes paid receipt");
            completed=false;
            service.TryResumeConsumablePurchase(tag,ack=>SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,ack),ok=>{completed=true;result=ok;});
            Check(data.CoreResources.Wood==10,"Retry in same process does not grant twice");
            Sync(saves,data,true);
            Check(consumeCount==1&&!completed&&service.IsPurchaseInProgress,"Consume succeeds only after grant Sync; payment stays locked for cleanup");
            Check(data.MonetizationProgress.PendingConsumablePurchases.Count==0&&saves.IsDirty,"Consume removes journal in memory but cleanup remains unacknowledged");
            Check(!service.TryPurchaseConsumable(tag,_=>true),"Repeat click cannot checkout while cleanup is pending");
            Sync(saves,data,false);
            Check(completed&&result&&!service.IsPurchaseInProgress&&purchaseCount==0,"Cleanup failure preserves paid success after durable grant and Consume; no new payment");
            completed=false;
            Check(service.TryPurchaseConsumable(tag,ack=>SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,ack),ok=>{completed=true;result=ok;}),"Next attempt verifies absent receipt and queues a clean boundary save");
            Check(purchaseCount==0&&data.CoreResources.Wood==10,"New checkout waits for acknowledged empty-journal snapshot");
            Sync(saves,data,false);
            Check(completed&&!result&&purchaseCount==0,"Boundary Sync failure prevents another paid checkout");
            // Restore the cloud state as if interrupted after Consume, before journal cleanup.
            var restored=JsonUtility.FromJson<GameData>(grantedSnapshot);restored.EnsureDefaults();
            Set(owner,"data",restored);Set(saves,"<Data>k__BackingField",restored);data=restored;
            completed=false;
            service.TryPurchaseConsumable(tag,ack=>SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,ack),ok=>{completed=true;result=ok;});
            Check(data.CoreResources.Wood==10&&purchaseCount==0,"Stale granted journal with no receipt is cleared before checkout, without granting again");
            Sync(saves,data,true);
            Check(purchaseCount==1&&data.CoreResources.Wood==20&&!completed,"Second sequential checkout grants a second bundle after durable boundary (Editor payment emulator)");
            Sync(saves,data,true);Sync(saves,data,true);
            Check(completed&&result&&consumeCount==2&&!service.IsPurchaseInProgress,"Second delivery and cleanup acknowledgements complete normally");
            // Replay interruption after grant Sync, before Consume, using the same confirmed receipt.
            restored=JsonUtility.FromJson<GameData>(grantedSnapshot);restored.EnsureDefaults();
            Set(owner,"data",restored);Set(saves,"<Data>k__BackingField",restored);data=restored;
            receipts.Add(receipt);service.RefreshPayments();completed=false;
            service.TryResumeConsumablePurchase(tag,ack=>SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,ack),ok=>{completed=true;result=ok;});
            Check(data.CoreResources.Wood==10&&consumeCount==2,"Reload with persisted grant and matching receipt skips a duplicate grant");
            Sync(saves,data,true);Sync(saves,data,true);
            Check(completed&&result&&consumeCount==3,"Recovered persisted delivery is consumed and cleaned after acknowledgements");
            // Return to a persisted granted journal, but with changed receipt fields: do not guess.
            restored=JsonUtility.FromJson<GameData>(grantedSnapshot);restored.EnsureDefaults();
            Set(owner,"data",restored);Set(saves,"<Data>k__BackingField",restored);data=restored;
            receipts.Add(new FetchPlayerPurchases {productId=88,tag=tag,createdAt="different",payload=""});service.RefreshPayments();
            Check(!SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,_=>{})&&data.CoreResources.Wood==10,"Changed fingerprint against a granted journal is ambiguous: no regrant");
            data.MonetizationProgress.PendingConsumablePurchases[0].ReceiptKey=null;
            Check(!SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,_=>{}),"Legacy granted tag-only journal is not silently bound to an arbitrary receipt");
            data.MonetizationProgress.PendingConsumablePurchases.Clear();receipts.Add(receipt);service.RefreshPayments();
            Check(service.GetPurchaseReceiptKey(tag)==string.Empty,"Multiple outstanding payments are not reduced to the first receipt");
            int before=data.CoreResources.Wood;
            Check(!SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,_=>{})&&data.CoreResources.Wood==before,"Ambiguous multiple receipts are neither granted nor consumed");
            receipts.Clear();receipts.Add(receipt);service.RefreshPayments();
            string unchangedKey=service.GetPurchaseReceiptKey(tag);
            SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,_=>{});Sync(saves,data,true);
            SpecialGoodsPurchaseRecovery.CompleteConsumedPurchase(tag,unchangedKey,_=>{});Sync(saves,data,true);
            before=data.CoreResources.Wood;
            SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,_=>{});
            Check(service.GetPurchaseReceiptKey(tag)==unchangedKey&&data.CoreResources.Wood==before+10,"Identical receipt fingerprint grants anew after acknowledged journal boundary");
            Call(saves,"FailAcknowledgements");
            Set(saves,"<IsSyncing>k__BackingField",true);
            Check(!service.TryResumeConsumablePurchase(tag,_=>true),"Recovery cannot overlap an active full Sync");
            Set(saves,"<IsSyncing>k__BackingField",false);
            bool invoked=false;
            service.TryResumeConsumablePurchase(tag,ack=>{Set(saves,"<Data>k__BackingField",new GameData());ack(true);invoked=true;return true;});
            Check(invoked&&consumeCount==3&&!service.IsPurchaseInProgress,"Profile replacement cancels delivery acknowledgement before Consume");
            File.WriteAllText(Path.Combine(root,"tmp/receipt-audit-validation.txt"),"PASS: "+checks.Count+" checks\n"+string.Join("\n",checks));
        }
        catch(Exception e){File.WriteAllText(Path.Combine(root,"tmp/receipt-audit-validation.txt"),"FAIL\n"+string.Join("\n",checks)+"\n"+e);}
        finally
        {
            if(productsHandler!=null)GP_Payments.OnFetchProducts-=productsHandler;
            if(receiptsHandler!=null)GP_Payments.OnFetchPlayerPurchases-=receiptsHandler;
            if(consume!=null)GP_Payments.OnConsumeSuccess-=consume.Invoke;
            if(purchase!=null)GP_Payments.OnPurchaseSuccess-=purchase.Invoke;
            GP_Settings.instance=original;
            GamePush.ConsoleController.GP_ConsoleController.Instance=originalLogger;
            Time.timeScale=previousTimeScale;AudioListener.pause=previousAudioPause;
            Singleton(typeof(SaveManager),null);Singleton(typeof(IslandManager),null);Singleton(typeof(GamePushService),null);
            SpecialGoodsPurchaseRecovery.ResetRecoveryAttempts();
            if(go!=null)UnityEngine.Object.DestroyImmediate(go);
            if(stub!=null)UnityEngine.Object.DestroyImmediate(stub);
            if(platform!=null)UnityEngine.Object.DestroyImmediate(platform);
            if(!dirty)typeof(EditorSceneManager).GetMethod("ClearSceneDirtiness",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.Invoke(null,new object[]{scene});
        }
    }
}
