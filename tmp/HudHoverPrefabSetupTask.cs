using System;
using System.Collections.Generic;
using System.IO;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class HudHoverPrefabSetupTask
{
    private const string PrefabPath = "Assets/FarmingIsland/Prefabs/UI/UIManager.prefab";
    static HudHoverPrefabSetupTask() { EditorApplication.update += Tick; }

    private static void Tick()
    {
        string root=Directory.GetParent(Application.dataPath).FullName;
        string request=Path.Combine(root,"tmp/hud-hover-setup-request.txt");
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(request);
        GameObject prefab=null;
        try
        {
            prefab=PrefabUtility.LoadPrefabContents(PrefabPath);
            Transform content=prefab.transform.Find("Canvas/LandscapeContent");
            if(content==null)throw new InvalidOperationException("HUD content missing");
            var configured=new List<string>();
            var positions=new Dictionary<RectTransform,Vector3>();
            foreach(RectTransform rect in prefab.GetComponentsInChildren<RectTransform>(true))
                positions[rect]=rect.localPosition;
            foreach(Transform hudRoot in new[]{content,content.parent})
            {
                foreach(Transform child in hudRoot)
                {
                    Button button=child.GetComponent<Button>();
                    if(button==null)continue;
                    Configure(button.gameObject,new[]{child as RectTransform},null);
                    configured.Add(child.name);
                }
            }
            Transform experience=content.Find("ExperienceHUD");
            Transform area=experience!=null?experience.Find("PerkClickArea"):null;
            if(area==null||area.GetComponent<Button>()==null)throw new InvalidOperationException("Perk click button missing");
            string[] names={"Slider","LevelText","PerkPointsIndicator"};
            var targets=new RectTransform[names.Length];
            for(int i=0;i<names.Length;i++)
            {
                targets[i]=experience.Find(names[i]) as RectTransform;
                if(targets[i]==null)throw new InvalidOperationException("Missing perk visual "+names[i]);
            }
            // These visuals are read-only. The authored click area owns the
            // raycast so hovering over the level label or XP bar reaches it too.
            foreach(Graphic graphic in experience.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.transform == area;
            Configure(area.gameObject,targets,area as RectTransform);
            configured.Add("PerkClickArea (Slider, LevelText, PerkPointsIndicator)");
            foreach(var pair in positions)
                if((pair.Key.localPosition-pair.Value).sqrMagnitude>0.000001f)
                    throw new InvalidOperationException("Authored position changed: "+pair.Key.name);
            PrefabUtility.SaveAsPrefabAsset(prefab,PrefabPath,out bool success);
            if(!success)throw new InvalidOperationException("Prefab save failed");
            File.WriteAllText(Path.Combine(root,"tmp/hud-hover-setup.txt"),"PASS: HUD hover configured; positions and hierarchy retained\n"+string.Join("\n",configured));
        }
        catch(Exception e){File.WriteAllText(Path.Combine(root,"tmp/hud-hover-setup.txt"),"FAIL\n"+e);}
        finally{if(prefab!=null)PrefabUtility.UnloadPrefabContents(prefab);}
    }

    private static void Configure(GameObject owner,RectTransform[] targets,RectTransform origin)
    {
        UIHoverScale hover=owner.GetComponent<UIHoverScale>();
        if(hover==null)hover=owner.AddComponent<UIHoverScale>();
        var serialized=new SerializedObject(hover);
        SerializedProperty refs=serialized.FindProperty("scaleTargets");
        refs.arraySize=targets.Length;
        for(int i=0;i<targets.Length;i++)refs.GetArrayElementAtIndex(i).objectReferenceValue=targets[i];
        serialized.FindProperty("scaleOrigin").objectReferenceValue=origin;
        serialized.FindProperty("hoverScale").floatValue=1.06f;
        serialized.FindProperty("duration").floatValue=0.15f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
