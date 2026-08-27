using System.IO;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    [InitializeOnLoad]
    public static class WorkerHouseContentBuilder
    {
        private const string ResourceFolder =
            "Assets/FarmingIsland/Resources/WorkerHouses";
        private const string ConfigPath =
            ResourceFolder + "/DefaultWorkerHouse.asset";
        private const string BuildingPath =
            "Assets/FarmingIsland/Resources/Buildings/WorkerHouse.asset";
        private const string PrefabPath =
            "Assets/FarmingIsland/Prefabs/Buildings/WorkerHouse.prefab";
        private const string MaterialFolder =
            "Assets/FarmingIsland/Materials/WorkerHouse";
        private const string BuildSessionKey =
            "FarmingIsland.WorkerHouse.Content.v1";

        private static readonly int[] StorageCapacities =
            { 500, 800, 1200, 1800, 2500 };

        private static readonly int[,] HouseUpgradeCosts =
        {
            { 1500, 80, 40 },
            { 3000, 150, 80 },
            { 6000, 250, 140 },
            { 10000, 400, 220 }
        };

        private static readonly WorkerUpgradeStat[] WorkerStats =
        {
            WorkerUpgradeStat.MoveSpeed,
            WorkerUpgradeStat.PlantingRadius,
            WorkerUpgradeStat.WateringRadius,
            WorkerUpgradeStat.WorkSpeed,
            WorkerUpgradeStat.HarvestRadius,
            WorkerUpgradeStat.MoveSpeed,
            WorkerUpgradeStat.PlantingRadius,
            WorkerUpgradeStat.WorkSpeed,
            WorkerUpgradeStat.HarvestYield
        };

        private static readonly float[] WorkerAmounts =
            { 0.4f, 0.25f, 0.25f, 0.15f, 0.25f, 0.4f, 0.25f, 0.15f, 1f };

        private static readonly int[] WorkerUpgradePrices =
            { 1500, 2200, 3200, 4500, 6000, 8000, 10500, 13500, 17000 };

        static WorkerHouseContentBuilder()
        {
            EditorApplication.delayCall += EnsureContent;
        }

        [MenuItem("Tools/Farming Island/Rebuild Worker House Content")]
        public static void RebuildContent()
        {
            EnsureFolders();

            BuildingData buildingData =
                CreateOrUpdateBuildingData();
            WorkerHouseConfig config =
                CreateOrUpdateConfig();
            BuildVisualPrefab(buildingData, config);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorApplication.delayCall +=
                WorkerHouseSceneConnector.EnsureCurrentSceneConnections;

            Debug.Log(
                "Worker house content rebuilt: config, building data, and visual prefab.");
        }

        private static void EnsureContent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            bool missing =
                AssetDatabase.LoadAssetAtPath<WorkerHouseConfig>(
                    ConfigPath) == null
                || AssetDatabase.LoadAssetAtPath<BuildingData>(
                    BuildingPath) == null
                || AssetDatabase.LoadAssetAtPath<GameObject>(
                    PrefabPath) == null;

            if (!missing
                || SessionState.GetBool(BuildSessionKey, false))
            {
                return;
            }

            SessionState.SetBool(BuildSessionKey, true);
            RebuildContent();
        }

        private static BuildingData CreateOrUpdateBuildingData()
        {
            BuildingData data =
                AssetDatabase.LoadAssetAtPath<BuildingData>(
                    BuildingPath);

            if (data == null)
            {
                data =
                    ScriptableObject.CreateInstance<BuildingData>();
                AssetDatabase.CreateAsset(data, BuildingPath);
            }

            ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>(
                "Assets/FarmingIsland/Resources/Items/Wood.asset");
            ItemData stone = AssetDatabase.LoadAssetAtPath<ItemData>(
                "Assets/FarmingIsland/Resources/Items/Stone.asset");

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("buildingId").stringValue =
                "worker_house";
            serialized.FindProperty("displayName").stringValue =
                "Домик фермера";
            SetLocalizedString(
                serialized.FindProperty("localizedDisplayName"),
                "building.worker_house.name",
                "Домик фермера",
                "Farmer House");
            serialized.FindProperty("description").stringValue =
                "Рабочий обслуживает соседнее поле и хранит собранный урожай.";
            SetLocalizedString(
                serialized.FindProperty("localizedDescription"),
                "building.worker_house.description",
                "Рабочий обслуживает соседнее поле и хранит собранный урожай.",
                "The worker tends the nearby field and stores its crops.");
            serialized.FindProperty("type").enumValueIndex =
                (int)BuildingType.WorkerHouse;
            serialized.FindProperty("canUpgrade").boolValue = true;

            SerializedProperty costs =
                serialized.FindProperty("buildCosts");
            costs.arraySize = 3;
            SetBuildingCost(
                costs.GetArrayElementAtIndex(0),
                BuildingCostType.Coins,
                null,
                1800);
            SetBuildingCost(
                costs.GetArrayElementAtIndex(1),
                BuildingCostType.Item,
                wood,
                100);
            SetBuildingCost(
                costs.GetArrayElementAtIndex(2),
                BuildingCostType.Item,
                stone,
                40);

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static WorkerHouseConfig CreateOrUpdateConfig()
        {
            WorkerHouseConfig config =
                AssetDatabase.LoadAssetAtPath<WorkerHouseConfig>(
                    ConfigPath);

            if (config == null)
            {
                config =
                    ScriptableObject.CreateInstance<WorkerHouseConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>(
                "Assets/FarmingIsland/Resources/Items/Wood.asset");
            ItemData stone = AssetDatabase.LoadAssetAtPath<ItemData>(
                "Assets/FarmingIsland/Resources/Items/Stone.asset");
            GameObject farmerObject =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/FarmingIsland/Prefabs/Farming/Farmer.prefab");
            Farmer farmerPrefab = farmerObject != null
                ? farmerObject.GetComponent<Farmer>()
                : null;

            SerializedObject serialized =
                new SerializedObject(config);
            serialized.FindProperty("displayName").stringValue =
                "Домик фермера";
            SetLocalizedString(
                serialized.FindProperty("localizedDisplayName"),
                "ui.worker_house.title",
                "Домик фермера",
                "Farmer House");
            serialized.FindProperty("farmerPrefab")
                .objectReferenceValue = farmerPrefab;
            serialized.FindProperty("hirePrice").intValue = 2000;
            serialized.FindProperty("carryCapacity").intValue = 30;
            serialized.FindProperty("baseMoveSpeed").floatValue = 3f;
            serialized.FindProperty("basePlantingRadius").floatValue =
                1.2f;
            serialized.FindProperty("baseWateringRadius").floatValue =
                1f;
            serialized.FindProperty("baseWorkSpeed").floatValue = 1f;
            serialized.FindProperty("baseHarvestRadius").floatValue =
                0.9f;
            serialized.FindProperty("baseMinHarvestYield").intValue = 2;
            serialized.FindProperty("baseMaxHarvestYield").intValue = 4;

            SerializedProperty capacities =
                serialized.FindProperty("storageCapacities");
            capacities.arraySize = StorageCapacities.Length;
            for (int i = 0; i < StorageCapacities.Length; i++)
            {
                capacities.GetArrayElementAtIndex(i).intValue =
                    StorageCapacities[i];
            }

            SerializedProperty houseUpgrades =
                serialized.FindProperty("houseUpgrades");
            houseUpgrades.arraySize =
                HouseUpgradeCosts.GetLength(0);
            for (int i = 0;
                 i < HouseUpgradeCosts.GetLength(0);
                 i++)
            {
                SerializedProperty upgrade =
                    houseUpgrades.GetArrayElementAtIndex(i);
                upgrade.FindPropertyRelative("targetLevel")
                    .intValue = i + 2;

                SerializedProperty costs =
                    upgrade.FindPropertyRelative("costs");
                costs.arraySize = 3;
                SetBuildingCost(
                    costs.GetArrayElementAtIndex(0),
                    BuildingCostType.Coins,
                    null,
                    HouseUpgradeCosts[i, 0]);
                SetBuildingCost(
                    costs.GetArrayElementAtIndex(1),
                    BuildingCostType.Item,
                    wood,
                    HouseUpgradeCosts[i, 1]);
                SetBuildingCost(
                    costs.GetArrayElementAtIndex(2),
                    BuildingCostType.Item,
                    stone,
                    HouseUpgradeCosts[i, 2]);
            }

            SerializedProperty workerUpgrades =
                serialized.FindProperty("workerUpgrades");
            workerUpgrades.arraySize = WorkerStats.Length;
            for (int i = 0; i < WorkerStats.Length; i++)
            {
                SerializedProperty upgrade =
                    workerUpgrades.GetArrayElementAtIndex(i);
                upgrade.FindPropertyRelative("targetLevel")
                    .intValue = i + 2;
                upgrade.FindPropertyRelative("stat")
                    .enumValueIndex = (int)WorkerStats[i];
                upgrade.FindPropertyRelative("amount")
                    .floatValue = WorkerAmounts[i];
                upgrade.FindPropertyRelative("coinCost")
                    .intValue = WorkerUpgradePrices[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            return config;
        }

        private static void BuildVisualPrefab(
            BuildingData buildingData,
            WorkerHouseConfig config)
        {
            Material walls = CreateOrUpdateMaterial(
                MaterialFolder + "/WorkerHouse_Walls.mat",
                new Color(0.83f, 0.69f, 0.43f, 1f));
            Material wood = CreateOrUpdateMaterial(
                MaterialFolder + "/WorkerHouse_Wood.mat",
                new Color(0.34f, 0.17f, 0.08f, 1f));
            Material roof = CreateOrUpdateMaterial(
                MaterialFolder + "/WorkerHouse_Roof.mat",
                new Color(0.63f, 0.18f, 0.12f, 1f));
            Material accent = CreateOrUpdateMaterial(
                MaterialFolder + "/WorkerHouse_Accent.mat",
                new Color(0.21f, 0.46f, 0.66f, 1f));
            Material preview = CreateOrUpdateMaterial(
                MaterialFolder + "/WorkerHouse_Preview.mat",
                new Color(0.72f, 0.72f, 0.68f, 1f));

            GameObject root = new GameObject("WorkerHouse");

            BoxCollider buildTrigger =
                root.AddComponent<BoxCollider>();
            buildTrigger.isTrigger = true;
            buildTrigger.center = new Vector3(0f, 1f, 0f);
            buildTrigger.size = new Vector3(3.4f, 2.5f, 3.4f);
            BuildSite buildSite = root.AddComponent<BuildSite>();

            GameObject previewRoot =
                new GameObject("PreviewRoot");
            previewRoot.transform.SetParent(root.transform, false);
            BuildPreview(previewRoot.transform, preview);

            GameObject builtRoot = new GameObject("BuiltRoot");
            builtRoot.transform.SetParent(root.transform, false);
            BuildHouse(
                builtRoot.transform,
                walls,
                wood,
                roof,
                accent);

            BoxCollider solidCollider =
                builtRoot.AddComponent<BoxCollider>();
            solidCollider.center = new Vector3(0f, 1f, 0.15f);
            solidCollider.size = new Vector3(2.5f, 2f, 2.15f);

            GameObject interaction =
                new GameObject("InteractionTrigger");
            interaction.transform.SetParent(root.transform, false);
            interaction.transform.localPosition =
                new Vector3(0f, 1f, -1.85f);
            BoxCollider interactionTrigger =
                interaction.AddComponent<BoxCollider>();
            interactionTrigger.isTrigger = true;
            interactionTrigger.size =
                new Vector3(3.2f, 2f, 1.8f);
            FarmWorkerHouse house =
                interaction.AddComponent<FarmWorkerHouse>();

            Transform homePoint =
                CreatePoint(
                    root.transform,
                    "WorkerHomePoint",
                    new Vector3(0f, 0f, -1.55f));
            Transform spawnPoint =
                CreatePoint(
                    root.transform,
                    "WorkerSpawnPoint",
                    new Vector3(0.55f, 0f, -1.35f));

            SerializedObject siteSerialized =
                new SerializedObject(buildSite);
            siteSerialized.FindProperty("buildingData")
                .objectReferenceValue = buildingData;
            siteSerialized.FindProperty("previewRoot")
                .objectReferenceValue = previewRoot;
            siteSerialized.FindProperty("builtRoot")
                .objectReferenceValue = builtRoot;
            siteSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject houseSerialized =
                new SerializedObject(house);
            houseSerialized.FindProperty("config")
                .objectReferenceValue = config;
            houseSerialized.FindProperty("requiredBuildSite")
                .objectReferenceValue = buildSite;
            houseSerialized.FindProperty("workerSpawnPoint")
                .objectReferenceValue = spawnPoint;
            houseSerialized.FindProperty("workerHomePoint")
                .objectReferenceValue = homePoint;
            houseSerialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildPreview(
            Transform root,
            Material material)
        {
            CreateCube(
                "Foundation",
                root,
                new Vector3(0f, 0.08f, 0f),
                new Vector3(2.6f, 0.16f, 2.3f),
                Vector3.zero,
                material);

            Vector3[] corners =
            {
                new Vector3(-1.2f, 0.45f, -1f),
                new Vector3(1.2f, 0.45f, -1f),
                new Vector3(-1.2f, 0.45f, 1f),
                new Vector3(1.2f, 0.45f, 1f)
            };

            for (int i = 0; i < corners.Length; i++)
            {
                CreateCube(
                    $"Stake_{i + 1}",
                    root,
                    corners[i],
                    new Vector3(0.12f, 0.9f, 0.12f),
                    Vector3.zero,
                    material);
            }
        }

        private static void BuildHouse(
            Transform root,
            Material walls,
            Material wood,
            Material roof,
            Material accent)
        {
            CreateCube(
                "Foundation",
                root,
                new Vector3(0f, 0.12f, 0f),
                new Vector3(2.8f, 0.24f, 2.5f),
                Vector3.zero,
                wood);
            CreateCube(
                "Walls",
                root,
                new Vector3(0f, 1f, 0.12f),
                new Vector3(2.45f, 1.75f, 2.1f),
                Vector3.zero,
                walls);

            CreateCube(
                "RoofLeft",
                root,
                new Vector3(-0.64f, 2.03f, 0.12f),
                new Vector3(1.55f, 0.22f, 2.65f),
                new Vector3(0f, 0f, 29f),
                roof);
            CreateCube(
                "RoofRight",
                root,
                new Vector3(0.64f, 2.03f, 0.12f),
                new Vector3(1.55f, 0.22f, 2.65f),
                new Vector3(0f, 0f, -29f),
                roof);

            CreateCube(
                "Door",
                root,
                new Vector3(0f, 0.76f, -0.96f),
                new Vector3(0.68f, 1.3f, 0.1f),
                Vector3.zero,
                wood);
            CreateCube(
                "DoorTop",
                root,
                new Vector3(0f, 1.38f, -1.025f),
                new Vector3(0.76f, 0.09f, 0.08f),
                Vector3.zero,
                accent);
            CreateCube(
                "WindowLeft",
                root,
                new Vector3(-0.78f, 1.05f, -0.96f),
                new Vector3(0.48f, 0.48f, 0.11f),
                Vector3.zero,
                accent);
            CreateCube(
                "WindowRight",
                root,
                new Vector3(0.78f, 1.05f, -0.96f),
                new Vector3(0.48f, 0.48f, 0.11f),
                Vector3.zero,
                accent);
            CreateCube(
                "Chimney",
                root,
                new Vector3(0.72f, 2.38f, 0.46f),
                new Vector3(0.34f, 0.85f, 0.34f),
                Vector3.zero,
                wood);
        }

        private static GameObject CreateCube(
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Vector3 localEulerAngles,
            Material material)
        {
            GameObject cube =
                GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = localScale;
            cube.transform.localEulerAngles = localEulerAngles;

            Collider collider = cube.GetComponent<Collider>();
            if (collider != null)
                Object.DestroyImmediate(collider);

            MeshRenderer renderer =
                cube.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;

            return cube;
        }

        private static Transform CreatePoint(
            Transform parent,
            string name,
            Vector3 localPosition)
        {
            GameObject point = new GameObject(name);
            point.transform.SetParent(parent, false);
            point.transform.localPosition = localPosition;
            return point.transform;
        }

        private static Material CreateOrUpdateMaterial(
            string path,
            Color color)
        {
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader =
                    Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    shader = Shader.Find("Standard");

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetBuildingCost(
            SerializedProperty property,
            BuildingCostType type,
            ItemData item,
            int amount)
        {
            property.FindPropertyRelative("type")
                .enumValueIndex = (int)type;
            property.FindPropertyRelative("item")
                .objectReferenceValue = item;
            property.FindPropertyRelative("amount")
                .intValue = amount;
        }

        private static void SetLocalizedString(
            SerializedProperty property,
            string key,
            string russian,
            string english)
        {
            property.FindPropertyRelative("key").stringValue = key;
            property.FindPropertyRelative("russian").stringValue =
                russian;
            property.FindPropertyRelative("english").stringValue =
                english;
        }

        private static void EnsureFolders()
        {
            EnsureFolder(ResourceFolder);
            EnsureFolder(
                "Assets/FarmingIsland/Resources/Buildings");
            EnsureFolder(
                "Assets/FarmingIsland/Prefabs/Buildings");
            EnsureFolder(MaterialFolder);
        }

        private static void EnsureFolder(string assetFolder)
        {
            string relative =
                assetFolder.Substring("Assets/".Length);
            string absolute =
                Path.Combine(Application.dataPath, relative);
            if (!Directory.Exists(absolute))
                Directory.CreateDirectory(absolute);
        }
    }
}
