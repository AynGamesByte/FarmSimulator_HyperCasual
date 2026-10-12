using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CryingSnow.FarmingIsland;
using GamePush;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class BackendLanguageHudTask
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly List<string> checks = new List<string>();
    static BackendLanguageHudTask() { EditorApplication.update += Tick; }
    static void Check(bool value, string label) { if (!value) throw new Exception(label); checks.Add("PASS: " + label); }
    static void Set(object obj, string field, object value) => obj.GetType().GetField(field, Private).SetValue(obj, value);
    static object Get(object obj, string field) => obj.GetType().GetField(field, Private).GetValue(obj);
    static object Call(object obj, string method, params object[] args) => obj.GetType().GetMethod(method, Private).Invoke(obj, args);
    static void Singleton(Type type, object value) => type.GetField("<Instance>k__BackingField", StaticPrivate).SetValue(null, value);
    static void Ready(GamePushService service) => ((Action)Get(service, "Ready"))?.Invoke();
    static void Tick()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string request = Path.Combine(root, "tmp/backend-language-hud-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request); checks.Clear();
        GameObject prefab = null, fixture = null;
        GP_PlatformSettings platform = null;
        GP_Settings originalSettings = GP_Settings.instance;
        var originalLogger = GamePush.ConsoleController.GP_ConsoleController.Instance;
        bool originalReady = GP_Init.isReady;
        try
        {
            Check(GamePushService.Instance == null && SaveManager.Instance == null && UIManager.Instance == null && LocalizationManager.Instance == null,
                "Isolated Edit Mode: no live gameplay or network writes");
            prefab = PrefabUtility.LoadPrefabContents("Assets/FarmingIsland/Prefabs/UI/UIManager.prefab");
            var ui = prefab.GetComponent<UIManager>();
            var row = new List<RectTransform>();
            foreach (RectTransform rect in prefab.GetComponentsInChildren<RectTransform>(true))
                if (rect.name == "InventoryButton" || rect.name == "RewardsButton" || rect.name == "SettingsButton"
                    || rect.name == "ChatButton" || rect.name == "LeaderBoardButton") row.Add(rect);
            Check(row.Count == 5, "Five existing authored HUD buttons found");
            var refs = new SerializedObject(ui).FindProperty("hudNavigationButtons");
            Check(refs.arraySize == 5, "Saved prefab contains five authored navigation references");
            Check(row.TrueForAll(r => r.GetComponent<UIHoverScale>() != null),
                "Existing hover components retained on all five buttons");
            Singleton(typeof(UIManager), ui);
            Call(ui, "InitializeHudNavigationLayout");
            var buttons = (RectTransform[])Get(ui, "hudNavigationButtons");
            var slots = (Vector2[])Get(ui, "hudNavigationPositions");

            fixture = new GameObject("BackendLanguageHudValidation") { hideFlags = HideFlags.HideAndDontSave };
            var service = fixture.AddComponent<GamePushService>();
            var saves = fixture.AddComponent<SaveManager>();
            var localization = fixture.AddComponent<LocalizationManager>();
            Singleton(typeof(GamePushService), service);
            Singleton(typeof(SaveManager), saves);
            var data = new GameData(); data.EnsureDefaults();
            Set(saves, "<Data>k__BackingField", data);
            Set(saves, "<LoadState>k__BackingField", ProgressLoadState.Loaded);
            platform = ScriptableObject.CreateInstance<GP_PlatformSettings>();
            platform.Language = Language.English;
            platform.Settings.Add(new PlatformSettings { Platform = Platform.NONE });
            GP_Settings.instance = new GP_Settings { viewLogs = false, platformSettings = platform };
            GamePush.ConsoleController.GP_ConsoleController.Instance = fixture.AddComponent<GamePush.ConsoleController.GP_ConsoleController>();
            GP_Init.isReady = true;
            var chat = prefab.GetComponentInChildren<GamePushChatButton>(true);
            var leaderboard = prefab.GetComponentInChildren<GamePushLeaderboardButton>(true);
            Call(chat, "Awake"); Call(leaderboard, "Awake");
            Call(chat, "RefreshVisibility"); Call(leaderboard, "RefreshVisibility");
            Check(!chat.gameObject.activeSelf && !leaderboard.gameObject.activeSelf, "Backend buttons hidden before SDK is ready");
            Set(service, "emulateBackendAllowedInEditor", false);
            Call(service, "ReadPlatformCapabilities");
            Set(service, "<IsReady>k__BackingField", true);
            Ready(service);
            Check(!chat.gameObject.activeSelf && !leaderboard.gameObject.activeSelf, "Backend-disabled platform hides chat and leaderboard");
            var active = Array.FindAll(buttons, b => b.gameObject.activeSelf);
            Check(active.Length == 3 && active[2].anchoredPosition == slots[4] && active[1].anchoredPosition == slots[3]
                && active[0].anchoredPosition == slots[2], "Remaining three buttons occupy the three rightmost authored slots");
            bool error = false;
            service.OpenMainChat(onOpenError: () => error = true);
            Check(error && !service.IsMainChatEnabled() && !service.HasAchievement("test") && service.GetAchievementProgress("test") == 0,
                "Backend-disabled chat and achievement access are blocked");
            leaderboard.OpenLeaderboard();
            Check(!(bool)Get(leaderboard, "opening"), "Hidden leaderboard cannot request publication");
            Set(service, "emulateBackendAllowedInEditor", true);
            Call(service, "ReadPlatformCapabilities"); Ready(service);
            Check(chat.gameObject.activeSelf && leaderboard.gameObject.activeSelf, "Ready event reactivates previously hidden buttons on supported platform");
            for (int i = 0; i < buttons.Length; i++)
                Check(buttons[i].anchoredPosition == slots[i], "Five-button authored slot restored: " + buttons[i].name);
            Set(service, "platformChatAvailable", false); Ready(service);
            active = Array.FindAll(buttons, b => b.gameObject.activeSelf);
            Check(!chat.gameObject.activeSelf && leaderboard.gameObject.activeSelf && active.Length == 4
                && active[0].anchoredPosition == slots[1], "Chat-only restriction packs four buttons while keeping leaderboard");
            Call(ui, "StoreHudVisibility"); Call(ui, "SetHudElementsActive", false); Call(ui, "RestoreHudVisibility");
            Check(!chat.gameObject.activeSelf && leaderboard.gameObject.activeSelf
                && active[0].anchoredPosition == slots[1], "HUD hide/restore retains feature visibility and packed positions");

            for (int i = 0; i < buttons.Length; i++) buttons[i].anchoredPosition = slots[i];
            foreach (var rect in buttons)
            {
                if (rect.name == "InventoryButton") rect.anchoredPosition = new Vector2(-830, -30);
                if (rect.name == "RewardsButton") rect.anchoredPosition = new Vector2(-670, -30);
                if (rect.name == "SettingsButton") rect.anchoredPosition = new Vector2(-510, -30);
            }
            Call(ui, "InitializeHudNavigationLayout");
            Set(service, "emulateBackendAllowedInEditor", false); Call(service, "ReadPlatformCapabilities"); Ready(service);
            buttons = (RectTransform[])Get(ui, "hudNavigationButtons");
            active = Array.FindAll(buttons, b => b.gameObject.activeSelf);
            Check(active.Length == 3 && active[0].name == "InventoryButton" && active[1].name == "RewardsButton"
                && active[2].name == "SettingsButton" && active[0].anchoredPosition.x == -510
                && active[1].anchoredPosition.x == -350 && active[2].anchoredPosition.x == -190,
                "Actual Level01 slot overrides retain Inventory-Rewards-Settings order packed against right edge");

            data.Settings.Language = "Russian";
            Call(localization, "Awake"); Call(localization, "OnEnable");
            Check(LocalizationManager.CurrentLanguage == GameLanguage.English && data.Settings.Language == "English",
                "GamePush English overrides an existing saved Russian language at startup");
            long before = (long)Get(saves, "changeVersion");
            Call(localization, "ApplyLoadedLanguage"); Call(localization, "ApplyGamePushLanguage");
            Check((long)Get(saves, "changeVersion") == before, "Repeated language initialization does not repeatedly mark progress dirty");
            platform.Language = Language.Russian; Call(localization, "ApplyGamePushLanguage");
            Check(LocalizationManager.CurrentLanguage == GameLanguage.Russian && data.Settings.Language == "Russian",
                "GamePush Russian selects Russian and mirrors it into GameData");
            platform.Language = Language.Turkish; Call(localization, "ApplyLoadedLanguage");
            Check(LocalizationManager.CurrentLanguage == GameLanguage.English && data.Settings.Language == "English",
                "Unsupported GamePush Turkish selects English after profile load");
            GP_Language.Change("uz");
            Check(LocalizationManager.CurrentLanguage == GameLanguage.English, "Unknown ISO language maps to English through installed SDK");
            GP_Language.Change(Language.Russian);
            Check(LocalizationManager.CurrentLanguage == GameLanguage.Russian, "Actual SDK language-change event updates UI to Russian");
            GP_Language.Change(Language.German);
            Check(LocalizationManager.CurrentLanguage == GameLanguage.English, "Actual SDK unsupported-language event updates UI to English");
            localization.SetRussian();
            Check(LocalizationManager.CurrentLanguage == GameLanguage.Russian && data.Settings.Language == "Russian", "Explicit in-game Russian selector remains functional");
            localization.SetEnglish();
            Check(LocalizationManager.CurrentLanguage == GameLanguage.English && data.Settings.Language == "English", "Explicit in-game English selector remains functional");
            GP_Init.isReady = false;
            Call(localization, "ApplyLoadedLanguage");
            Check(LocalizationManager.CurrentLanguage == GameLanguage.English, "Before SDK readiness the fallback is English");
            platform.Language = Language.Russian; GP_Init.isReady = true;
            Call(localization, "ApplyGamePushLanguage");
            Check(LocalizationManager.CurrentLanguage == GameLanguage.Russian, "SDK readiness after initial UI creation applies Russian");
            Check((float)typeof(SaveManager).GetField("DefaultAutosaveInterval", StaticPrivate).GetRawConstantValue() == 30f,
                "Compiled SaveManager default autosave interval is 30 seconds");
            Check((string)typeof(SaveManager).GetField("AutosaveIntervalVariableKey", StaticPrivate).GetRawConstantValue() == "autosave_interval_seconds",
                "Autosave configuration uses the GamePush variable autosave_interval_seconds");
            Set(saves, "autosaveInterval", 15f); Set(saves, "gameplayInitialized", true);
            Call(saves, "RefreshAutosaveInterval");
            Check((float)Get(saves, "autosaveInterval") == 30f
                && Mathf.Abs((float)Get(saves, "nextAutosaveTime") - Time.unscaledTime - 30f) < .1f,
                "Unavailable Editor remote variable falls back to 30 seconds and reschedules the single timer");
            float scheduled = (float)Get(saves, "nextAutosaveTime");
            Call(saves, "HandleVariablesFetched", new List<VariablesData>());
            Check((float)Get(saves, "nextAutosaveTime") == scheduled,
                "Repeated variable fetch with unchanged interval does not delay the next autosave");
            File.WriteAllText(Path.Combine(root, "tmp/backend-language-hud-validation.txt"),
                "PASS: " + checks.Count + " checks\n" + string.Join("\n", checks));
        }
        catch (Exception exception)
        {
            File.WriteAllText(Path.Combine(root, "tmp/backend-language-hud-validation.txt"),
                "FAIL\n" + string.Join("\n", checks) + "\n" + exception);
        }
        finally
        {
            if (fixture != null) UnityEngine.Object.DestroyImmediate(fixture);
            if (prefab != null) PrefabUtility.UnloadPrefabContents(prefab);
            Singleton(typeof(GamePushService), null); Singleton(typeof(SaveManager), null);
            Singleton(typeof(UIManager), null); Singleton(typeof(LocalizationManager), null);
            GP_Settings.instance = originalSettings;
            GamePush.ConsoleController.GP_ConsoleController.Instance = originalLogger;
            GP_Init.isReady = originalReady;
            if (platform != null) UnityEngine.Object.DestroyImmediate(platform);
        }
    }
}

