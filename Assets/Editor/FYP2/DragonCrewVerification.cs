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
            foreach(var rower in crew){var renderer=rower.GetComponentInChildren<SkinnedMeshRenderer>();if(AssetDatabase.GetAssetPath(renderer.sharedMesh)!=DragonBaldCrewSetup.ModelPath||!renderer.sharedMaterials.Contains(DragonBaldCrewSetup.ScalpMaterial))throw new InvalidOperationException("Crew has not received the bald mesh/material: "+rower.name);}
            checks.Add("PASS All 28 visible rowers use the dedicated bald, beardless mesh and skin material.");
            var clock=typeof(DragonBoatFestival).GetField("practiceStartedAt",BindingFlags.NonPublic|BindingFlags.Instance);float maximum=0,minimum=float.MaxValue,soleClearance=float.MaxValue,footDrift=0,armClearance=float.MaxValue;int footSamples=0;
            Transform Bone(DragonCrewRowing rower,string name)=>rower.GetComponentsInChildren<Transform>().First(t=>t.name==name);
            var firstChest=new Dictionary<DragonCrewRowing,Quaternion>();var firstHead=new Dictionary<DragonCrewRowing,Vector3>();
            var chestRange=crew.ToDictionary(r=>r,r=>0f);var headRange=crew.ToDictionary(r=>r,r=>0f);
            var feet=crew.ToDictionary(r=>r,r=>new[]{"L","R"}.Select(l=>DragonCrewFootingSetup.Vessel(r).InverseTransformPoint(Bone(r,"Foot_"+l).position)).ToArray());
            for(int phase=0;phase<24;phase++)
            {
                for(int i=0;i<3;i++)yield return null;clock.SetValue(game,Time.unscaledTime-phase/24f*(60/game.Stage.bpm));
                foreach(var rower in crew)typeof(DragonCrewRowing).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rower,null);
                foreach(var rower in crew)
                {
                    var vesselNow=DragonCrewFootingSetup.Vessel(rower);var chest=Bone(rower,"Chest");var head=Bone(rower,"Head");
                    var chestRotation=Quaternion.Inverse(vesselNow.rotation)*chest.rotation;var headPosition=vesselNow.InverseTransformPoint(head.position);
                    if(phase==0){firstChest[rower]=chestRotation;firstHead[rower]=headPosition;}
                    chestRange[rower]=Mathf.Max(chestRange[rower],Quaternion.Angle(firstChest[rower],chestRotation));
                    headRange[rower]=Mathf.Max(headRange[rower],Vector3.Distance(firstHead[rower],headPosition));
                    foreach(string arm in new[]{"L","R"})
                    {
                        var elbow=Bone(rower,"Forearm_"+arm);var wrist=Bone(rower,"Hand_"+arm);
                        for(int sample=0;sample<=8;sample++)
                        {
                            var point=Vector3.Lerp(elbow.position,wrist.position,sample/8f);
                            var bottom=Bone(rower,"Hips").position+vesselNow.up*.10f;var axis=chest.position+vesselNow.up*.09f-bottom;
                            var closest=bottom+axis*Mathf.Clamp01(Vector3.Dot(point-bottom,axis)/axis.sqrMagnitude);
                            float gap=Vector3.Distance(point,closest);armClearance=Mathf.Min(armClearance,gap);
                            if(gap<.115f)throw new InvalidOperationException("Forearm crosses torso center: "+rower.name+" "+arm+" distance "+gap);
                        }
                    }
                    foreach(string leg in new[]{"L","R"})
                    {
                        var shoe=DragonCrewFootingSetup.FootSurface(rower,leg);var vessel=DragonCrewFootingSetup.Vessel(rower);
                        footDrift=Mathf.Max(footDrift,Vector3.Distance(vessel.InverseTransformPoint(Bone(rower,"Foot_"+leg).position),feet[rower][leg=="L"?0:1]));
                        var center=shoe.Aggregate(Vector3.zero,(a,b)=>a+b)/shoe.Length;float floor=DragonCrewFootingSetup.FloorHeight(vessel,center.x,center.z);
                        float clearance=shoe.Min(v=>v.y)-floor;soleClearance=Mathf.Min(soleClearance,clearance);footSamples++;
                        if(clearance<.002f||clearance>.03f)throw new InvalidOperationException("Shoe penetrates or floats above the canoe floor: "+rower.name+" "+leg+" clearance "+clearance);
                        if(shoe.Any(v=>Mathf.Abs(v.z)>.465f))throw new InvalidOperationException("Shoe extends outside the inner floor: "+rower.name+" "+leg);
                    }
                    maximum=Mathf.Max(maximum,rower.GripError);minimum=Mathf.Min(minimum,rower.BladeOutboardDistance);
                    if(rower.BladeOutboardDistance<.85f)throw new InvalidOperationException("Blade crosses the hull center/inboard: "+rower.name+" side "+rower.side+" distance "+rower.BladeOutboardDistance);
                    if(rower.GripError>.035f)throw new InvalidOperationException("Hand is too far from shaft: "+rower.name+" side "+rower.side+" error "+rower.GripError);
                }
                if(phase==0||phase==6||phase==12||phase==18)
                {
                    var actor=crew.First(r=>r.side==-1&&DragonCrewFootingSetup.Vessel(r).name=="Player racing dragon boat");var vessel=DragonCrewFootingSetup.Vessel(actor);var focus=Bone(actor,"Hips").position+vessel.up*.42f;
                    var camera=focus+vessel.TransformDirection(new Vector3(.35f,.25f,-2.7f));
                    FYP2ExpansionCapture.Shot(camera,Quaternion.LookRotation(focus-camera,vessel.up),52,"Documentation/FYP2/DragonBoat/rowing-phase-"+phase.ToString("00")+".png");
                }
                if(phase==2){DragonBaldCrewSetup.Capture();DragonCrewFootingSetup.Capture();Directory.CreateDirectory("Documentation/FYP2/DragonBoat");FYP2ExpansionCapture.Shot(game.head.position,game.head.rotation,80,"Documentation/FYP2/DragonBoat/08-outboard-rowing-player.png");var p=game.boat.position;FYP2ExpansionCapture.Shot(p+new Vector3(3,2.6f,-6),Quaternion.LookRotation(p+new Vector3(3,.6f,0)-(p+new Vector3(3,2.6f,-6))),65,"Documentation/FYP2/DragonBoat/09-outboard-rowing-side.png");}
            }
            if(footDrift>.003f)throw new InvalidOperationException("Planted foot drift: "+footDrift);
            if(chestRange.Values.Min()<20||headRange.Values.Min()<.12f)throw new InvalidOperationException("Insufficient upper-body participation: chest "+chestRange.Values.Min()+" degrees, head travel "+headRange.Values.Min()+" m");
            checks.Add("PASS Every rower participates: minimum chest rotation range "+chestRange.Values.Min().ToString("0.0")+" degrees; minimum head travel "+headRange.Values.Min().ToString("0.000")+" m.");
            checks.Add("PASS Minimum forearm-to-torso-axis distance "+armClearance.ToString("0.000")+" m; maximum planted ankle drift "+footDrift.ToString("0.00000")+" m.");
            checks.Add("PASS "+footSamples+" skinned-shoe samples across all six boats: minimum floor clearance "+soleClearance.ToString("0.0000")+" m; all shoe vertices remain inside the inner floor width.");
            checks.Add("PASS 28 rowers / six boats / 24 stroke phases: left seats use +Z water; right seats use -Z water.");checks.Add("PASS Maximum palm-to-shaft-grip error "+maximum.ToString("0.000")+" m; minimum outboard blade distance "+minimum.ToString("0.000")+" m (hull half-width approximately 0.8 m).");
        }
        static void Finish(Exception error){EditorApplication.update-=Tick;steps=null;Application.runInBackground=background;Directory.CreateDirectory("Documentation/FYP2/DragonBoat");File.WriteAllText("Documentation/FYP2/DragonBoat/crew-verification.txt",(error==null?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\n"+string.Join("\n",checks)+"\n"+error);if(error!=null)Debug.LogError(error);EditorApplication.isPlaying=false;}
    }
}
#endif
