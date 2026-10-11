using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
internal static class WebGlSizeTask
{
    private static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    private const string Sky = "Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Textures/Polyverse Skies - Blue Sky.png";
    private const string AudioPrefab = "Assets/FarmingIsland/Prefabs/Core/AudioManager.prefab";
    private const string Track = "Assets/FarmingIsland/Sounds/Tracks/01 - Jam Toast.ogg";
    private const string Mill = "Assets/FarmingIsland/Sounds/SFX/NewSounds/windmill.mp3";
    private const string MillWav = "Assets/FarmingIsland/Sounds/SFX/NewSounds/windmill.wav";
    private static string Out(string name) { return Path.Combine(Root, "tmp/webgl-size-" + name); }

    static WebGlSizeTask() { EditorApplication.update += Tick; }
    private static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Out("request.txt"))) return;
        string command = File.ReadAllText(Out("request.txt")).Trim();
        File.Delete(Out("request.txt"));
        try
        {
            if (command == "inspect") Inspect();
            else if (command == "optimize") Optimize();
            else if (command == "tune-music") TuneMusic();
            else if (command == "build") Build();
            File.WriteAllText(Out(command + "-done.txt"), "OK");
        }
        catch (Exception ex)
        {
            File.WriteAllText(Out(command + "-done.txt"), ex.ToString());
            Debug.LogException(ex);
        }
    }

    private static BuildReport LastReport()
    {
        return UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget("Library/LastBuild.buildreport")
            .OfType<BuildReport>().FirstOrDefault();
    }

    private static void Report(BuildReport report, string name)
    {
        using (var writer = new StreamWriter(Out(name + ".txt")))
        {
            if (report == null) { writer.WriteLine("No report"); return; }
            var s = report.summary;
            writer.WriteLine("Result=" + s.result + " Bytes=" + s.totalSize + " Errors=" + s.totalErrors
                + " Warnings=" + s.totalWarnings + " Platform=" + s.platform + " Options=" + s.options
                + " Seconds=" + s.totalTime.TotalSeconds + " Output=" + s.outputPath);
            foreach (var f in report.GetFiles())
                if (f.size > 10000) writer.WriteLine("FILE\t" + f.size + "\t" + f.path);
            foreach (var a in report.packedAssets.SelectMany(p => p.contents)
                .GroupBy(a => a.sourceAssetPath).Select(g => new { Path = g.Key, Bytes = g.Sum(a => (long)a.packedSize) })
                .OrderByDescending(a => a.Bytes).Take(40))
                writer.WriteLine("ASSET\t" + a.Bytes + "\t" + a.Path);
            foreach (var a in report.packedAssets.SelectMany(p => p.contents)
                .Where(a => a.sourceAssetPath == Sky || a.sourceAssetPath == Track || a.sourceAssetPath == Mill || a.sourceAssetPath == MillWav))
                writer.WriteLine("TARGET\t" + a.packedSize + "\t" + a.sourceAssetPath);
        }
    }

    private static void Inspect()
    {
        Report(LastReport(), "before-build");
        using (var writer = new StreamWriter(Out("inspect.txt")))
        {
            writer.WriteLine("Target=" + EditorUserBuildSettings.activeBuildTarget);
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(Sky);
            writer.WriteLine("Sky=" + cube.width + " " + cube.format + " RuntimeBytes="
                + UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(cube));
            foreach (string path in new[] { Track, Mill })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                writer.WriteLine(path + " Seconds=" + clip.length + " Rate=" + clip.frequency
                    + " Channels=" + clip.channels + " Samples=" + clip.samples);
            }
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var dependencies = new HashSet<string>(AssetDatabase.GetDependencies(scenes, true));
            foreach (string path in dependencies.Where(p => p.Contains("TextMesh Pro/Examples & Extras")))
                writer.WriteLine("Scene depends on demo: " + path);
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                writer.WriteLine("Scene=" + scene.path + " Dirty=" + scene.isDirty);
            }
        }
        var mill = AssetDatabase.LoadAssetAtPath<AudioClip>(Mill);
        if (!mill.LoadAudioData()) throw new Exception("Could not load windmill audio");
        var samples = new float[mill.samples * mill.channels];
        if (!mill.GetData(samples, 0)) throw new Exception("Could not read windmill samples");
        WriteWav(Out("windmill-original.wav"), samples, mill.frequency, mill.channels);
    }

    private static void WriteWav(string path, float[] samples, int rate, int channels)
    {
        using (var writer = new BinaryWriter(File.Create(path)))
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples.Length * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16); writer.Write((short)1); writer.Write((short)channels);
            writer.Write(rate); writer.Write(rate * channels * 2);
            writer.Write((short)(channels * 2)); writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(samples.Length * 2);
            foreach (float value in samples) writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(value, -1f, 1f) * 32767f));
        }
    }

    private static void Optimize()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Sky);
        var texture = importer.GetPlatformTextureSettings("WebGL");
        texture.overridden = true;
        texture.maxTextureSize = 256;
        texture.format = TextureImporterFormat.Automatic;
        texture.textureCompression = TextureImporterCompression.CompressedHQ;
        texture.compressionQuality = 75;
        texture.crunchedCompression = false;
        importer.SetPlatformTextureSettings(texture);
        importer.SaveAndReimport();

        var musicImporter = (AudioImporter)AssetImporter.GetAtPath(Track);
        var music = musicImporter.GetOverrideSampleSettings("WebGL");
        music.loadType = AudioClipLoadType.CompressedInMemory;
        music.compressionFormat = AudioCompressionFormat.Vorbis;
        music.quality = 0.2f;
        music.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
        music.sampleRateOverride = 32000;
        musicImporter.SetOverrideSampleSettings("WebGL", music);
        musicImporter.SaveAndReimport();

        var contents = PrefabUtility.LoadPrefabContents(AudioPrefab);
        try
        {
            var data = new SerializedObject(contents.GetComponent<AudioManager>());
            var playlist = data.FindProperty("bgmPlaylist");
            playlist.arraySize = 1;
            playlist.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Track);
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents, AudioPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }

        string beforeGuid = AssetDatabase.AssetPathToGUID(Mill);
        AssetDatabase.StartAssetEditing();
        try
        {
            string error = AssetDatabase.MoveAsset(Mill, MillWav);
            if (!string.IsNullOrEmpty(error)) throw new Exception(error);
            File.Copy(Out("windmill-loop.wav"), Path.Combine(Root, MillWav), true);
            error = AssetDatabase.MoveAsset("Assets/TextMesh Pro/Examples & Extras/Resources",
                "Assets/TextMesh Pro/Examples & Extras/Demo Assets");
            if (!string.IsNullOrEmpty(error)) throw new Exception(error);
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.ImportAsset(MillWav, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        if (AssetDatabase.AssetPathToGUID(MillWav) != beforeGuid) throw new Exception("Windmill GUID changed");
        var millImporter = (AudioImporter)AssetImporter.GetAtPath(MillWav);
        var settings = millImporter.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.35f;
        settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
        settings.sampleRateOverride = 22050;
        settings.preloadAudioData = true;
        millImporter.defaultSampleSettings = settings;
        millImporter.SaveAndReimport();

        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(Sky);
        var millClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MillWav);
        File.WriteAllText(Out("optimized-assets.txt"), "Sky=" + cube.width + " " + cube.format
            + " RuntimeBytes=" + UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(cube)
            + "\nWindmill=" + millClip.length + " seconds " + millClip.frequency + " Hz " + millClip.channels
            + " channels GUID=" + beforeGuid + "\nPlaylist=1 track\n");
    }

    private static void Build()
    {
        var previous = LastReport();
        if (previous == null || previous.summary.platform != BuildTarget.WebGL)
            throw new Exception("Expected an existing WebGL report");
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = Out("build"),
            target = BuildTarget.WebGL,
            options = previous.summary.options & ~(BuildOptions.AutoRunPlayer | BuildOptions.CleanBuildCache | BuildOptions.ShowBuiltPlayer)
        };
        File.WriteAllText(Out("build-started.txt"), DateTime.UtcNow.ToString("O"));
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Report(report, "after-build");
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("WebGL build failed");
    }

    private static void TuneMusic()
    {
        // WebGL does not accept platform overrides for this AudioImporter.
        var importer = (AudioImporter)AssetImporter.GetAtPath(Track);
        var settings = importer.defaultSampleSettings;
        settings.quality = 0.2f;
        settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
        settings.sampleRateOverride = 32000;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AudioPrefab);
        var data = new SerializedObject(prefab.GetComponent<AudioManager>());
        if (data.FindProperty("bgmPlaylist").arraySize != 1) throw new Exception("Playlist not reduced");
        var sfx = data.FindProperty("SFXList");
        bool millFound = false;
        for (int i = 0; i < sfx.arraySize; i++)
        {
            var entry = sfx.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("id").enumValueIndex != (int)AudioID.Windmill) continue;
            millFound = AssetDatabase.GetAssetPath(entry.FindPropertyRelative("clip").objectReferenceValue) == MillWav;
        }
        if (!millFound) throw new Exception("Windmill reference lost");
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var dependencies = AssetDatabase.GetDependencies(scenes, true);
        if (dependencies.Any(p => p.Contains("Sounds/Tracks/") && p != Track && !p.EndsWith(".meta")))
            throw new Exception("Other playlist tracks remain in scene dependencies");
        if (dependencies.Any(p => p.Contains("TextMesh Pro/Examples & Extras")))
            throw new Exception("Game depends on TMP examples");
        File.WriteAllText(Out("asset-validation.txt"), "One playlist track; windmill WAV resolves through original GUID; no scene dependencies on other tracks or TMP examples.\n");
    }
}
