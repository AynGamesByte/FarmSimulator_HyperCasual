using System;
using DG.Tweening;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using GamePush;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using System.Reflection;
using System.Text;
using CryingSnow.FarmingIsland;
using CryingSnow.FarmingIsland.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class ConstructionOfferSlideTask
{
    const string PrefabPath = "Assets/FarmingIsland/Resources/UI/BuildingBuildWindow.prefab";
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    static StringBuilder Report;
    static ConstructionOfferSlideTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        string path = Path.Combine(Root, "tmp/construction-slide-request.txt");
        if (!File.Exists(path) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string mode = File.ReadAllText(path).Trim(); File.Delete(path); Report = new StringBuilder();
        try
        {
            if (mode == "author") Author(); else if (mode == "verify") Verify(); else throw new Exception("Unknown mode");
            File.WriteAllText(Path.Combine(Root, "tmp/construction-slide-" + mode + ".txt"), "PASS\n" + Report);
        }
        catch (Exception ex) { File.WriteAllText(Path.Combine(Root, "tmp/construction-slide-" + mode + ".txt"), "FAIL\n" + Report + ex); Debug.LogException(ex); }
    }
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); Report.AppendLine(message); }
    static object Get(object o, string name) { return o.GetType().GetField(name, Flags).GetValue(o); }
    static void Set(object o, string name, object value) { o.GetType().GetField(name, Flags).SetValue(o, value); }
    static object Call(object o, string name, params object[] args) { return o.GetType().GetMethod(name, Flags).Invoke(o, args); }
    static void Author()
    {
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            SpecialGoodsShopPrefabBuilder.ConfigureConstructionOfferCard(root.GetComponent<BuildingBuildWindow>());
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Check(root.transform.Find("Panel/ConstructionOfferReveal/ConstructionOffer/Rotating pulse") != null, "Mini card with reused Rotating pulse authored in existing prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        Check(main.isDirty == dirty && SceneManager.GetActiveScene() == main, "Main scene and dirty state unchanged");
    }

    static BuildSite Site(string name, PlayerController player)
    {
        var go = new GameObject("Isolated " + name); go.SetActive(false); go.AddComponent<BoxCollider>();
        var site = go.AddComponent<BuildSite>();
        Set(site, "siteId", "isolated_" + name); Set(site, "buildingData", AssetDatabase.LoadAssetAtPath<BuildingData>("Assets/FarmingIsland/Resources/Buildings/" + name + ".asset"));
        Set(site, "currentPlayer", player); return site;
    }
    static GameData ResetData(IslandManager wallet, BuildingManager manager, Inventory inventory)
    {
        var data = new GameData(); data.Coin = 10000; data.Diamonds = 1000;
        data.CoreResources.Wood = data.CoreResources.Stone = data.CoreResources.Plank = data.CoreResources.Brick = 10000;
        Set(wallet, "data", data); Set(manager, "progressData", data.BuildingProgress); Set(manager, "progressLoaded", true);
        ((HashSet<string>)Get(manager, "builtSiteIds")).Clear();
        inventory.Items.Clear(); inventory.SetMaxSlots(20); return data;
    }
    static void Show(BuildingBuildWindow window, BuildingManager manager, BuildSite site, PlayerController player, GamePushService service)
    {
        Set(service, "<IsReady>k__BackingField", false);
        Set(manager, "activeBuildWindow", window); Set(manager, "activeSite", site);
        WindowScaleAnimation.Hide(window.gameObject, true);
        window.Show(manager, site, player);
        window.transform.Find("Panel").localScale = Vector3.one;
    }
    static void Render(Camera camera, BuildingBuildWindow window, string file)
    {
        var rt = new RenderTexture(1100, 900, 24, RenderTextureFormat.ARGB32); rt.Create();
        var previous = RenderTexture.active; camera.targetTexture = rt;
        try
        {
            Canvas.ForceUpdateCanvases(); window.Refresh();
            window.transform.Find("Panel").localScale = Vector3.one;
            foreach (var text in window.GetComponentsInChildren<TMP_Text>(false)) text.ForceMeshUpdate();
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request); else camera.Render();
            RenderTexture.active = rt;
            var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            try { texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); texture.Apply(); File.WriteAllBytes(Path.Combine(Root, "tmp/" + file + ".png"), texture.EncodeToPNG()); }
            finally { Object.DestroyImmediate(texture); }
        }
        finally { camera.targetTexture = null; RenderTexture.active = previous; rt.Release(); Object.DestroyImmediate(rt); }
        Report.AppendLine(file + ": actual construction UI rendered");
    }
    static void VerifyAnimation(BuildingBuildWindow window, BuildingManager manager, BuildSite site,
        PlayerController player, GamePushService service, Camera camera, string name, GameLanguage language)
    {
        var card = (SpecialGoodsOfferCard)Get(window, "constructionOfferCard");
        var rect = (RectTransform)card.transform;
        var panel = (RectTransform)window.transform.Find("Panel");
        var mask = rect.parent.GetComponent<RectMask2D>();
        Check(mask != null && rect.parent.parent == panel && ((RectTransform)rect.parent).pivot.x == 0,
            name + ": editable reveal mask authored at the panel edge");
        Check(Mathf.Approximately(((RectTransform)rect.parent).anchoredPosition.x, 0)
            && rect.anchorMin.x == 0 && rect.anchorMax.x == 0, name + ": card moves horizontally from panel edge");
        var hidden = rect.anchoredPosition;
        var final = (Vector2)Get(window, "authoredOfferPosition");
        Check(Mathf.Approximately(hidden.x + rect.rect.width * (1 - rect.pivot.x), 0),
            name + ": card starts fully behind clip boundary");
        var tween = (Tween)Get(window, "constructionOfferTween");
        Check(tween != null && (bool)typeof(Tween).GetField("isIndependentUpdate", Flags).GetValue(tween) && Mathf.Approximately(tween.Delay(), 1),
            name + ": exactly one second of unscaled delay");
        tween.SetUpdate(UpdateType.Manual, true);
        DOTween.ManualUpdate(.9f, .9f);
        Check(rect.anchoredPosition == hidden, name + ": still hidden at 0.9 seconds");
        window.Hide();
        DOTween.ManualUpdate(2f, 2f);
        Check(Get(window, "constructionOfferTween") == null && !card.gameObject.activeSelf && rect.anchoredPosition == hidden,
            name + ": close before delay kills pending reveal and hides card");
        Show(window, manager, site, player, service);
        tween = (Tween)Get(window, "constructionOfferTween");
        tween.SetUpdate(UpdateType.Manual, true);
        DOTween.ManualUpdate(.9f, .9f);
        Check(rect.anchoredPosition == hidden, name + ": reopening starts a fresh full delay");
        if (name == "Apiary" && language == GameLanguage.Russian)
        {
            Render(camera, window, "construction-slide-hidden");
            Check(card.GetComponent<Image>().canvasRenderer.cull, "Hidden card is actually culled by authored mask");
        }
        window.Refresh(); Call(window, "HandleLanguageChanged", language);
        Check(ReferenceEquals(Get(window, "constructionOfferTween"), tween) && rect.anchoredPosition == hidden,
            name + ": price/content/language refresh does not restart reveal");
        var panelPosition = panel.anchoredPosition;
        DOTween.ManualUpdate(.18f, .18f);
        Check(rect.anchoredPosition.x > hidden.x && rect.anchoredPosition.x < final.x
            && Mathf.Approximately(rect.anchoredPosition.y, hidden.y), name + ": slide begins left to right after one second");
        window.Refresh();
        Check(panel.anchoredPosition == panelPosition && ReferenceEquals(Get(window, "constructionOfferTween"), tween),
            name + ": panel stays stationary and refresh preserves in-progress tween");
        if (name == "Apiary" && language == GameLanguage.Russian) Render(camera, window, "construction-slide-partial");
        DOTween.ManualUpdate(.5f, .5f);
        Check(Vector2.Distance(rect.anchoredPosition, final) < .001f && Get(window, "constructionOfferTween") == null,
            name + ": reveal completes at authored final position");
        window.Refresh();
        Check(Get(window, "constructionOfferTween") == null && rect.anchoredPosition == final,
            name + ": completed card does not animate again on refresh");
    }

    static void Verify()
    {
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        Check(IslandManager.Instance == null && BuildingManager.Instance == null && GamePushService.Instance == null && UIManager.Instance == null && LocalizationManager.Instance == null,
            "Isolated tests outside Play Mode; no live gameplay/payment managers");
        var isolated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(isolated); var random = UnityEngine.Random.state;
        var savedGp = typeof(GP_Settings).GetField("_instance", Flags).GetValue(null);
        var savedConsole = GamePush.ConsoleController.GP_ConsoleController.Instance;
        // Runtime Kill requires DOTween initialization, which normal Play Mode supplies.
        // The isolated manual Editor runner has no DOTweenComponent/game loop.
        var tweenGuard = typeof(TweenExtensions).Module.ResolveField(0x0400002b);
        Check(tweenGuard.Name == "initialized" && tweenGuard.DeclaringType == typeof(DOTween),
            "Local DOTween Kill initialization guard identified for manual Editor runner");
        bool savedTweenInitialized = (bool)tweenGuard.GetValue(null);
        tweenGuard.SetValue(null, true);
        var settings = ScriptableObject.CreateInstance<GP_PlatformSettings>();
        var platform = new PlatformSettings { Platform = settings.PlatformToEmulate, IsPaymentsAvailable = false };
        settings.Settings.Add(platform); GP_Settings.instance = new GP_Settings { viewLogs = false, platformSettings = settings };
        var walletInstance = typeof(IslandManager).GetField("<Instance>k__BackingField", Flags);
        var managerInstance = typeof(BuildingManager).GetField("<Instance>k__BackingField", Flags);
        var serviceInstance = typeof(GamePushService).GetField("<Instance>k__BackingField", Flags);
        var localeInstance = typeof(LocalizationManager).GetField("<Instance>k__BackingField", Flags);
        BuildingBuildWindow window = null; GamePushService service = null;
        SpecialGoodsShopWindow source = null;
        try
        {
            var managers = new GameObject("Isolated in-memory managers"); managers.SetActive(false);
            var console = managers.AddComponent<GamePush.ConsoleController.GP_ConsoleController>();
            GamePush.ConsoleController.GP_ConsoleController.Instance = console;
            var wallet = managers.AddComponent<IslandManager>(); Set(wallet, "isSaving", true); Set(wallet, "data", new GameData()); walletInstance.SetValue(null, wallet);
            var manager = managers.AddComponent<BuildingManager>(); managerInstance.SetValue(null, manager);
            service = managers.AddComponent<GamePushService>(); serviceInstance.SetValue(null, service);
            var locale = managers.AddComponent<LocalizationManager>(); localeInstance.SetValue(null, locale);
            var playerGo = new GameObject("Isolated player"); playerGo.SetActive(false); playerGo.tag = "Player";
            var player = playerGo.AddComponent<PlayerController>(); var inventory = playerGo.GetComponent<Inventory>();
            typeof(PlayerController).GetField("<Inventory>k__BackingField", Flags).SetValue(player, inventory);
            var cameraGo = new GameObject("Isolated UI preview camera"); cameraGo.layer = 31;
            var camera = cameraGo.AddComponent<Camera>(); camera.enabled = false; camera.orthographic = true; camera.orthographicSize = 450;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.09f, .12f, .15f, 1);
            camera.cullingMask = 1 << 31; camera.nearClipPlane = .1f; camera.farClipPlane = 100; camera.transform.position = new Vector3(0, 0, -20);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var canvasGo = new GameObject("Isolated UI Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); canvasGo.layer = 31;
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            window = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), canvasGo.transform).GetComponent<BuildingBuildWindow>();
            foreach (var t in window.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
            Call(window, "Awake"); source = (SpecialGoodsShopWindow)Get(window, "constructionPurchaseSource");
            var card = (SpecialGoodsOfferCard)Get(window, "constructionOfferCard");
            Call(card, "Awake"); Call(source, "Awake"); Call(window, "OnEnable");
            var cardRoot = card.transform; var diamond = cardRoot.Find("DiamondButton").GetComponent<Button>(); var money = cardRoot.Find("RealMoneyButton").GetComponent<Button>();
            var products = (List<FetchProducts>)Get(service, "paymentProducts");
            Check((bool)Get(card, "useAuthoredPaymentLayout") && source != null && Get(window, "constructionOffers") != null, "Serialized mini-card/controller/catalog references assigned");
            var pulse = cardRoot.Find("Rotating pulse").GetComponent<UIFxSpinPulse>();
            Check(Get(pulse, "rotateRoot") == pulse.transform && Get(pulse, "scaleRoot") == pulse.transform
                && (bool)Get(pulse, "useUnscaledTime"), "Cloned pulse references point to the cloned node and use UI time");
            foreach (var language in new[] { GameLanguage.English, GameLanguage.Russian })
            {
                Set(locale, "currentLanguage", language);
                foreach (var name in new[] { "Apiary", "FishTrap", "CrabTrap" })
                {
                    var data = ResetData(wallet, manager, inventory); var site = Site(name, player);
                    Show(window, manager, site, player, service);
                    VerifyAnimation(window, manager, site, player, service, camera, name, language);
                    var offer = (SpecialGoodsOffer)Get(window, "constructionOffer");
                    string expected = name == "Apiary" ? "bee_kit" : name == "FishTrap" ? "fishing_net" : "crab_cage";
                    Check(offer != null && offer.OfferId == expected && (Get(card, "itemIcon") as Image).sprite == offer.Icon,
                        name + "/" + language + ": correct catalog offer/icon selected from construction requirements");
                    Check(card.gameObject.activeSelf && money.gameObject.activeSelf && !money.interactable && !diamond.gameObject.activeSelf,
                        name + "/" + language + ": SDK loading shows disabled real-money price; no diamond alternative");
                    Check(((TMP_Text)Get(card, "realMoneyPriceText")).text == LocalizationManager.Tr("ui.label.loading"),
                        name + "/" + language + ": localized loading price visible");
                    var initialScale = ((RectTransform)money.transform).sizeDelta;
                    Set(service, "<IsReady>k__BackingField", true); Set(service, "<IsPaymentCatalogReady>k__BackingField", true);
                    platform.IsPaymentsAvailable = false; Call(source, "Refresh");
                    Check(diamond.gameObject.activeSelf && diamond.interactable && !money.gameObject.activeSelf
                        && ((TMP_Text)Get(card, "diamondPriceText")).text == offer.PaymentFallbackDiamondPrice.ToString(),
                        name + "/" + language + ": platform without payments offers same diamond fallback price");
                    Check(((RectTransform)money.transform).sizeDelta == initialScale && initialScale == new Vector2(192, 54),
                        name + "/" + language + ": merchant layout does not overwrite mini-card geometry");
                    if (language == GameLanguage.Russian) Render(camera, window, "construction-slide-" + name.ToLowerInvariant() + "-russian");

                    int before = data.Diamonds; data.Diamonds = offer.PaymentFallbackDiamondPrice - 1;
                    diamond.onClick.Invoke();
                    Check(data.Diamonds == offer.PaymentFallbackDiamondPrice - 1 && inventory.CountItem(offer.Item.ItemId) == 0,
                        name + "/" + language + ": insufficient diamonds do not grant or charge");
                    data.Diamonds = before; inventory.SetMaxSlots(1); inventory.Items.Add(new Item("Honey", 64));
                    diamond.onClick.Invoke();
                    Check(data.Diamonds == before && inventory.CountItem(offer.Item.ItemId) == 0,
                        name + "/" + language + ": full inventory prevents purchase without charge");
                    inventory.Items.Clear(); inventory.SetMaxSlots(20);
                    diamond.onClick.Invoke();
                    Check(data.Diamonds == before - offer.PaymentFallbackDiamondPrice && inventory.CountItem(offer.Item.ItemId) == offer.Amount
                        && !card.gameObject.activeSelf && ((Button)Get(window, "buildButton")).interactable,
                        name + "/" + language + ": real fallback button grants exact pack, refreshes construction and hides fulfilled offer");
                    Check(((RectTransform)window.transform.Find("Panel")).anchoredPosition == Vector2.zero,
                        name + "/" + language + ": main panel returns to authored position after resource obtained");

                    ResetData(wallet, manager, inventory); site = Site(name, player); Show(window, manager, site, player, service);
                    offer = (SpecialGoodsOffer)Get(window, "constructionOffer");
                    platform.IsPaymentsAvailable = true; Set(service, "<IsReady>k__BackingField", true); products.Clear();
                    products.Add(new FetchProducts { id = 101, tag = offer.GamePushProductTag, name = offer.DisplayName, price = 123, currency = "RUB", currencySymbol = "RUB" });
                    Call(source, "Refresh");
                    Check(money.gameObject.activeSelf && money.interactable && !diamond.gameObject.activeSelf
                        && ((TMP_Text)Get(card, "realMoneyPriceText")).text == "123 RUB",
                        name + "/" + language + ": IAP-supported platform displays exact catalog product price with no diamond choice");
                    Set(service, "<IsPurchaseInProgress>k__BackingField", true); Call(source, "Refresh"); money.onClick.Invoke();
                    Check(inventory.CountItem(offer.Item.ItemId) == 0, name + "/" + language + ": busy SDK rejects a second purchase before any checkout");
                    Set(source, "purchasingOffer", offer); Call(source, "Refresh");
                    Check(window.IsPurchasePending && !((Button)Get(window, "closeButton")).interactable && !((Button)Get(window, "buildButton")).interactable,
                        name + "/" + language + ": pending checkout locks close/build controls");
                    manager.CloseBuildWindow(site); ((Button)Get(window, "closeButton")).onClick.Invoke(); ((Button)Get(window, "buildButton")).onClick.Invoke();
                    Check(window.gameObject.activeSelf && Get(manager, "activeSite") == site && !site.IsBuilt,
                        name + "/" + language + ": manager/direct close/build paths cannot abandon pending purchase");
                    Set(service, "<IsPurchaseInProgress>k__BackingField", false);
                    Call(source, "HandleConsumablePurchaseCompleted", offer, false);
                    Check(!window.IsPurchasePending && inventory.CountItem(offer.Item.ItemId) == 0 && card.gameObject.activeSelf,
                        name + "/" + language + ": failed/cancelled callback unlocks construction without granting resources");
                    Set(source, "purchasingOffer", offer); Call(source, "Refresh");
                    Check(SpecialGoodsProgression.TryGrant(offer, inventory) && card.gameObject.activeSelf && window.IsPurchasePending,
                        name + "/" + language + ": delivery keeps pending card until checkout completion");
                    Call(source, "HandleConsumablePurchaseCompleted", offer, true);
                    Check(!window.IsPurchasePending && !card.gameObject.activeSelf && ((Button)Get(window, "buildButton")).interactable,
                        name + "/" + language + ": successful callback refreshes build availability in same window");
                    ((Button)Get(window, "buildButton")).onClick.Invoke();
                    Check(site.IsBuilt && inventory.CountItem(offer.Item.ItemId) == 0,
                        name + "/" + language + ": actual construction button consumes purchased resource and builds site");
                    Set(service, "<IsReady>k__BackingField", false); Set(service, "<IsPurchaseInProgress>k__BackingField", false);
                    WindowScaleAnimation.Hide(window.gameObject, true);
                    platform.IsPaymentsAvailable = false; products.Clear(); Set(service, "<IsPaymentCatalogReady>k__BackingField", false);
                }
            }
            ResetData(wallet, manager, inventory);
            var ordinary = Site("Apiary", player);
            var ordinaryData = Object.Instantiate(ordinary.BuildingData); var ordinarySo = new SerializedObject(ordinaryData);
            ordinarySo.FindProperty("buildCosts").arraySize = 1; ordinarySo.ApplyModifiedPropertiesWithoutUndo();
            Set(ordinary, "buildingData", ordinaryData); Show(window, manager, ordinary, player, service);
            Check(!card.gameObject.activeSelf && ((RectTransform)window.transform.Find("Panel")).anchoredPosition == Vector2.zero,
                "Building without missing premium construction item has no purchase card and unchanged position");
            Object.DestroyImmediate(ordinaryData);
            Check((bool)Get(wallet, "isSaving"), "In-memory save guard remained active; no live payment was started");
        }
        finally
        {
            if (service != null) { Set(service, "<IsReady>k__BackingField", false); Set(service, "<IsPurchaseInProgress>k__BackingField", false); }
            if (window != null) { Call(window, "OnDisable"); WindowScaleAnimation.Hide(window.gameObject, true); }
            if (source != null) Call(source, "OnDisable");
            walletInstance.SetValue(null, null); managerInstance.SetValue(null, null); serviceInstance.SetValue(null, null); localeInstance.SetValue(null, null);
            GamePush.ConsoleController.GP_ConsoleController.Instance = savedConsole;
            tweenGuard.SetValue(null, savedTweenInitialized);
            typeof(GP_Settings).GetField("_instance", Flags).SetValue(null, savedGp); Object.DestroyImmediate(settings); UnityEngine.Random.state = random;
            SceneManager.SetActiveScene(main); EditorSceneManager.CloseScene(isolated, true);
        }
        Check(main.isDirty == dirty && SceneManager.GetActiveScene() == main, "Scene state and editor payment-emulator settings restored");
    }
}
