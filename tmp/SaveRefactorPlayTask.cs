using System;
using System.IO;
using System.Reflection;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class SaveRefactorPlayTask
{
    const string Key="SaveRefactorPlayPhase";
    const BindingFlags P=BindingFlags.Instance|BindingFlags.NonPublic;
    static string Root=>Directory.GetParent(Application.dataPath).FullName;
    static string Evidence=>Path.Combine(Root,"tmp/save-refactor-play.txt");
    static float started;
    static int syncs;
    static int acknowledgements;
    static int ackSync=-1;
    static bool sameAckSync=true;
    static int baselineSyncs;
    static int autosaveSyncs;
    static float expectedAutosave;
    static float observedAutosave;
    static bool subscribed;
    static SaveManager source;
    static SaveRefactorPlayTask(){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
    static void Note(string s)=>File.AppendAllText(Evidence,s+"\n");
    static void Check(bool b,string s){if(!b)throw new Exception(s);Note("PASS: "+s);}
    static void Log(string s,string stack,LogType t)
    {if(SessionState.GetInt(Key,0)>0&&(t==LogType.Error||t==LogType.Exception))File.AppendAllText(Path.Combine(Root,"tmp/save-refactor-play-errors.txt"),s+"\n"+stack+"\n");}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        string request=Path.Combine(Root,"tmp/save-refactor-play-request.txt");
        int phase=SessionState.GetInt(Key,0);
        string abort=Path.Combine(Root,"tmp/save-refactor-play-abort.txt");
        if(File.Exists(abort)&&phase>0)
        {
            File.Delete(abort);SessionState.SetInt(Key,8);
            Note("STOPPED at user request; remaining runtime checks were cancelled.");
            if(EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.ExitPlaymode();else Restore();
            return;
        }
        try
        {
            if(phase==0&&File.Exists(request)&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                File.Delete(request);File.WriteAllText(Evidence,"Actual Editor Play Mode; GamePush is emulated, no real payments/network.\n");
                string backup=Path.Combine(Root,"tmp/save-refactor-editor-original.json");
                bool existed=File.Exists(SaveSystem.EditorPath);SessionState.SetBool(Key+"OriginalExists",existed);
                if(existed){File.Copy(SaveSystem.EditorPath,backup,true);File.Delete(SaveSystem.EditorPath);}
                var pipeline=GraphicsSettings.defaultRenderPipeline;
                if(pipeline!=null){File.WriteAllText(Path.Combine(Root,"tmp/save-refactor-pipeline-original.json"),EditorJsonUtility.ToJson(pipeline));SessionState.SetBool(Key+"PipelineDirty",EditorUtility.IsDirty(pipeline));}
                SessionState.SetInt(Key,1);EditorApplication.EnterPlaymode();return;
            }
            if(phase==1&&EditorApplication.isPlaying)
            {started=Time.unscaledTime;SessionState.SetInt(Key,2);return;}
            if(phase==2&&EditorApplication.isPlaying)
            {
                if(Time.unscaledTime<started+5f)return;
                var saves=SaveManager.Instance;var owner=IslandManager.Instance;
                Check(saves!=null&&saves.CanPlay&&saves.LoadState==ProgressLoadState.NewProfile,"New profile initializes scene through SaveManager");
                Check(owner.IsGameDataLoaded&&UIManager.Instance.IsInitialized,"Island and authored UI restore after data readiness");
                var player=UnityEngine.Object.FindFirstObjectByType<PlayerController>();
                Check(player!=null&&player.Inventory.IsInitialized,"Player inventory initializes after GameData");
                Check(ExperienceManager.Instance.IsBoundTo(owner),"Experience binds only after restored profile");
                source=saves;source.SyncCompleted+=SyncComplete;subscribed=true;
                owner.Coin=9876;owner.AddCoreResource("Wood",123);ExperienceManager.Instance.AddExperience(5);
                AudioManager.Instance.SetSFXVolume(.37f);AudioManager.Instance.SetBGM(false);LocalizationManager.Instance.SetLanguage(GameLanguage.Russian);
                saves.SaveNow(Acknowledged,"test important 1");saves.SaveNow(Acknowledged,"test important 2");saves.SaveNow(Acknowledged,"test important 3");
                started=Time.unscaledTime;SessionState.SetInt(Key,3);return;
            }
            if(phase==3&&EditorApplication.isPlaying)
            {
                if(Time.unscaledTime<started+1f)return;
                Check(syncs>=1&&acknowledgements==3&&sameAckSync,"Three important requests batch into one full acknowledged save");
                string json=File.ReadAllText(SaveSystem.EditorPath);GameData data=JsonUtility.FromJson<GameData>(json);
                Check(data.Coin==9876&&data.CoreResources.Wood==123&&data.ExperienceProgress.TotalExperience==5,"Actual collection preserves money/resources/experience");
                Check(data.InventoryDatabase.Count>0&&data.QuestProgress!=null&&data.BuildingProgress!=null&&data.DailyQuestProgress!=null,"Existing collectors contribute gameplay systems to one snapshot");
                Check(data.Settings.SfxVolume==.37f&&!data.Settings.MusicEnabled&&data.Settings.Language=="Russian","Audio and language preferences share the saved GameData");
                File.WriteAllText(Path.Combine(Root,"tmp/save-size-new-scene.json"),json);
                baselineSyncs=syncs;expectedAutosave=(float)typeof(SaveManager).GetField("nextAutosaveTime",P).GetValue(source);IslandManager.Instance.Coin=9877;SessionState.SetInt(Key,4);return;
            }
            if(phase==4&&EditorApplication.isPlaying)
            {
                float deadline=(float)typeof(SaveManager).GetField("nextAutosaveTime",P).GetValue(source);
                // The timer moves after dispatch; use first actual autosave rather than editing its deadline.
                source.MarkDirty(); // Simulate ordinary ongoing activity even after a focus-loss checkpoint.
                if(autosaveSyncs==0){if(Time.unscaledTime>expectedAutosave+3f)throw new Exception("30-second autosave did not dispatch");return;}
                Check(autosaveSyncs==1&&observedAutosave>=expectedAutosave,"Real 30-second dirty autosave dispatched once");
                Check(JsonUtility.FromJson<GameData>(File.ReadAllText(SaveSystem.EditorPath)).Coin==9877,"Ordinary mutation persisted on the shared timer");
                Note("Autosave observed at unscaled time="+observedAutosave.ToString("F2")+", expected deadline="+expectedAutosave.ToString("F2")+", next deadline="+deadline.ToString("F2"));
                File.Copy(SaveSystem.EditorPath,Path.Combine(Root,"tmp/save-size-play-autosave.json"),true);
                SessionState.SetInt(Key,5);EditorApplication.ExitPlaymode();return;
            }
            if(phase==5&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {SessionState.SetInt(Key,6);EditorApplication.EnterPlaymode();return;}
            if(phase==6&&EditorApplication.isPlaying){started=Time.unscaledTime;SessionState.SetInt(Key,7);return;}
            if(phase==7&&EditorApplication.isPlaying)
            {
                if(Time.unscaledTime<started+4f)return;
                var saves=SaveManager.Instance;
                Check(saves.CanPlay&&saves.LoadState==ProgressLoadState.Loaded,"Existing single Editor JSON restores after a full restart");
                Check(IslandManager.Instance.Coin==9877&&IslandManager.Instance.GetCoreResourceAmount("Wood")==123&&ExperienceManager.Instance.TotalExperience==5,"Restart preserves money/resources/experience");
                Check(Mathf.Approximately(AudioManager.Instance.SFXVolume,.37f)&&!AudioManager.Instance.IsBGMOn&&LocalizationManager.CurrentLanguage==GameLanguage.Russian,"Restart applies persisted settings to real managers");
                SessionState.SetInt(Key,8);EditorApplication.ExitPlaymode();return;
            }
            if(phase==8&&!EditorApplication.isPlayingOrWillChangePlaymode){Restore();Note("COMPLETE");}
        }
        catch(Exception e)
        {
            Note("FAIL: "+e);SessionState.SetInt(Key,8);
            if(EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.ExitPlaymode();else Restore();
        }
    }
    static void Acknowledged(bool ok) {if(!ok)return;if(ackSync>=0&&ackSync!=syncs)sameAckSync=false;ackSync=syncs;acknowledgements++;}
    static void SyncComplete(bool ok){if(!ok)return;syncs++;if((string)typeof(SaveManager).GetField("immediateReason",P).GetValue(source)=="autosave"){autosaveSyncs++;observedAutosave=Time.unscaledTime;}}
    static void Restore()
    {
        if(SessionState.GetBool(Key+"OriginalExists",false))File.Copy(Path.Combine(Root,"tmp/save-refactor-editor-original.json"),SaveSystem.EditorPath,true);
        else if(File.Exists(SaveSystem.EditorPath))File.Delete(SaveSystem.EditorPath);
        var pipeline=GraphicsSettings.defaultRenderPipeline;string snapshot=Path.Combine(Root,"tmp/save-refactor-pipeline-original.json");
        if(pipeline!=null&&File.Exists(snapshot)){EditorJsonUtility.FromJsonOverwrite(File.ReadAllText(snapshot),pipeline);if(!SessionState.GetBool(Key+"PipelineDirty",false))EditorUtility.ClearDirty(pipeline);}
        SessionState.SetInt(Key,0);
    }
}
