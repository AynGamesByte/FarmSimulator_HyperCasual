using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
[InitializeOnLoad]
internal static class SaveRefactorPlayTask
{
    static SaveRefactorPlayTask() { EditorApplication.update += Cleanup; }
    static void Cleanup()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        const string key = "SaveRefactorPlayPhase";
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.ExitPlaymode(); return; }
        string root = Directory.GetParent(Application.dataPath).FullName;
        int phase = SessionState.GetInt(key, 0);
        if (phase != 0)
        {
            string path = CryingSnow.FarmingIsland.SaveSystem.EditorPath;
            if (SessionState.GetBool(key + "OriginalExists", false)) File.Copy(Path.Combine(root, "tmp/save-refactor-editor-original.json"), path, true);
            else if (File.Exists(path)) File.Delete(path);
            var pipeline = GraphicsSettings.defaultRenderPipeline;
            string snapshot = Path.Combine(root, "tmp/save-refactor-pipeline-original.json");
            if (pipeline != null && File.Exists(snapshot))
            {
                EditorJsonUtility.FromJsonOverwrite(File.ReadAllText(snapshot), pipeline);
                if (!SessionState.GetBool(key + "PipelineDirty", false)) EditorUtility.ClearDirty(pipeline);
            }
            SessionState.SetInt(key, 0);
        }
        File.WriteAllText(Path.Combine(root, "tmp/save-refactor-cleanup.txt"), "Stopped. Editor fixture restored. Previous phase=" + phase);
        EditorApplication.update -= Cleanup;
    }
}
