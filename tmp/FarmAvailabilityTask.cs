using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class FarmAvailabilityTask
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly List<string> Lines = new List<string>();
    static FarmAvailabilityTask() { EditorApplication.update += Tick; }
    private static object Get(object target, string field) => target.GetType().GetField(field, Private).GetValue(target);
    private static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
    private static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Private).Invoke(target, args);
    private static void Singleton(Type type, object value) => type.GetField("<Instance>k__BackingField", StaticPrivate).SetValue(null, value);
    private static void Check(bool value, string label) { if (!value) throw new Exception(label); Lines.Add("PASS: " + label); }
    private static void Tick()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string request = Path.Combine(root, "tmp/farm-availability-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string operation = File.ReadAllText(request).Trim();
        if (operation != "inspect" && EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (operation == "validate" && typeof(Island).GetMethod("Start", Private).ReturnType != typeof(IEnumerator)) return;
        File.Delete(request); Lines.Clear();
        try { if (operation == "inspect") Inspect(); else Verify(operation == "reproduce"); }
        catch (Exception exception) { Lines.Add("FAIL: " + exception); }
        File.WriteAllLines(Path.Combine(root, "tmp/farm-availability-" + operation + ".txt"), Lines);
    }
    private static void Inspect()
    {
        Scene scene = SceneManager.GetActiveScene();
        Lines.Add($"Playing={EditorApplication.isPlaying}, scene={scene.path}, dirty={scene.isDirty}");
        Lines.Add($"SaveLoaded={SaveManager.Instance?.IsDataLoaded}, islandsLoaded={IslandManager.Instance?.IsGameDataLoaded}");
        foreach (Farm farm in Object.FindObjectsByType<Farm>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (farm.gameObject.scene != scene) continue;
            Island island = farm.GetComponentInParent<Island>(true);
            if (farm.CropData?.ItemId != "Corn" && island?.IsUnlocked != true) continue;
            var props = island != null ? Get(island, "props") as List<IProp> : null;
            int activeSoils = 0;
            foreach (Soil soil in farm.GetComponentsInChildren<Soil>(true)) if (soil.gameObject.activeSelf) activeSoils++;
            Lines.Add($"Farm crop={farm.CropData?.ItemId}, island={island?.name}, pos={island?.transform.position}, unlocked={island?.IsUnlocked}, active={farm.gameObject.activeInHierarchy}, ready={farm.IsReady}, soils={farm.SoilCount}, activeSoils={activeSoils}, cachedProps={props?.Count}, farmCached={props?.Contains(farm)}");
            foreach (FarmWorkerHouse house in Object.FindObjectsByType<FarmWorkerHouse>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (house.Farm != farm) continue;
                var site = house.GetComponentInParent<BuildSite>(true);
                Lines.Add($"House id={house.HouseId}, active={house.gameObject.activeInHierarchy}, rootScale={site?.transform.localScale}, built={site?.IsBuilt}, available={house.IsAvailable}, cached={props?.Contains(house)}");
            }
        }
        if (File.Exists(SaveSystem.EditorPath))
        {
            GameData data = JsonUtility.FromJson<GameData>(File.ReadAllText(SaveSystem.EditorPath));
            Lines.Add($"Editor save: version={data.SaveVersion}, tutorial={data.QuestProgress?.CurrentQuestIndex}, coin={data.Coin}");
            foreach (IslandUnlockData saved in data.IslandUnlocks)
                if (saved.IslandId.Contains("0:-8")) Lines.Add($"Saved corn island: id={saved.IslandId}, unlocked={saved.IsUnlocked}");
        }
        Lines.Add("Read-only inspection completed; no progress or scene changes.");
    }
    private static void Verify(bool reproduce)
    {
        Check(SaveManager.Instance == null && IslandManager.Instance == null && QuestManager.Instance == null, "Isolated Edit Mode; no live gameplay or save writes");
        Scene original = SceneManager.GetActiveScene(); bool originalDirty = original.isDirty;
        string beforeSave = File.Exists(SaveSystem.EditorPath) ? File.ReadAllText(SaveSystem.EditorPath) : null;
        Scene preview = EditorSceneManager.OpenPreviewScene("Assets/FarmingIsland/Scenes/Level01.unity");
        GameObject fixture = null;
        try
        {
            Island island = null; Farm farm = null; FarmWorkerHouse house = null;
            foreach (GameObject root in preview.GetRootGameObjects())
            foreach (Farm candidate in root.GetComponentsInChildren<Farm>(true))
            {
                Island parent = candidate.GetComponentInParent<Island>(true);
                if (parent?.name != "Island (10)" || candidate.CropData?.ItemId != "Corn") continue;
                farm = candidate; island = parent;
            }
            Check(farm != null && !island.IsUnlocked && island.gameObject.activeSelf, "Actual corn island is authored active but locked before saved progress restoration");
            foreach (FarmWorkerHouse candidate in island.GetComponentsInChildren<FarmWorkerHouse>(true))
                if (candidate.Farm == farm) house = candidate;
            Check(house != null && house.HouseId == "worker_house_island_10", "Actual corn farmer-house reference and stable save ID retained");
            BuildSite site = house.GetComponentInParent<BuildSite>(true);
            Check(site != null && site.BuildingData != null, "Actual farmer-house construction is configured");
            fixture = new GameObject("FarmAvailabilityFixture") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(fixture, preview);
            SaveManager saves = fixture.AddComponent<SaveManager>();
            IslandManager manager = fixture.AddComponent<IslandManager>();
            Singleton(typeof(SaveManager), saves); Singleton(typeof(IslandManager), manager);
            GameData data = new GameData(); data.EnsureDefaults();
            Set(saves, "<Data>k__BackingField", data);
            Set(manager, "data", data);
            // Initialize real soil objects in Edit Mode using the existing farm fixture pattern.
            Call(farm, "CreateTrigger");
            var soils = (List<Soil>)Get(farm, "soils");
            Soil template = (Soil)Get(farm, "soilPrefab");
            FarmVisual visual = farm.GetComponent<FarmVisual>();
            for (int x = 0; x < farm.GridLength; x++) for (int z = 0; z < farm.GridWidth; z++)
            {
                Soil soil = Object.Instantiate(template, farm.transform);
                soil.transform.localPosition = new Vector3(x + .5f, 0f, z + .5f);
                Call(soil, "Awake"); soil.Initialize(farm);
                if (visual != null) Call(visual, "Attach", soil, x, z, farm.GridLength, farm.GridWidth);
                soils.Add(soil); soil.gameObject.SetActive(false);
            }
            Call(house, "Awake");
            Set(island, "props", new List<IProp> { farm, house });
            Check(soils.Count == farm.GridLength * farm.GridWidth && !farm.IsReady && soils.TrueForAll(s => !s.gameObject.activeSelf), "Real corn soils start hidden and farm interaction starts disabled");
            Check(site.transform.localScale == Vector3.zero, "Farmer-house Awake hides the construction root until island props initialize");
            if (reproduce)
            {
                Check(Call(island, "Start") == null, "Previous Island.Start finishes immediately while authored island is locked");
                Restore(manager, saves, island, data);
                Check(manager.IsGameDataLoaded && island.IsUnlocked && !farm.IsReady && site.transform.localScale == Vector3.zero,
                    "BUG REPRODUCED: saved island is unlocked, but corn field and house remain hidden after early Start");
                Drain((IEnumerator)Call(island, "InitializeProps", true));
                Check(farm.IsReady && soils.TrueForAll(s => s.gameObject.activeSelf) && site.transform.localScale == Vector3.one,
                    "Explicit prop initialization recovers the actual corn field and farmer-house root");
            }
            else
            {
                int initialized = 0; island.OnPropsInitialized += () => initialized++;
                IEnumerator start = (IEnumerator)Call(island, "Start");
                Check(start.MoveNext() && start.Current == null && !farm.IsReady, "Early Start waits while saved progress is unavailable");
                Set(saves, "<LoadState>k__BackingField", ProgressLoadState.Loaded);
                Check(start.MoveNext() && start.Current == null && !farm.IsReady, "Loaded JSON alone cannot initialize props before IslandManager applies unlock states");
                Restore(manager, saves, island, data);
                Drain(start);
                Check(farm.IsReady && soils.TrueForAll(s => s.gameObject.activeSelf), "Saved unlocked corn field becomes visible and interactable after manager restoration");
                Check(site.transform.localScale == Vector3.one, "Saved unlocked corn farmer-house construction root returns to full scale");
                Check(initialized == 1 && manager.PropLocations.Count == 1, "Props completion and farm location registration occur exactly once");
                island.IsUnlocked = false;
                int count = initialized;
                Drain((IEnumerator)Call(island, "Start"));
                Check(initialized == count && manager.PropLocations.Count == 1, "Saved locked islands do not initialize props or gain farm locations");
                island.IsUnlocked = true; Set(island, "isActivating", true);
                Drain((IEnumerator)Call(island, "Start"));
                Check(initialized == count, "Start during a new-island animation preserves its existing completion path");
                Set(island, "isActivating", false);
                Set(manager, "gameDataInitialized", false);
                IEnumerator fresh = (IEnumerator)Call(island, "Start");
                Check(fresh.MoveNext() && fresh.Current == null, "Even authored unlocked islands wait until restored state is authoritative");
                Set(manager, "gameDataInitialized", true);
                Drain(fresh);
                Check(initialized == count + 1 && farm.IsReady, "Immediate loaded-state initialization completes without a new purchase or tutorial event");
                Check(data.Coin == 0 && data.BuildingProgress.BuiltSiteIds.Count == 0, "Initialization does not charge currency or mark the house built");
            }
        }
        finally
        {
            Singleton(typeof(SaveManager), null); Singleton(typeof(IslandManager), null);
            EditorSceneManager.ClosePreviewScene(preview);
        }
        string afterSave = File.Exists(SaveSystem.EditorPath) ? File.ReadAllText(SaveSystem.EditorPath) : null;
        Check(beforeSave == afterSave, "Existing player save remains byte-for-byte unchanged");
        Check(SceneManager.GetActiveScene() == original && original.isDirty == originalDirty, "User scene and dirty state remain unchanged");
    }
    private static void Restore(IslandManager manager, SaveManager saves, Island island, GameData data)
    {
        Set(saves, "<LoadState>k__BackingField", ProgressLoadState.Loaded);
        Set(manager, "gameDataInitialized", true);
        island.IsUnlocked = true;
    }
    private static void Drain(IEnumerator routine)
    {
        int steps = 0;
        while (routine.MoveNext())
        {
            if (++steps > 30) throw new Exception("Coroutine did not finish");
            if (routine.Current is IEnumerator nested) Drain(nested);
            else if (routine.Current is CustomYieldInstruction waiting && waiting.keepWaiting) throw new Exception("Unexpected pending callback");
        }
    }
}