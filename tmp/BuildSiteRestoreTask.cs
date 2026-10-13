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
internal static class BuildSiteRestoreTask
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly List<string> Lines = new List<string>();
    static BuildSiteRestoreTask() { EditorApplication.update += Tick; }
    static object Get(object target, string field) => target.GetType().GetField(field, Private).GetValue(target);
    static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Private).Invoke(target, args);
    static void Singleton(Type type, object value) => type.GetField("<Instance>k__BackingField", StaticPrivate).SetValue(null, value);
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Lines.Add("PASS: " + label); }
    static void Tick()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string request = Path.Combine(root, "tmp/build-site-restore-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string operation = File.ReadAllText(request).Trim();
        if (operation != "inspect" && EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (operation == "validate" && typeof(BuildSite).GetMethod("RestoreStateWhenReady", Private) == null) return;
        File.Delete(request); Lines.Clear();
        try { if (operation == "inspect") Inspect(); else Verify(operation == "reproduce"); }
        catch (Exception error) { Lines.Add("FAIL: " + error); }
        File.WriteAllLines(Path.Combine(root, "tmp/build-site-restore-" + operation + ".txt"), Lines);
    }
    static void Inspect()
    {
        Lines.Add($"Playing={EditorApplication.isPlaying}, sceneDirty={SceneManager.GetActiveScene().isDirty}");
        GameData saved = File.Exists(SaveSystem.EditorPath) ? JsonUtility.FromJson<GameData>(File.ReadAllText(SaveSystem.EditorPath)) : null;
        foreach (FarmWorkerHouse house in Object.FindObjectsByType<FarmWorkerHouse>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (house.HouseId != "worker_house_island_3" && house.HouseId != "worker_house_island_10") continue;
            BuildSite site = house.GetComponentInParent<BuildSite>(true);
            GameObject built = site != null ? Get(site, "builtRoot") as GameObject : null;
            ConstructionSiteMarker marker = site != null ? Get(site, "constructionMarker") as ConstructionSiteMarker : null;
            Lines.Add($"House={house.HouseId}, visualBuilt={site?.IsBuilt}, modelActive={built?.activeInHierarchy}, markerActive={marker?.gameObject.activeInHierarchy}, workerLevel={house.WorkerLevel}");
            if (saved == null) continue;
            bool isSavedBuilt = saved.BuildingProgress.BuiltSiteIds.Contains(house.HouseId);
            foreach (BuildingSiteProgressData entry in saved.BuildingProgress.Sites)
                if (entry.SiteId == house.HouseId && entry.IsBuilt) isSavedBuilt = true;
            Lines.Add($"Saved house={house.HouseId}, built={isSavedBuilt}");
            foreach (FarmWorkerHouseProgressData worker in saved.BuildingProgress.WorkerHouses)
                if (worker.HouseId == house.HouseId) Lines.Add($"Saved worker level={worker.WorkerLevel}, stored={worker.StoredAmount}, carried={worker.CarriedAmount}");
        }
        Lines.Add("Read-only inspection; save and scene unchanged.");
    }
    static void Verify(bool reproduce)
    {
        Check(SaveManager.Instance == null && IslandManager.Instance == null && BuildingManager.Instance == null,
            "Isolated Edit Mode, no live gameplay or progress writes");
        Scene original = SceneManager.GetActiveScene(); bool dirty = original.isDirty;
        string savedBefore = File.Exists(SaveSystem.EditorPath) ? File.ReadAllText(SaveSystem.EditorPath) : null;
        Scene preview = EditorSceneManager.OpenPreviewScene("Assets/FarmingIsland/Scenes/Level01.unity");
        try
        {
            var fixture = new GameObject("BuildSiteRestoreFixture") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(fixture, preview);
            SaveManager saves = fixture.AddComponent<SaveManager>();
            IslandManager islands = fixture.AddComponent<IslandManager>();
            BuildingManager buildings = fixture.AddComponent<BuildingManager>();
            Singleton(typeof(SaveManager), saves); Singleton(typeof(IslandManager), islands); Singleton(typeof(BuildingManager), buildings);
            var houses = new List<FarmWorkerHouse>();
            foreach (GameObject root in preview.GetRootGameObjects())
            foreach (FarmWorkerHouse house in root.GetComponentsInChildren<FarmWorkerHouse>(true))
                if (house.HouseId == "worker_house_island_3" || house.HouseId == "worker_house_island_10") houses.Add(house);
            Check(houses.Count == 2, "Actual tomato and corn farmer houses located with stable save IDs");
            foreach (FarmWorkerHouse house in houses)
            {
                BuildSite site = house.GetComponentInParent<BuildSite>(true);
                Island island = site.GetComponentInParent<Island>(true); island.IsUnlocked = true;
                Call(site, "Awake"); Call(house, "Awake"); house.Animate(true, null);
                Set(site, "buildCompleteParticlePrefab", null); // Visual-only fixture: avoid spawning feedback into the user scene.
                GameObject model = (GameObject)Get(site, "builtRoot");
                Check(model != null && model.GetComponentInChildren<Renderer>(true) != null, house.HouseId + ": actual built model and renderers are configured");
                GameData data = new GameData(); data.EnsureDefaults(); data.Coin = 2855;
                data.BuildingProgress.BuiltSiteIds.Add(site.SiteId);
                data.BuildingProgress.WorkerHouses.Add(new FarmWorkerHouseProgressData(site.SiteId) { WorkerLevel = 1 });
                Set(saves, "<Data>k__BackingField", data); Set(saves, "<LoadState>k__BackingField", ProgressLoadState.WaitingForSdk);
                Set(islands, "data", data); Set(islands, "gameDataInitialized", false);
                Set(buildings, "progressLoaded", false); ((HashSet<string>)Get(buildings, "builtSiteIds")).Clear();
                object start = Call(site, reproduce ? "Start" : "RestoreStateWhenReady");
                if (reproduce)
                {
                    Check(start == null && !site.IsBuilt && !model.activeSelf, house.HouseId + ": early Start hides the built house before progress loading");
                    Restore(saves, islands);
                    Call(house, "LoadProgress");
                    Check(buildings.IsSiteBuilt(site.SiteId) && house.IsWorkerHired && house.IsAvailable,
                        house.HouseId + ": saved building and hired worker restore successfully later");
                    var marker = (ConstructionSiteMarker)Get(site, "constructionMarker");
                    Check(!site.IsBuilt && !model.activeSelf && marker != null && marker.gameObject.activeSelf,
                        house.HouseId + ": BUG REPRODUCED: hired worker can use house while only ConstructionSiteMarker is shown");
                    Call(site, "Start");
                    Check(site.IsBuilt && model.activeSelf && !marker.gameObject.activeSelf, house.HouseId + ": applying the state after loading recovers the actual house and removes marker");
                }
                else
                {
                    IEnumerator routine = (IEnumerator)start;
                    Check(routine.MoveNext() && routine.Current == null, house.HouseId + ": Start waits for progress");
                    Set(saves, "<LoadState>k__BackingField", ProgressLoadState.Loaded);
                    Check(routine.MoveNext() && routine.Current == null, house.HouseId + ": loaded JSON alone cannot select an incorrect building visual");
                    Singleton(typeof(BuildingManager), null); Set(islands, "gameDataInitialized", true);
                    Check(routine.MoveNext() && routine.Current == null, house.HouseId + ": Start also waits for the BuildingManager singleton");
                    Singleton(typeof(BuildingManager), buildings); Drain(routine);
                    var marker = (ConstructionSiteMarker)Get(site, "constructionMarker");
                    var trigger = (Collider)Get(site, "trigger");
                    Call(house, "LoadProgress");
                    Check(site.IsBuilt && model.activeInHierarchy && model.GetComponentInChildren<Renderer>() != null,
                        house.HouseId + ": saved built model and actual renderers are active after restore");
                    Check((marker == null || !marker.gameObject.activeSelf) && !trigger.enabled,
                        house.HouseId + ": restored house has no active construction marker or build trigger");
                    Check(house.IsWorkerHired && house.IsAvailable && data.Coin == 2855,
                        house.HouseId + ": existing worker and house access persist without another charge");
                    data.BuildingProgress.BuiltSiteIds.Clear(); Set(buildings, "progressLoaded", false);
                    Drain((IEnumerator)Call(site, "RestoreStateWhenReady"));
                    marker = (ConstructionSiteMarker)Get(site, "constructionMarker");
                    Check(!site.IsBuilt && !model.activeSelf && marker != null && marker.gameObject.activeSelf && trigger.enabled,
                        house.HouseId + ": unbuilt state shows the marker and enables construction");
                    int markers = site.GetComponentsInChildren<ConstructionSiteMarker>(true).Length;
                    site.ApplyBuiltState(true);
                    Check(model.activeSelf && !marker.gameObject.activeSelf && !trigger.enabled,
                        house.HouseId + ": normal construction still swaps marker for the house");
                    Call(site, "ApplyBuiltState", false, false); Call(site, "ApplyBuiltState", true, false);
                    Check(site.GetComponentsInChildren<ConstructionSiteMarker>(true).Length == markers && model.activeSelf && !marker.gameObject.activeSelf,
                        house.HouseId + ": repeated state updates reuse the authored model and existing marker");
                    data.BuildingProgress.Sites.Add(new BuildingSiteProgressData { SiteId = site.SiteId, IsBuilt = true });
                    Set(buildings, "progressLoaded", false); Drain((IEnumerator)Call(site, "RestoreStateWhenReady"));
                    Check(site.IsBuilt && model.activeSelf && !marker.gameObject.activeSelf,
                        house.HouseId + ": built state also restores from the legacy Sites entry");
                    Call(site, "OnDisable");
                    site.ApplyBuiltState(false);
                    Call(site, "OnEnable");
                    Check(site.IsBuilt && model.activeSelf && !marker.gameObject.activeSelf,
                        house.HouseId + ": actual OnEnable restores a built house after disable/re-enable");
                    Set(islands, "gameDataInitialized", false);
                    Call(site, "OnEnable"); Call(site, "OnDisable");
                    Set(islands, "gameDataInitialized", true);
                    Call(site, "OnEnable");
                    Check(site.IsBuilt && model.activeSelf && !marker.gameObject.activeSelf,
                        house.HouseId + ": loading interrupted by a disabled island can restart restoration on enable");
                }
            }
        }
        finally
        {
            Singleton(typeof(SaveManager), null); Singleton(typeof(IslandManager), null); Singleton(typeof(BuildingManager), null);
            EditorSceneManager.ClosePreviewScene(preview);
        }
        string savedAfter = File.Exists(SaveSystem.EditorPath) ? File.ReadAllText(SaveSystem.EditorPath) : null;
        Check(savedBefore == savedAfter, "Existing player save is byte-for-byte unchanged");
        Check(SceneManager.GetActiveScene() == original && original.isDirty == dirty, "User scene and dirty state are unchanged");
    }
    static void Restore(SaveManager saves, IslandManager islands)
    {
        Set(saves, "<LoadState>k__BackingField", ProgressLoadState.Loaded);
        Set(islands, "gameDataInitialized", true);
    }
    static void Drain(IEnumerator routine)
    {
        int steps = 0;
        while (routine.MoveNext())
            if (++steps > 10 || routine.Current != null) throw new Exception("Unexpected pending building initialization");
    }
}