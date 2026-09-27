#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    /// <summary>Imports the authored tool geometry without an FBX axis/scale conversion.</summary>
    public static class ToolTierAssetBuilder
    {
        private const string SourcePath = "ArtSource/Tools/tool_tiers.json";
        private const string ModelsPath = "Assets/FarmingIsland/Models/Tools";
        private const string PrefabsPath = "Assets/FarmingIsland/Prefabs/Tools";
        private const string PlayerPath = "Assets/FarmingIsland/Prefabs/Characters/Player.prefab";
        private static readonly string[] ToolNames = { "SeedBag", "WateringCan", "axe", "pickaxe", "FarmScythe", "FishingRod" };

        [Serializable] private sealed class Source { public Geometry[] meshes; }
        [Serializable] private sealed class Geometry
        {
            public string name, tool, tier;
            public Vector3[] vertices, normals;
            public Vector2[] uv;
            public int[] triangles;
        }

        [MenuItem("Tools/Farming Island/Rebuild Rare and Premium Tools")]
        public static void Build()
        {
            if (!File.Exists(SourcePath)) throw new FileNotFoundException("Tool authoring source is missing.", SourcePath);
            var source = JsonUtility.FromJson<Source>(File.ReadAllText(SourcePath));
            var palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/FarmingIsland/Materials/Palette.mat");
            if (palette == null || source.meshes == null || source.meshes.Length != 12)
                throw new InvalidOperationException("Expected the shared palette and twelve authored tool meshes.");

            // Check every input before writing assets.
            foreach (var geometry in source.meshes)
            {
                if (!ToolNames.Contains(geometry.tool) || (geometry.tier != "Rare" && geometry.tier != "Premium") ||
                    geometry.name != geometry.tool + "_" + geometry.tier ||
                    geometry.vertices.Length != geometry.normals.Length || geometry.vertices.Length != geometry.uv.Length ||
                    geometry.triangles.Length % 3 != 0 || geometry.triangles.Any(i => i < 0 || i >= geometry.vertices.Length))
                    throw new InvalidDataException("Invalid tool geometry: " + geometry.name);
            }
            if (source.meshes.Select(m => m.name).Distinct().Count() != 12)
                throw new InvalidDataException("Duplicate tool geometry.");

            foreach (string tier in new[] { "Rare", "Premium" })
            {
                EnsureFolder(ModelsPath, tier);
                EnsureFolder(PrefabsPath, tier);
            }

            foreach (var geometry in source.meshes)
            {
                string meshPath = $"{ModelsPath}/{geometry.tier}/{geometry.name}.asset";
                var mesh = new Mesh { name = geometry.name, vertices = geometry.vertices, normals = geometry.normals,
                    uv = geometry.uv, triangles = geometry.triangles };
                mesh.RecalculateBounds();
                Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (existing == null) AssetDatabase.CreateAsset(mesh, meshPath);
                else
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh = existing;
                    EditorUtility.SetDirty(mesh);
                }

                GameObject original = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsPath}/{geometry.tool}.prefab");
                var root = new GameObject(geometry.name);
                try
                {
                    root.transform.localPosition = original.transform.localPosition;
                    root.transform.localRotation = original.transform.localRotation;
                    root.transform.localScale = original.transform.localScale;
                    root.AddComponent<MeshFilter>().sharedMesh = mesh;
                    root.AddComponent<MeshRenderer>().sharedMaterial = palette;
                    PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsPath}/{geometry.tier}/{geometry.name}.prefab");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }

            GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                var serialized = new SerializedObject(player.GetComponent<PlayerController>());
                SerializedProperty variants = serialized.FindProperty("toolMeshVariants");
                variants.arraySize = ToolNames.Length;
                for (int i = 0; i < ToolNames.Length; i++)
                {
                    string tool = ToolNames[i];
                    SerializedProperty entry = variants.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("baseMesh").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsPath}/{tool}.prefab").GetComponentInChildren<MeshFilter>(true).sharedMesh;
                    entry.FindPropertyRelative("rareMesh").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Mesh>($"{ModelsPath}/Rare/{tool}_Rare.asset");
                    entry.FindPropertyRelative("premiumMesh").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Mesh>($"{ModelsPath}/Premium/{tool}_Premium.asset");
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }

            AssetDatabase.SaveAssets();
            Debug.Log("Created twelve Palette tool variants and assigned them to the player's existing purchase-style switch.");
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
