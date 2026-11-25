using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static SilatJurusOneAnimationBuilder;
using Pose=SilatJurusOneAnimationBuilder.Pose;
public static class SilatJurusFiveAnimationBuilder
{
    const string Output="Library/SilatJurus5Preview";
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    // Standing visual approximation of the reference. Unseen hand shapes use palms.
    // Crossed travel is softened into staggered steps for the VR practice station.
    static readonly Pose[] Poses={
        P(0,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        P(1.2f,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        // 2:02 upright palm guard, opposite fist close to the waist.
        P(3.2f,.18f,V(.02f,0,0),V(-.24f,0,-.17f),V(.24f,0,.19f),V(-.21f,1.02f,.10f),V(.28f,1.60f,.30f),yaw:45,chest:6,lc:1,rn:Vector3.forward),
        // 2:03 low palm with the lead palm extending; softened crossing step.
        P(5.9f,.29f,V(.05f,0,0),V(-.18f,0,.11f),V(.20f,0,.27f),V(-.22f,.99f,.35f),V(.27f,1.42f,.55f),yaw:45,chest:5,ln:Vector3.down,rn:Vector3.forward),
        // 2:05–2:06 forward/high guard; leading hand partly outside frame.
        P(7.7f,.24f,V(.04f,0,.02f),V(-.26f,0,-.14f),V(.29f,0,.22f),V(-.12f,1.24f,.27f),V(.31f,1.47f,.48f),yaw:45,ln:Vector3.up,rn:Vector3.forward),
        P(9.6f,.18f,V(.03f,0,0),V(-.25f,0,-.16f),V(.27f,0,.20f),V(-.13f,1.15f,.24f),V(.43f,1.75f,.26f),yaw:40,chest:6,ln:Vector3.down,rn:Vector3.forward),
        // 2:08 fist held low while stepping into a wider stance.
        P(11.6f,.34f,V(.05f,0,0),V(-.33f,0,-.15f),V(.35f,0,.20f),V(-.15f,1.18f,.24f),V(.34f,1.02f,.38f),yaw:45,rc:1,ln:Vector3.up),
        // 2:09 outward arm extension, supported by the other guard.
        P(13.6f,.36f,V(.03f,0,0),V(-.39f,0,-.12f),V(.39f,0,.19f),V(-.13f,1.23f,.24f),V(.57f,1.47f,.27f),yaw:50,chest:8,ln:Vector3.forward,rn:Vector3.down),
        // 2:11 change support with upright palm and low opposite hand.
        P(16.2f,.21f,V(0,0,0),V(-.25f,0,-.10f),V(.25f,0,.15f),V(-.25f,.98f,.25f),V(.28f,1.55f,.33f),yaw:25,ln:Vector3.down,rn:Vector3.forward),
        // 2:12 one bent high guard; opposite hand extends sideways and low.
        P(18.3f,.32f,V(-.04f,0,0),V(-.28f,0,.20f),V(.25f,0,-.15f),V(-.28f,1.65f,.15f),V(.51f,1.12f,.22f),yaw:-20,chest:-6,ln:Vector3.forward,rn:Vector3.down),
        // 2:14 bring the hands forward while rising; no forced high kick.
        P(21.2f,.12f,V(0,0,0),V(-.18f,0,.03f),V(.18f,0,-.03f),V(-.24f,1.52f,.35f),V(.30f,1.35f,.50f),yaw:25,ln:Vector3.forward,rn:Vector3.down),
        // 2:16–2:17 arm extends level while the other returns to the waist.
        P(23.4f,.06f,V(0,0,0),V(-.15f,0,-.02f),V(.15f,0,.03f),V(-.18f,1.02f,.10f),V(.23f,1.43f,.58f),yaw:10,chest:-5,lc:1,rn:Vector3.down),
        // 2:20 bent knees with a forward upward palm; other hand at waist.
        P(26.5f,.34f,V(.02f,0,0),V(-.28f,0,-.12f),V(.30f,0,.20f),V(-.18f,1.02f,.12f),V(.28f,1.31f,.52f),yaw:35,chest:5,lc:1,rn:Vector3.up),
        P(30.0f,.18f,V(0,0,0),V(-.23f,0,0),V(.23f,0,0),V(-.23f,1.15f,.22f),V(.23f,1.15f,.22f)),
        P(32.5f,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        P(34,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left)
    };
    // Deliberate rhythm: quicker techniques, readable guard positions, unhurried return.
    static readonly float[] RhythmTimes={0,.8f,2.2f,4.3f,5.6f,6.9f,8.5f,9.8f,11.9f,13.7f,15.7f,17.4f,20f,23f,25f,26f};
    public static float RemapTime(float time)
    {
        for(int i=1;i<Poses.Length;i++)if(time<=Poses[i].t)return Mathf.Lerp(RhythmTimes[i-1],RhythmTimes[i],Mathf.InverseLerp(Poses[i-1].t,Poses[i].t,time));
        return RhythmTimes[RhythmTimes.Length-1];
    }
    static Pose[] RhythmicPoses(){var result=(Pose[])Poses.Clone();for(int i=0;i<result.Length;i++)result[i].t=RhythmTimes[i];return result;}
    [InitializeOnLoadMethod]static void Pending(){EditorApplication.delayCall+=()=>{if(!File.Exists(Output+"/generate.request"))return;File.Delete(Output+"/generate.request");try{Generate();}catch(Exception e){File.WriteAllText(Output+"/status.txt",e.ToString());Debug.LogException(e);}};}
    [MenuItem("Tools/Silat/Generate Jurus 5 VR Preview")]
    public static void Generate(){GenerateStudy("Assets/Silat/Training/SilatJurus5VRStudy.anim",Output,26,RhythmicPoses(),"SilatJurus5VRStudy","Reference https://www.youtube.com/watch?v=tHZvw4P4OcI Jurus 5 approximately 2:00-2:21. Observed full-screen frames at 2:02,03,05,06,08,09,11,12,14,16,17,20; Jurus 6 title at 2:23. Hand-authored VR approximation, not mocap or authenticated instruction. Occluded gestures use relaxed palms. Coordinated pelvis/torso/hand frame, alternating lifted steps, continuous monotone pose curves. Increased knee flexion and stance depth at user request; lowest authored pelvis lowering 0.36 reference metres. Crossed travel softened to staggered steps. Relaxed lead-in and return added. Rhythm reference: https://www.youtube.com/watch?v=INzM6ON_8F0 (independent Jurus 5 demonstration, approximately 9 seconds). Hand-authored coaching rhythm remains slower, 26 seconds. Pelvis leads the chest and hand arrival slightly; larger knee range retained.");}
}
