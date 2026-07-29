#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class OutdoorKitchenModelBuilder
    {
        private const string ModelPath =
            "Assets/FarmingIsland/Models/MyBuildings/Kitchen_Outdoor_v2.fbx";
        private const string PaletteMaterialPath =
            "Assets/FarmingIsland/Materials/Palette.mat";
        private const string PrefabPath =
            "Assets/FarmingIsland/Prefabs/MyBuildings/kitchen_v2.prefab";

        [MenuItem("Tools/Farming Island/Build Outdoor Kitchen v2 %#k")]
        public static void Build()
        {
            ConfigureModelImporter();

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            Material palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);

            if (model == null || palette == null)
            {
                Debug.LogError(
                    $"Cannot build outdoor kitchen prefab. Model: {model != null}, palette: {palette != null}");
                return;
            }

            GameObject root = new GameObject("kitchen_v2");

            try
            {
                GameObject visual = Object.Instantiate(model);
                visual.name = "Kitchen_Outdoor_v2";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int index = 0; index < materials.Length; index++)
                        materials[index] = palette;

                    renderer.sharedMaterials = materials;
                }

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                Debug.Log($"Outdoor kitchen prefab built: {PrefabPath}", prefab);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void ConfigureModelImporter()
        {
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);

            if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter importer)
                return;

            bool changed = false;
            if (importer.importAnimation)
            {
                importer.importAnimation = false;
                changed = true;
            }

            if (importer.isReadable)
            {
                importer.isReadable = false;
                changed = true;
            }

            if (importer.addCollider)
            {
                importer.addCollider = false;
                changed = true;
            }

            if (importer.generateSecondaryUV)
            {
                importer.generateSecondaryUV = false;
                changed = true;
            }

            if (importer.meshCompression != ModelImporterMeshCompression.Low)
            {
                importer.meshCompression = ModelImporterMeshCompression.Low;
                changed = true;
            }

            if (changed)
                importer.SaveAndReimport();
        }
    }
}
#endif
