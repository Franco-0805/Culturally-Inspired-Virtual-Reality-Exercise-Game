using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEditor;
using Object=UnityEngine.Object;
public static class SilatBlenderClipBake
{
    public static string Bake()
    {
        return BakeClip("Assets/Silat/Training/Blender/SilatSidestepStudy.fbx", "Assets/Silat/Training/Blender/SilatSidestepGrounded.anim", "Assets/Silat/Training/Blender/SilatSidestepTrial.asset", "Blender Sidestep Grounded");
    }
    public static string BakeClip(string source, string path, string routinePath, string clipName)
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
        var imported=AssetDatabase.LoadAllAssetsAtPath(source).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
        var station=Object.FindObjectOfType<Silat.SilatActivation>();
        float desiredSole=.004f;var floor=GameObject.Find("floor");if(floor){float ground=float.NegativeInfinity;var ray=new Ray(station.coach.transform.position+Vector3.up*3,Vector3.down);foreach(var c in floor.GetComponentsInChildren<Collider>())if(c.Raycast(ray,out var hit,8))ground=Mathf.Max(ground,hit.point.y);if(!float.IsNegativeInfinity(ground))desiredSole=ground-station.coach.transform.position.y+.006f;}
        var root=Object.Instantiate(station.coach.gameObject);root.hideFlags=HideFlags.HideAndDontSave;root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        foreach(var behaviour in root.GetComponentsInChildren<MonoBehaviour>())behaviour.enabled=false;
        var animator=root.GetComponent<Animator>();animator.runtimeAnimatorController=null;animator.applyRootMotion=false;
        var bones=root.GetComponentsInChildren<Transform>().Where(t=>t!=root.transform).ToArray();var curves=Enumerable.Range(0,bones.Length*7).Select(_=>new List<Keyframe>()).ToArray();
        var graph=PlayableGraph.Create("Bake Blender Trial");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var playable=AnimationClipPlayable.Create(graph,imported);playable.SetSpeed(0);AnimationPlayableOutput.Create(graph,"Bake",animator).SetSourcePlayable(playable);graph.Play();
        var skin=root.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name.Contains("Skin"));var mesh=new Mesh();var hips=animator.GetBoneTransform(HumanBodyBones.Hips);var verts=new List<Vector3>();
        try
        {
            int samples=Mathf.RoundToInt(imported.length*30);
            for(int f=0;f<=samples;f++)
            {
                float time=f/30f;playable.SetTime(time);graph.Evaluate(0);skin.BakeMesh(mesh);mesh.GetVertices(verts);float sole=float.PositiveInfinity;
                foreach(var v in verts)sole=Mathf.Min(sole,skin.transform.TransformPoint(v).y);
                // Preserve all authored bone motion, correcting only vertical sole clearance.
                hips.position+=Vector3.up*(desiredSole-sole);
                for(int i=0;i<bones.Length;i++)
                {
                    Vector3 p=bones[i].localPosition;Quaternion q=bones[i].localRotation;float[] v={p.x,p.y,p.z,q.x,q.y,q.z,q.w};for(int j=0;j<7;j++)curves[i*7+j].Add(new Keyframe(time,v[j]));
                }
            }
            var clip=new AnimationClip{name=clipName,frameRate=30};string[] properties={"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
            for(int i=0;i<curves.Length;i++){var curve=new AnimationCurve(curves[i].ToArray());for(int j=0;j<curve.length;j++){AnimationUtility.SetKeyLeftTangentMode(curve,j,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,j,AnimationUtility.TangentMode.Linear);}AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(bones[i/7],root.transform),typeof(Transform),properties[i%7]),curve);}
            clip.EnsureQuaternionContinuity();var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(existing){EditorUtility.CopySerialized(clip,existing);Object.DestroyImmediate(clip);clip=existing;EditorUtility.SetDirty(clip);}else AssetDatabase.CreateAsset(clip,path);
            var trial=AssetDatabase.LoadAssetAtPath<Silat.SilatTrainingRoutine>(routinePath);trial.animation=clip;EditorUtility.SetDirty(trial);AssetDatabase.SaveAssets();return $"Baked {samples+1} grounded samples onto existing coach skeleton, {clip.length:F2} seconds. Source FBX retained.";
        }
        finally{graph.Destroy();Object.DestroyImmediate(mesh);Object.DestroyImmediate(root);}
    }
}
