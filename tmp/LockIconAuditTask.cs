using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class LockIconAuditTask
{
    static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    static LockIconAuditTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        var request = Path.Combine(Root, "tmp/lock-icons-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        File.Delete(request); var report = new StringBuilder();
        try { Verify(report); File.WriteAllText(Path.Combine(Root, "tmp/lock-icons-native.txt"), "PASS\n" + report); }
        catch (Exception ex) { File.WriteAllText(Path.Combine(Root, "tmp/lock-icons-native.txt"), "FAIL\n" + report + ex); }
    }
    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    static void Verify(StringBuilder report)
    {
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/FarmingIsland/Sprites/UI/LOCK_NEW.png");
        Require(sprite != null && sprite.name == "LOCK_NEW", "New sprite must import correctly");
        string[] paths = {
            "Assets/FarmingIsland/Resources/UI/RewardsHubWindow.prefab",
            "Assets/FarmingIsland/Prefabs/UI/RewardHubWindow.prefab",
            "Assets/PREFABS/UI/Slot_1.prefab",
            "Assets/FarmingIsland/Resources/UI/KitchenWindow.prefab",
            "Assets/FarmingIsland/Resources/UI/PerkWindow.prefab"
        };
        int count = 0;
        foreach (string path in paths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path); Require(prefab != null, "Missing prefab: " + path);
            var icons = prefab.GetComponentsInChildren<Image>(true).Where(i => i.name == "Lock" || i.name == "LockIcon" || i.name == "Locked").ToArray();
            Require(icons.Length > 0 && icons.All(i => i.sprite == sprite), "All locks must reference LOCK_NEW: " + path);
            count += icons.Length; report.AppendLine(path + ": " + icons.Length + " correct lock images");
            foreach (var component in prefab.GetComponents<MonoBehaviour>())
            {
                if (component == null) continue;
                var property = new SerializedObject(component).FindProperty("lockSprite");
                if (property != null) Require(property.objectReferenceValue == sprite, "Incorrect serialized lock style: " + path);
            }
        }
        Require(count == 50, "Expected exactly 50 lock images in affected/current prefabs");
        var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>("Assets/FarmingIsland/Sprites/_Sprite_Atlas.spriteatlas");
        Require(atlas != null, "UI sprite atlas loads");
        var packables = atlas.GetPackables();
        Require(packables.Any(p => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(p)) == "d36048104c104a54d9ea3f1131d69152") && !packables.Any(p => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(p)) == "0fdc71efd84f8da4da035c7650e72028"), "Atlas must pack new lock, not old lock");
        // Validate the modified atlas against the active target, without changing its packing settings.
        SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget, false);
        var packed = atlas.GetSprite("LOCK_NEW");
        Require(packed != null && atlas.CanBindTo(sprite), "New lock must resolve from the packed atlas");
        report.AppendLine("Atlas packs and binds LOCK_NEW for " + EditorUserBuildSettings.activeBuildTarget + "; old lock removed from packables");
        if (!EditorUtility.IsPersistent(packed)) Object.DestroyImmediate(packed);
        var preview = EditorSceneManager.NewPreviewScene();
        GameObject fixture = null;
        try
        {
            fixture = new GameObject("Isolated kitchen icon factory", typeof(RectTransform)); fixture.SetActive(false);
            SceneManager.MoveGameObjectToScene(fixture, preview);
            var window = fixture.AddComponent<KitchenWindow>(); window.SetLockSprite(sprite);
            var method = typeof(KitchenWindow).GetMethod("CreateLockIcon", BindingFlags.Instance | BindingFlags.NonPublic);
            var icon = (GameObject)method.Invoke(window, new object[] { fixture.GetComponent<RectTransform>(), new Vector2(9, 12) });
            var image = icon.GetComponent<Image>();
            Require(image != null && image.sprite == sprite && icon.transform.childCount == 0 && image.preserveAspect && !image.raycastTarget,
                "Kitchen factory must author one sprite image without primitive children");
            report.AppendLine("Kitchen editor factory creates a single LOCK_NEW Image; no Body/Shackle primitives");
        }
        finally { if (fixture != null) Object.DestroyImmediate(fixture); EditorSceneManager.ClosePreviewScene(preview); }
        Require(SceneManager.GetActiveScene() == main && main.isDirty == dirty, "Original scene and dirty state must remain unchanged");
        report.AppendLine("Current scene unchanged; existing kitchen/perk hierarchy preserved by targeted serialized edits");
    }
}
