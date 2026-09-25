using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland
{
    public static class CostumeContentBuilder
    {
        private const string DatabasePath =
            "Assets/FarmingIsland/Resources/Data/CustomizationDatabase.asset";
        private const string SourceConfigsFolder =
            "Assets/ithappy/Cute_Characters/Configs/FullBody";
        private const string BaseModelPath =
            "Assets/ithappy/Cute_Characters/Prefabs/Base_Model.prefab";
        private const string OutputPrefabFolder =
            "Assets/FarmingIsland/Prefabs/Customization/Costumes";
        private const string OutputIconFolder =
            "Assets/FarmingIsland/Sprites/Customization";
        private const int FirstPremiumCostumeNumber = 11;
        private const int DefaultCoinPrice = 100;
        private const int IconSize = 256;
        private const string PreviewPrefabFolder =
            "Assets/FarmingIsland/Editor/GeneratedCostumePreviews";
        private const double IconGenerationTimeout = 60d;

        private sealed class PendingIcon
        {
            public CustomizationItem Item;
            public string IconPath;
            public string PreviewPath;
            public GameObject PreviewAsset;
        }

        private static readonly List<PendingIcon> pendingIcons =
            new List<PendingIcon>();
        private static CustomizationDatabase iconDatabase;
        private static double iconDeadline;

        [MenuItem("Tools/Farming Island/Customization/Rebuild Costume Catalog")]
        public static void RebuildCostumeCatalog()
        {
            CustomizationDatabase database =
                AssetDatabase.LoadAssetAtPath<CustomizationDatabase>(DatabasePath);
            if (database == null)
            {
                Debug.LogError($"CustomizationDatabase not found at {DatabasePath}.");
                return;
            }

            Dictionary<string, CustomizationItem> previousItems =
                CacheItems(database.items);
            AddOrUpdateCostumes(database, previousItems, false);
            QueueCostumeIcons(database, true);
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log("Costume catalog rebuilt from 14 Cute Characters full-body configs.");
        }

        public static void AddOrUpdateCostumes(
            CustomizationDatabase database,
            IReadOnlyDictionary<string, CustomizationItem> previousItems = null,
            bool queueMissingIcons = true)
        {
            if (database == null) return;

            EnsureAssetFolder(OutputPrefabFolder);
            EnsureAssetFolder(OutputIconFolder);

            List<string> configPaths = AssetDatabase
                .FindAssets("Costume_", new[] { SourceConfigsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                .OrderBy(GetCostumeNumber)
                .ToList();

            database.items.RemoveAll(item =>
                item != null && item.category == "Costumes");

            for (int i = 0; i < configPaths.Count; i++)
            {
                string configPath = configPaths[i];
                int costumeNumber = GetCostumeNumber(configPath);
                if (costumeNumber <= 0 || costumeNumber == int.MaxValue) continue;

                string id = $"Costume_{costumeNumber}";
                GameObject costumePrefab = BuildCostumePrefab(configPath, id);
                if (costumePrefab == null) continue;

                CustomizationItem previousItem = null;
                previousItems?.TryGetValue(id, out previousItem);

                bool premiumByDefault = costumeNumber >= FirstPremiumCostumeNumber;
                CustomizationItem item = new CustomizationItem
                {
                    id = id,
                    name = previousItem != null ? previousItem.name : id,
                    localizedName = previousItem != null
                        ? previousItem.localizedName
                        : default,
                    price = previousItem != null
                        ? previousItem.price
                        : DefaultCoinPrice,
                    category = "Costumes",
                    prefab = costumePrefab,
                    icon = previousItem != null ? previousItem.icon : null,
                    unlockedByDefault = previousItem != null
                        && previousItem.unlockedByDefault,
                    purchaseType = previousItem != null
                        ? previousItem.purchaseType
                        : premiumByDefault
                            ? CustomizationPurchaseType.RealMoney
                            : CustomizationPurchaseType.Coins,
                    gamePushProductTag = previousItem != null
                        ? previousItem.gamePushProductTag
                        : premiumByDefault ? id.ToUpperInvariant() : string.Empty,
                    realMoneyPriceFallback = previousItem != null
                        ? previousItem.realMoneyPriceFallback
                        : "IAP",
                    paymentFallbackDiamondPrice = previousItem != null
                        ? previousItem.paymentFallbackDiamondPrice
                        : premiumByDefault
                            ? 450 + Mathf.Max(
                                0,
                                costumeNumber - FirstPremiumCostumeNumber) * 50
                            : 450
                };

                if (item.icon == null)
                {
                    string iconPath = $"{OutputIconFolder}/{id}.png";
                    item.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                }

                database.items.Add(item);
            }

            if (queueMissingIcons)
                QueueCostumeIcons(database, false);
        }

        private static void QueueCostumeIcons(
            CustomizationDatabase database,
            bool force)
        {
            ClearPendingIcons();
            if (database == null) return;

            EnsureAssetFolder(PreviewPrefabFolder);
            AssetPreview.SetPreviewTextureCacheSize(64);
            iconDatabase = database;

            for (int i = 0; i < database.items.Count; i++)
            {
                CustomizationItem item = database.items[i];
                if (item == null || item.category != "Costumes" || item.prefab == null)
                    continue;

                string iconPath = $"{OutputIconFolder}/{item.id}.png";
                if (!force && AssetDatabase.LoadAssetAtPath<Sprite>(iconPath) != null)
                    continue;

                string previewPath =
                    $"{PreviewPrefabFolder}/{item.id}_Preview.prefab";
                GameObject previewAsset = BuildIconPreviewPrefab(item, previewPath);
                if (previewAsset == null) continue;

                pendingIcons.Add(new PendingIcon
                {
                    Item = item,
                    IconPath = iconPath,
                    PreviewPath = previewPath,
                    PreviewAsset = previewAsset
                });
            }

            if (pendingIcons.Count == 0)
            {
                FinishIconGeneration();
                return;
            }

            iconDeadline = EditorApplication.timeSinceStartup
                + IconGenerationTimeout;
            EditorApplication.update -= UpdateCostumeIcons;
            EditorApplication.update += UpdateCostumeIcons;
        }

        private static GameObject BuildIconPreviewPrefab(
            CustomizationItem item,
            string previewPath)
        {
            GameObject baseModel = AssetDatabase.LoadAssetAtPath<GameObject>(BaseModelPath);
            if (baseModel == null) return null;

            GameObject model = PrefabUtility.InstantiatePrefab(baseModel) as GameObject;
            if (model == null) return null;

            try
            {
                model.name = item.id + "_Preview";
                model.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                Animator animator = model.GetComponent<Animator>();
                if (animator != null)
                    animator.enabled = false;

                PlayerCustomizationView view =
                    model.AddComponent<PlayerCustomizationView>();
                view.PreviewItem(item);
                UnityEngine.Object.DestroyImmediate(view);

                return PrefabUtility.SaveAsPrefabAsset(model, previewPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(model);
            }
        }

        private static void UpdateCostumeIcons()
        {
            bool timedOut = EditorApplication.timeSinceStartup >= iconDeadline;

            for (int i = pendingIcons.Count - 1; i >= 0; i--)
            {
                PendingIcon pending = pendingIcons[i];
                Texture2D preview = AssetPreview.GetAssetPreview(pending.PreviewAsset);
                if (preview == null && !timedOut)
                    continue;

                if (preview != null)
                {
                    Texture2D shopIcon = CreateShopIcon(preview);
                    File.WriteAllBytes(pending.IconPath, shopIcon.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(shopIcon);
                    AssetDatabase.ImportAsset(
                        pending.IconPath,
                        ImportAssetOptions.ForceSynchronousImport);
                    ConfigureIconImporter(pending.IconPath);
                    pending.Item.icon =
                        AssetDatabase.LoadAssetAtPath<Sprite>(pending.IconPath);
                }
                else
                {
                    Debug.LogWarning(
                        $"Timed out while generating icon for {pending.Item.id}.");
                }

                AssetDatabase.DeleteAsset(pending.PreviewPath);
                pendingIcons.RemoveAt(i);
            }

            if (pendingIcons.Count == 0)
                FinishIconGeneration();
        }

        private static Texture2D CreateShopIcon(Texture2D preview)
        {
            Color32[] source = preview.GetPixels32();
            Color32 background = source[0];
            int minX = preview.width;
            int minY = preview.height;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < preview.height; y++)
            {
                for (int x = 0; x < preview.width; x++)
                {
                    if (IsPreviewBackground(source[y * preview.width + x], background))
                        continue;

                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            Texture2D result = new Texture2D(
                IconSize,
                IconSize,
                TextureFormat.RGBA32,
                false);
            Color32[] output = new Color32[IconSize * IconSize];
            result.SetPixels32(output);

            if (maxX < minX || maxY < minY)
            {
                result.Apply();
                return result;
            }

            int contentWidth = maxX - minX + 1;
            int contentHeight = maxY - minY + 1;
            float scale = Mathf.Min(
                IconSize * 0.88f / contentWidth,
                IconSize * 0.88f / contentHeight);
            int targetWidth = Mathf.Max(1, Mathf.RoundToInt(contentWidth * scale));
            int targetHeight = Mathf.Max(1, Mathf.RoundToInt(contentHeight * scale));
            int offsetX = (IconSize - targetWidth) / 2;
            int offsetY = (IconSize - targetHeight) / 2;

            for (int y = 0; y < targetHeight; y++)
            {
                for (int x = 0; x < targetWidth; x++)
                {
                    float sourceX = minX + (x + 0.5f) / scale;
                    float sourceY = minY + (y + 0.5f) / scale;
                    Color color = preview.GetPixelBilinear(
                        sourceX / Mathf.Max(1f, preview.width - 1f),
                        sourceY / Mathf.Max(1f, preview.height - 1f)).gamma;
                    int sampleX = Mathf.Clamp(
                        Mathf.RoundToInt(sourceX),
                        0,
                        preview.width - 1);
                    int sampleY = Mathf.Clamp(
                        Mathf.RoundToInt(sourceY),
                        0,
                        preview.height - 1);
                    if (IsPreviewBackground(
                            source[sampleY * preview.width + sampleX],
                            background))
                    {
                        color.a = 0f;
                    }

                    result.SetPixel(offsetX + x, offsetY + y, color);
                }
            }

            result.Apply();
            return result;
        }

        private static bool IsPreviewBackground(
            Color32 color,
            Color32 background)
        {
            int difference = Mathf.Abs(color.r - background.r)
                + Mathf.Abs(color.g - background.g)
                + Mathf.Abs(color.b - background.b);
            return difference <= 18;
        }

        private static void ConfigureIconImporter(string iconPath)
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(iconPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static void FinishIconGeneration()
        {
            EditorApplication.update -= UpdateCostumeIcons;

            if (iconDatabase != null)
            {
                EditorUtility.SetDirty(iconDatabase);
                AssetDatabase.SaveAssets();
            }

            iconDatabase = null;
            AssetDatabase.DeleteAsset(PreviewPrefabFolder);
            Debug.Log("Costume shop icons generated.");

            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void ClearPendingIcons()
        {
            EditorApplication.update -= UpdateCostumeIcons;
            for (int i = 0; i < pendingIcons.Count; i++)
            {
                if (!string.IsNullOrEmpty(pendingIcons[i].PreviewPath))
                    AssetDatabase.DeleteAsset(pendingIcons[i].PreviewPath);
            }

            pendingIcons.Clear();
            iconDatabase = null;
        }

        private static GameObject BuildCostumePrefab(
            string configPath,
            string costumeId)
        {
            UnityEngine.Object config = AssetDatabase.LoadMainAssetAtPath(configPath);
            if (config == null)
            {
                Debug.LogWarning($"Costume config could not be loaded: {configPath}");
                return null;
            }

            SerializedObject serializedConfig = new SerializedObject(config);
            SerializedProperty slots = serializedConfig.FindProperty("Slots");
            if (slots == null || !slots.isArray || slots.arraySize == 0)
            {
                Debug.LogWarning($"Costume config has no parts: {configPath}");
                return null;
            }

            GameObject root = new GameObject(costumeId);
            try
            {
                for (int i = 0; i < slots.arraySize; i++)
                {
                    SerializedProperty slot = slots.GetArrayElementAtIndex(i);
                    GameObject part = slot.FindPropertyRelative("GameObject")
                        ?.objectReferenceValue as GameObject;
                    if (part == null) continue;

                    GameObject instance = PrefabUtility.InstantiatePrefab(part) as GameObject;
                    if (instance == null)
                        instance = UnityEngine.Object.Instantiate(part);

                    instance.name = part.name;
                    instance.transform.SetParent(root.transform, false);
                    instance.transform.SetLocalPositionAndRotation(
                        Vector3.zero,
                        Quaternion.identity);
                    instance.transform.localScale = Vector3.one;
                }

                string prefabPath = $"{OutputPrefabFolder}/{costumeId}.prefab";
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Sprite RenderCostumeIcon(
            CustomizationItem item,
            string iconPath)
        {
            GameObject baseModel = AssetDatabase.LoadAssetAtPath<GameObject>(BaseModelPath);
            if (baseModel == null || item?.prefab == null)
                return null;

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            RenderTexture renderTexture = null;
            Texture2D texture = null;
            try
            {
                GameObject model = PrefabUtility.InstantiatePrefab(
                    baseModel,
                    previewScene) as GameObject;
                if (model == null) return null;

                model.transform.SetPositionAndRotation(
                    Vector3.zero,
                    Quaternion.identity);

                PlayerCustomizationView view =
                    model.AddComponent<PlayerCustomizationView>();
                view.PreviewItem(item);

                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                if (!TryGetVisibleBounds(renderers, out Bounds bounds))
                    return null;

                GameObject cameraObject = new GameObject("CostumeIconCamera");
                SceneManager.MoveGameObjectToScene(cameraObject, previewScene);
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(
                    bounds.extents.y,
                    bounds.extents.x) * 1.12f;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = 100f;
                camera.transform.position = bounds.center
                    + Vector3.forward * (bounds.extents.z + 5f);
                camera.transform.LookAt(bounds.center, Vector3.up);

                CreateDirectionalLight(
                    previewScene,
                    "KeyLight",
                    new Vector3(35f, 145f, 0f),
                    1.15f);
                CreateDirectionalLight(
                    previewScene,
                    "FillLight",
                    new Vector3(25f, -35f, 180f),
                    0.65f);

                renderTexture = new RenderTexture(
                    IconSize,
                    IconSize,
                    24,
                    RenderTextureFormat.ARGB32)
                {
                    antiAliasing = 4
                };
                renderTexture.Create();
                camera.targetTexture = renderTexture;
                camera.Render();

                RenderTexture previousActive = RenderTexture.active;
                RenderTexture.active = renderTexture;
                texture = new Texture2D(
                    IconSize,
                    IconSize,
                    TextureFormat.RGBA32,
                    false);
                texture.ReadPixels(
                    new Rect(0f, 0f, IconSize, IconSize),
                    0,
                    0);
                texture.Apply();
                RenderTexture.active = previousActive;

                File.WriteAllBytes(iconPath, texture.EncodeToPNG());
                AssetDatabase.ImportAsset(
                    iconPath,
                    ImportAssetOptions.ForceSynchronousImport);

                TextureImporter importer =
                    AssetImporter.GetAtPath(iconPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }

                return AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Could not render icon for {item.id}: {exception.Message}");
                return null;
            }
            finally
            {
                if (renderTexture != null)
                {
                    renderTexture.Release();
                    UnityEngine.Object.DestroyImmediate(renderTexture);
                }

                if (texture != null)
                    UnityEngine.Object.DestroyImmediate(texture);

                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static bool TryGetVisibleBounds(
            IEnumerable<Renderer> renderers,
            out Bounds bounds)
        {
            bounds = default;
            bool found = false;

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled) continue;

                if (renderer is SkinnedMeshRenderer skinnedRenderer)
                    skinnedRenderer.updateWhenOffscreen = true;

                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return found && bounds.size.sqrMagnitude > 0.0001f;
        }

        private static void CreateDirectionalLight(
            Scene scene,
            string name,
            Vector3 eulerAngles,
            float intensity)
        {
            GameObject lightObject = new GameObject(name);
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            lightObject.transform.rotation = Quaternion.Euler(eulerAngles);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        private static Dictionary<string, CustomizationItem> CacheItems(
            IEnumerable<CustomizationItem> items)
        {
            var result = new Dictionary<string, CustomizationItem>();
            if (items == null) return result;

            foreach (CustomizationItem item in items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.id)) continue;
                result[item.id] = item;
            }

            return result;
        }

        private static int GetCostumeNumber(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            const string prefix = "Costume_";
            return name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(name.Substring(prefix.Length), out int number)
                    ? number
                    : int.MaxValue;
        }

        private static void EnsureAssetFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;

            string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string name = Path.GetFileName(folderPath);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
                return;

            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
