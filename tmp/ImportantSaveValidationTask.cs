using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class ImportantSaveValidationTask
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    const BindingFlags StaticPrivate=BindingFlags.Static|BindingFlags.NonPublic;
    static readonly List<string> checks=new List<string>();
    static ImportantSaveValidationTask(){EditorApplication.update+=Tick;}
    static void Check(bool value,string label){if(!value)throw new Exception(label);checks.Add("PASS: "+label);}
    static void Set(object target,string name,object value)=>target.GetType().GetField(name,Private).SetValue(target,value);
    static T Get<T>(object target,string name)=>(T)target.GetType().GetField(name,Private).GetValue(target);
    static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name,Private).Invoke(target,args);
    static void Singleton(Type type,object value)=>type.GetField("<Instance>k__BackingField",StaticPrivate).SetValue(null,value);
    static void ClearRequest(SaveManager saves){Set(saves,"immediateSaveTime",float.PositiveInfinity);Set(saves,"syncedVersion",Get<long>(saves,"changeVersion"));}
    static GameData Snapshot(IslandManager owner,GameData data){Call(owner,"CollectGameData",data);var restored=JsonUtility.FromJson<GameData>(JsonUtility.ToJson(data));restored.EnsureDefaults();return restored;}
    static void BeginAcknowledgement(SaveManager saves,GameData data){Set(saves,"activeVersion",Get<long>(saves,"changeVersion"));Set(saves,"activePlayerId",0);Set(saves,"activeProfileGeneration",Get<int>(saves,"profileGeneration"));Set(saves,"activeJson",JsonUtility.ToJson(data));Set(saves,"<IsSyncing>k__BackingField",true);}
    static void Tick()
    {
        string root=Directory.GetParent(Application.dataPath).FullName;
        string request=Path.Combine(root,"tmp/important-save-request.txt");
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);checks.Clear();GameObject go=null,merchantGo=null;
        try
        {
            Check(SaveManager.Instance==null&&IslandManager.Instance==null&&BuildingManager.Instance==null&&GamePushService.Instance==null,"Isolated Edit Mode without real payment or cloud operations");
            go=new GameObject("ImportantSaveValidation"){hideFlags=HideFlags.HideAndDontSave};
            var saves=go.AddComponent<SaveManager>();var owner=go.AddComponent<IslandManager>();var buildings=go.AddComponent<BuildingManager>();
            Singleton(typeof(SaveManager),saves);Singleton(typeof(IslandManager),owner);Singleton(typeof(BuildingManager),buildings);
            var data=new GameData();data.EnsureDefaults();data.Coin=1000;
            Set(saves,"<Data>k__BackingField",data);Set(saves,"<LoadState>k__BackingField",ProgressLoadState.Loaded);Set(saves,"owner",owner);
            Set(owner,"data",data);Set(owner,"gameDataInitialized",true);Set(owner,"islands",new List<Island>());
            saves.NotifyGameplayReady();
            Check(Mathf.Abs(Get<float>(saves,"nextAutosaveTime")-Time.unscaledTime-15f)<.1f,"First autosave deadline is 15 seconds after gameplay readiness");
            saves.MarkDirty();Set(saves,"nextAutosaveTime",Time.unscaledTime);Set(saves,"<IsSyncing>k__BackingField",true);Call(saves,"Update");
            Check(Get<string>(saves,"immediateReason")=="autosave"&&Mathf.Abs(Get<float>(saves,"nextAutosaveTime")-Time.unscaledTime-15f)<.1f,"Dirty tick queues autosave and schedules next 15-second tick without parallel save");
            Set(saves,"<IsSyncing>k__BackingField",false);ClearRequest(saves);
            var playerGo=new GameObject("Player"){hideFlags=HideFlags.HideAndDontSave};playerGo.transform.SetParent(go.transform);playerGo.tag="Player";
            var player=playerGo.AddComponent<PlayerController>();var inventory=playerGo.GetComponent<Inventory>();Set(player,"<Inventory>k__BackingField",inventory);
            var start=(IEnumerator)Call(inventory,"Start");while(start.MoveNext())throw new Exception("Inventory unexpectedly waits in isolated fixture");
            Check(inventory.IsInitialized,"Player inventory uses its real save collector and resource wallet");
            string[] names={"Apiary","FishTrap","CrabTrap"};string[] ids={"apiary_01","fish_trap_01","crab_trap_01"};
            for(int i=0;i<names.Length;i++)
            {
                var definition=AssetDatabase.LoadAssetAtPath<BuildingData>("Assets/FarmingIsland/Resources/Buildings/"+names[i]+".asset");
                Check(definition!=null&&definition.BuildCosts.Any(c=>c.Item!=null&&(c.Item.ItemId=="BeeKit"||c.Item.ItemId=="FishingNet"||c.Item.ItemId=="CrabCage")),names[i]+": actual building costs include its paid construction item");
                var siteGo=new GameObject(ids[i]){hideFlags=HideFlags.HideAndDontSave};siteGo.transform.SetParent(go.transform);var site=siteGo.AddComponent<BuildSite>();Set(site,"siteId",ids[i]);Set(site,"buildingData",definition);
                var expected=new Dictionary<string,int>();
                foreach(var cost in definition.BuildCosts){if(cost.Type==BuildingCostType.Coins){data.Coin+=cost.Amount;continue;}int add=Mathf.Max(0,cost.Amount+1-inventory.CountItem(cost.Item.ItemId));if(add>0)Check(inventory.TryAddItem(cost.Item.ItemId,add),names[i]+": cost fixture can be granted");expected[cost.Item.ItemId]=inventory.CountItem(cost.Item.ItemId)-cost.Amount;}
                ClearRequest(saves);
                Check(buildings.TryBuild(site,player)&&site.IsBuilt,names[i]+": real TryBuild succeeds");
                Check(Get<string>(saves,"immediateReason")=="construction: "+ids[i]&&!float.IsPositiveInfinity(Get<float>(saves,"immediateSaveTime")),names[i]+": important save queued after construction");
                var restored=Snapshot(owner,data);var savedInventory=restored.InventoryDatabase.Single(db=>db.InventoryId==Get<string>(inventory,"inventoryId"));
                Check(restored.BuildingProgress.BuiltSiteIds.Contains(ids[i])&&expected.All(kv=>CoreResourceCatalog.Contains(kv.Key)?restored.CoreResources.GetAmount(kv.Key)==kv.Value:savedInventory.Items.Where(item=>item.ItemId==kv.Key).Sum(item=>item.Amount)==kv.Value),names[i]+": same JSON contains built site and correctly spent inventory/wallet");
            }
            bool callbackCalled=false,callbackSuccess=true;saves.SaveNow(ok=>{callbackCalled=true;callbackSuccess=ok;});BeginAcknowledgement(saves,data);Call(saves,"CompleteSync",false,null,0);
            Check(saves.IsDirty&&callbackCalled&&!callbackSuccess,"Failed construction acknowledgement keeps changes dirty and does not confirm delivery");
            ClearRequest(saves);
            merchantGo=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FarmingIsland/Resources/UI/MerchantWindow.prefab"));merchantGo.hideFlags=HideFlags.HideAndDontSave;
            var merchant=merchantGo.GetComponent<MerchantWindow>();Call(merchant,"Awake");Set(merchant,"inventory",inventory);Set(merchant,"player",player);
            string itemId="Tomato";Check(inventory.TryAddItem(itemId,4),"Merchant test stock granted");
            var stack=inventory.Items.First(item=>item.ItemId==itemId);Get<List<Item>>(merchant,"selectedStacks").Add(stack);int previousCoins=data.Coin;int earned=EconomyModifiers.GetMerchantSaleValue(stack.Data,stack.Amount);
            ClearRequest(saves);BeginAcknowledgement(saves,data);string oldJson=Get<string>(saves,"activeJson");Call(merchant,"HandleSell");
            Check(data.Coin==previousCoins+earned&&inventory.CountItem(itemId)==0,"Merchant sale grants coins and removes sold stack");
            Check(Get<string>(saves,"immediateReason")=="merchant sale"&&!float.IsPositiveInfinity(Get<float>(saves,"immediateSaveTime")),"Every successful merchant sale queues important save");
            Call(saves,"CompleteSync",true,oldJson,0);
            Check(saves.IsDirty,"An older in-flight Sync cannot acknowledge the new sale");
            var saleSnapshot=Snapshot(owner,data);Check(saleSnapshot.Coin==data.Coin&&!saleSnapshot.InventoryDatabase.Single(db=>db.InventoryId==Get<string>(inventory,"inventoryId")).Items.Any(item=>item.ItemId==itemId),"Sale proceeds and removed goods share one JSON snapshot");
            BeginAcknowledgement(saves,data);Call(saves,"CompleteSync",true,JsonUtility.ToJson(data),0);
            Check(!saves.IsDirty,"Acknowledged current snapshot clears dirty state");
            File.WriteAllText(Path.Combine(root,"tmp/important-save-validation.txt"),"PASS: "+checks.Count+" checks\n"+string.Join("\n",checks));
        }
        catch(Exception exception){File.WriteAllText(Path.Combine(root,"tmp/important-save-validation.txt"),"FAIL\n"+string.Join("\n",checks)+"\n"+exception);}
        finally
        {
            if(merchantGo!=null)UnityEngine.Object.DestroyImmediate(merchantGo);
            if(go!=null)UnityEngine.Object.DestroyImmediate(go);
            Singleton(typeof(SaveManager),null);Singleton(typeof(IslandManager),null);Singleton(typeof(BuildingManager),null);
        }
    }
}
