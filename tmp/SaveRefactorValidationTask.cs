using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using CryingSnow.FarmingIsland;
using GamePush;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Newtonsoft.Json.Linq;

[InitializeOnLoad]
internal static class SaveRefactorValidationTask
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly List<string> checks = new List<string>();
    static SaveRefactorValidationTask() { EditorApplication.update += Tick; }
    static void Check(bool value, string description)
    { if (!value) throw new Exception(description); checks.Add("PASS: " + description); }
    static void Set(object o, string f, object v) => o.GetType().GetField(f, Private).SetValue(o,v);
    static T Get<T>(object o,string f) => (T)o.GetType().GetField(f,Private).GetValue(o);
    static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name,Private).Invoke(o,args);
    static void Singleton(Type t,object v) => t.GetField("<Instance>k__BackingField",StaticPrivate).SetValue(null,v);
    static GameData Parse(string json, out bool migrated)
    {
        var args = new object[] {json,false};
        GameData data = (GameData)typeof(SaveManager).GetMethod("ParseProgress",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);
        migrated = (bool)args[1]; return data;
    }
    static void Reject(string json)
    {
        bool rejected=false;
        try { Parse(json,out _); } catch(TargetInvocationException e) { rejected=e.InnerException is Newtonsoft.Json.JsonException; }
        Check(rejected,"Corrupt/unknown progress rejected: " + json.Substring(0,Math.Min(45,json.Length)));
    }
    static void ActiveSync(SaveManager saves,GameData data)
    {
        Set(saves,"activeVersion",Get<long>(saves,"changeVersion"));
        Set(saves,"activePlayerId",0);
        Set(saves,"activeJson",JsonUtility.ToJson(data));
        Set(saves,"<IsSyncing>k__BackingField",true);
    }
    static void Complete(SaveManager saves,bool ok)
    { Call(saves,"CompleteSync",ok,ok?Get<string>(saves,"activeJson"):null,0); }
    static void Tick()
    {
        string root=Directory.GetParent(Application.dataPath).FullName;
        string request=Path.Combine(root,"tmp/save-refactor-validation-request.txt");
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);checks.Clear();
        GameObject go=null;
        Scene scene=SceneManager.GetActiveScene();bool sceneDirty=scene.isDirty;float previousTimeScale=Time.timeScale;bool previousAudioPause=AudioListener.pause;
        bool existed=File.Exists(SaveSystem.EditorPath);string original=existed?File.ReadAllText(SaveSystem.EditorPath):null;
        try
        {
            Check(SaveManager.Instance==null&&GamePushService.Instance==null,"Isolated Edit Mode without a live save or transaction");
            go=new GameObject("SaveRefactorValidation");go.hideFlags=HideFlags.HideAndDontSave;go.SetActive(false);
            var saves=go.AddComponent<SaveManager>();var owner=go.AddComponent<IslandManager>();var service=go.AddComponent<GamePushService>();
            Singleton(typeof(SaveManager),saves);Singleton(typeof(IslandManager),owner);Singleton(typeof(GamePushService),service);
            Set(owner,"islands",new List<Island>());Set(owner,"authoredIslandUnlocks",new List<bool>{true,false});Set(owner,"gameDataInitialized",true);
            var data=new GameData(1234,new List<bool>{true,false});
            Set(owner,"data",data);Set(saves,"owner",owner);Set(saves,"<Data>k__BackingField",data);Set(saves,"<LoadState>k__BackingField",ProgressLoadState.Loaded);Set(saves,"gameplayInitialized",true);
            Check(!saves.IsDirty,"Loaded unmodified profile starts clean");
            for(int i=0;i<1000;i++)saves.MarkDirty();
            Check(Get<long>(saves,"changeVersion")==1,"1000 ordinary mutations coalesce without serialization or Sync");
            bool firstAck=false,lateAck=false;
            saves.SaveNow(ok=>firstAck=ok,"first payment grant");ActiveSync(saves,data);
            data.Coin+=77;saves.MarkDirty();
            saves.SaveNow(ok=>lateAck=ok,"later grant");
            Complete(saves,true);
            Check(firstAck&&!lateAck&&saves.IsDirty,"Older Sync confirms only its grant and preserves mutations during Sync");
            ActiveSync(saves,data);Complete(saves,false);
            Check(!lateAck&&saves.IsDirty,"Failed Sync keeps dirty progress and does not acknowledge paid delivery");
            bool recoveryAck=false;saves.SaveNow(ok=>recoveryAck=ok);ActiveSync(saves,data);Complete(saves,true);
            Check(recoveryAck&&!saves.IsDirty,"A later successful snapshot safely confirms recovered delivery");
            data.MonetizationProgress.PendingConsumablePurchases.Add(new PendingConsumablePurchaseData("old-paid","bundle") { RewardGranted=true });
            data.Settings.Language="Russian";data.Settings.SfxVolume=.21f;data.Settings.GraphicsQuality=GraphicsQualityPreset.Low;
            string json=JsonUtility.ToJson(data);GameData round=Parse(json,out bool migrated);
            Check(!migrated&&round.Coin==1311&&round.Settings.SfxVolume==.21f&&round.MonetizationProgress.PendingConsumablePurchases[0].RewardGranted,"Current schema preserves currency/settings/payment journal");
            var old=JObject.Parse(json);old["SaveVersion"]=7;old.Remove("Settings");old["SaveRevision"]=42;old["CloudPlayerId"]=42;
            GameData legacy=Parse(old.ToString(),out migrated);
            Check(migrated&&legacy.Coin==1311&&legacy.MonetizationProgress.PendingConsumablePurchases[0].RewardGranted&&legacy.Settings.SfxEnabled,"v7 cloud schema migrates without losing paid markers");
            Reject("{}");Reject("null");Reject("{broken");Reject("{\"Coin\":1,\"Coin\":2,\"UnlockedIslands\":[]}");Reject("{\"Coin\":0,\"UnlockedIslands\":[],\"SaveVersion\":999}");
            bool invalidAck=true;Call(saves,"BlockLoading",ProgressLoadState.CorruptProgress,"Intentional test corruption");
            Check(!saves.SaveNow(ok=>invalidAck=ok)&&!invalidAck&&!saves.CanPlay,"Corrupt profile blocks saving/gameplay rather than creating empty progress");
            Set(saves,"<LoadState>k__BackingField",ProgressLoadState.Loaded);Set(saves,"gameplayInitialized",true);
            Set(saves,"changeVersion",0L);Set(saves,"syncedVersion",0L);
            var receipts=Get<List<FetchPlayerPurchases>>(service,"playerPurchases");
            receipts.Add(new FetchPlayerPurchases{tag="paid-bundle",productId=88,createdAt="2026-10-12T10:00:00Z",payload="test"});
            var offer=new SpecialGoodsOffer();Set(offer,"offerId","test-bundle");Set(offer,"rewardType",SpecialGoodsRewardType.CoreResourceBundle);Set(offer,"gamePushProductTag","paid-bundle");Set(offer,"amount",10);
            bool paidAck=false;
            Check(SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,ok=>paidAck=ok),"Receipt grant requests acknowledged full save");
            Check(data.CoreResources.Wood==10&&!paidAck,"Paid goods exist before Sync, acknowledgement still pending");
            ActiveSync(saves,data);Complete(saves,false);
            Check(!paidAck&&data.MonetizationProgress.PendingConsumablePurchases.Find(p=>p.ProductTag=="paid-bundle").RewardGranted,"Failed Sync retains grant journal and unconsumed receipt");
            SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,ok=>paidAck=ok);
            Check(data.CoreResources.Wood==10,"Retry of same receipt does not issue goods twice");
            ActiveSync(saves,data);Complete(saves,true);Check(paidAck,"Only a successful matching snapshot authorizes Consume");
            string oldKey=service.GetPurchaseReceiptKey("paid-bundle");
            receipts[0].createdAt="2026-10-12T11:00:00Z";
            SpecialGoodsPurchaseRecovery.BeginConsumableDelivery(offer,null,_=>{});
            Check(data.CoreResources.Wood==20&&oldKey!=service.GetPurchaseReceiptKey("paid-bundle"),"A new receipt grants again even when old cleanup was not synced");
            Set(saves,"<IsSyncing>k__BackingField",true);bool delivered=false;
            Check(!service.TryResumeConsumablePurchase("paid-bundle",_=>{delivered=true;return true;})&&!delivered,"Checkout/recovery cannot overlap an in-flight full Sync");
            Set(saves,"<IsSyncing>k__BackingField",false);
            // Clear previous acknowledgements, then check account-bound payment callback.
            Call(saves,"FailAcknowledgements");Action<bool> confirm=null;bool completedPayment=true;
            Check(service.TryResumeConsumablePurchase("paid-bundle",ack=>{confirm=ack;return true;},ok=>completedPayment=ok),"Consumable waits for external delivery acknowledgement");
            Set(saves,"<Data>k__BackingField",new GameData());confirm(true);
            Check(!completedPayment&&!service.IsPurchaseInProgress,"Old-profile acknowledgement cannot consume into another account");
            Set(saves,"<Data>k__BackingField",data);
            // Actual single-file Editor persistence uses the real collector and timer.
            int gathered=0;owner.OnSaveGame+=d=>gathered++;
            saves.NotifyGameplayReady();Set(saves,"retryNotBefore",0f);Set(saves,"immediateSaveTime",float.PositiveInfinity);
            Set(saves,"changeVersion",0L);Set(saves,"syncedVersion",0L);saves.MarkDirty();
            Call(saves,"Update");Check(gathered==0,"No full serialization before autosave deadline for ordinary mutations");
            Set(saves,"nextAutosaveTime",-1f);Call(saves,"Update");
            Check(gathered==1&&!saves.IsDirty&&File.Exists(SaveSystem.EditorPath),"Dirty 30-second timer collects and persists exactly one complete snapshot");
            Set(saves,"nextAutosaveTime",-1f);Call(saves,"Update");Check(gathered==1,"Clean autosave interval does not save");
            bool editorMissing;string persisted=SaveSystem.ReadEditorJson(out editorMissing);
            Check(!editorMissing&&Parse(persisted,out _).CoreResources.Wood==20,"Single Editor JSON restores complete progress");
            WriteSize(root,"isolated-complete",persisted);
            string oldLocal=Path.Combine(Application.persistentDataPath,"Level01.json");
            if(File.Exists(oldLocal))
            { GameData existing=Parse(File.ReadAllText(oldLocal),out _);WriteSize(root,"existing-editor-v7-migrated",JsonUtility.ToJson(existing));checks.Add("Measured existing Editor progress; it is not a downloaded cloud profile."); }
            UnityEngine.Object.DestroyImmediate(go);go=null;
            Check(scene.isDirty==sceneDirty,"Validation preserves authored scene dirty state");
            File.WriteAllLines(Path.Combine(root,"tmp/save-refactor-validation.txt"),checks);
        }
        catch(Exception e){File.WriteAllText(Path.Combine(root,"tmp/save-refactor-validation.txt"),string.Join("\n",checks)+"\nFAIL\n"+e);}
        finally
        {
            Time.timeScale=previousTimeScale;AudioListener.pause=previousAudioPause;
            Singleton(typeof(SaveManager),null);Singleton(typeof(IslandManager),null);Singleton(typeof(GamePushService),null);
            if(go!=null)UnityEngine.Object.DestroyImmediate(go);
            if(existed)File.WriteAllText(SaveSystem.EditorPath,original);else if(File.Exists(SaveSystem.EditorPath))File.Delete(SaveSystem.EditorPath);
        }
    }
    static void WriteSize(string root,string name,string json)
    {
        byte[] bytes=Encoding.UTF8.GetBytes(json);long gzip;
        using(var stream=new MemoryStream()) {using(var compressed=new GZipStream(stream,System.IO.Compression.CompressionLevel.Optimal,true))compressed.Write(bytes,0,bytes.Length);gzip=stream.Length;}
        File.WriteAllText(Path.Combine(root,"tmp/save-size-"+name+".json"),json);
        File.AppendAllText(Path.Combine(root,"tmp/save-refactor-sizes.txt"),name+": utf8="+bytes.Length+", gzip="+gzip+"\n");
    }
}
