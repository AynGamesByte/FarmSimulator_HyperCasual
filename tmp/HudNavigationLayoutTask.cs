using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class HudNavigationLayoutTask
{
    const string PrefabPath = "Assets/FarmingIsland/Prefabs/UI/UIManager.prefab";
    const string ScenePath = "Assets/FarmingIsland/Scenes/Level01.unity";
    static readonly string[] Names = { "InventoryButton", "RewardsButton", "SettingsButton", "ChatButton", "LeaderBoardButton" };
    static readonly List<string> Checks = new List<string>();
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static HudNavigationLayoutTask() { EditorApplication.update += Tick; }
    static void Check(bool valid, string label) { if (!valid) throw new Exception(label); Checks.Add("PASS: " + label); }
    static object Call(object instance, string method, params object[] args)
        => instance.GetType().GetMethod(method, Private).Invoke(instance, args);
    static RectTransform[] Buttons(GameObject root)
    {
        var result = new RectTransform[Names.Length];
        foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
            for (int i = 0; i < Names.Length; i++)
                if (rect.name == Names[i]) result[i] = rect;
        Check(Array.TrueForAll(result, rect => rect != null), "All five original buttons exist");
        return result;
    }
    static void Tick()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string request = Path.Combine(root, "tmp/hud-navigation-layout-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string operation = File.ReadAllText(request).Trim();
        File.Delete(request); Checks.Clear();
        GameObject contents = null;
        Scene preview = default;
        try
        {
            Check(GamePushService.Instance == null && UIManager.Instance == null, "Isolated Edit Mode, no live gameplay or backend writes");
            contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (operation == "reproduce") Reproduce(contents);
            else if (operation == "author") Author(contents);
            else if (operation == "validate")
            {
                Validate(contents, "Prefab");
                preview = EditorSceneManager.OpenPreviewScene(ScenePath);
                UIManager sceneUi = null;
                foreach (GameObject sceneRoot in preview.GetRootGameObjects())
                {
                    sceneUi = sceneRoot.GetComponentInChildren<UIManager>(true);
                    if (sceneUi != null) break;
                }
                Check(sceneUi != null, "Actual Level01 UIManager loaded with all serialized scene overrides");
                Validate(sceneUi.gameObject, "Level01");
            }
            else throw new Exception("Unknown operation " + operation);
            File.WriteAllText(Path.Combine(root, "tmp/hud-navigation-layout-" + operation + ".txt"),
                "PASS: " + Checks.Count + " checks\n" + string.Join("\n", Checks));
        }
        catch (Exception exception)
        {
            File.WriteAllText(Path.Combine(root, "tmp/hud-navigation-layout-" + operation + ".txt"),
                "FAIL\n" + string.Join("\n", Checks) + "\n" + exception);
        }
        finally
        {
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            if (contents != null) PrefabUtility.UnloadPrefabContents(contents);
        }
    }
    static void Reproduce(GameObject root)
    {
        RectTransform[] buttons = Buttons(root);
        buttons[0].anchoredPosition = new Vector2(-830, -30);
        buttons[1].anchoredPosition = new Vector2(-670, -30);
        buttons[2].anchoredPosition = new Vector2(-510, -30);
        foreach (RectTransform button in buttons)
        {
            var hover = button.GetComponent<UIHoverScale>();
            var serialized = new SerializedObject(hover);
            serialized.FindProperty("scaleOrigin").objectReferenceValue = button;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Call(hover, "Awake");
        }
        var ui = root.GetComponent<UIManager>();
        Call(ui, "InitializeHudNavigationLayout");
        buttons[3].gameObject.SetActive(false); buttons[4].gameObject.SetActive(false);
        Call(ui, "RefreshHudNavigationLayout");
        Check(Mathf.Approximately(buttons[0].anchoredPosition.x, -510), "Inventory is initially packed into its three-button slot");
        var inventoryHover = buttons[0].GetComponent<UIHoverScale>();
        Call(inventoryHover, "AnimateTo", 1.06f); Call(inventoryHover, "CompleteAnimation");
        Call(inventoryHover, "AnimateTo", 1f); Call(inventoryHover, "CompleteAnimation");
        Check(Mathf.Approximately(buttons[0].anchoredPosition.x, -830),
            "Bug reproduced: hover restores cached -830 instead of packed -510");
    }
    static void Author(GameObject root)
    {
        RectTransform[] buttons = Buttons(root);
        Transform parent = buttons[0].parent;
        Check(Array.TrueForAll(buttons, button => button.parent == parent), "Five buttons share their authored Canvas parent");
        Check(parent.Find("HudNavigation") == null, "Navigation container does not already exist");
        int sibling = int.MaxValue;
        foreach (RectTransform button in buttons) sibling = Math.Min(sibling, button.GetSiblingIndex());
        var container = new GameObject("HudNavigation", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        container.layer = parent.gameObject.layer;
        var row = (RectTransform)container.transform;
        row.SetParent(parent, false); row.SetSiblingIndex(sibling);
        row.anchorMin = row.anchorMax = row.pivot = Vector2.one;
        row.anchoredPosition = new Vector2(-40, -30);
        row.sizeDelta = new Vector2(790, 150);
        var layout = container.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 10; layout.childAlignment = TextAnchor.UpperRight;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        layout.childScaleWidth = layout.childScaleHeight = false;
        for (int i = 0; i < buttons.Length; i++)
        {
            RectTransform button = buttons[i];
            Check(button.sizeDelta == new Vector2(150, 150), button.name + " retains its original size");
            button.SetParent(row, false); button.SetSiblingIndex(i);
            button.pivot = new Vector2(.5f, .5f);
            var hover = new SerializedObject(button.GetComponent<UIHoverScale>());
            hover.FindProperty("scaleOrigin").objectReferenceValue = null;
            hover.ApplyModifiedPropertiesWithoutUndo();
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
        Check(saved, "Prefab authored and saved through Unity Editor");
    }
    static void Validate(GameObject root, string label)
    {
        RectTransform[] buttons = Buttons(root);
        var row = buttons[0].parent as RectTransform;
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        Check(layout != null && Array.TrueForAll(buttons, button => button.parent == row), label + ": one authored layout controls all five buttons");
        Check(!layout.childScaleWidth && !layout.childScaleHeight, label + ": hover scale does not change layout spacing");
        foreach (RectTransform button in buttons)
        {
            var hover = button.GetComponent<UIHoverScale>();
            Check(hover != null && new SerializedObject(hover).FindProperty("scaleOrigin").objectReferenceValue == null,
                label + ": " + button.name + " scales in place with scene overrides applied");
            Call(hover, "Awake");
        }
        foreach (int mask in new[] { 31, 7, 5, 23 })
        {
            var visible = new List<RectTransform>();
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].gameObject.SetActive((mask & (1 << i)) != 0);
                if (buttons[i].gameObject.activeSelf) visible.Add(buttons[i]);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
            var positions = new Vector3[visible.Count];
            for (int i = 0; i < visible.Count; i++) positions[i] = visible[i].localPosition;
            for (int i = 1; i < visible.Count; i++)
                Check(Mathf.Abs(positions[i].x - positions[i - 1].x - 160) < .01f,
                    label + ": " + visible.Count + " buttons have no empty slot before " + visible[i].name);
            Check(Mathf.Abs(positions[positions.Length - 1].x + 75) < .01f, label + ": " + visible.Count + " buttons stay at the right edge");
            for (int iteration = 0; iteration < 3; iteration++)
            {
                foreach (RectTransform button in visible)
                {
                    var hover = button.GetComponent<UIHoverScale>();
                    hover.OnPointerEnter(null); Call(hover, "CompleteAnimation");
                    Check(Mathf.Abs(button.localScale.x - 1.06f) < .001f, label + ": real hover animation enlarges " + button.name);
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(row);
                Check(visible.TrueForAll(button => Vector3.Distance(button.localPosition, positions[visible.IndexOf(button)]) < .01f),
                    label + ": " + visible.Count + " buttons keep their positions on hover pass " + iteration);
                for (int i = 1; i < visible.Count; i++)
                    Check(visible[i].localPosition.x - visible[i - 1].localPosition.x
                        >= (visible[i].rect.width * visible[i].localScale.x + visible[i - 1].rect.width * visible[i - 1].localScale.x) / 2,
                        label + ": adjacent enlarged buttons do not overlap");
                foreach (RectTransform button in visible)
                {
                    var hover = button.GetComponent<UIHoverScale>();
                    hover.OnPointerExit(null); Call(hover, "CompleteAnimation");
                }
            }
            foreach (RectTransform button in buttons) button.gameObject.SetActive(false);
            foreach (RectTransform button in visible) button.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
            Check(visible.TrueForAll(button => Vector3.Distance(button.localPosition, positions[visible.IndexOf(button)]) < .01f),
                label + ": " + visible.Count + " buttons survive HUD disable/enable without drifting");
        }
    }
}

