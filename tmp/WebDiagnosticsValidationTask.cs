using System;
using System.IO;
using System.Reflection;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class WebDiagnosticsValidationTask
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static WebDiagnosticsValidationTask() { EditorApplication.update += Tick; }
    private static void Require(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
    private static void Set(object target, string name, object value)
    {
        target.GetType().GetField(name, Private).SetValue(target, value);
    }
    private static T Get<T>(object target, string name)
    {
        return (T)target.GetType().GetField(name, Private).GetValue(target);
    }
    private static object Call(object target, string name, params object[] args)
    {
        return target.GetType().GetMethod(name, Private).Invoke(target, args);
    }
    private static void Tick()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string request = Path.Combine(root, "tmp/web-diagnostics-validation-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling
            || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        GameObject testObject = null;
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;
        try
        {
            Require(GamePushService.Instance == null, "Run isolated checks in Edit Mode without a live service.");
            testObject = new GameObject("WebDiagnosticsValidation", typeof(GamePushService), typeof(ExperienceManager), typeof(QuestManager));
            testObject.hideFlags = HideFlags.HideAndDontSave;
            var service = testObject.GetComponent<GamePushService>();
            Set(service, "<IsReady>k__BackingField", true);
            Set(service, "useEditorInterstitialInterval", false);
            service.SetNormalGameplayStarted(true);
            float deadline = Get<float>(service, "nextAutoInterstitialTime");
            Require(deadline >= Time.unscaledTime + 179f && deadline <= Time.unscaledTime + 181f,
                "Tutorial completion must start the 180-second fallback timer.");
            service.SetNormalGameplayStarted(true);
            Require(Get<float>(service, "nextAutoInterstitialTime") == deadline,
                "Repeated tutorial-state updates must not postpone ads.");
            service.SetNormalGameplayStarted(false);
            Require(float.IsPositiveInfinity(Get<float>(service, "nextAutoInterstitialTime")),
                "Incomplete tutorial must disable the timer.");
            Call(service, "Update");
            float nextCheck = Get<float>(service, "nextAutoInterstitialCheckTime");
            Require(nextCheck > Time.unscaledTime, "Blocked ads must defer their next check.");
            Call(service, "Update");
            Require(Get<float>(service, "nextAutoInterstitialCheckTime") == nextCheck,
                "Repeated checks in the same frame must be skipped.");
            service.SetNormalGameplayStarted(true);
            Set(service, "nextAutoInterstitialTime", -1f);
            Set(service, "nextAutoInterstitialCheckTime", -1f);
            Call(service, "Update");
            Require(Get<string>(service, "lastAutoInterstitialBlockReason").StartsWith("gameplay inactive"),
                "Due ads must report inactive gameplay.");
            service.SetAutoInterstitialEnabled(false);
            Require(float.IsPositiveInfinity(Get<float>(service, "nextAutoInterstitialTime")),
                "Disabled ads must not have a live deadline.");

            Require(UIManager.Instance == null && QuestManager.Instance == null,
                "Tutorial check must not use a live UI or quest manager.");
            service.SetAutoInterstitialEnabled(true);
            service.SetNormalGameplayStarted(false);
            typeof(GamePushService).GetField("<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, service);
            var quest = testObject.GetComponent<QuestManager>();
            var tutorial = QuestManager.CreateTutorialQuests();
            Set(quest, "quests", tutorial);
            Set(quest, "useDynamicProgression", false);
            Set(quest, "currentQuestIndex", tutorial.Count - 1);
            Set(quest, "initialized", true);
            Call(quest, "CompleteQuest");
            Require(Get<bool>(service, "normalGameplayStarted"),
                "Completing the last tutorial step in the same session must enable fullscreen ads.");
            Require(Get<float>(service, "nextAutoInterstitialTime") >= Time.unscaledTime + 179f,
                "Last tutorial completion must schedule the fullscreen timer without restarting.");
            typeof(GamePushService).GetField("<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);

            var experience = testObject.GetComponent<ExperienceManager>();
            experience.AddExperience(7);
            Require(experience.TotalExperience == 7 && experience.CurrentExperience == 7,
                "Collection experience must still be awarded immediately.");
            var data = new GameData();
            data.EnsureDefaults();
            Call(experience, "SaveProgress", data);
            Require(data.ExperienceProgress.TotalExperience == 7,
                "Checkpoint must contain the latest collection experience.");
            string json = SaveSystem.SerializeData(data);
            Require(!json.Contains("\n"), "Runtime save JSON must be compact.");
            var roundTrip = SaveSystem.DeserializeData<GameData>(json);
            Require(roundTrip != null && roundTrip.ExperienceProgress.TotalExperience == 7,
                "Compact JSON must preserve saved experience.");
            MethodInfo snapshot = typeof(IslandManager).GetMethod("GetGameplayJson", BindingFlags.Static | BindingFlags.NonPublic);
            string original = (string)snapshot.Invoke(null, new object[] { data });
            data.SaveRevision = 123;
            data.LastSavedUtcTicks = 456;
            data.LastServerUtcTicks = 789;
            Require(original == (string)snapshot.Invoke(null, new object[] { data }),
                "Cloud duplicate detection must ignore save metadata.");
            Require(data.SaveRevision == 123 && data.LastSavedUtcTicks == 456 && data.LastServerUtcTicks == 789,
                "Snapshot comparison must restore metadata.");
            data.ExperienceProgress.TotalExperience++;
            Require(original != (string)snapshot.Invoke(null, new object[] { data }),
                "Cloud duplicate detection must retain changed gameplay.");
            UnityEngine.Object.DestroyImmediate(testObject);
            testObject = null;
            Require(scene.isDirty == wasDirty, "Validation must preserve the user's scene dirty state.");
            File.WriteAllText(Path.Combine(root, "tmp/web-diagnostics-validation.txt"),
                "PASS: isolated Edit Mode assertions; no live game/save/network execution.\n");
        }
        catch (Exception exception)
        {
            File.WriteAllText(Path.Combine(root, "tmp/web-diagnostics-validation.txt"), "FAIL\n" + exception);
        }
        finally
        {
            typeof(GamePushService).GetField("<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
            if (testObject != null) UnityEngine.Object.DestroyImmediate(testObject);
        }
    }
}
