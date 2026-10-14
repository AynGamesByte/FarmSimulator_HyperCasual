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

internal static class GamePushReviewValidationTask
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly List<string> checks = new List<string>();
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
    public static void Execute()
    {
        string root=Directory.GetParent(Application.dataPath).FullName;
        checks.Clear();
        GameObject playerObject=null; GameObject go=null;GP_PaymentsStub stub=null;GP_PlatformSettings platform=null;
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
            // Exercise the real recovery iterator across startup ordering and temporary failures.
            Set(saves,"<Data>k__BackingField",data);Set(owner,"data",data);
            data.MonetizationProgress.PendingConsumablePurchases.Clear();
            receipts.Clear();receipts.Add(receipt);service.RefreshPayments();
            var catalog=ScriptableObject.CreateInstance<SpecialGoodsCatalog>();
            Get<List<SpecialGoodsOffer>>(catalog,"offers").Add(offer);
            typeof(SpecialGoodsPurchaseRecovery).GetField("catalog",StaticPrivate).SetValue(null,catalog);
            playerObject=new GameObject("RecoveryPlayer");playerObject.tag="Player";
            var player=playerObject.AddComponent<PlayerController>();
            var inventory=playerObject.GetComponent<Inventory>();
            Set(player,"<Inventory>k__BackingField",inventory);Set(inventory,"<IsInitialized>k__BackingField",true);
            SpecialGoodsPurchaseRecovery.ResetRecoveryAttempts();
            Set(saves,"gameplayInitialized",false);
            var recovery=(System.Collections.IEnumerator)Call(service,"RestoreConsumablePurchasesWhenReady");
            Check(recovery.MoveNext() && recovery.Current==null,"Recovery yields before handle assignment, even when dependencies are ready");
            before=data.CoreResources.Wood;
            Check(recovery.MoveNext()&&!service.IsPurchaseInProgress&&data.CoreResources.Wood==before,"Startup waits for SaveManager.CanPlay without dropping recovery");
            Set(saves,"gameplayInitialized",true);Set(saves,"<IsSyncing>k__BackingField",true);
            Check(recovery.MoveNext()&&!service.IsPurchaseInProgress,"Recovery waits while a save is in flight");
            Set(saves,"<IsSyncing>k__BackingField",false);
            Check(recovery.MoveNext()&&service.IsPurchaseInProgress&&data.CoreResources.Wood==before+10,"Startup recovery resumes automatically once saving is ready");
            Sync(saves,data,false);
            Check(recovery.MoveNext()&&!service.IsPurchaseInProgress,"Failed delivery is retained with retry backoff");
            var retries=(Dictionary<string,float>)typeof(SpecialGoodsPurchaseRecovery).GetField("automaticRecoveryAttempts",StaticPrivate).GetValue(null);
            retries[tag]=Time.unscaledTime-1;
            Check(recovery.MoveNext()&&service.IsPurchaseInProgress&&data.CoreResources.Wood==before+10,"Expired backoff retries a saved grant without issuing another reward");
            int consumedBefore=consumeCount;
            Sync(saves,data,true);Sync(saves,data,true);
            Check(consumeCount==consumedBefore+1&&!service.IsPurchaseInProgress,"Recovered delivery is consumed only after successful save");
            Check(!recovery.MoveNext(),"Recovery terminates when no consumable receipts remain");
            Check(Get<Coroutine>(service,"consumableRecoveryCoroutine")==null,"Completed recovery releases its scheduler handle");
            // Fetch errors/timeouts must not leave the SDK request lock permanently occupied.
            Set(service,"paymentFetchInProgress",true);Set(service,"playerPurchasesReady",false);
            bool fetchFailed=false;
            Set(service,"receiptsFetched",new Action<bool>(ok=>fetchFailed=!ok));
            var timeout=(System.Collections.IEnumerator)Call(service,"WaitForPurchaseReceipt");
            Check(timeout.MoveNext()&&!fetchFailed,"Fetch timeout waits before reporting failure");
            Check(!timeout.MoveNext()&&fetchFailed&&!Get<bool>(service,"paymentFetchInProgress"),"Fetch timeout fails the waiter and unlocks the next request");
            var retryFetch=(System.Collections.IEnumerator)Call(service,"RestoreConsumablePurchasesWhenReady");
            retryFetch.MoveNext();
            Check(retryFetch.MoveNext()&&retryFetch.Current is WaitForSecondsRealtime,"Missing receipt fetch retries with a delay");
            retryFetch.MoveNext();
            Check(Get<bool>(service,"playerPurchasesReady"),"Recovery fetches purchases again after a transient error");
            // Use the authored bee-kit offer and the actual Inventory grant/save code.
            var authored=Resources.Load<SpecialGoodsCatalog>("Data/SpecialGoodsCatalog");
            SpecialGoodsOffer bee=null;
            foreach(var candidate in authored.Offers) if(candidate.OfferId=="bee_kit") bee=candidate;
            Check(bee!=null&&!bee.IsOneTimePurchase&&bee.Amount==3,"Authored bee kit is a consumable pack of three items");
            products.Add(new FetchProducts {id=99,tag=bee.GamePushProductTag});
            receipts.Add(new FetchPlayerPurchases {productId=99,tag=bee.GamePushProductTag,createdAt="2026-10-14T11:05:00Z",gift=true});
            service.RefreshPayments();completed=false;consumedBefore=consumeCount;
            Check(service.TryResumeConsumablePurchase(bee.GamePushProductTag,ack=>SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(bee,inventory,ack),ok=>{completed=true;result=ok;}),"Gifted bee-kit receipt starts delivery without another checkout");
            Check(inventory.CountItem(bee.Item.ItemId)==3&&consumeCount==consumedBefore,"Bee kit grants exactly three items before consumption");
            Set(inventory,"inventoryId","review-player");Call(inventory,"SaveProgress",data);
            string beeSnapshot=JsonUtility.ToJson(data);
            var beeSaved=JsonUtility.FromJson<GameData>(beeSnapshot);
            Check(beeSaved.InventoryDatabase.Count>0&&beeSaved.MonetizationProgress.PendingConsumablePurchases.Count==1,"Bee items and delivery journal are present together in the save snapshot");
            Sync(saves,data,true);Sync(saves,data,true);
            Check(completed&&result&&consumeCount==consumedBefore+1&&inventory.CountItem(bee.Item.ItemId)==3,"Bee kit is consumed after saving, with no duplicate items");
            UnityEngine.Object.DestroyImmediate(catalog);
            typeof(SpecialGoodsPurchaseRecovery).GetField("catalog",StaticPrivate).SetValue(null,null);
            File.WriteAllText(Path.Combine(root,"tmp/gamepush-review-validation.txt"),"PASS: "+checks.Count+" checks\n"+string.Join("\n",checks));
        }
        catch(Exception e){File.WriteAllText(Path.Combine(root,"tmp/gamepush-review-validation.txt"),"FAIL\n"+string.Join("\n",checks)+"\n"+e);}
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
            if(playerObject!=null)UnityEngine.Object.DestroyImmediate(playerObject);
            if(go!=null)UnityEngine.Object.DestroyImmediate(go);
            if(stub!=null)UnityEngine.Object.DestroyImmediate(stub);
            if(platform!=null)UnityEngine.Object.DestroyImmediate(platform);
            if(!dirty)typeof(EditorSceneManager).GetMethod("ClearSceneDirtiness",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.Invoke(null,new object[]{scene});
        }
    }
}
