#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FYP2.Dragon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class DragonCrewVerification
    {
        const string Pending="FYP2.CrewVerification.Pending";static IEnumerator steps;static int frame;static bool background;static readonly List<string> checks=new List<string>();
        [InitializeOnLoadMethod]static void Install(){EditorApplication.playModeStateChanged-=OnPlay;EditorApplication.playModeStateChanged+=OnPlay;}
        public static void Run(){if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");var active=EditorSceneManager.GetActiveScene();if(active.isDirty)EditorSceneManager.SaveScene(active);EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");SessionState.SetBool(Pending,true);SessionState.SetBool(EditorXRInputMode.ForceSimulation,true);EditorApplication.isPlaying=true;}
        static void OnPlay(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Pending,false))return;SessionState.SetBool(Pending,false);checks.Clear();background=Application.runInBackground;Application.runInBackground=true;steps=Steps();frame=-1;EditorApplication.update+=Tick;}
        static void Tick(){EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.isPaused||frame==Time.frameCount)return;frame=Time.frameCount;try{if(steps.MoveNext())return;Finish(null);}catch(Exception e){Finish(e);}}
        static IEnumerator Steps()
        {
            var game=Object.FindObjectOfType<DragonBoatFestival>();for(int i=0;i<12;i++)yield return null;game.BeginPractice();for(int i=0;i<5;i++)yield return null;
            var crew=Object.FindObjectsOfType<DragonCrewRowing>();if(crew.Length!=28)throw new InvalidOperationException("Expected 28 rowers across all six boats.");
            var clock=typeof(DragonBoatFestival).GetField("practiceStartedAt",BindingFlags.NonPublic|BindingFlags.Instance);float maximum=0,minimum=float.MaxValue;
            for(int phase=0;phase<12;phase++)
            {
                clock.SetValue(game,Time.unscaledTime-phase/12f*(60/game.Stage.bpm));for(int i=0;i<3;i++)yield return null;
                foreach(var rower in crew)
                {
                    maximum=Mathf.Max(maximum,rower.GripError);minimum=Mathf.Min(minimum,rower.BladeOutboardDistance);
                    if(rower.BladeOutboardDistance<.85f)throw new InvalidOperationException("Blade crosses the hull center/inboard: "+rower.name+" side "+rower.side+" distance "+rower.BladeOutboardDistance);
                    if(rower.GripError>.11f)throw new InvalidOperationException("Hand is too far from shaft: "+rower.name+" side "+rower.side+" error "+rower.GripError);
                }
                if(phase==2){Directory.CreateDirectory("Documentation/FYP2/DragonBoat");FYP2ExpansionCapture.Shot(game.head.position,game.head.rotation,80,"Documentation/FYP2/DragonBoat/08-outboard-rowing-player.png");var p=game.boat.position;FYP2ExpansionCapture.Shot(p+new Vector3(3,2.6f,-6),Quaternion.LookRotation(p+new Vector3(3,.6f,0)-(p+new Vector3(3,2.6f,-6))),65,"Documentation/FYP2/DragonBoat/09-outboard-rowing-side.png");}
            }
            checks.Add("PASS 28 rowers / six boats / twelve stroke phases: left seats use +Z water; right seats use -Z water.");checks.Add("PASS Maximum wrist-to-shaft-grip error "+maximum.ToString("0.000")+" m; minimum outboard blade distance "+minimum.ToString("0.000")+" m (hull half-width approximately 0.8 m).");
        }
        static void Finish(Exception error){EditorApplication.update-=Tick;steps=null;Application.runInBackground=background;Directory.CreateDirectory("Documentation/FYP2/DragonBoat");File.WriteAllText("Documentation/FYP2/DragonBoat/crew-verification.txt",(error==null?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\n"+string.Join("\n",checks)+"\n"+error);if(error!=null)Debug.LogError(error);EditorApplication.isPlaying=false;}
    }
}
#endif
