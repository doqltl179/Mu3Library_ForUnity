// Measure faults of a VRChat avatar that performance ranks, the SDK's checks, and pictures of still poses miss.
//
// Copy this file to Assets/AvatarProbe/Editor/ of a COPY of the Unity project, and run one method at a time:
//
//     Unity.exe -batchmode -projectPath COPY -logFile probe.log -executeMethod AvatarProbe.Check -avatar Assets/My/Avatar.prefab
//
// -avatar names a prefab or a scene that holds the avatar. Leave out -quit and -nographics. The results are the lines of
// the log that start with "PROBE". The exit code is 0 without an ERROR, 1 with one, and 2 when the probe itself failed.
//
// Check   Components: PhysBones that move a human bone, visemes, eyelids, performance ranks.
// View    First person: the share of the screen that shows the inside of clothes, and the nearest surface, per view
//         position, pose, and direction. A modelled lining counts as an outside, so look at the pictures too.
//         Constraints do not run in it, so a helper bone stays unbent: judge the hips with Sit instead.
//         -view "x,y,z;x,y,z"  candidates; without it, the position that the avatar has
//         -pitch 0,45,80,90  -yaw 0,45  degrees down and to the side     -near 0.05  near clipping distance in meters
//         -out FOLDER  writes a picture per line, and eyes.png: the face, a red line at the height of the first
//         candidate, and a tick for each centimeter
// Crouch  Play mode: from standing to crouching, with the PhysBones and constraints and without them. The head has to
//         arrive at the same place.
// Sit     Play mode: the avatar sits down on a chair. For each mesh around the hips: how much of its thickness between the
//         hip joints and the waist is left, and how far its front and its back went in. When the thighs pull on more than
//         the region around the joints, the front folds in like a wedge. Each mesh is measured on its own, so trousers
//         below a coat count too; the pictures show only the outermost layer, so take them with and without the coat.
//         Where a coat opens, its hem moves up, or a thigh lies in front, there is no thickness to measure; the report
//         says at how many places, and only the pictures show a fault there. Hair or a strap that reaches the hips and is
//         one mesh with the body or the clothes counts as a part of them, so look at the pictures there too.
//         -out FOLDER  writes pictures of the hips, standing and sitting     -size 0.7  their height in meters
//         -clip proxy_sit  another pose with bent hips, from the SDK's ProxyAnim folder
// Walk    Play mode: the avatar stands, walks, stops, runs, stops, and turns around, and really moves forward. For each
//         PhysBone: how far it hangs away from where it hangs while standing, and how far it swings around that place.
//         A part that hangs far away and hardly swings is dragged along by the walk. For each PhysBone with a chain of
//         bones also: how much of what shows of it while standing is buried in the body or in the clothes on the way.
//         The angles do not tell that: a strap can hang at the right angle inside the chest. The arms and other loose
//         parts do not count as something to sink into.
//         -out FOLDER  writes pictures of the walk and the run, to look for a layer that comes through another one
//         -height 0.9  the middle of the pictures in meters     -size 1.2  their height in meters
//
// -on and -off name objects of the avatar, separated by commas, to switch before the test: use them for another outfit.
// -clips names other poses for View, from the SDK's ProxyAnim folder. Only the game itself shows the final result.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDKBase;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;
using Object = UnityEngine.Object;

public static class AvatarProbe
{
    const string Clips = "Packages/com.vrchat.avatars/Samples/AV3 Demo Assets/Animation/ProxyAnim/";
    const string Playing = "AvatarProbe.Playing";   // survives the reload of the scripts when play mode starts
    const string Mode = "AvatarProbe.Mode";
    const float InsideLimit = .5f;   // percent of the screen
    const float HeadLimit = .02f;   // meters
    const float DragLimit = 15;   // degrees that a loose part may hang away from its place while it hardly swings
    const float JumpLimit = 20;   // degrees that a loose part may turn from one frame to the next
    const float BuriedLimit = 10;   // percent of a loose part that may be inside the body or the clothes at any moment
    const float ThickLimit = 80;   // percent of the thickness above the hip joints that has to be left on a chair: 85 and more looked right, 75 and less caved in
    static int errors;

    static void Say(string text) => Debug.Log("PROBE " + text);
    static void Error(string text) { errors++; Say("ERROR " + text); }
    static void Warn(string text) => Say("WARNING " + text);

    static string Arg(string name, string fallback = "")
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-" + name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
    }

    static float[] Numbers(string text) => text.Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
    static string F(float value, string format = "F3") => value.ToString(format, CultureInfo.InvariantCulture);
    static string F(Vector3 v) => $"({F(v.x)}, {F(v.y)}, {F(v.z)})";

    static void Run(Action work)
    {
        if (!Application.isBatchMode) { Debug.LogError("AvatarProbe closes the Editor when it is done, so it runs only with -batchmode."); return; }
        errors = 0;
        try { work(); }
        catch (Exception e) { Say("FAILED " + e); EditorApplication.Exit(2); return; }
        if (!SessionState.GetBool(Playing, false)) Finish();
    }

    static void Finish()
    {
        Say(errors == 0 ? "done, no ERROR" : $"done, {errors} ERROR");
        EditorApplication.Exit(errors == 0 ? 0 : 1);
    }

    static VRCAvatarDescriptor Open()
    {
        string path = Arg("avatar");
        if (path.EndsWith(".unity")) EditorSceneManager.OpenScene(path);
        else
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new Exception($"-avatar {path}: no prefab or scene there");
            Object.Instantiate(prefab).name = prefab.name;
        }
        var found = Object.FindObjectsOfType<VRCAvatarDescriptor>();
        if (found.Length != 1) throw new Exception($"{path} holds {found.Length} active avatars, not one");
        var animator = found[0].GetComponent<Animator>();
        if (!animator || !animator.isHuman) throw new Exception("the avatar has no Animator with a humanoid rig");
        foreach (bool on in new[] { true, false })
            foreach (string name in Arg(on ? "on" : "off").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var named = found[0].GetComponentsInChildren<Transform>(true).Where(t => t.name == name.Trim()).ToList();
                if (named.Count == 0) throw new Exception($"-{(on ? "on" : "off")} {name}: the avatar has no object with this name");
                foreach (var t in named) t.gameObject.SetActive(on);
            }
        return found[0];
    }

    static Dictionary<Transform, HumanBodyBones> HumanBones(Animator animator)
    {
        var bones = new Dictionary<Transform, HumanBodyBones>();
        for (var b = HumanBodyBones.Hips; b < HumanBodyBones.LastBone; b++)
            if (animator.GetBoneTransform(b) is Transform t && t) bones[t] = b;
        return bones;
    }

    // ---------- Check

    public static void Check() => Run(() =>
    {
        var avatar = Open();
        var human = HumanBones(avatar.GetComponent<Animator>());
        CheckPhysBones(avatar, human);
        CheckFace(avatar);
        if ((avatar.transform.lossyScale - Vector3.one).magnitude > .001f) Warn($"the avatar is scaled by {F(avatar.transform.lossyScale)}: apply the scale before setting the view position");
        var head = human.First(b => b.Value == HumanBodyBones.Head).Key;
        Say($"view position {F(avatar.ViewPosition)}, head bone {F(avatar.transform.InverseTransformPoint(head.position))}: compare its height with the pupils in eyes.png of View");
        var pipeline = avatar.GetComponent<VRC.Core.PipelineManager>();
        Say(pipeline && !string.IsNullOrEmpty(pipeline.blueprintId) ? "has an avatar ID: an upload updates that avatar" : "has no avatar ID: an upload makes a new avatar");
        CheckRanks(avatar.gameObject);
    });

    static void CheckPhysBones(VRCAvatarDescriptor avatar, Dictionary<Transform, HumanBodyBones> human)
    {
        var movedBy = new Dictionary<Transform, string>();
        var constrained = new HashSet<Transform>(avatar.GetComponentsInChildren<VRCConstraintBase>(true).Select(c => c.TargetTransform ? c.TargetTransform : c.transform)
            .Concat(avatar.GetComponentsInChildren<IConstraint>(true).Select(c => ((Component)c).transform)));
        var all = avatar.GetComponentsInChildren<VRCPhysBone>(true);
        foreach (var bone in all)
        {
            var root = Root(bone);
            string name = $"PhysBone {bone.name} with the root {root.name}";
            var moved = Moved(root, Ignored(bone, all)).ToList();
            var body = moved.Where(human.ContainsKey).Select(t => t.name).ToList();
            if (body.Count > 0) Error($"{name}: moves the human bones {string.Join(", ", body.Take(5))}. The body trembles or does not follow a crouch; put an extra joint under the human bone and hang the loose bones on it");
            foreach (var t in moved)
            {
                if (constrained.Contains(t)) Error($"{name}: also moves {t.name}, which a constraint turns; put an extra joint between them");
                if (movedBy.TryGetValue(t, out string other)) Warn($"{t.name} is moved by two PhysBones, {other} and {bone.name}");
                movedBy[t] = bone.name;
            }
        }
        Say($"{movedBy.Count} bones are moved by PhysBones");
    }

    static Transform Root(VRCPhysBone bone) => bone.rootTransform ? bone.rootTransform : bone.transform;

    static HashSet<Transform> Ignored(VRCPhysBone bone, IEnumerable<VRCPhysBone> all)
    {
        var ignored = new HashSet<Transform>(bone.ignoreTransforms ?? new List<Transform>());
        if (bone.ignoreOtherPhysBones) ignored.UnionWith(all.Select(Root).Where(t => t != Root(bone)));
        return ignored;
    }

    static IEnumerable<Transform> Moved(Transform root, HashSet<Transform> ignored)
    {
        if (ignored.Contains(root)) yield break;
        yield return root;
        foreach (Transform child in root)
            foreach (var t in Moved(child, ignored)) yield return t;
    }

    static void CheckFace(VRCAvatarDescriptor avatar)
    {
        if (avatar.lipSync != VRC_AvatarDescriptor.LipSyncStyle.VisemeBlendShape) Warn($"lip sync is {avatar.lipSync}, so the visemes were not checked");
        else if (!avatar.VisemeSkinnedMesh) Error("lip sync has no face mesh");
        else
        {
            var names = Enum.GetNames(typeof(VRC_AvatarDescriptor.Viseme)).Where(n => n != "Count").ToArray();
            for (int i = 0; i < names.Length; i++)
            {
                string key = avatar.VisemeBlendShapes != null && i < avatar.VisemeBlendShapes.Length ? avatar.VisemeBlendShapes[i] : null;
                int index = string.IsNullOrEmpty(key) ? -1 : avatar.VisemeSkinnedMesh.sharedMesh.GetBlendShapeIndex(key);
                if (index < 0) Error($"viseme {names[i]}: the face mesh has no blend shape '{key}'");
            }
        }
        var eyes = avatar.customEyeLookSettings;
        if (!avatar.enableEyeLook || !eyes.leftEye || !eyes.rightEye) Warn("eye movement is off or lacks an eye bone");
        if (avatar.enableEyeLook && eyes.eyelidType == VRCAvatarDescriptor.EyelidType.Blendshapes)
        {
            // The descriptor stores numbers, which point to another shape when the order in the mesh changes. So name them.
            var mesh = eyes.eyelidsSkinnedMesh ? eyes.eyelidsSkinnedMesh.sharedMesh : null;
            var names = (eyes.eyelidsBlendshapes ?? new int[0]).Select(i => mesh && i >= 0 && i < mesh.blendShapeCount ? mesh.GetBlendShapeName(i) : "none").ToList();
            if (names.Count == 0 || names[0] == "none") Error("eyelids use blend shapes, but no blink is set");
            else Say($"eyelids: {string.Join(", ", names)} for blinking, looking up, and looking down; check that these are the right ones");
        }
    }

    static void CheckRanks(GameObject avatar)
    {
        var stats = new AvatarPerformanceStats(false);
        AvatarPerformance.CalculatePerformanceStats(avatar.name, avatar, stats, false);
        Say($"performance rank on PC: {stats.GetPerformanceRatingForCategory(AvatarPerformanceCategory.Overall)}");
        foreach (AvatarPerformanceCategory c in Enum.GetValues(typeof(AvatarPerformanceCategory)))
        {
            if (c == AvatarPerformanceCategory.None || c == AvatarPerformanceCategory.Overall || c == AvatarPerformanceCategory.AvatarPerformanceCategoryCount) continue;
            var rank = stats.GetPerformanceRatingForCategory(c);
            if (rank <= PerformanceRating.Good) continue;
            SDKPerformanceDisplay.GetSDKPerformanceInfoText(stats, c, out string text, out _, out _);
            Warn($"{c} is {rank}: {(text ?? "").Replace("\n", " ")}");
        }
    }

    // ---------- View

    const string InsideShader = @"Shader ""Hidden/AvatarProbe/Inside"" { SubShader { Cull Off Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include ""UnityCG.cginc""
float4 vert(float4 p : POSITION) : SV_POSITION { return UnityObjectToClipPos(p); }
fixed4 frag(fixed side : VFACE) : SV_Target { return side > 0 ? fixed4(0, 1, 0, 1) : fixed4(1, 0, 0, 1); }
ENDCG } } }";

    static AnimationClip Clip(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips + name + ".anim");
        return clip ? clip : throw new Exception($"no animation {name} in {Clips}");
    }

    static Camera NewCamera(int width, int height)
    {
        var camera = new GameObject("probe camera").AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.5f, .6f, .75f);
        camera.allowHDR = false;
        camera.targetTexture = new RenderTexture(width, height, 24);
        camera.aspect = width / (float)height;
        return camera;
    }

    static Texture2D Picture(Camera camera)
    {
        camera.Render();
        var target = camera.targetTexture;
        RenderTexture.active = target;
        var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        picture.Apply();
        return picture;
    }

    /// Only the avatar, in a light that falls on its front when it faces `heading`.
    static void Stage(Transform body, float heading)
    {
        foreach (var other in Object.FindObjectsOfType<Renderer>().Where(r => !r.transform.IsChildOf(body))) other.enabled = false;
        var light = new GameObject("probe light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, heading + 150, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white * .4f;
    }

    static void Save(Texture2D picture, string path) { File.WriteAllBytes(path, picture.EncodeToPNG()); Object.DestroyImmediate(picture); }

    public static void View() => Run(() =>
    {
        var avatar = Open();
        var body = avatar.transform;
        body.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Stage(body, 0);
        foreach (var c in avatar.GetComponentsInChildren<VRCConstraintBase>()) c.enabled = false;   // they do not run outside play mode
        var head = avatar.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
        Vector3 headAt = head.position;
        Quaternion headTurn = head.rotation;
        var views = Arg("view").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(Numbers).Select(v => new Vector3(v[0], v[1], v[2])).ToList();
        if (views.Count == 0) views.Add(avatar.ViewPosition);
        string folder = Arg("out");
        if (folder != "") { Directory.CreateDirectory(folder); Eyes(views[0], Path.Combine(folder, "eyes.png")); }
        var meshes = avatar.GetComponentsInChildren<Renderer>().Where(r => r.enabled && (r is SkinnedMeshRenderer || r is MeshRenderer)).ToList();
        var camera = NewCamera(folder == "" ? 256 : 640, folder == "" ? 144 : 360);
        camera.fieldOfView = 60;
        camera.nearClipPlane = Numbers(Arg("near", "0.05"))[0];
        var shader = ShaderUtil.CreateShaderAsset(InsideShader, false);
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("the shader that marks the inside did not compile");
        var inside = new Material(shader);
        var rest = avatar.GetComponentsInChildren<Transform>().ToDictionary(t => t, t => (t.localPosition, t.localRotation, t.localScale));
        var worst = new float[views.Count];
        bool first = true;
        foreach (string name in Arg("clips", "proxy_stand_still,proxy_crouch_still,proxy_low_crawl_still,proxy_sit").Split(','))
            foreach (float yaw in Numbers(Arg("yaw", "0,45")))
                foreach (float pitch in Numbers(Arg("pitch", "0,45,80,90")))
                {
                    foreach (var r in rest) { r.Key.localPosition = r.Value.localPosition; r.Key.localRotation = r.Value.localRotation; r.Key.localScale = r.Value.localScale; }
                    Clip(name).SampleAnimation(avatar.gameObject, 0);
                    body.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    // The game turns the camera around the head bone and hides the head from its wearer.
                    var look = Quaternion.Euler(pitch, yaw, 0);
                    head.rotation = look * headTurn;
                    var baked = Bake(meshes, head);
                    var points = baked.SelectMany(b => Points(b)).ToList();
                    for (int i = 0; i < views.Count; i++)
                    {
                        camera.transform.SetPositionAndRotation(head.position + look * (views[i] - headAt), look);
                        if (first) { camera.Render(); first = false; }   // new objects are missing from the first picture
                        string file = $"{name}_down{pitch:F0}_side{yaw:F0}_{i}.png";
                        if (folder != "") Save(Picture(camera), Path.Combine(folder, file));
                        foreach (var b in baked) b.sharedMaterials = b.sharedMaterials.Select(_ => inside).ToArray();
                        var marked = Picture(camera);
                        float share = marked.GetPixels32().Count(p => p.r > 200 && p.g < 60 && p.b < 60) * 100f / (marked.width * marked.height);
                        Object.DestroyImmediate(marked);
                        foreach (var b in baked) b.sharedMaterials = materials[b];
                        worst[i] = Mathf.Max(worst[i], share);
                        Say($"{name} down {pitch:F0} side {yaw:F0} view {F(views[i])}: inside {F(share, "F1")}% of the screen, nearest surface {Nearest(points, camera)}");
                    }
                    foreach (var b in baked) { Object.DestroyImmediate(b.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(b.gameObject); }
                    materials.Clear();
                }
        for (int i = 0; i < views.Count; i++)
            if (worst[i] > InsideLimit) Warn($"view {F(views[i])} shows the inside on up to {F(worst[i], "F1")}% of the screen");
            else Say($"view {F(views[i])}: at most {F(worst[i], "F1")}% inside");
    });

    static readonly Dictionary<MeshRenderer, Material[]> materials = new Dictionary<MeshRenderer, Material[]>();

    // A skinned mesh is computed once per frame, so several poses in one frame need meshes made from each pose.
    static List<MeshRenderer> Bake(List<Renderer> meshes, Transform head)
    {
        var scale = head.localScale;
        head.localScale = Vector3.one * .0001f;
        var result = new List<MeshRenderer>();
        foreach (var r in meshes)
        {
            if (!(r is SkinnedMeshRenderer) && r.transform.IsChildOf(head)) { r.enabled = false; continue; }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var copy = new GameObject("baked");
            if (r is SkinnedMeshRenderer skinned) skinned.BakeMesh(mesh, true);
            else { Object.DestroyImmediate(mesh); mesh = Object.Instantiate(r.GetComponent<MeshFilter>().sharedMesh); }
            copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
            copy.transform.localScale = r.transform.lossyScale;
            copy.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = copy.AddComponent<MeshRenderer>();
            materials[renderer] = renderer.sharedMaterials = r.sharedMaterials;
            r.enabled = false;
            result.Add(renderer);
        }
        head.localScale = scale;
        return result;
    }

    static IEnumerable<Vector3> Points(MeshRenderer renderer)
    {
        var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
        var place = renderer.transform.localToWorldMatrix;
        var vertices = mesh.vertices;
        return mesh.triangles.Distinct().Select(i => place.MultiplyPoint3x4(vertices[i]));
    }

    static string Nearest(List<Vector3> points, Camera camera)
    {
        float nearest = float.MaxValue, up = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2), side = up * camera.aspect;
        var turn = Quaternion.Inverse(camera.transform.rotation);
        foreach (var p in points)
        {
            var v = turn * (p - camera.transform.position);
            if (v.z > 0 && Mathf.Abs(v.x) < side * v.z + .01f && Mathf.Abs(v.y) < up * v.z + .01f) nearest = Mathf.Min(nearest, v.z);
        }
        return nearest == float.MaxValue ? "none" : F(nearest * 100, "F1") + " cm";
    }

    static void Eyes(Vector3 view, string path)
    {
        var camera = NewCamera(800, 400);
        camera.orthographic = true;
        camera.orthographicSize = .07f;
        camera.nearClipPlane = .01f;
        camera.transform.SetPositionAndRotation(new Vector3(0, view.y, 1), Quaternion.Euler(0, 180, 0));
        camera.Render();
        var picture = Picture(camera);
        int middle = picture.height / 2;
        for (int x = 0; x < picture.width; x++) picture.SetPixel(x, middle, Color.red);
        for (int cm = -6; cm <= 6; cm++)
            for (int x = 0; x < 14; x++) picture.SetPixel(x, middle + Mathf.RoundToInt(cm * picture.height / 14f), Color.red);
        Save(picture, path);
        Object.DestroyImmediate(camera.gameObject);
    }

    // ---------- Crouch

    static readonly List<Animator> pair = new List<Animator>();
    static int start;
    static bool crouched;
    static float stood;
    static double deadline;

    public static void Crouch() => Run(() => StartPlaying("Crouch"));

    static void StartPlaying(string mode)
    {
        Open();
        SessionState.SetBool(Playing, true);
        SessionState.SetString(Mode, mode);
        EditorSettings.enterPlayModeOptionsEnabled = false;
        Continue();
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Continue()
    {
        if (!Application.isBatchMode || !SessionState.GetBool(Playing, false)) return;
        string mode = SessionState.GetString(Mode, "");
        deadline = EditorApplication.timeSinceStartup + (mode == "Walk" ? 600 : 120);
        EditorApplication.update += mode == "Walk" ? WalkStep : mode == "Sit" ? SitStep : (EditorApplication.CallbackFunction)Step;
    }

    static void Stop(EditorApplication.CallbackFunction step, Exception e = null)
    {
        EditorApplication.update -= step;
        SessionState.SetBool(Playing, false);
        if (e == null) { Finish(); return; }
        Say("FAILED " + e);
        EditorApplication.Exit(2);
    }

    static void Step()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("play mode did not start or did not get through both poses in two minutes");
            if (!EditorApplication.isPlaying) return;
            if (pair.Count == 0) { SetUp(); start = Time.frameCount; return; }
            if (Time.frameCount - start < 180) return;
            if (!crouched)
            {
                stood = Compare("standing");
                foreach (var a in pair) Play(a, "proxy_crouch_still");
                crouched = true;
                start = Time.frameCount;
                return;
            }
            float height = Compare("crouching");
            if (height > stood * .85f) Error($"even without PhysBones and constraints the head only came down from {F(stood)} m to {F(height)} m, so the crouch did not play and nothing was tested");
            Stop(Step);
        }
        catch (Exception e) { Stop(Step, e); }
    }

    static void SetUp()
    {
        Time.captureDeltaTime = 1 / 60f;
        var original = Object.FindObjectOfType<VRCAvatarDescriptor>().gameObject;
        original.SetActive(false);
        for (int i = 0; i < 2; i++)
        {
            var copy = Object.Instantiate(original, new Vector3(3 * i, 0, 0), Quaternion.identity);
            if (i == 1)
            {
                foreach (var c in copy.GetComponentsInChildren<VRCPhysBone>(true)) Object.DestroyImmediate(c);
                foreach (var c in copy.GetComponentsInChildren<VRCConstraintBase>(true)) Object.DestroyImmediate(c);
                foreach (var c in copy.GetComponentsInChildren<IConstraint>(true)) Object.DestroyImmediate((Component)c);
            }
            copy.SetActive(true);
            var animator = copy.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // without a window nothing is visible, and the animation would stop
            animator.applyRootMotion = false;
            pair.Add(animator);
            Play(animator, "proxy_stand_still");
        }
    }

    // Most clips of the SDK say nothing about the feet, and foot IK would then pull them up to the hips.
    static void Play(Animator animator, string clip) => AnimationPlayableUtilities.PlayClip(animator, Clip(clip), out _).SetApplyFootIK(false);

    /// The height of the head without PhysBones and constraints.
    static float Compare(string pose)
    {
        Vector3 Head(Animator a) => a.transform.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.Head).position);
        Vector3 with = Head(pair[0]), without = Head(pair[1]);
        float apart = (with - without).magnitude;
        string text = $"{pose}: the head is {F(with.y)} m high, {F(without.y)} m without PhysBones and constraints, {F(apart * 100, "F1")} cm apart";
        if (apart > HeadLimit) Error(text + ". A PhysBone or a constraint holds the body back; see Check");
        else Say(text);
        return without.y;
    }

    // ---------- Sit

    // For each mesh, rays from the front and from the back: where they end, per place above the hip joints. All lengths are
    // meters along the direction in which the pelvis faces, from the hips bone.
    class Pelvis { public float[] faces; public readonly List<Place> places = new List<Place>(); }
    class Place { public string at; public float front, back; public int frontFace, backFace; public float Thick => front - back; }

    static Dictionary<string, Pelvis> stands;
    static Quaternion hipsTurn;
    static Vector3 thigh;

    public static void Sit() => Run(() => StartPlaying("Sit"));

    static void SitStep()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("play mode did not start or did not get through both poses in two minutes");
            if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;   // the Editor can update twice in one frame
            lastFrame = Time.frameCount;
            if (!walker) { SetUpWalker("0.7"); start = Time.frameCount; return; }
            if (Time.frameCount - start < 2 * Rate) return;
            var hip = walker.GetBoneTransform(HumanBodyBones.Hips);
            if (stands == null)
            {
                hipsTurn = Quaternion.Inverse(hip.rotation) * walker.transform.rotation;
                thigh = Thigh(hip);
                stands = Thickness(hip);
                FilmHips("standing");
                Play(walker, Arg("clip", "proxy_sit"));
                start = Time.frameCount;
                return;
            }
            float bent = Vector3.Angle(thigh, Thigh(hip));
            Say($"the thighs are bent by {F(bent, "F0")} degrees");
            if (bent < 60) Error("this is less than on a chair, so the clip did not play or is another pose, and nothing was tested");
            else ReportSit(Thickness(hip));
            FilmHips("sitting");
            Stop(SitStep);
        }
        catch (Exception e) { Stop(SitStep, e); }
    }

    /// The direction of the left thigh, seen from the pelvis.
    static Vector3 Thigh(Transform hip) =>
        Quaternion.Inverse(hip.rotation) * (walker.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position - walker.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position);

    /// The rays turn with the pelvis. The arms do not count: on a chair the hands lie in front of the hips.
    static Dictionary<string, Pelvis> Thickness(Transform hip)
    {
        var body = hip.rotation * hipsTurn;
        Vector3 forward = body * Vector3.forward;
        var arms = Arms();
        var found = new Dictionary<string, Pelvis>();
        var one = new Mesh();
        var surface = new GameObject("probe hips").AddComponent<MeshCollider>();
        bool backs = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        foreach (var renderer in walker.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.sharedMesh && r.sharedMesh.boneWeights.Length > 0))
        {
            var joints = renderer.bones;
            var counts = renderer.sharedMesh.boneWeights.Select(w => On(w, joints, arms) < .5f).ToArray();
            var all = renderer.sharedMesh.triangles;
            var corners = Enumerable.Range(0, all.Length / 3).Where(t => counts[all[3 * t]] && counts[all[3 * t + 1]] && counts[all[3 * t + 2]])
                .SelectMany(t => new[] { all[3 * t], all[3 * t + 1], all[3 * t + 2] }).ToArray();
            if (corners.Length == 0) continue;
            renderer.BakeMesh(one, true);
            var world = renderer.transform.localToWorldMatrix;
            var points = one.vertices.Select(v => world.MultiplyPoint3x4(v)).ToArray();
            var solid = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = points, triangles = corners };
            surface.sharedMesh = solid;
            string name = renderer.name;
            while (found.ContainsKey(name)) name += "'";
            float Along(Vector3 point) => Vector3.Dot(point - hip.position, forward);
            var pelvis = found[name] = new Pelvis { faces = Enumerable.Range(0, corners.Length / 3).Select(t => Along((points[corners[3 * t]] + points[corners[3 * t + 1]] + points[corners[3 * t + 2]]) / 3)).ToArray() };
            foreach (bool left in new[] { true, false })
            {
                var joint = walker.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg).position;
                float unit = Vector3.Distance(joint, walker.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg).position);
                foreach (float side in new[] { 0, .07f })
                    for (int up = 0; up <= 12; up++)   // from the joint to a third of the length of the thigh above it, which is about the waist
                    {
                        var at = joint + body * new Vector3((left ? -side : side) * unit, up * unit / 36, 0);
                        var place = new Place { at = $"{F(up * unit / 36 * 100, "F0")} cm above the {(left ? "left" : "right")} hip joint", frontFace = -1, backFace = -1 };
                        if (surface.Raycast(new Ray(at + forward * unit * 3, -forward), out var hit, unit * 6)) { place.front = Along(hit.point); place.frontFace = hit.triangleIndex; }
                        if (surface.Raycast(new Ray(at - forward * unit * 3, forward), out hit, unit * 6)) { place.back = Along(hit.point); place.backFace = hit.triangleIndex; }
                        pelvis.places.Add(place);
                    }
            }
            surface.sharedMesh = null;
            Object.DestroyImmediate(solid);
        }
        Physics.queriesHitBackfaces = backs;
        Object.DestroyImmediate(one);
        Object.DestroyImmediate(surface.gameObject);
        return found;
    }

    static void ReportSit(Dictionary<string, Pelvis> sits)
    {
        float unit = thigh.magnitude;
        int measured = 0;
        foreach (var name in stands.Keys)
        {
            // A strap, or cloth on one side only, has no thickness of its own, and at the rim of the body a few millimeters count too much
            var all = stands[name].places.Zip(sits[name].places, (was, now) => (was, now)).Where(p => p.was.frontFace >= 0 && p.was.backFace >= 0 && p.was.Thick > unit * .25f).ToList();
            // A ray that enters through an opening, or below a hem that moved up, ends on what was the other side while standing
            float Stood(int face) => stands[name].faces[face];
            // On a chair the thighs lie in front of the lowest places, and the ray ends on the knee
            var both = all.Where(p => p.now.Thick < p.was.Thick * 1.5f && p.now.frontFace >= 0 && p.now.backFace >= 0 && Stood(p.now.frontFace) > (p.was.front + p.was.back) / 2 && Stood(p.now.backFace) < (p.was.front + p.was.back) / 2).ToList();
            if (all.Count == 0) continue;
            string open = both.Count < all.Count ? $" ({all.Count - both.Count} of {all.Count} places are open or behind a thigh on a chair and were not measured)" : "";
            if (both.Count == 0) { Say(name + open); continue; }
            measured++;
            float Left((Place was, Place now) p) => p.now.Thick * 100 / p.was.Thick;
            var worst = both.OrderBy(Left).First();
            string text = $"{name}: at least {F(Left(worst), "F0")}% of the thickness above the hip joints is left, {worst.was.at}, where the front went in by {F((worst.was.front - worst.now.front) * 100, "F1")} cm and the back by {F((worst.now.back - worst.was.back) * 100, "F1")} cm{open}";
            if (Left(worst) < ThickLimit) Warn(text + ". The thigh pulls on the pelvis: keep its weights to the region around the joint, and let a helper bone between the two take the fold");
            else Say(text);
        }
        if (measured == 0) Warn("no mesh has a front and a back above the hip joints, or every place is open or behind a thigh, so nothing was measured");
    }

    static void FilmHips(string pose)
    {
        if (!filming) return;
        var hip = walker.GetBoneTransform(HumanBodyBones.Hips);
        filming.Render();   // new objects are missing from the first picture
        foreach (var (side, up) in new[] { (0, 25), (45, 25), (90, 0), (180, 0) })
        {
            var look = Quaternion.Euler(up, walker.transform.eulerAngles.y + 180 - side, 0);
            filming.transform.SetPositionAndRotation(hip.position - look * Vector3.forward * 3, look);
            Save(Picture(filming), Path.Combine(Arg("out"), $"{pose}_{side:D3}.png"));
        }
    }

    // ---------- Walk

    // The clips of the SDK for walking and running hold a single frame, so the steps are made here.
    // Seconds, meters per second, double steps per second, degrees of thigh, knee, and arm, meters up and down, degrees turned.
    static readonly (string name, float time, float speed, float pace, float thigh, float knee, float arm, float bob, float turn)[] Gaits =
    {
        ("standing", 2, 0, 0, 0, 0, 0, 0, 0), ("walking", 4, 1.8f, .95f, 24, 45, 22, .02f, 0), ("stopping", 2, 0, 0, 0, 0, 0, 0, 0),
        ("running", 4, 4, 1.4f, 42, 85, 38, .042f, 0), ("stopping after the run", 2, 0, 0, 0, 0, 0, 0, 0), ("turning around", 2, 0, 0, 0, 0, 0, 0, 180),
    };
    const int Rate = 120;   // pictures per second. At 60, some frames hold two steps of the PhysBones, and the values jump
    const float Settle = 1;   // seconds of each gait that are not measured, since the avatar is still changing its speed

    class Loose { public string name; public Transform frame, top, tip; public Vector3 end, last; public readonly Dictionary<int, List<Vector3>> seen = new Dictionary<int, List<Vector3>>(); public float jump; public string jumpAt; }

    static readonly List<Loose> loose = new List<Loose>();
    static readonly Dictionary<HumanBodyBones, Quaternion> standing = new Dictionary<HumanBodyBones, Quaternion>();
    static Animator walker;
    static Vector3 hips, walked;
    static float phase, heading;
    static int gait, tick, lastFrame;
    static Camera filming;

    // A loose part that shows its surface, and the skinned meshes that it can sink into
    class Hanging { public string name; public readonly List<(int mesh, int vertex)> points = new List<(int, int)>(); public int[][] open; public readonly Dictionary<int, List<float>> buried = new Dictionary<int, List<float>>(); public float deepest; }

    static readonly List<Hanging> hanging = new List<Hanging>();
    static readonly List<(SkinnedMeshRenderer renderer, int[] solid)> skins = new List<(SkinnedMeshRenderer, int[])>();
    static MeshCollider solid;
    static Mesh baked;
    static Vector3[] outwards;
    const int Ways = 24;

    public static void Walk() => Run(() => StartPlaying("Walk"));

    static void WalkStep()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("play mode did not start or did not get through the walk in ten minutes");
            if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;   // the Editor can update twice in one frame
            lastFrame = Time.frameCount;
            if (!walker) { SetUpWalker("1.2"); start = Time.frameCount; return; }
            if (Time.frameCount - start < 60) return;
            if (standing.Count == 0) TakeOver();
            else Measure();
            if (++tick >= Gaits[gait].time * Rate) { gait++; tick = 0; }
            if (gait == Gaits.Length) { ReportWalk(); Stop(WalkStep); return; }
            Move();
        }
        catch (Exception e) { Stop(WalkStep, e); }
    }

    static void SetUpWalker(string size)
    {
        Time.captureDeltaTime = 1f / Rate;
        walker = Object.FindObjectOfType<VRCAvatarDescriptor>().GetComponent<Animator>();
        walker.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        walker.applyRootMotion = false;
        Play(walker, "proxy_stand_still");
        if (Arg("out") == "") return;
        Directory.CreateDirectory(Arg("out"));
        filming = NewCamera(360, 480);
        filming.orthographic = true;
        filming.orthographicSize = Numbers(Arg("size", size))[0] / 2;
        filming.nearClipPlane = .01f;
        Stage(walker.transform, walker.transform.eulerAngles.y);
    }

    /// Keep the standing pose, and move the bones by hand from here on.
    static void TakeOver()
    {
        walker.enabled = false;
        var root = walker.transform;
        foreach (var bone in new[] { HumanBodyBones.Spine, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
                                     HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm })
            standing[bone] = Quaternion.Inverse(root.rotation) * walker.GetBoneTransform(bone).rotation;
        hips = root.InverseTransformPoint(walker.GetBoneTransform(HumanBodyBones.Hips).position);
        walked = root.position;
        heading = root.eulerAngles.y;
        var all = walker.GetComponentsInChildren<VRCPhysBone>(true);
        foreach (var bone in all)
        {
            if (!bone.isActiveAndEnabled) { Say($"{bone.name}: this PhysBone is switched off, so it was not measured; -on and -off switch the object that holds it"); continue; }
            int before = loose.Count;
            var from = Root(bone);
            var moved = Moved(from, Ignored(bone, all)).ToList();
            bool fixedRoot = moved.Count(t => t.parent == from) > 1 && bone.multiChildType == VRC.Dynamics.VRCPhysBoneBase.MultiChildType.Ignore;
            foreach (var tip in moved.Where(t => !moved.Any(o => o.parent == t)))
            {
                var top = tip;
                while (top != from && !(fixedRoot && top.parent == from)) top = top.parent;
                if (top == tip && bone.endpointPosition == Vector3.zero) continue;   // nothing hangs on this bone
                loose.Add(new Loose { name = $"{bone.name}, {top.name}" + (tip == top ? "" : $" to {tip.name}"), frame = from.parent, top = top, tip = tip, end = bone.endpointPosition });
            }
            if (loose.Count == before) Warn($"{bone.name}: this PhysBone moves nothing that could be measured. A single bone needs an Endpoint Position to swing");
        }
        if (loose.Count == 0) Say("no PhysBone was measured");
        SetUpBuried(all.Where(b => b.isActiveAndEnabled).Select(b => (b.name, moved: new HashSet<Transform>(Moved(Root(b), Ignored(b, all))))).ToList());
    }

    /// Hair, hems, and straps are chains of bones. A PhysBone with one bone per chain moves a part of the body, such as the
    /// chest: other parts can sink into it. The arms swing past hems and straps and cover them for a moment, so they do not count.
    static void SetUpBuried(List<(string name, HashSet<Transform> moved)> bones)
    {
        var found = walker.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.sharedMesh && r.sharedMesh.boneWeights.Length > 0).ToList();
        var used = new HashSet<Transform>(found.SelectMany(r => r.sharedMesh.boneWeights.SelectMany(w => new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
            .Where(w => w.Item2 > .1f).Select(w => w.Item1).Distinct().Select(i => r.bones[i]).Where(t => t)));
        var chains = bones.Where(b => b.moved.Any(t => used.Contains(t) && Above(t, b.moved).Any(used.Contains))).ToList();
        foreach (var b in bones.Except(chains))
            Say($"{b.name}: " + (b.moved.Any(used.Contains) ? "no chain of two bones with weights, so it counts as a part of the body and was not tested for sinking into it"
                                                            : "no skinned mesh that is switched on hangs on it, so it was not tested for sinking into the body"));
        if (chains.Count == 0) return;
        var hangs = new HashSet<Transform>(chains.SelectMany(b => b.moved));
        var arms = Arms();
        var all = chains.Select(b => new Hanging { name = b.name }).ToList();
        for (int m = 0; m < found.Count; m++)
        {
            var mesh = found[m].sharedMesh;
            var weights = mesh.boneWeights;
            var joints = found[m].bones;
            var stays = weights.Select(w => On(w, joints, hangs) < .1f && On(w, joints, arms) < .5f).ToArray();
            var corners = mesh.triangles;
            skins.Add((found[m], Enumerable.Range(0, corners.Length / 3).Where(t => stays[corners[3 * t]] && stays[corners[3 * t + 1]] && stays[corners[3 * t + 2]])
                .SelectMany(t => new[] { corners[3 * t], corners[3 * t + 1], corners[3 * t + 2] }).ToArray()));
            for (int b = 0; b < chains.Count; b++)
                all[b].points.AddRange(corners.Distinct().Where(i => On(weights[i], joints, chains[b].moved) > .5f).Select(i => (m, i)));
        }
        if (skins.All(s => s.solid.Length == 0)) { Warn("every surface hangs on a PhysBone, so nothing could be tested for sinking into the body"); return; }
        foreach (var h in all)
        {
            if (h.points.Count == 0) { Say($"{h.name}: no point of a skinned mesh hangs mostly on it, so it was not tested for sinking into the body"); continue; }
            int step = Mathf.Max(1, h.points.Count / 400);
            var some = h.points.Where((_, i) => i % step == 0).ToList();
            h.points.Clear();
            h.points.AddRange(some);
            h.open = some.Select(_ => Enumerable.Range(0, Ways).ToArray()).ToArray();
            hanging.Add(h);
        }
        solid = new GameObject("probe body").AddComponent<MeshCollider>();
        baked = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        outwards = new[] { 0, 40, -40 }.SelectMany(up => Enumerable.Range(0, Ways / 3).Select(i => Quaternion.Euler(up, i * 45, 0) * Vector3.forward)).ToArray();
    }

    static HashSet<Transform> Arms() =>
        new HashSet<Transform>(new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm }.SelectMany(b => walker.GetBoneTransform(b).GetComponentsInChildren<Transform>(true)));

    /// The share of a vertex that hangs on the bones of a set.
    static float On(BoneWeight w, Transform[] joints, HashSet<Transform> set)
    {
        float Part(int i, float weight) => weight > 0 && joints[i] && set.Contains(joints[i]) ? weight : 0;
        return Part(w.boneIndex0, w.weight0) + Part(w.boneIndex1, w.weight1) + Part(w.boneIndex2, w.weight2) + Part(w.boneIndex3, w.weight3);
    }

    static IEnumerable<Transform> Above(Transform t, HashSet<Transform> moved)
    {
        for (t = t.parent; t && moved.Contains(t); t = t.parent) yield return t;
    }

    /// While the avatar stands, each point has directions in which nothing covers it: around it, and 40 degrees up and down.
    /// It is buried when most of these are covered. Not all of them: from inside an open coat, some lead out through the front.
    static void MeasureBuried()
    {
        var places = new List<Vector3[]>();
        var corners = new List<Vector3>();
        var triangles = new List<int>();
        var one = new Mesh();
        foreach (var (renderer, faces) in skins)
        {
            renderer.BakeMesh(one, true);
            var place = renderer.transform.localToWorldMatrix;
            var points = one.vertices.Select(v => place.MultiplyPoint3x4(v)).ToArray();
            int first = corners.Count;
            places.Add(points);
            corners.AddRange(points);
            triangles.AddRange(faces.Select(i => first + i));
        }
        Object.DestroyImmediate(one);
        baked.Clear();
        baked.SetVertices(corners);
        baked.SetTriangles(triangles, 0);
        solid.sharedMesh = null;
        solid.sharedMesh = baked;
        bool backs = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        var turn = Quaternion.Euler(0, heading, 0);
        var ways = outwards.Select(w => turn * w).ToArray();
        foreach (var h in hanging)
        {
            int inside = 0, showing = 0;
            for (int i = 0; i < h.points.Count; i++)
            {
                if (h.open[i].Length < 3) continue;
                var point = places[h.points[i].mesh][h.points[i].vertex];
                var free = h.open[i].Where(w => !solid.Raycast(new Ray(point + ways[w] * .0005f, ways[w]), out _, 3));
                if (gait == 0) { h.open[i] = free.ToArray(); continue; }   // what is covered while standing is meant to be covered
                int enough = (h.open[i].Length + 2) / 3;
                showing++;
                if (free.Take(enough).Count() >= enough) continue;
                inside++;
                h.deepest = Mathf.Max(h.deepest, h.open[i].Min(w => solid.Raycast(new Ray(point + ways[w] * .0005f, ways[w]), out var surface, 3) ? surface.distance : 3));
            }
            if (gait == 0) continue;
            if (!h.buried.TryGetValue(gait, out var list)) h.buried[gait] = list = new List<float>();
            list.Add(100f * inside / Mathf.Max(1, showing));
        }
        Physics.queriesHitBackfaces = backs;
    }

    static void Move()
    {
        var now = Gaits[gait];
        var before = Gaits[Mathf.Max(0, gait - 1)];
        float time = tick / (float)Rate, mix = Mathf.SmoothStep(0, 1, time / .25f);
        float Mix(float a, float b) => Mathf.Lerp(a, b, mix);
        phase += 2 * Mathf.PI * (now.pace > 0 ? now.pace : before.pace) / Rate;
        if (time < .35f) heading += now.turn / .35f / Rate;
        var root = walker.transform;
        var facing = Quaternion.Euler(0, heading, 0);
        walked += facing * Vector3.forward * Mix(before.speed, now.speed) / Rate;
        root.SetPositionAndRotation(walked, facing);
        float thigh = Mix(before.thigh, now.thigh), knee = Mix(before.knee, now.knee), arm = Mix(before.arm, now.arm), bob = Mix(before.bob, now.bob);
        walker.GetBoneTransform(HumanBodyBones.Hips).position = root.TransformPoint(hips) + Vector3.up * (bob * (Mathf.Cos(2 * phase) - 1));
        void Turn(HumanBodyBones bone, float down, float side = 0) => walker.GetBoneTransform(bone).rotation = facing * Quaternion.Euler(down, side, 0) * standing[bone];
        Turn(HumanBodyBones.Spine, bob * 60 * Mathf.Cos(2 * phase), -arm * .15f * Mathf.Sin(phase));
        for (int left = 1; left >= -1; left -= 2)
        {
            HumanBodyBones Side(HumanBodyBones a, HumanBodyBones b) => left > 0 ? a : b;
            float leg = -thigh * (Mathf.Sin(phase) * left * .8f + .2f), bend = knee * (Mathf.Max(0, Mathf.Cos(phase) * left) + .15f), swing = arm * Mathf.Sin(phase) * left;
            Turn(Side(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg), leg);
            Turn(Side(HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg), leg + bend);
            Turn(Side(HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot), (leg + bend) / 2);
            Turn(Side(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm), swing);
            Turn(Side(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm), swing - arm / 2);
        }
    }

    /// Read what the PhysBones made of the last step.
    static void Measure()
    {
        bool settled = tick >= Settle * Rate;
        foreach (var l in loose)
        {
            var tip = l.tip == l.top || l.end != Vector3.zero ? l.tip.TransformPoint(l.end) : l.tip.position;
            var way = Quaternion.Inverse(l.frame.rotation) * (tip - l.top.position).normalized;
            float jump = l.last == Vector3.zero ? 0 : Vector3.Angle(way, l.last);
            if (jump > l.jump) { l.jump = jump; l.jumpAt = Gaits[gait].name; }
            l.last = way;
            if (!settled) continue;
            if (!l.seen.TryGetValue(gait, out var list)) l.seen[gait] = list = new List<Vector3>();
            list.Add(way);
        }
        if (settled && hanging.Count > 0 && tick % (Rate / 8) == 0) MeasureBuried();
        if (!filming || !settled || Gaits[gait].speed <= 0) return;
        int step = Mathf.RoundToInt(Rate / Gaits[gait].pace), frame = tick - Mathf.RoundToInt(Settle * Rate);   // one double step in eight pictures
        if (frame >= step || frame * 8 / step == (frame - 1) * 8 / step && frame > 0) return;
        foreach (int side in new[] { 35, 90, 180 })
        {
            var look = Quaternion.Euler(0, heading + 180 - side, 0);
            filming.transform.SetPositionAndRotation(walked + Vector3.up * Numbers(Arg("height", "0.9"))[0] - look * Vector3.forward * 3, look);
            Save(Picture(filming), Path.Combine(Arg("out"), $"{Gaits[gait].name}_{side:D3}_{frame * 8 / step}.png"));
        }
    }

    static void ReportWalk()
    {
        foreach (var l in loose)
        {
            Vector3 Middle(int g) => l.seen[g].Aggregate(Vector3.zero, (a, b) => a + b).normalized;
            var rest = Middle(0);
            var parts = new List<string>();
            var dragged = new List<string>();
            var left = new List<string>();
            for (int g = 1; g < Gaits.Length; g++)
            {
                var middle = Middle(g);
                float away = Vector3.Angle(middle, rest), swing = l.seen[g].Max(v => Vector3.Angle(v, middle));
                parts.Add($"{Gaits[g].name} {F(away, "F0")} away, swings {F(swing, "F0")}");
                if (away > DragLimit && swing < away / 2) (Gaits[g].speed > 0 ? dragged : left).Add(Gaits[g].name);
            }
            Say($"{l.name}: degrees {string.Join("; ", parts)}");
            if (dragged.Count > 0) Warn($"{l.name}: hangs away from its place and hardly swings while {string.Join(" and ", dragged)}. The walk drags it: set Immobile Type to World and raise Immobile, or look at its colliders");
            if (left.Count > 0) Warn($"{l.name}: does not come back to its place after {string.Join(" and ", left)}. Look for a collider that holds it, or raise Pull");
            if (l.jump > JumpLimit) Warn($"{l.name}: turns by {F(l.jump, "F0")} degrees in one frame while {l.jumpAt}");
        }
        foreach (var h in hanging)
        {
            int showing = h.open.Count(o => o.Length >= 3);
            if (showing * 2 < h.points.Count) Warn($"{h.name}: only {showing} of its {h.points.Count} tested points show while the avatar stands. Look whether it is inside the body or the clothes already then; the walk is tested only with the points that show");
            if (showing == 0) continue;
            var gaits = h.buried.Keys.OrderBy(g => g).ToList();
            var sunk = gaits.Where(g => h.buried[g].Max() > BuriedLimit).Select(g => Gaits[g].name).ToList();
            Say($"{h.name}: percent buried of the {showing} of {h.points.Count} tested points that show while standing, usually and at most: "
                + string.Join("; ", gaits.Select(g => $"{Gaits[g].name} {F(h.buried[g].OrderBy(v => v).ElementAt(h.buried[g].Count / 2), "F0")} and {F(h.buried[g].Max(), "F0")}")) + $"; at most {F(h.deepest * 1000, "F0")} mm to the nearest surface");
            if (sunk.Count > 0) Warn($"{h.name}: a part of it sinks into the body or the clothes while {string.Join(" and ", sunk)}. Give it a collider at each height that it passes, the chest included, or a larger radius");
        }
    }
}
