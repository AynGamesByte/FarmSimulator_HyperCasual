using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using CryingSnow.FarmingIsland;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class FallLoopTask
{
    const string SourcePath = "Assets/FarmingIsland/Animations/Clips/Jump.fbx";
    const string ClipPath = "Assets/FarmingIsland/Animations/Clips/FallLoop.anim";
    const string ControllerPath = "Assets/FarmingIsland/Animations/Controllers/Player.controller";
    const int First = 15, Last = 24, Span = Last - First;
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly string Root = Directory.GetParent(Application.dataPath).FullName;
    static StringBuilder Report;
    static FallLoopTask() { EditorApplication.update += Tick; }
    static void Tick()
    {
        string request = Path.Combine(Root, "tmp/fall-loop-request.txt");
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string mode = File.ReadAllText(request).Trim();
        File.Delete(request); Report = new StringBuilder();
        try
        {
            Report.AppendLine("Playing=" + EditorApplication.isPlayingOrWillChangePlaymode);
            if (mode == "inspect") Inspect();
            else
            {
                Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Editor authoring/verification outside Play Mode");
                if (mode == "adjust") Adjust();
                else if (mode == "build") Build();
                else if (mode == "verify") Verify();
                else throw new Exception("Unknown request: " + mode);
            }
            File.WriteAllText(Path.Combine(Root, "tmp/fall-loop-" + mode + ".txt"), "PASS\n" + Report);
        }
        catch (Exception ex) { File.WriteAllText(Path.Combine(Root, "tmp/fall-loop-" + mode + ".txt"), "FAIL\n" + Report + ex); }
    }
    static void Check(bool ok, string text) { if (!ok) throw new Exception(text); Report.AppendLine(text); }
    static AnimationClip Source() => AssetDatabase.LoadAllAssetsAtPath(SourcePath).OfType<AnimationClip>().Single(c => c.name == "Jump");
    static AnimatorController Controller() => AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
    static void Inspect()
    {
        var source = Source();
        Report.AppendLine("Jump: fps=" + source.frameRate + ", duration=" + source.length + ", human=" + source.isHumanMotion
            + ", curves=" + AnimationUtility.GetCurveBindings(source).Length + ", objectCurves=" + AnimationUtility.GetObjectReferenceCurveBindings(source).Length);
        foreach (var binding in AnimationUtility.GetCurveBindings(source).Take(6))
            Report.AppendLine(binding.type.Name + " " + binding.path + " / " + binding.propertyName);
        var machine = Controller().layers[0].stateMachine;
        Report.AppendLine("Base states: " + string.Join(", ", machine.states.Select(s => s.state.name)));
    }
    static void Build()
    {
        var source = Source(); float rate = source.frameRate, duration = Span * 2f / rate;
        Check(source.isHumanMotion && source.length * rate >= Last, "Source humanoid contains requested frames 15..24");
        Check(AnimationUtility.GetObjectReferenceCurveBindings(source).Length == 0, "Source has only numeric curves");
        Check(!File.Exists(Path.Combine(Root, ClipPath)), "New FallLoop asset path is free");
        var controller = Controller(); var machine = controller.layers[0].stateMachine;
        var jump = machine.states.Single(s => s.state.name == "Jump").state;
        Check(jump.motion == source && jump.transitions.Length == 0 && machine.states.All(s => s.state.name != "Fall"), "Existing Jump and base state graph match expected configuration");
        var oldStates = controller.layers.SelectMany(l => l.stateMachine.states).Select(c => c.state).Where(s => s != jump)
            .ToDictionary(s => s, s => EditorJsonUtility.ToJson(s));
        var oldTransitions = controller.layers.SelectMany(l => l.stateMachine.states).SelectMany(c => c.state.transitions)
            .ToDictionary(t => t, t => EditorJsonUtility.ToJson(t));
        var bindings = AnimationUtility.GetCurveBindings(source);
        var clip = Object.Instantiate(source); clip.name = "FallLoop"; clip.ClearCurves();
        var curves = new AnimationCurve[bindings.Length];
        for (int c = 0; c < bindings.Length; c++)
        {
            var original = AnimationUtility.GetEditorCurve(source, bindings[c]); var keys = new Keyframe[Span * 2 + 1];
            var values = new float[keys.Length];
            for (int i = 0; i < keys.Length; i++) values[i] = original.Evaluate((First + (i <= Span ? i : Span * 2 - i)) / rate);
            for (int i = 0; i < keys.Length; i++)
            {
                float slope = i == 0 || i == Span || i == keys.Length - 1 ? 0f : (values[i + 1] - values[i - 1]) * rate * .5f;
                keys[i] = new Keyframe(i / rate, values[i], slope, slope);
            }
            curves[c] = new AnimationCurve(keys) { preWrapMode = WrapMode.Loop, postWrapMode = WrapMode.Loop };
        }
        AnimationUtility.SetEditorCurves(clip, bindings, curves);
        AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
        var settings = AnimationUtility.GetAnimationClipSettings(source);
        settings.startTime = 0f; settings.stopTime = duration; settings.loopTime = true; settings.loopBlend = false; settings.cycleOffset = 0f;
        AnimationUtility.SetAnimationClipSettings(clip, settings); clip.wrapMode = WrapMode.Loop;
        AssetDatabase.CreateAsset(clip, ClipPath);
        var fall = machine.AddState("Fall", new Vector3(40, 430, 0)); fall.motion = clip;
        fall.writeDefaultValues = jump.writeDefaultValues; fall.iKOnFeet = jump.iKOnFeet; fall.speed = jump.speed;
        fall.cycleOffset = .5f; // Enter at frame24, then reverse, matching the jump's final pose.
        var transition = jump.AddTransition(fall); transition.hasExitTime = true; transition.exitTime = 1f;
        transition.hasFixedDuration = true; transition.duration = .06f; transition.offset = 0f; transition.canTransitionToSelf = false;
        transition.interruptionSource = TransitionInterruptionSource.None;
        EditorUtility.SetDirty(controller); AssetDatabase.SaveAssetIfDirty(clip); AssetDatabase.SaveAssetIfDirty(controller);
        foreach (var pair in oldStates) Check(EditorJsonUtility.ToJson(pair.Key) == pair.Value, "Preserved state: " + pair.Key.name);
        foreach (var pair in oldTransitions) if (EditorJsonUtility.ToJson(pair.Key) != pair.Value) throw new Exception("Unrelated transition changed: " + pair.Key.name);
        Report.AppendLine("Created FallLoop: " + rate + "fps, " + duration + "s, 18 frame intervals, " + bindings.Length + " curves");
        Report.AppendLine("Only Jump->Fall transition and Fall state added; existing layers/parameters/script-driven landing/swimming preserved.");
    }
    static void Adjust()
    {
        var controller = Controller(); var jump = controller.layers[0].stateMachine.states.Single(s => s.state.name == "Jump").state;
        var transition = jump.transitions.Single();
        transition.interruptionSource = TransitionInterruptionSource.None;
        EditorUtility.SetDirty(controller); AssetDatabase.SaveAssetIfDirty(controller);
        Report.AppendLine("Jump->Fall uses ordinary transition settings; script CrossFade controls landing/water");
    }
    static object Get(object obj, string field) => obj.GetType().GetField(field, Flags).GetValue(obj);
    static void Set(object obj, string field, object value) => obj.GetType().GetField(field, Flags).SetValue(obj, value);
    static void Call(object obj, string method) => obj.GetType().GetMethod(method, Flags).Invoke(obj, null);
    static void Advance(Animator animator, float duration)
    {
        int count = Mathf.CeilToInt(duration * 120f); for (int i = 0; i < count; i++) animator.Update(duration / count);
    }
    static void Verify()
    {
        var source = Source(); var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath); float rate = source.frameRate;
        Check(clip != null && clip.isHumanMotion && clip.isLooping && Mathf.Abs(clip.length - 18f / rate) < .0001f, "FallLoop imported as looping humanoid with exact 18-frame duration");
        var bindings = AnimationUtility.GetCurveBindings(source); float maxFrameError = 0, maxMirrorError = 0;
        foreach (var binding in bindings)
        {
            var original = AnimationUtility.GetEditorCurve(source, binding); var loop = AnimationUtility.GetEditorCurve(clip, binding);
            if (loop == null) throw new Exception("Missing curve: " + binding.propertyName);
            for (int i = 0; i <= 18; i++) maxFrameError = Mathf.Max(maxFrameError, Mathf.Abs(loop.Evaluate(i / rate) - original.Evaluate((First + (i <= Span ? i : 18 - i)) / rate)));
            for (int i = 0; i <= 180; i++) maxMirrorError = Mathf.Max(maxMirrorError, Mathf.Abs(loop.Evaluate(i / (10f * rate)) - loop.Evaluate((180 - i) / (10f * rate))));
            var keys = loop.keys;
            if (Mathf.Abs(keys[0].value - keys[keys.Length - 1].value) > .0001f
                || Mathf.Abs(keys[0].outTangent) > .0001f || Mathf.Abs(keys[keys.Length - 1].inTangent) > .0001f
                || Mathf.Abs(keys[Span].inTangent) > .0001f || Mathf.Abs(keys[Span].outTangent) > .0001f)
                throw new Exception("Loop/reversal must have matching poses and zero velocity: " + binding.propertyName);
        }
        Check(maxFrameError < .0001f && maxMirrorError < .0001f, "Exact forward/reverse frames and continuous seams: errors=" + maxFrameError + "/" + maxMirrorError);
        var controller = Controller(); var machine = controller.layers[0].stateMachine;
        var jump = machine.states.Single(s => s.state.name == "Jump").state; var fall = machine.states.Single(s => s.state.name == "Fall").state;
        Check(fall.motion == clip && jump.transitions.Length == 1 && jump.transitions[0].destinationState == fall
            && jump.transitions[0].hasExitTime && jump.transitions[0].exitTime == 1f, "Animator plays original Jump once and automatically enters Fall");
        var main = SceneManager.GetActiveScene(); bool dirty = main.isDirty;
        var isolated = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(isolated);
        var errors = new List<string>(); Application.LogCallback capture = (message, trace, type) => { if (type == LogType.Error || type == LogType.Exception) errors.Add(message); };
        Application.logMessageReceived += capture;
        try
        {
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FarmingIsland/Prefabs/Characters/Player.prefab")).GetComponent<PlayerController>();
            player.transform.position = new Vector3(1000, 20, 1000); Call(player, "Awake");
            var animator = player.GetComponent<Animator>(); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.fireEvents = false; animator.Rebind(); animator.Update(0);
            Set(player, "isGrounded", false); Set(player, "isSwimming", false); Set(player, "movement", Vector3.zero); Call(player, "UpdateLocomotionAnimator");
            Advance(animator, .2f); Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Jump")
                || animator.GetNextAnimatorStateInfo(0).IsName("Base Layer.Jump"), "Actual PlayerController begins Jump while airborne");
            Advance(animator, source.length + 3 * clip.length); Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Fall")
                && animator.GetCurrentAnimatorStateInfo(0).loop && animator.GetCurrentAnimatorStateInfo(0).normalizedTime > 2, "Actual Animator continues Fall over multiple cycles instead of holding Jump");
            Set(player, "movement", Vector3.right); Call(player, "UpdateLocomotionAnimator"); Advance(animator, clip.length);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Fall"), "Movement input does not interrupt aerial loop");
            Set(player, "isGrounded", true); Call(player, "UpdateLocomotionAnimator"); Advance(animator, .4f);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Move"), "Landing with input resumes Move through original PlayerController logic");
            Set(player, "isGrounded", false); Set(player, "movement", Vector3.zero); Call(player, "UpdateLocomotionAnimator"); Advance(animator, source.length + .3f);
            Set(player, "isSwimming", true); Call(player, "UpdateLocomotionAnimator"); Advance(animator, .4f);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Swimming"), "Falling into water resumes existing Swimming");
            Set(player, "isSwimming", false); Call(player, "UpdateLocomotionAnimator"); Advance(animator, .2f);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Jump")
                || animator.GetNextAnimatorStateInfo(0).IsName("Base Layer.Jump"), "Jumping out of water restarts original Jump");
            Set(player, "isGrounded", true); Call(player, "UpdateLocomotionAnimator"); Advance(animator, .4f);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle"), "Landing without input resumes Idle");
            foreach (float landingTime in new[] { source.length - .02f, source.length + .02f })
            {
                foreach (bool water in new[] { false, true })
                {
                    animator.Play(Animator.StringToHash("Base Layer.Jump"), 0, 0); animator.Update(0);
                    Set(player, "isGrounded", false); Set(player, "isSwimming", false); Set(player, "movement", Vector3.zero);
                    Set(player, "locomotionMode", Enum.Parse(Get(player, "locomotionMode").GetType(), "Jumping"));
                    Advance(animator, landingTime); Set(player, "isGrounded", !water); Set(player, "isSwimming", water);
                    Call(player, "UpdateLocomotionAnimator"); Advance(animator, .5f);
                    var current = animator.GetCurrentAnimatorStateInfo(0); var next = animator.GetNextAnimatorStateInfo(0);
                    Report.AppendLine("Boundary state: current=" + current.fullPathHash + "/" + current.normalizedTime + ", next=" + next.fullPathHash
                        + "/" + next.normalizedTime + ", transitioning=" + animator.IsInTransition(0) + ", playerMode=" + Get(player, "locomotionMode"));
                    string expected = water ? "Base Layer.Swimming" : "Base Layer.Idle";
                    Check(current.IsName(expected) || next.IsName(expected),
                        "Landing/water around Jump->Fall boundary selects correct blend target: " + landingTime + "/" + water);
                    Advance(animator, .6f);
                    Check(animator.GetCurrentAnimatorStateInfo(0).IsName(expected) && !animator.IsInTransition(0),
                        "Original CrossFade completes and stays in landing/water state: " + landingTime + "/" + water);
                }
            }
            Check(AnimationUtility.GetAnimationEvents(clip).Length == 0, "FallLoop repeats without copying footsteps or other gameplay events");
            PoseCheck(player, source, clip);
            Call(player, "OnDisable");
        }
        finally { SceneManager.SetActiveScene(main); EditorSceneManager.CloseScene(isolated, true); Application.logMessageReceived -= capture; }
        Check(errors.Count == 0, "No Unity errors/exceptions: " + string.Join("; ", errors));
        Check(SceneManager.GetActiveScene() == main && main.isDirty == dirty, "Original scene restored and unchanged");
    }
    static void RenderStrip(PlayerController player, PlayableGraph graph, AnimationPlayableOutput output, AnimationClipPlayable clip, float rate)
    {
        const int width = 224, height = 280, count = 7;
        var camera = new GameObject("Isolated pose camera").AddComponent<Camera>();
        camera.scene = player.gameObject.scene; camera.enabled = false; camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.10f, .12f, .18f); camera.orthographic = true; camera.orthographicSize = 1.05f;
        camera.allowHDR = false; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 15f;
        camera.transform.position = player.transform.position + new Vector3(3, 1.7f, -4);
        camera.transform.LookAt(player.transform.position + Vector3.up * 1f);
        var light = new GameObject("Isolated pose light").AddComponent<Light>(); light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(35, -40, 0); light.intensity = 1.2f; light.shadows = LightShadows.None;
        var texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32); texture.Create(); camera.targetTexture = texture;
        var frame = new Texture2D(width, height, TextureFormat.RGB24, false); var strip = new Texture2D(width * count, height, TextureFormat.RGB24, false);
        var oldActive = RenderTexture.active;
        // Multiple poses in one Editor tick need CPU snapshots to bypass the renderer's per-frame skinning cache.
        var skins = player.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r.sharedMesh != null).ToArray();
        var meshes = new Mesh[skins.Length]; var snapshots = new GameObject[skins.Length];
        for (int i = 0; i < skins.Length; i++)
        {
            meshes[i] = new Mesh(); snapshots[i] = new GameObject("Isolated baked pose"); snapshots[i].transform.SetParent(skins[i].transform, false);
            snapshots[i].AddComponent<MeshFilter>().sharedMesh = meshes[i]; snapshots[i].AddComponent<MeshRenderer>().sharedMaterials = skins[i].sharedMaterials;
            skins[i].enabled = false;
        }
        try
        {
            output.SetSourcePlayable(clip);
            for (int i = 0; i < count; i++)
            {
                clip.SetTime(i * 3f / rate); graph.Evaluate(0);
                for (int m = 0; m < skins.Length; m++) skins[m].BakeMesh(meshes[m]);
                camera.Render(); camera.Render(); RenderTexture.active = texture;
                frame.ReadPixels(new Rect(0, 0, width, height), 0, 0); frame.Apply(); strip.SetPixels(i * width, 0, width, height, frame.GetPixels());
            }
            strip.Apply(); File.WriteAllBytes(Path.Combine(Root, "tmp/fall-loop-poses.png"), strip.EncodeToPNG());
            Report.AppendLine("Rendered actual player poses: source frames15,18,21,24,21,18,15");
        }
        finally
        {
            for (int i = 0; i < skins.Length; i++) { skins[i].enabled = true; Object.DestroyImmediate(snapshots[i]); Object.DestroyImmediate(meshes[i]); }
            RenderTexture.active = oldActive; camera.targetTexture = null; texture.Release(); Object.DestroyImmediate(texture);
            Object.DestroyImmediate(frame); Object.DestroyImmediate(strip); Object.DestroyImmediate(camera.gameObject); Object.DestroyImmediate(light.gameObject);
        }
    }
    static void PoseCheck(PlayerController player, AnimationClip source, AnimationClip clip)
    {
        var animator = player.GetComponent<Animator>(); animator.runtimeAnimatorController = null;
        var bones = Enumerable.Range(0, (int)HumanBodyBones.LastBone).Select(i => animator.GetBoneTransform((HumanBodyBones)i)).Where(t => t != null).ToArray();
        var graph = PlayableGraph.Create("Isolated fall pose validation"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var original = AnimationClipPlayable.Create(graph, source); original.SetSpeed(0); original.SetApplyFootIK(false);
        var loop = AnimationClipPlayable.Create(graph, clip); loop.SetSpeed(0); loop.SetApplyFootIK(false);
        var output = AnimationPlayableOutput.Create(graph, "Pose", animator); graph.Play();
        float maxAngle = 0f, maxMotion = 0f; bool moved = false; Quaternion[] first = null;
        try
        {
            for (int i = 0; i <= Span * 2; i++)
            {
                output.SetSourcePlayable(original); original.SetTime((First + (i <= Span ? i : Span * 2 - i)) / source.frameRate); graph.Evaluate(0);
                var pose = bones.Select(b => b.localRotation).ToArray();
                output.SetSourcePlayable(loop); loop.SetTime(i / source.frameRate); graph.Evaluate(0);
                for (int b = 0; b < bones.Length; b++) maxAngle = Mathf.Max(maxAngle, Quaternion.Angle(pose[b], bones[b].localRotation));
                if (first == null) first = bones.Select(b => b.localRotation).ToArray();
                else for (int b = 0; b < bones.Length; b++)
                {
                    float delta = Quaternion.Angle(first[b], bones[b].localRotation); maxMotion = Mathf.Max(maxMotion, delta);
                    if (delta > .1f) moved = true;
                }
            }
            Check(bones.Length > 20 && moved && maxAngle < .1f, "PlayableGraph retargeting verifies all 19 mirrored poses on actual player avatar; max bone error=" + maxAngle + ", pose motion=" + maxMotion);
            RenderStrip(player, graph, output, loop, source.frameRate);
        }
        finally { graph.Destroy(); }
    }
}
