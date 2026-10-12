using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CryingSnow.FarmingIsland;
using GamePush;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
internal static class GraphicsDefaultsValidationTask
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly List<string> checks = new List<string>();
    static GraphicsDefaultsValidationTask() { EditorApplication.update += Tick; }
    static void Check(bool value, string label) { if (!value) throw new Exception(label); checks.Add("PASS: " + label); }
    static void Set(object obj, string field, object value) => obj.GetType().GetField(field, Private).SetValue(obj,value);
    static object Call(object obj, string method, params object[] args) => obj.GetType().GetMethod(method,Private).Invoke(obj,args);
    static void Singleton(Type type, object value) => type.GetField("<Instance>k__BackingField",StaticPrivate).SetValue(null,value);
    static GameData Parse(SaveManager saves, string json, out bool migrated)
    { var args = new object[] { json, false }; var data = (GameData)typeof(SaveManager).GetMethod("ParseProgress",StaticPrivate).Invoke(null,args); migrated = (bool)args[1]; return data; }
    static void Tick()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string request = Path.Combine(root,"tmp/graphics-defaults-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request); checks.Clear();
        var originalSettings = GP_Settings.instance;
        var originalLogger = GamePush.ConsoleController.GP_ConsoleController.Instance;
        bool originalReady = GP_Init.isReady;
        var originalSun = RenderSettings.sun;
        float originalLod = QualitySettings.lodBias;
        int originalAA = QualitySettings.antiAliasing, originalVsync = QualitySettings.vSyncCount, originalFps = Application.targetFrameRate;
        GameObject go = null;
        GP_PlatformSettings platform = null;
        UniversalRenderPipelineAsset pipeline = null;
        try
        {
            Check(SaveManager.Instance == null && GraphicsManager.Instance == null,"Isolated Edit Mode: no running game");
            go = new GameObject("GraphicsDefaultsValidation") { hideFlags = HideFlags.HideAndDontSave };
            var saves = go.AddComponent<SaveManager>(); var graphics = go.AddComponent<GraphicsManager>();
            Singleton(typeof(SaveManager),saves); Singleton(typeof(GraphicsManager),graphics);
            var data = new GameData(); data.EnsureDefaults();
            Set(saves,"<Data>k__BackingField",data); Set(saves,"<LoadState>k__BackingField",ProgressLoadState.Loaded);
            pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>(); Set(graphics,"_URPAsset",pipeline);
            var sun = go.AddComponent<Light>(); sun.type = LightType.Directional; RenderSettings.sun = sun;
            platform = ScriptableObject.CreateInstance<GP_PlatformSettings>();
            platform.IsMobile = true; platform.Settings.Add(new PlatformSettings { Platform = Platform.NONE });
            GP_Settings.instance = new GP_Settings { viewLogs = false, platformSettings = platform };
            GamePush.ConsoleController.GP_ConsoleController.Instance = go.AddComponent<GamePush.ConsoleController.GP_ConsoleController>();
            GP_Init.isReady = false; float before = pipeline.renderScale; Call(graphics,"InitializeGraphics");
            Check(Mathf.Approximately(before,pipeline.renderScale) && !saves.IsDirty,"Automatic graphics wait for SDK readiness");
            GP_Init.isReady = true; Call(graphics,"InitializeGraphics");
            Check(graphics.CurrentQualityPreset == GraphicsQualityPreset.High && !data.Settings.GraphicsChangedByPlayer,"GamePush mobile selects automatic High");
            Check(Mathf.Approximately(pipeline.renderScale,.9f) && pipeline.msaaSampleCount == 2 && !pipeline.supportsHDR && sun.shadows == LightShadows.Hard,"Mobile High applies real URP settings and hard shadows");
            Check(pipeline.mainLightShadowmapResolution == 1024 && pipeline.shadowDistance == 40f && pipeline.shadowCascadeCount == 2 && QualitySettings.lodBias == 1f,"High applies its shadow budget and LOD");
            platform.IsMobile = false; Call(graphics,"InitializeGraphics");
            Check(graphics.CurrentQualityPreset == GraphicsQualityPreset.Ultra && !data.Settings.GraphicsChangedByPlayer && saves.IsDirty,"Same automatic profile on GamePush desktop selects Ultra and marks data dirty");
            Check(pipeline.renderScale == 1f && pipeline.msaaSampleCount == 4 && pipeline.supportsHDR && sun.shadows == LightShadows.Soft,"Desktop Ultra applies real URP settings and soft shadows");
            Check(pipeline.mainLightShadowmapResolution == 2048 && pipeline.shadowDistance == 60f && pipeline.shadowCascadeCount == 3 && QualitySettings.lodBias == 1.25f,"Ultra applies its shadow budget and LOD");
            graphics.SetQualityPreset(GraphicsQualityPreset.High);
            var manual = Parse(saves,JsonUtility.ToJson(data),out bool manualMigrated);
            Check(manual.Settings.GraphicsChangedByPlayer && !manualMigrated,"Manual selection survives JSON save/load without migration");
            Set(saves,"<Data>k__BackingField",manual); Call(graphics,"InitializeGraphics");
            Check(graphics.CurrentQualityPreset == GraphicsQualityPreset.High,"Saved manual High is retained on desktop");
            graphics.SetQualityPreset(GraphicsQualityPreset.Ultra); platform.IsMobile = true; Call(graphics,"InitializeGraphics");
            Check(graphics.CurrentQualityPreset == GraphicsQualityPreset.Ultra,"Saved manual Ultra is retained on mobile");
            graphics.SetRenderScale(.4f); graphics.SetShadows(false); Call(graphics,"InitializeGraphics");
            Check(manual.Settings.GraphicsChangedByPlayer && Mathf.Approximately(pipeline.renderScale,.7f) && sun.shadows == LightShadows.None,"Custom render scale and shadow choice survive initialization");
            graphics.SetShadows(true);
            Check(sun.shadows == LightShadows.Soft,"Re-enabling shadows on Ultra restores soft shadows");
            graphics.SetQualityPreset(GraphicsQualityPreset.Low); Call(graphics,"InitializeGraphics");
            Check(graphics.CurrentQualityPreset == GraphicsQualityPreset.Low && pipeline.msaaSampleCount == 1 && !pipeline.supportsHDR && Mathf.Approximately(pipeline.renderScale,.6f) && sun.shadows == LightShadows.None,"Manual Low is retained with its full preset");
            Singleton(typeof(GraphicsManager),null);
            typeof(GraphicsManager).GetMethod("SaveQualityPreference",StaticPrivate).Invoke(null,new object[] { GraphicsQualityPreset.Ultra });
            Check(manual.Settings.GraphicsChangedByPlayer && manual.Settings.GraphicsQuality == GraphicsQualityPreset.Ultra && manual.Settings.RenderScale == 1f && manual.Settings.ShadowsEnabled,"Settings fallback persists complete manual preset without graphics manager");
            Singleton(typeof(GraphicsManager),graphics);
            JObject legacy = JObject.Parse(JsonUtility.ToJson(manual)); ((JObject)legacy["Settings"]).Remove("GraphicsChangedByPlayer");
            var migrated = Parse(saves,legacy.ToString(),out bool wasMigrated);
            Check(wasMigrated && !migrated.Settings.GraphicsChangedByPlayer,"Pre-release profile without marker migrates to automatic device defaults");
            Set(saves,"<Data>k__BackingField",migrated); Call(graphics,"InitializeGraphics");
            Check(graphics.CurrentQualityPreset == GraphicsQualityPreset.High,"Legacy Ultra resets to automatic High on mobile as authorized");
            legacy["SaveVersion"] = 7; legacy.Remove("Settings");
            var v7 = Parse(saves,legacy.ToString(),out bool v7Migrated);
            Check(v7Migrated && !v7.Settings.GraphicsChangedByPlayer,"Old v7 without settings starts in automatic mode");
            var invalid = JObject.Parse(JsonUtility.ToJson(manual)); invalid["Settings"]["GraphicsChangedByPlayer"] = "true";
            bool rejected = false; try { Parse(saves,invalid.ToString(),out _); } catch (TargetInvocationException) { rejected = true; }
            Check(rejected,"Invalid preference marker is rejected without replacing progress");
            File.WriteAllText(Path.Combine(root,"tmp/graphics-defaults-validation.txt"),"PASS: " + checks.Count + " checks\n" + string.Join("\n",checks));
        }
        catch(Exception exception) { File.WriteAllText(Path.Combine(root,"tmp/graphics-defaults-validation.txt"),"FAIL\n" + string.Join("\n",checks) + "\n" + exception); }
        finally
        {
            Singleton(typeof(SaveManager),null); Singleton(typeof(GraphicsManager),null);
            RenderSettings.sun = originalSun; QualitySettings.lodBias = originalLod; QualitySettings.antiAliasing = originalAA; QualitySettings.vSyncCount = originalVsync; Application.targetFrameRate = originalFps;
            GP_Settings.instance = originalSettings; GP_Init.isReady = originalReady;
            GamePush.ConsoleController.GP_ConsoleController.Instance = originalLogger;
            if(go != null) UnityEngine.Object.DestroyImmediate(go);
            if(platform != null) UnityEngine.Object.DestroyImmediate(platform);
            if(pipeline != null) UnityEngine.Object.DestroyImmediate(pipeline);
        }
    }
}
