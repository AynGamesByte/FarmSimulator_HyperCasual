using System.IO;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    public class SaveFileManager : EditorWindow
    {
        [MenuItem("Tools/Farming Island/Save File Manager")]
        private static void OpenWindow() => GetWindow<SaveFileManager>("Editor Save");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Editor uses one JSON for testing without GamePush. WebGL uses the SDK player profile.", MessageType.Info);
            EditorGUILayout.SelectableLabel(SaveSystem.EditorPath);
            if (GUILayout.Button("Open Save Folder"))
                EditorUtility.RevealInFinder(Application.persistentDataPath);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(SaveSystem.EditorPath)))
            {
                if (GUILayout.Button("Reset Editor Test Progress") && EditorUtility.DisplayDialog(
                    "Reset Editor Progress", "Delete the Editor test JSON? GamePush progress is unaffected.", "Reset", "Cancel"))
                    File.Delete(SaveSystem.EditorPath);
            }
        }
    }
}
