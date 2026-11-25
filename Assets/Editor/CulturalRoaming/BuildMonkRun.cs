using System;using System.IO;using System.Linq;using UnityEditor;using UnityEditor.Animations;using UnityEngine;
[InitializeOnLoad] static class BuildMonkRun
{
    static BuildMonkRun(){EditorApplication.update+=Build;}
    static void Build()
    {
        const string request="Library/CulturalRoaming/build-monk-run.request";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isPlaying)return;
        File.Delete(request);
        try{
            const string root="Assets/CulturalRoaming/Chinese/chinese-warrior-monk/";
            var source=AssetDatabase.LoadAllAssetsAtPath(root+"Animation/Running.fbx").OfType<AnimationClip>().FirstOrDefault(c=>c.name=="mixamo.com");
            if(!source)throw new Exception("Running animation not found");
            const string path="Assets/Resources/ArenaCombat/Run.anim";
            var run=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!run){run=UnityEngine.Object.Instantiate(source);run.name="Run";AssetDatabase.CreateAsset(run,path);}
            else {EditorUtility.CopySerialized(source,run);run.name="Run";}
            // The rig is Generic. Remove only accumulated horizontal root travel: the physics
            // controller owns movement, while the remaining pose and stride stay animated.
            foreach(var binding in AnimationUtility.GetCurveBindings(run)){
                if(binding.type!=typeof(Transform) || (binding.path!="Bip01" && binding.path!="Bip01/Bip01 Pelvis") ||
                   (binding.propertyName!="m_LocalPosition.x" && binding.propertyName!="m_LocalPosition.z"))continue;
                var curve=AnimationUtility.GetEditorCurve(run,binding);var keys=curve.keys;if(keys.Length<2)continue;
                float span=keys[keys.Length-1].time-keys[0].time;if(span<=0)continue;
                float drift=(keys[keys.Length-1].value-keys[0].value)/span;
                for(int i=0;i<keys.Length;i++){var k=keys[i];k.value-=drift*(k.time-keys[0].time);k.inTangent-=drift;k.outTangent-=drift;keys[i]=k;}
                curve.keys=keys;AnimationUtility.SetEditorCurve(run,binding,curve);
            }
            var settings=AnimationUtility.GetAnimationClipSettings(run);settings.loopTime=true;settings.loopBlend=true;AnimationUtility.SetAnimationClipSettings(run,settings);EditorUtility.SetDirty(run);
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Resources/ArenaCombat/MonkCombat.controller");
            if(!controller)throw new Exception("Combat controller missing");var sm=controller.layers[0].stateMachine;
            var state=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Run");if(!state)state=sm.AddState("Run",new Vector3(500,300));state.motion=run;EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();File.WriteAllText(request+".result","PASS: Running clip "+source.length+" seconds, looped and connected to Run; original attack and idle retained.");
        }catch(Exception e){File.WriteAllText(request+".result","FAIL "+e);}
    }
}
