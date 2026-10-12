using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class GameplayUiPrefabBuilder
    {
        private const string ResourceUiFolder = "Assets/FarmingIsland/Resources/UI";
        private const string WorkbenchPrefabPath = ResourceUiFolder + "/WorkbenchWindow.prefab";
        private const string KitchenPrefabPath = ResourceUiFolder + "/KitchenWindow.prefab";
        private const string AnimalHabitatPrefabPath =
            ResourceUiFolder + "/AnimalHabitatWindow.prefab";
        private const string WorkerHousePrefabPath =
            ResourceUiFolder + "/WorkerHouseWindow.prefab";
        private const string BuildingBuildPrefabPath =
            ResourceUiFolder + "/BuildingBuildWindow.prefab";
        private const string MerchantPrefabPath =
            ResourceUiFolder + "/MerchantWindow.prefab";
        private const string ProductionPrefabPath =
            ResourceUiFolder + "/ProductionWindow.prefab";
        private const string OrderBoardPrefabPath =
            "Assets/FarmingIsland/Prefabs/UI/OrderBoardWindow.prefab";
        private const string SettingsPrefabPath =
            "Assets/FarmingIsland/Prefabs/UI/SettingsWindow.prefab";
        private const string UiManagerPrefabPath =
            "Assets/FarmingIsland/Prefabs/UI/UIManager.prefab";
        private const string PaletteManagerPath =
            "Assets/FarmingIsland/Settings/UIPaletteManager.asset";
        private const string LockSpritePath =
            "Assets/FarmingIsland/Sprites/UI/LOCK_NEW.png";
        private const string RoundedSpritePath =
            "Assets/FarmingIsland/Sprites/UI/Square_Rounded.png";
        private const string UpgradeArrowSpritePath =
            "Assets/TEXTURES/newArrow.png";
        private const string WorkerHouseIconPath =
            "Assets/FarmingIsland/Sprites/Buildings/WorkerHouse.png";
        private const string WorkerPortraitPath =
            "Assets/TEXTURES/Perks/workersPerk.png";
        private const string WorkerSpeedIconPath =
            "Assets/TEXTURES/Pictoicon_Speed.Png";
        private const string WorkerRadiusIconPath =
            "Assets/TEXTURES/Icon_Gps.png";
        private const string WorkerYieldIconPath =
            "Assets/FarmingIsland/Sprites/SeedBag.png";
        private const string DishGlowSpritePath =
            "Assets/TEXTURES/UI_FX/Particle/Texture/fx_glow_small.png";
        private const string VideoAdSpritePath =
            "Assets/FarmingIsland/Sprites/UI/videoadsIcon.png";
        private const string FontPath =
            "Assets/LilitaOne_BSS SDF.asset";
        private const string BuildSessionKey =
            "FarmingIsland.GameplayUiPrefabs.Built.v23";

        [MenuItem("Tools/Farming Island/Rebuild Gameplay UI Prefabs")]
        public static void RebuildPrefabs()
        {
            EnsureFolder();
            BuildWorkbenchPrefab();
            BuildKitchenPrefab();
            BuildAnimalHabitatPrefab();
            BuildWorkerHousePrefab();
            BuildBuildingBuildPrefab();
            BuildMerchantPrefab();
            BuildProductionPrefab();
            BuildOrderBoardPrefab();
            BuildSettingsPrefab();
            BuildInventoryWindowInUiManagerPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"Gameplay UI prefabs rebuilt:\n{WorkbenchPrefabPath}\n{KitchenPrefabPath}\n{AnimalHabitatPrefabPath}\n{WorkerHousePrefabPath}\n{BuildingBuildPrefabPath}\n{MerchantPrefabPath}\n{ProductionPrefabPath}\n{OrderBoardPrefabPath}\n{SettingsPrefabPath}");
        }

        [MenuItem("Tools/Farming Island/Rebuild Production UI Prefab")]
        public static void RebuildProductionWindowPrefab()
        {
            EnsureFolder();
            BuildProductionPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Farming Island/UI/Bake Runtime Layouts Into Prefabs")]
        public static void BakeRuntimeLayoutsIntoPrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Exit Play Mode before baking UI prefabs.");
                return;
            }

            EnsureFolder();
            BuildMerchantPrefab();
            BuildInventoryWindowInUiManagerPrefab();
            ApplyCurrentPalette();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "Runtime-generated inventory and merchant cells were baked into their prefabs and the current UI palette was reapplied.");
        }

        [MenuItem("Tools/Farming Island/Rebuild Settings Window Prefab")]
        public static void RebuildSettingsWindowPrefab()
        {
            BuildSettingsPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void EnsurePrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            GameObject workbenchPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    WorkbenchPrefabPath);
            bool workbenchMissing = workbenchPrefab == null;
            bool workbenchOutdated = !workbenchMissing
                && (workbenchPrefab.transform.Find(
                        "Panel/Details/StatsCard/StatRow1") == null
                    || workbenchPrefab.transform.Find(
                        "Panel/CoinBadge/Amount") == null
                    || workbenchPrefab.transform.Find(
                        "Panel/Tab_Inventory") == null);
            GameObject kitchenPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    KitchenPrefabPath);
            bool kitchenMissing = kitchenPrefab == null;
            bool kitchenOutdated = !kitchenMissing
                && kitchenPrefab.transform.Find(
                    "Panel/ProgressContent/Slot1/LockIcon") == null;
            GameObject animalHabitatPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(AnimalHabitatPrefabPath);
            bool animalHabitatMissing = animalHabitatPrefab == null;
            bool workerHouseMissing =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    WorkerHousePrefabPath) == null;
            bool buildingBuildMissing =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    BuildingBuildPrefabPath) == null;
            bool merchantMissing =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    MerchantPrefabPath) == null;
            GameObject productionPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    ProductionPrefabPath);
            bool productionMissing = productionPrefab == null;
            bool productionOutdated = !productionMissing
                && (productionPrefab.transform.Find(
                        "Panel/ProductionCard") == null
                    || productionPrefab.transform.Find(
                        "Panel/Tab_Production") == null
                    || productionPrefab.transform.Find(
                        "Panel/UpgradeContent/SummaryCard/SpeedRow/CurrentValue") == null
                    || productionPrefab.transform.Find(
                        "Panel/UpgradeContent/SummaryCard/SpeedRow/Arrow") == null
                    || productionPrefab.transform.Find(
                        "Panel/UpgradeContent/SummaryCard/Costs/Cost1") == null
                    || productionPrefab.transform.Find("Panel") == null
                    || productionPrefab.transform.Find("Panel").localScale.x < 2.2f
                    || productionPrefab.transform.Find(
                        "Panel/QueueCard/InputAmount") == null
                    || productionPrefab.transform.Find(
                        "Panel/RewardedCollectButton") == null);
            productionOutdated = productionOutdated
                || (!productionMissing
                    && productionPrefab.transform.Find(
                        "Panel/QueueCard/OutputIcon") != null);
            productionOutdated = productionOutdated
                || (!productionMissing
                    && productionPrefab.transform.Find(
                        "Panel/RewardedCollectButton/VideoIcon") == null);
            GameObject orderBoardPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    OrderBoardPrefabPath);
            bool orderBoardMissing = orderBoardPrefab == null;
            bool orderBoardOutdated = !orderBoardMissing
                && (orderBoardPrefab.transform.Find(
                        "Panel/Subtitle") == null
                    || orderBoardPrefab.transform.Find(
                        "Panel/LayoutV3") == null
                    || orderBoardPrefab.transform.Find(
                        "Panel/OrdersViewport/Orders/Slot1/ProgressBar/Fill") == null);
            GameObject settingsPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    SettingsPrefabPath);
            bool settingsMissing = settingsPrefab == null;
            bool settingsOutdated = !settingsMissing
                && settingsPrefab.transform.Find(
                    "Panel/SettingsLayoutV1") == null;
            GameObject workerHousePrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    WorkerHousePrefabPath);
            bool workerHouseOutdated = !workerHouseMissing
                && (workerHousePrefab.transform.Find(
                        "Panel/Tabs/StorageTab") == null
                    || workerHousePrefab.transform.Find(
                        "Panel/Tabs/WorkerTab") == null
                    || workerHousePrefab.transform.Find(
                        "Panel/Storage/StorageSummary") == null
                    || workerHousePrefab.transform.Find(
                        "Panel/Worker/WorkSpeedCard") == null
                    || workerHousePrefab.transform.Find(
                        "Panel/Worker/WorkerPortrait") == null
                    || workerHousePrefab.transform.Find(
                        "Panel/Storage/StorageUpgrade/StorageIcon") == null
                    || workerHousePrefab.transform.Find(
                        "Panel/Worker/WorkerStatus") != null);
            bool animalHabitatOutdated = !animalHabitatMissing
                && (animalHabitatPrefab.transform.Find(
                        "Panel/Habitat/SelectionSection/AnimalList") == null
                    || animalHabitatPrefab.transform.Find(
                        "Panel/Habitat/UpgradeSection/UpgradeCosts") == null
                    || animalHabitatPrefab.transform.Find(
                        "Panel/AnimalDetails/ProductRow/Value") == null
                    || animalHabitatPrefab.transform.Find(
                        "Panel/AnimalDetails/ActionButton/ActionCostIcon") == null);
            bool builtThisSession = SessionState.GetBool(BuildSessionKey, false);

            if (!workbenchMissing
                && !workbenchOutdated
                && !kitchenMissing
                && !kitchenOutdated
                && !animalHabitatMissing
                && !animalHabitatOutdated
                && !workerHouseMissing
                && !workerHouseOutdated
                && !buildingBuildMissing
                && !merchantMissing
                && !productionMissing
                && !productionOutdated
                && !orderBoardMissing
                && !orderBoardOutdated
                && !settingsMissing
                && !settingsOutdated)
                return;

            if (builtThisSession)
            {
                bool rebuiltPrefab = false;
                if (workerHouseMissing || workerHouseOutdated)
                {
                    EnsureFolder();
                    BuildWorkerHousePrefab();
                    rebuiltPrefab = true;
                }

                if (productionMissing || productionOutdated)
                {
                    EnsureFolder();
                    BuildProductionPrefab();
                    rebuiltPrefab = true;
                }

                if (settingsMissing || settingsOutdated)
                {
                    BuildSettingsPrefab();
                    rebuiltPrefab = true;
                }

                if (rebuiltPrefab)
                {
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }

                return;
            }

            SessionState.SetBool(BuildSessionKey, true);
            EnsureFolder();

            if (workbenchMissing || workbenchOutdated)
                BuildWorkbenchPrefab();
            if (kitchenMissing || kitchenOutdated)
                BuildKitchenPrefab();
            if (animalHabitatMissing || animalHabitatOutdated)
                BuildAnimalHabitatPrefab();
            if (workerHouseMissing || workerHouseOutdated)
                BuildWorkerHousePrefab();
            if (buildingBuildMissing)
                BuildBuildingBuildPrefab();
            if (merchantMissing)
                BuildMerchantPrefab();
            if (productionMissing || productionOutdated)
                BuildProductionPrefab();
            if (orderBoardMissing || orderBoardOutdated)
                BuildOrderBoardPrefab();
            if (settingsMissing || settingsOutdated)
                BuildSettingsPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void BuildWorkbenchPrefab()
        {
            GameObject root = CreateWindowRoot("WorkbenchWindow");
            WorkbenchWindow window = root.AddComponent<WorkbenchWindow>();
            window.SetRoundedSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    RoundedSpritePath));
            window.RebuildEditorLayout();

            SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, WorkbenchPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildKitchenPrefab()
        {
            GameObject root = CreateWindowRoot("KitchenWindow");
            KitchenWindow window = root.AddComponent<KitchenWindow>();
            window.SetRoundedSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    RoundedSpritePath));
            window.SetDishGlowSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    DishGlowSpritePath));
            window.SetLockSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    LockSpritePath));
            window.RebuildEditorLayout();

            SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, KitchenPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildAnimalHabitatPrefab()
        {
            GameObject root = CreateWindowRoot("AnimalHabitatWindow");
            AnimalHabitatWindow window =
                root.AddComponent<AnimalHabitatWindow>();
            window.SetRoundedSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    RoundedSpritePath));
            window.RebuildEditorLayout();

            SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, AnimalHabitatPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildWorkerHousePrefab()
        {
            GameObject root =
                CreateWindowRoot("WorkerHouseWindow");
            WorkerHouseWindow window =
                root.AddComponent<WorkerHouseWindow>();
            window.SetRoundedSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    RoundedSpritePath));
            window.SetUpgradeArrowSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    UpgradeArrowSpritePath));
            window.SetDecorativeSprites(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    WorkerHouseIconPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    WorkerPortraitPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    WorkerSpeedIconPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    WorkerRadiusIconPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    WorkerYieldIconPath));
            window.RebuildEditorLayout();

            SetLayerRecursively(
                root,
                LayerMask.NameToLayer("UI"));
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(
                root,
                WorkerHousePrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildBuildingBuildPrefab()
        {
            GameObject root =
                CreateWindowRoot("BuildingBuildWindow");
            BuildingBuildWindow window =
                root.AddComponent<BuildingBuildWindow>();
            window.SetRoundedSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    RoundedSpritePath));
            window.RebuildEditorLayout();
            SpecialGoodsShopPrefabBuilder.ConfigureConstructionOfferCard(window);

            SetLayerRecursively(
                root,
                LayerMask.NameToLayer("UI"));
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(
                root,
                BuildingBuildPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildMerchantPrefab()
        {
            GameObject root = CreateWindowRoot("MerchantWindow");
            MerchantWindow window = root.AddComponent<MerchantWindow>();
            window.SetRoundedSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    RoundedSpritePath));
            window.RebuildEditorLayout();

            SetLayerRecursively(
                root,
                LayerMask.NameToLayer("UI"));
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(
                root,
                MerchantPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildInventoryWindowInUiManagerPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                UiManagerPrefabPath);
            try
            {
                InventoryWindow window =
                    root.GetComponentInChildren<InventoryWindow>(true);
                if (window == null)
                {
                    Debug.LogError(
                        $"InventoryWindow was not found in {UiManagerPrefabPath}.");
                    return;
                }

                window.SetRoundedSprite(
                    AssetDatabase.LoadAssetAtPath<Sprite>(
                        RoundedSpritePath));
                window.RebuildEditorLayout();
                SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
                PrefabUtility.SaveAsPrefabAsset(root, UiManagerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ApplyCurrentPalette()
        {
            EditorTools.UIPaletteManager palette =
                AssetDatabase.LoadAssetAtPath<EditorTools.UIPaletteManager>(
                    PaletteManagerPath);
            if (palette == null)
            {
                Debug.LogWarning(
                    $"UI palette was not found at {PaletteManagerPath}.");
                return;
            }

            EditorTools.UIPalettePrefabUtility.RefreshBindings(palette);
            EditorTools.UIPalettePrefabUtility.Apply(palette);
            EditorUtility.SetDirty(palette);
        }

        private static void BuildProductionPrefab()
        {
            GameObject root = CreateWindowRoot("ProductionWindow");
            ProductionWindow window = root.AddComponent<ProductionWindow>();
            window.SetRoundedSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    RoundedSpritePath));
            window.SetArrowSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    UpgradeArrowSpritePath));
            window.SetVideoAdSprite(
                AssetDatabase.LoadAssetAtPath<Sprite>(
                    VideoAdSpritePath));
            window.RebuildEditorLayout();

            SetLayerRecursively(
                root,
                LayerMask.NameToLayer("UI"));
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(
                root,
                ProductionPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildOrderBoardPrefab()
        {
            GameObject existing =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    OrderBoardPrefabPath);
            bool loadedContents = existing != null;
            GameObject root = loadedContents
                ? PrefabUtility.LoadPrefabContents(
                    OrderBoardPrefabPath)
                : CreateWindowRoot("OrderBoardWindow");

            try
            {
                if (root.GetComponent<CanvasRenderer>() == null)
                    root.AddComponent<CanvasRenderer>();
                if (root.GetComponent<Image>() == null)
                    root.AddComponent<Image>();

                OrderBoardWindow window =
                    root.GetComponent<OrderBoardWindow>();
                if (window == null)
                    window = root.AddComponent<OrderBoardWindow>();

                window.SetRoundedSprite(
                    AssetDatabase.LoadAssetAtPath<Sprite>(
                        RoundedSpritePath));
                window.RebuildEditorLayout();

                SetLayerRecursively(
                    root,
                    LayerMask.NameToLayer("UI"));
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    OrderBoardPrefabPath);
            }
            finally
            {
                if (loadedContents)
                    PrefabUtility.UnloadPrefabContents(root);
                else
                    Object.DestroyImmediate(root);
            }
        }

        // Keeps the settings layout in an editable prefab instead of
        // constructing it when the game is running.
        private static void BuildSettingsPrefab()
        {
            GameObject existing =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    SettingsPrefabPath);
            bool loadedContents = existing != null;
            GameObject root = loadedContents
                ? PrefabUtility.LoadPrefabContents(
                    SettingsPrefabPath)
                : CreateWindowRoot("SettingsWindow");

            try
            {
                root.name = "SettingsWindow";
                if (root.GetComponent<CanvasRenderer>() == null)
                    root.AddComponent<CanvasRenderer>();
                if (root.GetComponent<Image>() == null)
                    root.AddComponent<Image>();

                SettingsWindow window =
                    root.GetComponent<SettingsWindow>();
                if (window == null)
                    window = root.AddComponent<SettingsWindow>();

                window.SetEditorAssets(
                    AssetDatabase.LoadAssetAtPath<Sprite>(
                        RoundedSpritePath),
                    AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                        FontPath));
                window.RebuildEditorLayout();

                SetLayerRecursively(
                    root,
                    LayerMask.NameToLayer("UI"));
                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    SettingsPrefabPath);
            }
            finally
            {
                if (loadedContents)
                    PrefabUtility.UnloadPrefabContents(root);
                else
                    Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateWindowRoot(string name)
        {
            return new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
        }

        private static void EnsureFolder()
        {
            string absoluteFolder = Path.Combine(
                Application.dataPath,
                "FarmingIsland",
                "Resources",
                "UI");

            if (!Directory.Exists(absoluteFolder))
                Directory.CreateDirectory(absoluteFolder);
        }

        private static void SetLayerRecursively(GameObject gameObject, int layer)
        {
            if (gameObject == null || layer < 0) return;

            gameObject.layer = layer;
            for (int i = 0; i < gameObject.transform.childCount; i++)
                SetLayerRecursively(gameObject.transform.GetChild(i).gameObject, layer);
        }
    }
}
