#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class ConstructionMarkerBillboardBuilder
    {
        public const string IconPath = "Assets/FarmingIsland/Sprites/UI/ConstructionTools.png";
        private const string Materials = "Assets/FarmingIsland/Materials/ConstructionMarker/";
        private const string Models = "Assets/FarmingIsland/Models/ConstructionMarker/";

        [MenuItem("Tools/Farming Island/Upgrade Construction Marker Billboard")]
        public static void UpgradePrefab()
        {
            // A temporary standalone copy; the artist can replace this PNG without changing the perk icon.
            if (!File.Exists(IconPath))
                File.Copy("Assets/TEXTURES/Perks/hummerPerk.png", IconPath);
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            string path=ConstructionMarkerContentBuilder.PrefabPath;
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var component=root.GetComponent<ConstructionSiteMarker>();
                var data=new SerializedObject(component);
                var floating=(Transform)data.FindProperty("floatingRoot").objectReferenceValue;
                var tools=(Transform)data.FindProperty("toolsRoot").objectReferenceValue;
                while(tools.childCount>0) Object.DestroyImmediate(tools.GetChild(0).gameObject);
                tools.name="Tools billboard (camera facing)";
                tools.localRotation=Quaternion.identity;
                tools.localScale=Vector3.one*2.56f;
                var filter=tools.GetComponent<MeshFilter>();
                if(filter==null) filter=tools.gameObject.AddComponent<MeshFilter>();
                filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Models+"Halo Quad.asset");
                var renderer=tools.GetComponent<MeshRenderer>();
                if(renderer==null) renderer=tools.gameObject.AddComponent<MeshRenderer>();
                var material=AssetDatabase.LoadAssetAtPath<Material>(Materials+"Tools Billboard.mat");
                if(material==null)
                {
                    material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    AssetDatabase.CreateAsset(material,Materials+"Tools Billboard.mat");
                }
                material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath));
                material.SetColor("_BaseColor",Color.white);
                material.SetFloat("_Surface",1f);
                material.SetFloat("_Blend",0f);
                material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite",0f);
                material.SetFloat("_Cull",(float)CullMode.Off);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.SetOverrideTag("RenderType","Transparent");
                material.renderQueue=(int)RenderQueue.Transparent;
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                EditorUtility.SetDirty(material);

                var visuals=data.FindProperty("visualRoot").objectReferenceValue as GameObject;
                if(visuals==null)
                {
                    visuals=new GameObject("Visuals (distance culled)");
                    visuals.transform.SetParent(root.transform,false);
                    // Keep every authored transform and effect unchanged while adding the visibility container.
                    floating.SetParent(visuals.transform,false);
                    var lines=data.FindProperty("outline");
                    for(int i=0;i<lines.arraySize;i++)
                    {
                        var line=lines.GetArrayElementAtIndex(i).objectReferenceValue as LineRenderer;
                        if(line!=null) line.transform.SetParent(visuals.transform,false);
                    }
                    data.FindProperty("visualRoot").objectReferenceValue=visuals;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                var appearance = root.GetComponent<ScaleVisibility>();
                if (appearance == null) appearance = root.AddComponent<ScaleVisibility>();
                var transition = new SerializedObject(appearance);
                transition.FindProperty("target").objectReferenceValue = visuals.transform;
                transition.ApplyModifiedPropertiesWithoutUndo();
                data.Update();
                data.FindProperty("appearance").objectReferenceValue = appearance;
                data.ApplyModifiedPropertiesWithoutUndo();
                foreach (var particle in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = particle.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
                foreach(string name in new[]{"Tool Halo","Outline Glow"})
                {
                    var glow=AssetDatabase.LoadAssetAtPath<Material>(Materials+name+".mat");
                    glow.SetFloat("_PulseAmplitude",0.16f);
                    glow.SetFloat("_PulsePeriod",2.8f);
                    EditorUtility.SetDirty(glow);
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
                AssetDatabase.SaveAssets();
            }
            finally {PrefabUtility.UnloadPrefabContents(root);}
        }
    }
}
#endif
