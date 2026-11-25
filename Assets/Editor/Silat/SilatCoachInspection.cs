using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using Silat;

public static class SilatCoachInspection
{
    [MenuItem("Tools/Silat/Preview Coach In Play Mode")]
    public static void Preview()
    {
        if (!EditorApplication.isPlaying) return;
        var playback = Object.FindObjectOfType<SilatCoachPlayback>();
        if (!playback) return;
        var bones = playback.GetComponentsInChildren<Transform>();
        var before = bones.Select(x => x.localRotation).ToArray();
        playback.PlayDemonstration();
        var start = EditorApplication.timeSinceStartup;
        EditorApplication.CallbackFunction check = null;
        check = () =>
        {
            if (EditorApplication.timeSinceStartup - start < 2) return;
            EditorApplication.update -= check;
            if (!playback) return;
            var changed = bones.Where((x,i) => Quaternion.Angle(before[i],x.localRotation) > .1f).Count();
            var result = changed > 0 ? "PASS" : "FAIL";
            File.WriteAllText("Library/SilatCoachPlaybackVerification.txt", $"{result}: {changed} transforms changed during playback.\n");
            Debug.Log($"Coach playback verification: {result}, {changed} moving transforms.");
        };
        EditorApplication.update += check;
    }
    [MenuItem("Tools/Silat/Repair Coach")]
    public static void Repair()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != "Assets/Scenes_dst/Silat scene.unity") return;
        var coach = GameObject.Find("TOK JANGGUT SILAT");
        var station = Object.FindObjectOfType<SilatActivation>();
        if (!coach || !station) return;
        // Preserve a copy including any edits already made in the open scene.
        if (!File.Exists("Library/SilatBeforeCoachRepair.unity")) EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Library/SilatBeforeCoachRepair.unity", true);
        var materialPath = "Assets/Silat/Coach/CoachMaterial.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, materialPath); }
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Silat/Coach/CoachBaseColor.png");
        material.mainTextureScale = Vector2.one;
        material.mainTextureOffset = Vector2.zero;
        material.color = Color.white;
        material.SetFloat("_Glossiness", .2f);
        foreach (var renderer in coach.GetComponentsInChildren<SkinnedMeshRenderer>())
        { Undo.RecordObject(renderer, "Repair coach material"); renderer.sharedMaterial = material; PrefabUtility.RecordPrefabInstancePropertyModifications(renderer); }
        var bones = coach.GetComponentsInChildren<Transform>();
        var head = bones.FirstOrDefault(x => x.name == "mixamorig:Head");
        var hat = GameObject.Find("ZAMRUD-01_Tanjak Seri Megah");
        if (head && hat && hat.transform.parent != head) Undo.SetTransformParent(hat.transform, head, "Attach coach headwear");
        var lf = bones.FirstOrDefault(x => x.name == "mixamorig:LeftFoot");
        var lt = bones.FirstOrDefault(x => x.name == "mixamorig:LeftToeBase");
        var rf = bones.FirstOrDefault(x => x.name == "mixamorig:RightFoot");
        var rt = bones.FirstOrDefault(x => x.name == "mixamorig:RightToeBase");
        if (lf && lt && rf && rt)
        {
            var forward = Vector3.ProjectOnPlane((lt.position-lf.position)+(rt.position-rf.position), Vector3.up);
            var toward = Vector3.ProjectOnPlane(station.head.position - coach.transform.position, Vector3.up);
            if (forward.sqrMagnitude > .0001f && toward.sqrMagnitude > .0001f)
            { Undo.RecordObject(coach.transform, "Face coach toward player"); coach.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(forward,toward,Vector3.up),Vector3.up) * coach.transform.rotation; PrefabUtility.RecordPrefabInstancePropertyModifications(coach.transform); }
        }
        var animator = coach.GetComponent<Animator>();
        if (!animator) animator = Undo.AddComponent<Animator>(coach);
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var playback = coach.GetComponent<SilatCoachPlayback>();
        if (!playback) playback = Undo.AddComponent<SilatCoachPlayback>(coach);
        playback.demonstration = AssetDatabase.LoadAllAssetsAtPath("Assets/Colour and texture/TOK JANGGUT SILAT.fbx").OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
        if (!Enumerable.Range(0,station.onActivated.GetPersistentEventCount()).Any(i => station.onActivated.GetPersistentTarget(i) == playback))
            UnityEventTools.AddPersistentListener(station.onActivated, playback.PlayDemonstration);
        EditorUtility.SetDirty(material); EditorUtility.SetDirty(playback); EditorUtility.SetDirty(station);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = coach;
        Inspect();
        Debug.Log("Coach repaired: dedicated texture, attached headwear, facing player and activation-triggered animation.");
    }
    [MenuItem("Tools/Silat/Inspect Coach")]
    public static void Inspect()
    {
        var b = new StringBuilder();
        var coach = GameObject.Find("TOK JANGGUT SILAT");
        if (!coach) return;
        foreach (var r in coach.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            b.AppendLine($"Mesh {r.name}: bones={r.bones.Length}, root={r.rootBone}, bounds={r.bounds}");
            foreach (var m in r.sharedMaterials)
            {
                b.AppendLine($"Material {m.name}, shader={m.shader.name}, path={AssetDatabase.GetAssetPath(m)}");
                b.AppendLine($"Texture={m.mainTexture}, scale={m.mainTextureScale}, offset={m.mainTextureOffset}");
                if (m.mainTexture) b.AppendLine($"Texture path={AssetDatabase.GetAssetPath(m.mainTexture)}");
            }
        }
        foreach (var a in coach.GetComponentsInChildren<Animator>())
            b.AppendLine($"Animator: avatar={a.avatar}, valid={a.avatar && a.avatar.isValid}, humanoid={a.isHuman}, controller={a.runtimeAnimatorController}");
        foreach (var t in coach.GetComponentsInChildren<Transform>())
            if (new[]{"mixamorig:Head","mixamorig:LeftShoulder","mixamorig:RightShoulder","mixamorig:LeftFoot","mixamorig:LeftToeBase","mixamorig:RightFoot","mixamorig:RightToeBase"}.Contains(t.name))
                b.AppendLine($"Bone {t.name}: position={t.position}, forward={t.forward}");
        var hat = GameObject.Find("ZAMRUD-01_Tanjak Seri Megah");
        if (hat) b.AppendLine($"Hat parent={hat.transform.parent}, localPosition={hat.transform.localPosition}");
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Colour and texture/TOK JANGGUT SILAT.fbx"))
            if (asset is AnimationClip c) b.AppendLine($"Clip={c.name}, duration={c.length}, legacy={c.legacy}");
        File.WriteAllText("Library/SilatCoachInspection.txt", b.ToString());
        Debug.Log(b.ToString());
    }
}
