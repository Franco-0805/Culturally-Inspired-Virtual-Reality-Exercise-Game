using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Silat;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SilatFoundationAnimationBuilder
{
    const string Folder = "Assets/Silat/Training";
    const string ClipPath = Folder + "/SilatFoundations.anim";
    const string RoutinePath = Folder + "/SilatFoundations.asset";
    const float Duration = 26;
    const int Fps = 20;

    struct Pose
    {
        public float time, spread, lower, shift;
        public Vector3 left, right;
        public Pose(float t, float s, float l, float x, Vector3 a, Vector3 b)
        { time = t; spread = s; lower = l; shift = x; left = a; right = b; }
    }
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static readonly Pose[] Poses =
    {
        new Pose(0, .12f, 0, 0, V(-.28f,1.26f,.26f), V(.28f,1.26f,.26f)),
        new Pose(2, .12f, 0, 0, V(-.055f,1.31f,.29f), V(.055f,1.31f,.29f)),
        new Pose(3, .12f, 0, 0, V(-.055f,1.31f,.29f), V(.055f,1.31f,.29f)),
        new Pose(5, .40f, .20f, 0, V(-.31f,1.25f,.36f), V(.19f,1.04f,.22f)),
        new Pose(6, .40f, .20f, 0, V(-.31f,1.25f,.36f), V(.19f,1.04f,.22f)),
        new Pose(8, .42f, .22f, -.11f, V(-.61f,1.32f,.39f), V(.18f,1.03f,.23f)),
        new Pose(9, .42f, .22f, -.11f, V(-.61f,1.32f,.39f), V(.18f,1.03f,.23f)),
        new Pose(11, .40f, .19f, -.04f, V(-.25f,1.25f,.34f), V(.22f,1.06f,.23f)),
        new Pose(13, .42f, .22f, .11f, V(-.18f,1.03f,.23f), V(.61f,1.32f,.39f)),
        new Pose(14, .42f, .22f, .11f, V(-.18f,1.03f,.23f), V(.61f,1.32f,.39f)),
        new Pose(16, .40f, .18f, .04f, V(-.22f,1.06f,.23f), V(.25f,1.25f,.34f)),
        new Pose(18, .38f, .16f, -.08f, V(-.27f,1.20f,.61f), V(.20f,1.03f,.22f)),
        new Pose(19, .38f, .16f, -.08f, V(-.27f,1.20f,.61f), V(.20f,1.03f,.22f)),
        new Pose(20, .38f, .16f, .08f, V(-.20f,1.03f,.22f), V(.27f,1.20f,.61f)),
        new Pose(22, .38f, .16f, .08f, V(-.20f,1.03f,.22f), V(.27f,1.20f,.61f)),
        new Pose(23, .38f, .16f, .08f, V(-.20f,1.03f,.22f), V(.27f,1.20f,.61f)),
        new Pose(25, .12f, 0, 0, V(-.055f,1.31f,.29f), V(.055f,1.31f,.29f)),
        new Pose(26, .12f, 0, 0, V(-.28f,1.26f,.26f), V(.28f,1.26f,.26f))
    };

    [MenuItem("Tools/Silat/Generate Foundation Animation And Install")]
    public static void Install()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before generating an animation.");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes_dst/Silat scene.unity") throw new InvalidOperationException("Open the Silat scene first.");
        var station = UnityEngine.Object.FindObjectOfType<SilatActivation>();
        if (!station || !station.coach) throw new InvalidOperationException("The Silat station needs its new coach.");
        EditorSceneManager.SaveScene(scene, "Library/SilatBeforeFoundation-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity", true);
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        var animation = Generate(station.coach.GetComponent<Animator>(), GetSceneFloorY());
        var routine = AssetDatabase.LoadAssetAtPath<SilatTrainingRoutine>(RoutinePath);
        if (!routine) { routine = ScriptableObject.CreateInstance<SilatTrainingRoutine>(); AssetDatabase.CreateAsset(routine, RoutinePath); }
        Undo.RecordObject(routine, "Configure Silat foundation routine");
        routine.displayName = "Silat Foundations";
        routine.animation = animation;
        routine.playbackSpeed = .8f;
        routine.provenance = "Hand-authored prototype inspired by basic Silat stances, open-hand deflections and salutation. Not motion capture, not a certified traditional jurus. Cultural reference: Akademi Penchak Malaysia, Tutorial Silat / Bunga Silat, https://www.youtube.com/watch?v=6Fdq9irf0ig . This animation does not reproduce that tutorial. Review with a qualified Malay Silat instructor before teaching or claiming style authenticity.";
        routine.cues = new[]
        {
            Cue(0, "OPENING", "Bring your palms together gently in front of your chest."),
            Cue(3, "LOW GUARD", "Set a wide, low stance. Hold a curved lead hand and a closed rear fist."),
            Cue(6, "LEFT DEFLECTION", "Step and turn left. Sweep with an open palm; keep the other hand in a fist by your chest."),
            Cue(9, "RESET GUARD", "Shift your weight back to center. Shape the lead hand into a relaxed claw."),
            Cue(11, "RIGHT DEFLECTION", "Step and turn right. Sweep with an open palm; guard your chest with a fist."),
            Cue(14, "RESET GUARD", "Return to the wide stance. Keep one curved hand and one closed fist."),
            Cue(16, "LEFT PALM EXTENSION", "Turn your waist and extend the left palm. Keep the rear hand closed in guard."),
            Cue(19, "RESET GUARD", "Draw the extended hand back and settle your weight."),
            Cue(20, "RIGHT PALM EXTENSION", "Turn your waist and extend the right palm. Keep the rear hand closed in guard."),
            Cue(23, "CLOSING", "Rise gently. Bring your palms together, then return to ready.")
        };
        EnsureResultsPanel(station);
        var training = station.GetComponent<SilatTrainingSession>();
        if (!training) training = Undo.AddComponent<SilatTrainingSession>(station.gameObject);
        Undo.RecordObject(training, "Connect foundation training");
        training.station = station;
        training.routine = routine;
        Undo.RecordObject(station, "Enable formal training after warm-up");
        station.training = training;
        Undo.RecordObject(station.instruction,"Fit training cues on the panel");
        station.instruction.enableWordWrapping = true;
        station.instruction.enableAutoSizing = true;
        station.instruction.fontSizeMin = 18;
        station.instruction.fontSizeMax = 25;
        EditorUtility.SetDirty(station.instruction);
        foreach (var item in new UnityEngine.Object[] { routine, training, station }) EditorUtility.SetDirty(item);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Selection.activeObject = animation;
        RenderPreview(station.coach.GetComponent<Animator>(), animation);
        Debug.Log($"Silat foundation installed: {animation.length:0.00}s animation baked for SilatCoach, {routine.playbackSpeed:0.0}x speed, 10 cues. Original warm-up retained.");
    }
    static SilatTrainingRoutine.Cue Cue(float time, string title, string text) => new SilatTrainingRoutine.Cue { time = time, title = title, instruction = text };

    static void EnsureResultsPanel(SilatActivation station)
    {
        if (!station.panel) return;
        var view = station.panel.GetComponentInChildren<SilatResultsPanel>(true);
        if (!view)
        {
            var root = new GameObject("Session Results Panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(station.panel, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(850, 420);
            var background = root.GetComponent<Image>();
            background.color = new Color(.012f, .035f, .055f, .99f);
            background.raycastTarget = true;
            view = root.AddComponent<SilatResultsPanel>();
            view.station = station;
            view.root = root;
            view.score = ResultText("Score", root.transform, "85", new Vector2(-235, 42), new Vector2(250, 150), 86, Color.white);
            view.accuracy = ResultText("Accuracy", root.transform, "ACCURACY     85%", new Vector2(150, 85), new Vector2(400, 48), 28, Color.white);
            view.synchronization = ResultText("Synchronization", root.transform, "SYNCHRONIZATION     80%", new Vector2(150, 20), new Vector2(470, 48), 26, Color.white);
            ResultText("Result Heading", root.transform, "SESSION COMPLETE", new Vector2(0, 170), new Vector2(760, 48), 32, new Color(.22f, .87f, 1));
            view.trackingNote = ResultText("Tracking Note", root.transform,
                "Estimated from head and hand tracking. Full-body tracking is not available.",
                new Vector2(0, -70), new Vector2(760, 44), 18, new Color(.65f, .78f, .84f));
            view.trainAgain = ResultButton("Train Again", root.transform, "TRAIN AGAIN", new Vector2(-165, -145));
            view.continueButton = ResultButton("Continue", root.transform, "CONTINUE", new Vector2(165, -145));
            root.SetActive(false);
        }
        view.station = station;
    }
    static TMP_Text ResultText(string name, Transform parent, string value, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = go.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = fontSize * .75f;
        text.fontSizeMax = fontSize;
        text.raycastTarget = false;
        return text;
    }
    static Button ResultButton(string name, Transform parent, string label, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(270, 56);
        var image = go.GetComponent<Image>();
        image.color = new Color(.08f, .35f, .44f);
        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        ResultText("Label", go.transform, label, Vector2.zero, new Vector2(260, 50), 22, Color.white);
        return button;
    }

    static void RenderPreview(Animator source, AnimationClip animation)
    {
        var clone = UnityEngine.Object.Instantiate(source.gameObject);
        clone.hideFlags = HideFlags.HideAndDontSave;
        clone.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        clone.transform.localScale = Vector3.one;
        foreach (var behaviour in clone.GetComponentsInChildren<MonoBehaviour>()) behaviour.enabled = false;
        var animator = clone.GetComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.avatar = null;
        foreach (var t in clone.GetComponentsInChildren<Transform>()) t.gameObject.layer = 31;
        var skins = clone.GetComponentsInChildren<SkinnedMeshRenderer>();
        var baked = new List<Mesh>();
        foreach (var skin in skins)
        {
            var meshObject = new GameObject("Baked preview mesh");
            meshObject.transform.SetParent(skin.transform,false);
            meshObject.layer = 31;
            var mesh = new Mesh();
            baked.Add(mesh);
            meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            meshObject.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            skin.enabled = false;
        }
        var cameraObject = new GameObject("Silat Pose Preview Camera") { hideFlags = HideFlags.HideAndDontSave };
        var camera = cameraObject.AddComponent<Camera>();
        camera.cullingMask = 1 << 31;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.055f,.085f,.11f);
        camera.fieldOfView = 38;
        camera.transform.position = V(0,1.15f,3.5f);
        camera.transform.LookAt(V(0,.9f,0));
        const int width = 480, height = 540;
        var target = new RenderTexture(width,height,24);
        var sheet = new Texture2D(width*3,height*2,TextureFormat.RGB24,false);
        var tile = new Texture2D(width,height,TextureFormat.RGB24,false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            float[] times = { 2,5,8,13,18,25 };
            for (int i = 0; i < times.Length; i++)
            {
                animation.SampleAnimation(clone,times[i]);
                for (int j = 0; j < skins.Length; j++) skins[j].BakeMesh(baked[j]);
                camera.Render();
                RenderTexture.active = target;
                tile.ReadPixels(new Rect(0,0,width,height),0,0);
                tile.Apply();
                sheet.SetPixels((i%3)*width,(1-i/3)*height,width,height,tile.GetPixels());
            }
            sheet.Apply();
            File.WriteAllBytes("Library/SilatFoundationsPreview.png",sheet.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(tile);
            UnityEngine.Object.DestroyImmediate(sheet);
            UnityEngine.Object.DestroyImmediate(cameraObject);
            UnityEngine.Object.DestroyImmediate(clone);
            foreach (var mesh in baked) UnityEngine.Object.DestroyImmediate(mesh);
        }
    }

    static float GetSceneFloorY()
    {
        var floorRoot = GameObject.Find("floor");
        if (floorRoot)
        {
            var colliders = floorRoot.GetComponentsInChildren<Collider>();
            if (colliders.Length > 0) return colliders.Max(c => c.bounds.max.y);
            var renderers = floorRoot.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0) return renderers.Max(r => r.bounds.max.y);
        }
        return 0f;
    }

    internal static AnimationClip Generate(Animator source, float groundY, string clipPath = ClipPath)
    {
        if (!source || !source.avatar || !source.avatar.isHuman || !source.avatar.isValid)
            throw new InvalidOperationException("The coach needs a valid Humanoid Avatar.");
        var clone = UnityEngine.Object.Instantiate(source.gameObject);
        clone.name = "Silat Animation Authoring Rig";
        clone.hideFlags = HideFlags.HideAndDontSave;
        clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        clone.transform.localScale = Vector3.one;
        foreach (var behaviour in clone.GetComponentsInChildren<MonoBehaviour>()) behaviour.enabled = false;
        var animator = clone.GetComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.Rebind();
        try
        {
            // Bake the exact coach skeleton. Humanoid muscle reconstruction can
            // distort the custom Avatar's knees; direct bone curves preserve IK.
            var bones = clone.GetComponentsInChildren<Transform>().Where(t => t != clone.transform).ToArray();
            var positions = bones.Select(t => t.localPosition).ToArray();
            var rotations = bones.Select(t => t.localRotation).ToArray();
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var footL = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var footR = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            float floor = Mathf.Min(footL.position.y, footR.position.y);
            float size = (head.position.y - floor + .12f) / 1.78f;
            Vector3 hipsBase = hips.position;
            Vector3 leftFootBase = footL.position, rightFootBase = footR.position;
            float footPlaneOffsetL = footL.position.y - groundY;
            float footPlaneOffsetR = footR.position.y - groundY;
            Quaternion hipsBaseRotation = hips.rotation;
            var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            Quaternion chestBaseRotation = chest ? chest.rotation : Quaternion.identity;
            Quaternion leftFootRotation = footL.rotation, rightFootRotation = footR.rotation;
            Quaternion handLOffset = PalmOffset(animator,true);
            Quaternion handROffset = PalmOffset(animator,false);
            var keys = Enumerable.Range(0, bones.Length * 7).Select(_ => new List<Keyframe>()).ToArray();
            for (int frame = 0; frame <= Duration * Fps; frame++)
            {
                float time = frame / (float)Fps;
                Pose pose = At(time);
                for (int i = 0; i < bones.Length; i++)
                { bones[i].localPosition = positions[i]; bones[i].localRotation = rotations[i]; }
                hips.position = hipsBase + V(pose.shift, -pose.lower, 0) * size;
                float turn = pose.shift * 170f;
                hips.rotation = Quaternion.AngleAxis(pose.shift * 55f, Vector3.up) * hipsBaseRotation;
                if (chest)
                {
                    float lean = Mathf.Lerp(2f, 7f, IsActiveMove(time));
                    chest.rotation = Quaternion.AngleAxis(turn, Vector3.up) * Quaternion.AngleAxis(lean, animator.transform.right) * chestBaseRotation;
                }
                float leftMove = LeftMoveWeight(time), rightMove = RightMoveWeight(time);
                float activeMove = Mathf.Max(leftMove, rightMove);
                float leftStep = Mathf.Lerp(.12f, .18f, leftMove) + Mathf.Lerp(0f, -.08f, rightMove);
                float rightStep = Mathf.Lerp(0f, -.08f, leftMove) + Mathf.Lerp(0f, .18f, rightMove);
                // Keep the ankle target at its original grounded height while
                // the hips lower. Small positive clearance prevents the sole
                // mesh from being pushed below the floor by ankle rotation.
                float footClearance = .008f * size;
                Vector3 lFoot = V(-pose.spread * size, groundY + footPlaneOffsetL + footClearance, leftFootBase.z + leftStep * size);
                Vector3 rFoot = V(pose.spread * size, groundY + footPlaneOffsetR + footClearance, rightFootBase.z + rightStep * size);
                Solve(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, lFoot, lFoot + V(-.10f,.25f,.65f) * size);
                Solve(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, rFoot, rFoot + V(.10f,.25f,.65f) * size);
                float footTurn = -18f * leftMove + 18f * rightMove;
                footL.rotation = Quaternion.AngleAxis(footTurn, Vector3.up) * leftFootRotation;
                footR.rotation = Quaternion.AngleAxis(footTurn, Vector3.up) * rightFootRotation;
                Vector3 left = pose.left * size + Vector3.up * floor;
                Vector3 right = pose.right * size + Vector3.up * floor;
                Solve(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, left, V(-.55f,.85f,.10f) * size + Vector3.up * floor);
                Solve(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, right, V(.55f,.85f,.10f) * size + Vector3.up * floor);
                SetHandPose(animator, HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, handLOffset, time, true);
                SetHandPose(animator, HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, handROffset, time, false);
                SetFingerShape(animator, true, FingerCurlAt(time, true), handLOffset);
                SetFingerShape(animator, false, FingerCurlAt(time, false), handROffset);
                for (int i = 0; i < bones.Length; i++)
                {
                    Vector3 p = bones[i].localPosition;
                    Quaternion q = bones[i].localRotation;
                    float[] values = { p.x, p.y, p.z, q.x, q.y, q.z, q.w };
                    for (int j = 0; j < 7; j++) keys[i*7+j].Add(new Keyframe(time,values[j]));
                }
            }
            var clip = new AnimationClip { name = "SilatFoundations", frameRate = Fps, legacy = false, wrapMode = WrapMode.Once };
            string[] properties = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            var bindings = new EditorCurveBinding[keys.Length];
            var curves = new AnimationCurve[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                bindings[i] = EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(bones[i/7],clone.transform), typeof(Transform), properties[i%7]);
                curves[i] = new AnimationCurve(Reduce(keys[i]).ToArray());
                for (int k = 0; k < curves[i].length; k++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curves[i], k, AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(curves[i], k, AnimationUtility.TangentMode.ClampedAuto);
                }
            }
            AnimationUtility.SetEditorCurves(clip, bindings, curves);
            clip.EnsureQuaternionContinuity();
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (existing) { EditorUtility.CopySerialized(clip, existing); UnityEngine.Object.DestroyImmediate(clip); clip = existing; EditorUtility.SetDirty(clip); }
            else AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }
        finally { UnityEngine.Object.DestroyImmediate(clone); }
    }
    internal static List<Keyframe> Reduce(List<Keyframe> source)
    {
        var keep = new SortedSet<int> { 0, source.Count-1 };
        ReduceSegment(source, 0, source.Count-1, keep);
        return keep.Select(i => source[i]).ToList();
    }
    internal static Quaternion PalmOffset(Animator animator, bool left)
    {
        var hand = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var middle = animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
        var index = animator.GetBoneTransform(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
        var little = animator.GetBoneTransform(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
        Vector3 fingers = (middle.position-hand.position).normalized;
        Vector3 normal = Vector3.Cross(fingers,index.position-little.position).normalized*(left ? 1 : -1);
        return Quaternion.Inverse(Quaternion.LookRotation(normal,fingers))*hand.rotation;
    }
    static float Pulse(float time, float start, float end, float fade = .45f)
    {
        float enter = Mathf.SmoothStep(0, 1, Mathf.Clamp01((time - start) / fade));
        float exit = Mathf.SmoothStep(0, 1, Mathf.Clamp01((end - time) / fade));
        return Mathf.Min(enter, exit);
    }
    static float LeftMoveWeight(float time) => Mathf.Max(Pulse(time, 7.5f, 10.5f), Pulse(time, 17.5f, 19.5f, .35f));
    static float RightMoveWeight(float time) => Mathf.Max(Pulse(time, 12.5f, 15.5f), Pulse(time, 21.5f, 24f));
    static float IsActiveMove(float time) => Mathf.Max(LeftMoveWeight(time), RightMoveWeight(time));

    static float ShapeCurl(int stage, bool left)
    {
        switch (stage)
        {
            case 0: case 9: return 0f;
            case 2: return left ? 0f : 1f;
            case 4: return left ? 1f : 0f;
            case 6: return left ? 0f : 1f;
            case 8: return left ? 1f : 0f;
            case 1: case 3: case 5: case 7: return (left == (stage == 1 || stage == 5)) ? .58f : 1f;
            default: return 0f;
        }
    }
    static int GestureStage(float time)
    {
        if (time < 2.5f) return 0;
        if (time < 7.5f) return 1;
        if (time < 10.5f) return 2;
        if (time < 12.5f) return 3;
        if (time < 15.5f) return 4;
        if (time < 17.5f) return 5;
        if (time < 19.5f) return 6;
        if (time < 21.5f) return 7;
        if (time < 24f) return 8;
        return 9;
    }
    static float FingerCurlAt(float time, bool left)
    {
        const float fade = .38f;
        float[] boundaries = { 2.5f, 7.5f, 10.5f, 12.5f, 15.5f, 17.5f, 19.5f, 21.5f, 24f };
        int stage = GestureStage(time);
        float curl = ShapeCurl(stage, left);
        for (int i = 0; i < boundaries.Length; i++)
        {
            float u = Mathf.InverseLerp(boundaries[i] - fade, boundaries[i] + fade, time);
            if (u > 0f && u < 1f)
                return Mathf.Lerp(ShapeCurl(i, left), ShapeCurl(i + 1, left), Mathf.SmoothStep(0f, 1f, u));
        }
        return curl;
    }
    internal static void SetFingerShape(Animator animator, bool left, float curl, Quaternion handOffset)
    {
        var hand = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        if (!hand) return;
        Quaternion handFrame = hand.rotation * Quaternion.Inverse(handOffset);
        Vector3 palmNormal = handFrame * Vector3.forward;
        Vector3 fingersDirection = handFrame * Vector3.up;
        Vector3 curlAxis = Vector3.Cross(palmNormal, fingersDirection).normalized;
        if (curlAxis.sqrMagnitude < .001f) return;
        HumanBodyBones[][] digits = left
            ? new[]
            {
                new[] { HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal },
                new[] { HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal },
                new[] { HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal },
                new[] { HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal }
            }
            : new[]
            {
                new[] { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal },
                new[] { HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal },
                new[] { HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal },
                new[] { HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal }
            };
        // Flexion angles are deliberately restrained. Large additive rotations
        // look like the fingers are twisted instead of naturally curled.
        float[] angles = { Mathf.Lerp(3f, 55f, curl), Mathf.Lerp(4f, 65f, curl), Mathf.Lerp(4f, 35f, curl) };
        foreach (var digit in digits)
            for (int joint = 0; joint < digit.Length; joint++)
            {
                Transform bone = animator.GetBoneTransform(digit[joint]);
                if (!bone || !bone.parent) continue;
                Vector3 parentAxis = bone.parent.InverseTransformDirection(curlAxis).normalized;
                bone.localRotation = Quaternion.AngleAxis(angles[joint], parentAxis) * bone.localRotation;
            }
        HumanBodyBones[] thumb = left
            ? new[] { HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal }
            : new[] { HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal };
        float[] thumbAngles = { Mathf.Lerp(5f, 28f, curl), Mathf.Lerp(3f, 38f, curl), Mathf.Lerp(2f, 20f, curl) };
        for (int joint = 0; joint < thumb.Length; joint++)
        {
            Transform bone = animator.GetBoneTransform(thumb[joint]);
            if (!bone || !bone.parent) continue;
            Vector3 parentAxis = bone.parent.InverseTransformDirection(curlAxis).normalized;
            bone.localRotation = Quaternion.AngleAxis(thumbAngles[joint], parentAxis) * bone.localRotation;
        }
    }
    static void SetHandPose(Animator animator, HumanBodyBones bone, HumanBodyBones forearmBone, Quaternion offset, float time, bool left)
    {
        Vector3 forward = animator.transform.forward;
        Vector3 side = animator.transform.right * (left ? -1 : 1);
        Vector3 inward = -side;
        Vector3 normal = PalmNormalAt(time, left, forward, side, inward);

        // Keep the wrist aligned with the forearm. The previous world-up vector
        // forced a hard bend whenever the arm swept sideways or across the chest.
        Transform hand = animator.GetBoneTransform(bone);
        Transform forearm = animator.GetBoneTransform(forearmBone);
        Vector3 fingers = hand && forearm ? (hand.position - forearm.position).normalized : Vector3.up;
        fingers = Vector3.ProjectOnPlane(fingers - forward * .025f, normal).normalized;
        if (fingers.sqrMagnitude < .001f)
            fingers = Vector3.ProjectOnPlane(animator.transform.up, normal).normalized;
        animator.GetBoneTransform(bone).rotation = Quaternion.LookRotation(normal, fingers) * offset;
    }
    static Vector3 PalmNormalForStage(int stage, bool left, Vector3 forward, Vector3 side, Vector3 inward)
    {
        if (stage == 0 || stage == 9) return inward;
        if (stage == 1 || stage == 3 || stage == 5 || stage == 7)
            return (forward * .45f + inward * .9f + Vector3.down * .15f).normalized;
        bool extending = (stage == 2 && left) || (stage == 4 && !left) || (stage == 6 && left) || (stage == 8 && !left);
        if (stage == 2 || stage == 4)
            return extending ? (side * .8f + forward * .15f).normalized : (inward * .85f + Vector3.down * .25f).normalized;
        return extending ? (forward * .55f + Vector3.down * .65f + inward * .2f).normalized
            : (inward * .85f + forward * .2f + Vector3.down * .15f).normalized;
    }
    static Vector3 PalmNormalAt(float time, bool left, Vector3 forward, Vector3 side, Vector3 inward)
    {
        const float fade = .38f;
        float[] boundaries = { 2.5f, 7.5f, 10.5f, 12.5f, 15.5f, 17.5f, 19.5f, 21.5f, 24f };
        for (int i = 0; i < boundaries.Length; i++)
        {
            float u = Mathf.InverseLerp(boundaries[i] - fade, boundaries[i] + fade, time);
            if (u > 0f && u < 1f)
                return Vector3.Slerp(PalmNormalForStage(i, left, forward, side, inward), PalmNormalForStage(i + 1, left, forward, side, inward), Mathf.SmoothStep(0f, 1f, u)).normalized;
        }
        return PalmNormalForStage(GestureStage(time), left, forward, side, inward);
    }
    static void ReduceSegment(List<Keyframe> keys, int first, int last, SortedSet<int> keep)
    {
        float error = .0005f;
        int split = -1;
        for (int i = first+1; i < last; i++)
        {
            float expected = Mathf.Lerp(keys[first].value, keys[last].value, Mathf.InverseLerp(keys[first].time, keys[last].time, keys[i].time));
            float difference = Mathf.Abs(keys[i].value-expected);
            if (difference > error) { error = difference; split = i; }
        }
        if (split < 0) return;
        keep.Add(split);
        ReduceSegment(keys,first,split,keep);
        ReduceSegment(keys,split,last,keep);
    }
    static Pose At(float time)
    {
        for (int i = 1; i < Poses.Length; i++)
        {
            if (time > Poses[i].time) continue;
            Pose a = Poses[i-1], b = Poses[i];
            float u = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.time, b.time, time));
            return new Pose(time, Mathf.Lerp(a.spread,b.spread,u), Mathf.Lerp(a.lower,b.lower,u), Mathf.Lerp(a.shift,b.shift,u), Vector3.Lerp(a.left,b.left,u), Vector3.Lerp(a.right,b.right,u));
        }
        return Poses[Poses.Length-1];
    }
    internal static void Solve(Animator animator, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end, Vector3 target, Vector3 pole)
    {
        var a = animator.GetBoneTransform(upper);
        var b = animator.GetBoneTransform(lower);
        var c = animator.GetBoneTransform(end);
        float lengthA = Vector3.Distance(a.position,b.position), lengthB = Vector3.Distance(b.position,c.position);
        Vector3 direction = target - a.position;
        float distance = Mathf.Clamp(direction.magnitude, Mathf.Abs(lengthA-lengthB)+.001f, lengthA+lengthB-.001f);
        direction.Normalize();
        Vector3 bend = Vector3.ProjectOnPlane(pole - a.position, direction).normalized;
        if (bend.sqrMagnitude < .001f) bend = Vector3.ProjectOnPlane(Vector3.forward,direction).normalized;
        float along = (lengthA*lengthA - lengthB*lengthB + distance*distance)/(2*distance);
        float height = Mathf.Sqrt(Mathf.Max(0,lengthA*lengthA-along*along));
        Vector3 joint = a.position + direction*along + bend*height;
        a.rotation = Quaternion.FromToRotation(b.position-a.position, joint-a.position)*a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position-b.position, target-b.position)*b.rotation;
    }

    [MenuItem("Tools/Silat/Preview Foundation Training In Play Mode")]
    public static void Preview()
    {
        if (!EditorApplication.isPlaying) return;
        var station = UnityEngine.Object.FindObjectOfType<SilatActivation>();
        if (!station || !station.training || !station.training.Available) return;
        station.SendMessage("OnApplicationFocus", true);
        station.ResetSession();
        station.handVisuals.SetHandsVisible(true);
        station.training.Prepare();
        station.training.SuppressScoreHistory = true;
        station.training.TryBegin();
    }
}
