using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CryingSnow.FarmingIsland;
using TMPro;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class CurrencyLoadValidationTask
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly List<string> checks = new List<string>();
    static CurrencyLoadValidationTask() { EditorApplication.update += Tick; }
    static void Check(bool value,string label) { if(!value) throw new Exception(label); checks.Add("PASS: "+label); }
    static void Set(object target,string field,object value) => target.GetType().GetField(field,Private).SetValue(target,value);
    static void Call(object target,string method) => target.GetType().GetMethod(method,Private).Invoke(target,null);
    static void Singleton(Type type,object value) => type.GetField("<Instance>k__BackingField",StaticPrivate).SetValue(null,value);
    static void Tick()
    {
        string root=Directory.GetParent(Application.dataPath).FullName;
        string request=Path.Combine(root,"tmp/currency-load-request.txt");
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        bool baseline=File.ReadAllText(request).Trim()=="baseline"; File.Delete(request); checks.Clear();
        GameObject go=null;
        try
        {
            Check(SaveManager.Instance==null&&IslandManager.Instance==null,"Isolated Edit Mode: no running game or cloud writes");
            go=new GameObject("CurrencyLoadValidation"){hideFlags=HideFlags.HideAndDontSave};
            var saves=go.AddComponent<SaveManager>(); var owner=go.AddComponent<IslandManager>();
            Singleton(typeof(SaveManager),saves); Singleton(typeof(IslandManager),owner); Set(owner,"islands",new List<Island>());
            var coinObject=new GameObject("Coins",typeof(RectTransform),typeof(TextMeshProUGUI)); coinObject.hideFlags=HideFlags.HideAndDontSave; coinObject.transform.SetParent(go.transform);
            var diamondObject=new GameObject("Diamonds",typeof(RectTransform),typeof(TextMeshProUGUI)); diamondObject.hideFlags=HideFlags.HideAndDontSave; diamondObject.transform.SetParent(go.transform);
            var coins=coinObject.AddComponent<CoinDisplay>(); var diamonds=diamondObject.AddComponent<DiamondDisplay>();
            var coinText=coinObject.GetComponent<TextMeshProUGUI>(); var diamondText=diamondObject.GetComponent<TextMeshProUGUI>();
            Call(coins,"Awake"); Call(diamonds,"Awake"); Call(coins,"Start"); Call(diamonds,"Start");
            Check(coinText.text==0.ToAbbreviatedString()&&diamondText.text==0.ToAbbreviatedString(),"HUD initialized before asynchronous progress reads zero");
            var saved=new GameData(); saved.EnsureDefaults(); saved.Coin=7000; saved.Diamonds=58;
            var data=JsonUtility.FromJson<GameData>(JsonUtility.ToJson(saved)); data.EnsureDefaults();
            Set(saves,"<Data>k__BackingField",data); Set(saves,"<LoadState>k__BackingField",ProgressLoadState.Loaded);
            Call(owner,"LoadGameData");
            Check(owner.Coin==7000&&owner.Diamonds==58,"Existing progress loads correct balances without a sale");
            if(baseline)
                Check(coinText.text==0.ToAbbreviatedString()&&diamondText.text==0.ToAbbreviatedString(),"Before fix: HUD remains stale at zero after progress restoration");
            else
                Check(coinText.text==7000.ToAbbreviatedString()&&diamondText.text==58.ToAbbreviatedString(),"After fix: both HUD counters show saved balances immediately");
            Check(!saves.IsDirty,"Restoring HUD does not mutate balances or request a save");
            owner.Coin+=100;
            Check(coinText.text==7100.ToAbbreviatedString(),"Sale still updates the actual saved balance normally");
            if(!baseline)
            {
                var lateObject=new GameObject("LateCoins",typeof(RectTransform),typeof(TextMeshProUGUI)); lateObject.hideFlags=HideFlags.HideAndDontSave; lateObject.transform.SetParent(go.transform);
                var late=lateObject.AddComponent<CoinDisplay>(); Call(late,"Awake"); Call(late,"Start");
                Check(lateObject.GetComponent<TextMeshProUGUI>().text==7100.ToAbbreviatedString(),"HUD starting after restoration also reads correct balance");
                var fresh=new GameData(); fresh.EnsureDefaults(); fresh.Coin=250; fresh.Diamonds=0;
                Set(saves,"<Data>k__BackingField",fresh); Call(owner,"LoadGameData");
                Check(coinText.text==250.ToAbbreviatedString()&&diamondText.text==0.ToAbbreviatedString(),"New-profile balances are displayed after restoration");
            }
            File.WriteAllText(Path.Combine(root,baseline?"tmp/currency-load-before.txt":"tmp/currency-load-validation.txt"),"PASS: "+checks.Count+" checks\n"+string.Join("\n",checks));
        }
        catch(Exception exception){File.WriteAllText(Path.Combine(root,baseline?"tmp/currency-load-before.txt":"tmp/currency-load-validation.txt"),"FAIL\n"+string.Join("\n",checks)+"\n"+exception);}
        finally
        {
            if(go!=null)UnityEngine.Object.DestroyImmediate(go);
            Singleton(typeof(SaveManager),null); Singleton(typeof(IslandManager),null);
        }
    }
}
