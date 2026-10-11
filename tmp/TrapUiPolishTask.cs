using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CryingSnow.FarmingIsland;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class TrapUiPolishTask
{
    const string PrefabPath = "Assets/FarmingIsland/Resources/UI/TrapWindow.prefab";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    static StringBuilder Report;
    static TrapUiPolishTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        var request = Path.Combine(Root, "tmp/trap-ui-polish-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var mode = File.ReadAllText(request).Trim(); File.Delete(request); Report = new StringBuilder();
        try
        {
            if (mode == "author") Author(); else if (mode == "verify") Verify(); else throw new Exception("Unknown operation");
            File.WriteAllText(Path.Combine(Root, "tmp/trap-ui-polish-" + mode + ".txt"), "PASS\n" + Report);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(Root, "tmp/trap-ui-polish-" + mode + ".txt"), "FAIL\n" + Report + ex);
            Debug.LogException(ex);
        }
    }
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Report.AppendLine(name); }
    static object Get(object o, string field) { return o.GetType().GetField(field, Flags).GetValue(o); }
    static void Set(object o, string field, object value) { o.GetType().GetField(field, Flags).SetValue(o, value); }
    static object Call(object o, string method, params object[] args) { return o.GetType().GetMethod(method, Flags).Invoke(o, args); }
    static void Rect(Transform t, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)t; rect.anchoredPosition = position; rect.sizeDelta = size;
    }
    static void Text(Transform t, float size)
    {
        var text = t.GetComponent<TMP_Text>(); text.fontSize = size; text.enableAutoSizing = false;
    }
    static void Author()
    {
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (var name in new[] { "RareChance", "ProductionTime", "SlotCapacity" })
            {
                var card = prefab.transform.Find("Panel/UpgradesContent/" + name);
                Check(card != null, name + ": existing card found");
                Rect(card.Find("Label"), new Vector2(-90, 33), new Vector2(184, 64)); Text(card.Find("Label"), 18);
                Rect(card.Find("Values"), new Vector2(-90, -25), new Vector2(184, 44)); Text(card.Find("Values"), 32);
                for (int i = 0; i < 3; i++)
                {
                    var cost = card.Find("Cost" + (i + 1));
                    Rect(cost, new Vector2(54 + i * 96, 34), new Vector2(88, 76));
                    Rect(cost.Find("Icon"), new Vector2(0, 14), new Vector2(44, 44));
                    Rect(cost.Find("Amount"), new Vector2(0, -24), new Vector2(80, 28)); Text(cost.Find("Amount"), 22);
                }
                Rect(card.Find("UpgradeButton"), new Vector2(150, -41), new Vector2(280, 58));
                Rect(card.Find("UpgradeButton/Label"), Vector2.zero, new Vector2(265, 48));
            }
            PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        Check(main.isDirty == dirty && SceneManager.GetActiveScene() == main, "Only prefab modified; active scene and dirty state preserved");
    }
    static string Plain(TMP_Text text) { return System.Text.RegularExpressions.Regex.Replace(text.text, "<[^>]+>", ""); }
    static Rect Bounds(Transform child, Transform parent)
    {
        var corners = new Vector3[4]; ((RectTransform)child).GetWorldCorners(corners);
        var a = parent.InverseTransformPoint(corners[0]); var b = parent.InverseTransformPoint(corners[2]);
        return UnityEngine.Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }
    static void Render(Camera camera, TrapWindow window, string file)
    {
        Canvas.ForceUpdateCanvases();
        window.transform.Find("Panel").localScale = Vector3.one;
        foreach (var t in window.GetComponentsInChildren<TMP_Text>(false)) t.ForceMeshUpdate();
        var target = new RenderTexture(1000, 900, 24, RenderTextureFormat.ARGB32);
        target.Create(); camera.targetTexture = target;
        RenderTexture previous = RenderTexture.active;
        try
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try { texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); texture.Apply(); File.WriteAllBytes(Path.Combine(Root, "tmp/" + file + ".png"), texture.EncodeToPNG()); }
            finally { Object.DestroyImmediate(texture); }
        }
        finally { camera.targetTexture = null; RenderTexture.active = previous; target.Release(); Object.DestroyImmediate(target); }
        Report.AppendLine(file + ": actual prefab rendered at 1000x900");
    }
    static void Verify()
    {
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        Check(IslandManager.Instance == null && LocalizationManager.Instance == null && UIManager.Instance == null && GamePushService.Instance == null,
            "Isolated checks outside Play Mode; live gameplay managers absent");
        var isolated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(isolated);
        var random = UnityEngine.Random.state;
        var localeInstance = typeof(LocalizationManager).GetField("<Instance>k__BackingField", Flags);
        var walletInstance = typeof(IslandManager).GetField("<Instance>k__BackingField", Flags);
        TrapWindow window = null;
        try
        {
            var managerGo = new GameObject("Isolated wallet and language"); managerGo.SetActive(false);
            var wallet = managerGo.AddComponent<IslandManager>(); Set(wallet, "isSaving", true); Set(wallet, "data", new GameData()); walletInstance.SetValue(null, wallet);
            var locale = managerGo.AddComponent<LocalizationManager>(); localeInstance.SetValue(null, locale);
            var playerGo = new GameObject("Isolated player"); playerGo.SetActive(false); playerGo.tag = "Player";
            var player = playerGo.AddComponent<PlayerController>(); var inventory = playerGo.GetComponent<Inventory>();
            typeof(PlayerController).GetField("<Inventory>k__BackingField", Flags).SetValue(player, inventory); inventory.SetMaxSlots(20);
            var cameraGo = new GameObject("Isolated UI preview camera"); cameraGo.layer = 31;
            var camera = cameraGo.AddComponent<Camera>(); camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.09f, .12f, .15f, 1);
            camera.cullingMask = 1 << 31; camera.orthographic = true; camera.orthographicSize = 450;
            camera.nearClipPlane = .1f; camera.farClipPlane = 100; camera.transform.position = new Vector3(0, 0, -20);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var canvasGo = new GameObject("Isolated preview Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.layer = 31;
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1;
            window = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), canvasGo.transform).GetComponent<TrapWindow>();
            foreach (var t in window.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
            var windowRect = (RectTransform)window.transform; windowRect.anchorMin = Vector2.zero; windowRect.anchorMax = Vector2.one; windowRect.offsetMin = Vector2.zero; windowRect.offsetMax = Vector2.zero;
            Call(window, "Awake");
            foreach (var language in new[] { GameLanguage.English, GameLanguage.Russian })
            {
                Set(locale, "currentLanguage", language);
                foreach (var name in new[] { "Apiary", "CrabTrap", "FishTrap" })
                {
                    var config = AssetDatabase.LoadAssetAtPath<TrapConfig>("Assets/FarmingIsland/Resources/Traps/" + name + ".asset");
                    var go = new GameObject("Isolated " + name); go.SetActive(false); go.AddComponent<BoxCollider>();
                    var trap = go.AddComponent<TrapBuilding>(); trap.ConfigureEditor(null, config, null);
                    var progress = new TrapBuildingProgressData(config.TrapId, DateTime.UtcNow.Ticks);
                    Set(trap, "progressLoaded", true); Set(trap, "progressData", progress); Call(trap, "EnsureSlotCount");
                    Set(trap, "activeWindow", window); Set(trap, "currentPlayer", player);
                    window.Show(trap, player); window.transform.Find("Panel").localScale = Vector3.one;
                    window.transform.Find("Panel/UpgradesTab").GetComponent<Button>().onClick.Invoke(); window.Refresh();
                    string prefix = name + "/" + language;
                    var speedLabel = window.transform.Find("Panel/UpgradesContent/ProductionTime/Label").GetComponent<TMP_Text>();
                    string expected = name == "Apiary" ? (language == GameLanguage.Russian ? "ВРЕМЯ СБОРА" : "COLLECTION TIME") : LocalizationManager.Tr("ui.trap.production_time");
                    Check(speedLabel.text == expected, prefix + ": correct source-specific production label");
                    foreach (TrapUpgradeType type in Enum.GetValues(typeof(TrapUpgradeType)))
                    {
                        var card = window.transform.Find("Panel/UpgradesContent/" + type);
                        var text = card.Find("Values").GetComponent<TMP_Text>();
                        string expectedValue = (string)Call(window, "FormatUpgradeValue", type, trap.GetNextUpgrade(type).Value);
                        Check(Plain(text) == expectedValue && !text.text.Contains("→"), prefix + "/" + type + ": only next upgrade value shown");
                        var valueBounds = Bounds(card.Find("Values"), card);
                        var labelBounds = Bounds(card.Find("Label"), card);
                        var iconBounds = Bounds(card.Find("IconBackground/Icon"), card);
                        Check(!valueBounds.Overlaps(iconBounds) && !labelBounds.Overlaps(iconBounds) && !valueBounds.Overlaps(labelBounds), prefix + "/" + type + ": main icon, label and value separated");
                        for (int i = 1; i <= 3; i++)
                        {
                            var cost = card.Find("Cost" + i);
                            var icon = cost.Find("Icon"); var amount = cost.Find("Amount").GetComponent<TMP_Text>();
                            Check(((RectTransform)icon).sizeDelta == new Vector2(44, 44) && amount.fontSize == 22
                                && !Bounds(icon, card).Overlaps(Bounds(amount.transform, card)) && !Bounds(cost, card).Overlaps(Bounds(card.Find("UpgradeButton"), card)),
                                prefix + "/" + type + ": enlarged cost " + i + " fits without overlap");
                        }
                    }
                    if (name == "Apiary")
                        Render(camera, window, "trap-ui-polish-apiary-" + language.ToString().ToLowerInvariant());
                    var data = new GameData(); data.Coin = 100000; data.CoreResources.Plank = 5000; data.CoreResources.Stone = 5000; Set(wallet, "data", data);
                    foreach (TrapUpgradeType type in Enum.GetValues(typeof(TrapUpgradeType)))
                    {
                        var card = window.transform.Find("Panel/UpgradesContent/" + type); var button = card.Find("UpgradeButton").GetComponent<Button>();
                        while (trap.GetNextUpgrade(type) != null) button.onClick.Invoke();
                        window.Refresh();
                        Check(Plain(card.Find("Values").GetComponent<TMP_Text>()) == LocalizationManager.Tr("ui.label.max") && !button.interactable
                            && Enumerable.Range(1, 3).All(i => !card.Find("Cost" + i).gameObject.activeSelf),
                            prefix + "/" + type + ": actual upgrade buttons reach MAX with value and costs hidden");
                    }
                    WindowScaleAnimation.Hide(window.gameObject, true);
                }
            }
            Check(!window.transform.Find("Panel/CatchContent/Timer").gameObject.activeSelf, "Hidden production countdown preserved");
            Check((bool)Get(wallet, "isSaving"), "Save guard remained active; no player saves written");
        }
        finally
        {
            if (window != null) WindowScaleAnimation.Hide(window.gameObject, true);
            localeInstance.SetValue(null, null); walletInstance.SetValue(null, null); UnityEngine.Random.state = random;
            SceneManager.SetActiveScene(main); EditorSceneManager.CloseScene(isolated, true);
        }
        Check(main.isDirty == dirty && SceneManager.GetActiveScene() == main, "Main scene and dirty state preserved by validation");
    }
}
