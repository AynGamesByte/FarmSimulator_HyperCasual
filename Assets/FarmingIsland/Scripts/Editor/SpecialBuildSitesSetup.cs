using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland.Editor
{
    /// <summary>
    /// Explicit, undoable scene setup. Never runs on import and never overwrites
    /// an existing site's layout, costs or hand-assigned icons.
    /// </summary>
    public static class SpecialBuildSitesSetup
    {
        private const string ScenePath = "Assets/FarmingIsland/Scenes/Level01.unity";
        private const string Buildings = "Assets/FarmingIsland/Resources/Buildings/";
        private const string Items = "Assets/FarmingIsland/Resources/Items/";
        private const string Models = "Assets/FarmingIsland/Models/MyBuildings/";
        private const string Icons = "Assets/FarmingIsland/Textures/ConstructionIcons";
        private static readonly List<Action> pendingIcons = new List<Action>();
        private static double iconDeadline;

        [MenuItem("Tools/Farming Island/Setup Apiary and Traps")]
        public static void Setup()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
            {
                Debug.LogWarning("Open Level01 outside Play Mode before setting up the apiary and traps.");
                return;
            }

            Transform[] transforms = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            BuildSite[] sites = transforms.Select(t => t.GetComponent<BuildSite>())
                .Where(site => site != null).ToArray();
            Island[] islands = transforms.Select(t => t.GetComponent<Island>())
                .Where(island => island != null && !island.IsBridge).ToArray();
            GameObject workerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/FarmingIsland/Prefabs/Buildings/WorkerHouse.prefab");
            Transform preview = workerPrefab != null ? workerPrefab.transform.Find("PreviewRoot") : null;
            if (preview == null)
                throw new InvalidOperationException("WorkerHouse/PreviewRoot is missing; scene was not changed.");

            var plans = new List<SitePlan>();
            if (!sites.Any(site => site.SiteId == "apiary_01"))
            {
                Island island = islands.Single(i => i.name == "Island (41)");
                Transform[] hives = new[] { "beeSwarmBlue", "beeSwarmRed", "beeSwarmSand" }
                    .Select(name => transforms.Single(t => t.name == name && t.IsChildOf(island.transform))).ToArray();
                plans.Add(new SitePlan("Apiary", "apiary_01", island, hives));
            }
            foreach (string name in new[] { "CrabTrap", "FishTrap" })
            {
                string id = name == "CrabTrap" ? "crab_trap_01" : "fish_trap_01";
                if (sites.Any(site => site.SiteId == id)) continue;
                Transform model = transforms.Single(t => t.name == name);
                Island island = model.GetComponentInParent<Island>();
                if (island == null)
                {
                    island = islands.OrderBy(i => HorizontalDistance(i.transform.position, model.position)).First();
                    if (HorizontalDistance(island.transform.position, model.position) > 144f)
                        throw new InvalidOperationException($"No nearby island for {name}; scene was not changed.");
                }
                plans.Add(new SitePlan(name, id, island, new[] { model }));
            }

            // Validate everything before touching the authored scene.
            foreach (SitePlan plan in plans)
            {
                if (plan.Data == null || !plan.Data.HasBuildCosts)
                    throw new InvalidOperationException($"Missing building data for {plan.Name}.");
                if (plan.Models.Any(model => model.GetComponentInParent<BuildSite>() != null))
                    throw new InvalidOperationException($"{plan.Name} already belongs to another build site.");
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Setup apiary and traps");
            try
            {
                foreach (SitePlan plan in plans)
                    CreateSite(plan, preview);
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }

            if (plans.Count > 0) EditorSceneManager.MarkSceneDirty(scene);
            GenerateMissingIcons();
            Debug.Log($"Special build sites: added {plans.Count}. Existing sites were left unchanged. " +
                "Save the scene (Ctrl+S). New apiary and crab-trap sites include resource production.");
        }

        private sealed class SitePlan
        {
            public readonly string Name;
            public readonly string Id;
            public readonly Island Island;
            public readonly Transform[] Models;
            public readonly BuildingData Data;

            public SitePlan(string name, string id, Island island, Transform[] models)
            {
                Name = name;
                Id = id;
                Island = island;
                Models = models;
                Data = AssetDatabase.LoadAssetAtPath<BuildingData>(Buildings + name + ".asset");
            }
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            return new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude;
        }

        private static void CreateSite(SitePlan plan, Transform previewTemplate)
        {
            Vector3 center = Vector3.zero;
            foreach (Transform model in plan.Models) center += model.position;
            center /= plan.Models.Length;
            // The trap models sit below water; the trigger/preview belong at
            // island height so that a player on the shore can reach the window.
            center.y = plan.Island.transform.position.y;

            GameObject root = new GameObject(plan.Name + "BuildSite");
            Undo.RegisterCreatedObjectUndo(root, "Create build site");
            Undo.SetTransformParent(root.transform, plan.Island.transform, "Parent build site");
            root.transform.position = center;

            GameObject built = new GameObject("BuiltRoot");
            Undo.RegisterCreatedObjectUndo(built, "Create built root");
            Undo.SetTransformParent(built.transform, root.transform, "Parent built root");
            built.transform.localPosition = Vector3.zero;
            foreach (Transform model in plan.Models)
                Undo.SetTransformParent(model, built.transform, "Keep authored model position");

            if (plan.Name == "Apiary")
            {
                ConfigurePassiveProducer(
                    built,
                    plan.Id,
                    "Honey",
                    120f,
                    "interaction.collect_honey",
                    "Собрать мёд",
                    "Collect honey",
                    new Vector3(7f, 3f, 5f));
            }
            else if (plan.Name == "CrabTrap")
            {
                ConfigurePassiveProducer(
                    built,
                    plan.Id,
                    "Crab",
                    180f,
                    "interaction.collect_crab",
                    "Собрать крабов",
                    "Collect crabs",
                    new Vector3(5f, 3f, 5f));
            }

            GameObject preview = UnityEngine.Object.Instantiate(previewTemplate.gameObject, root.transform, false);
            preview.name = "PreviewRoot";
            preview.SetActive(true);
            Undo.RegisterCreatedObjectUndo(preview, "Create construction preview");

            BoxCollider trigger = Undo.AddComponent<BoxCollider>(root);
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0f);
            trigger.size = new Vector3(plan.Models.Length > 1 ? 7f : 5f, 3f, 5f);
            BuildSite site = Undo.AddComponent<BuildSite>(root);
            SerializedObject serialized = new SerializedObject(site);
            serialized.FindProperty("siteId").stringValue = plan.Id;
            serialized.FindProperty("buildingData").objectReferenceValue = plan.Data;
            serialized.FindProperty("builtRoot").objectReferenceValue = built;
            serialized.FindProperty("previewRoot").objectReferenceValue = preview;
            serialized.ApplyModifiedProperties();
            // Keep models visible in Edit Mode. BuildSite applies saved state in Play Mode.
            preview.SetActive(false);
            Debug.Log($"{plan.Name}: attached to {plan.Island.name}, SiteId={plan.Id}", root);
        }

        private static void ConfigurePassiveProducer(
            GameObject built,
            string producerId,
            string itemId,
            float secondsPerCollection,
            string localizationKey,
            string russianLabel,
            string englishLabel,
            Vector3 triggerSize)
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(
                Items + itemId + ".asset");
            if (item == null)
                throw new InvalidOperationException(
                    $"Missing passive resource item: {itemId}.");

            BoxCollider trigger = Undo.AddComponent<BoxCollider>(built);
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0f);
            trigger.size = triggerSize;

            PassiveResourceProducer producer =
                Undo.AddComponent<PassiveResourceProducer>(built);
            SerializedObject serialized = new SerializedObject(producer);
            serialized.FindProperty("producerId").stringValue = producerId;
            serialized.FindProperty("resourceItem").objectReferenceValue = item;
            serialized.FindProperty("amountPerCollection").intValue = 1;
            serialized.FindProperty("secondsPerCollection").floatValue =
                secondsPerCollection;
            serialized.FindProperty("maxStoredCollections").intValue = 5;

            SerializedProperty label =
                serialized.FindProperty("interactionLabel");
            label.FindPropertyRelative("key").stringValue = localizationKey;
            label.FindPropertyRelative("russian").stringValue = russianLabel;
            label.FindPropertyRelative("english").stringValue = englishLabel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Tools/Farming Island/Generate Missing Construction Icons")]
        public static void GenerateMissingIcons()
        {
            pendingIcons.Clear();
            QueueIcon("beeSwarmBlue", "BeeKit", "Apiary");
            QueueIcon("CrabTrap", "CrabCage", "CrabTrap");
            QueueIcon("FishTrap", "FishingNet", "FishTrap");
            iconDeadline = EditorApplication.timeSinceStartup + 30d;
            EditorApplication.update -= UpdateIcons;
            EditorApplication.update += UpdateIcons;
        }

        private static void QueueIcon(string modelName, string itemName, string buildingName)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + modelName + ".fbx");
            if (model == null) return;
            Action job = null;
            job = () =>
            {
                string path = Icons + "/" + itemName + ".png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    if (!File.Exists(path))
                    {
                        Texture2D texture = AssetPreview.GetAssetPreview(model);
                        if (texture == null) return;
                        Directory.CreateDirectory(Icons);
                        File.WriteAllBytes(path, texture.EncodeToPNG());
                    }
                    AssetDatabase.ImportAsset(path);
                    TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                    sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
                AssignMissingIcon(Items + itemName + ".asset", sprite);
                AssignMissingIcon(Buildings + buildingName + ".asset", sprite);
                pendingIcons.Remove(job);
            };
            pendingIcons.Add(job);
        }

        private static void AssignMissingIcon(string path, Sprite sprite)
        {
            UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null || sprite == null) return;
            SerializedObject serialized = new SerializedObject(asset);
            SerializedProperty icon = serialized.FindProperty("icon");
            if (icon.objectReferenceValue != null) return;
            icon.objectReferenceValue = sprite;
            serialized.ApplyModifiedProperties();
        }

        private static void UpdateIcons()
        {
            try
            {
                foreach (Action job in pendingIcons.ToArray()) job();
                if (pendingIcons.Count > 0 && EditorApplication.timeSinceStartup < iconDeadline) return;
                if (pendingIcons.Count > 0)
                    Debug.LogWarning("Some model previews are not ready. Run Generate Missing Construction Icons again.");
                AssetDatabase.SaveAssets();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            EditorApplication.update -= UpdateIcons;
            pendingIcons.Clear();
        }
    }
}
