using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
[InitializeOnLoad] static class VerifySalahLoop {
 static VerifySalahLoop(){EditorApplication.delayCall+=Check;}
 static void Check(){const string request="Library/CulturalRoaming/verify-salah-loop.request";if(!File.Exists(request))return;File.Delete(request);GameObject instance=null;
 try{
 var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/CulturalRoaming/Generated/Salah Demonstration.controller");
 var state=controller.layers[0].stateMachine.defaultState;var clip=state.motion as AnimationClip;
 if(!clip || clip.length<=0)throw new Exception("Missing prayer animation");
 var transition=state.transitions[0];if(transition.destinationState!=state||!transition.hasExitTime||!transition.canTransitionToSelf)throw new Exception("Repeat transition invalid");
 instance=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/muslim-prayer-islam-salah/source/abdul male.fbx"));instance.hideFlags=HideFlags.HideAndDontSave;
 var animator=instance.AddComponent<Animator>();animator.runtimeAnimatorController=controller;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.Rebind();animator.Update(0);
 int resets=0;float previous=0;for(float t=0;t<clip.length*2.5f;t+=.05f){animator.Update(.05f);float now=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;if(now<previous-.5f)resets++;previous=now;}
 if(resets<2)throw new Exception("Expected two repeats, got "+resets);
 File.WriteAllText(request+".result","PASS: actual Animator evaluated for 2.5 cycles; "+resets+" automatic restarts; clip duration "+clip.length+" seconds.");
 }catch(Exception e){File.WriteAllText(request+".result","FAIL: "+e);}finally{if(instance)UnityEngine.Object.DestroyImmediate(instance);}}
}
