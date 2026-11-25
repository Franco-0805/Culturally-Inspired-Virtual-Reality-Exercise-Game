using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static SilatJurusOneAnimationBuilder;
using Pose = SilatJurusOneAnimationBuilder.Pose;

public static class SilatJurusFourAnimationBuilder
{
    const string Output="Library/SilatJurus4Preview";
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    // Hand-authored observations, not mocap. Floor positions and high kicks are
    // adapted for standing VR practice. Travel and turns stay within the station.
    static readonly Pose[] Poses={
        P(0,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        P(1.2f,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        // 1:40 low leg extension; standing lunge with hands sweeping low.
        P(3.4f,.30f,V(.08f,0,0),V(-.34f,0,-.14f),V(.38f,0,.20f),V(-.12f,.94f,.30f),V(.35f,1.02f,.22f),yaw:45,chest:8,ln:Vector3.up,rn:Vector3.down),
        P(4.4f,.30f,V(.08f,0,0),V(-.34f,0,-.14f),V(.38f,0,.20f),V(-.12f,.94f,.30f),V(.35f,1.02f,.22f),yaw:45,chest:8,ln:Vector3.up,rn:Vector3.down),
        // 1:42 one palm faces up near the face, other hand low.
        P(6.2f,.26f,V(.06f,0,0),V(-.30f,0,-.13f),V(.34f,0,.18f),V(-.12f,1.04f,.25f),V(.30f,1.53f,.36f),yaw:45,ln:Vector3.down,rn:Vector3.up),
        P(7.2f,.26f,V(.06f,0,0),V(-.30f,0,-.13f),V(.34f,0,.18f),V(-.12f,1.04f,.25f),V(.30f,1.53f,.36f),yaw:45,ln:Vector3.down,rn:Vector3.up),
        // 1:45 rise and turn; upright palm beside the face, opposite fist at waist.
        P(9.3f,.12f,V(.02f,0,0),V(-.26f,0,-.16f),V(.26f,0,.21f),V(-.21f,1.04f,.12f),V(.26f,1.57f,.25f),yaw:65,chest:5,lc:1,rn:Vector3.forward),
        P(10.5f,.12f,V(.02f,0,0),V(-.26f,0,-.16f),V(.26f,0,.21f),V(-.21f,1.04f,.12f),V(.26f,1.57f,.25f),yaw:65,chest:5,lc:1,rn:Vector3.forward),
        // 1:48 low fist with opposite chest guard during stepping.
        P(12.4f,.12f,V(.06f,0,0),V(-.26f,0,-.12f),V(.28f,0,.18f),V(-.12f,1.31f,.27f),V(.27f,.94f,.28f),yaw:55,chest:8,rc:1,ln:Vector3.forward),
        // 1:49 turn into a straight fist extension, other hand at waist.
        P(14.5f,.17f,V(0,0,.03f),V(-.27f,0,.22f),V(.27f,0,-.17f),V(-.18f,1.02f,.12f),V(.21f,1.43f,.60f),yaw:5,chest:-8,lc:1,rc:1),
        P(15.3f,.17f,V(0,0,.03f),V(-.27f,0,.22f),V(.27f,0,-.17f),V(-.18f,1.02f,.12f),V(.21f,1.43f,.60f),yaw:5,chest:-8,lc:1,rc:1),
        // 1:51 palm guard with lower lunge.
        P(17.3f,.26f,V(-.04f,0,0),V(-.35f,0,.20f),V(.34f,0,-.16f),V(-.16f,1.36f,.32f),V(.13f,1.31f,.40f),yaw:-10,chest:-5,ln:Vector3.forward,rn:Vector3.forward),
        // 1:53 high kick reduced to supported knee lift and low extension.
        P(19.3f,.02f,V(.10f,0,0),V(-.14f,.38f,.25f),V(.13f,0,0),V(-.30f,1.31f,.31f),V(.14f,1.25f,.23f),yaw:-10),
        P(20.6f,.02f,V(.10f,0,0),V(-.15f,.35f,.57f),V(.13f,0,0),V(-.37f,1.35f,.28f),V(.15f,1.25f,.23f),yaw:-10,chest:-5),
        P(22.0f,.13f,V(0,0,0),V(-.25f,0,.20f),V(.24f,0,-.10f),V(-.20f,1.33f,.24f),V(.18f,1.30f,.27f),yaw:0),
        // 1:55 high diagonal extension with the other palm across chest.
        P(24.2f,.15f,V(0,0,.02f),V(-.30f,0,.20f),V(.29f,0,-.14f),V(-.48f,1.70f,.30f),V(-.04f,1.28f,.29f),yaw:-10,chest:-8,ln:Vector3.up,rn:Vector3.forward),
        P(25.4f,.15f,V(0,0,.02f),V(-.30f,0,.20f),V(.29f,0,-.14f),V(-.48f,1.70f,.30f),V(-.04f,1.28f,.29f),yaw:-10,chest:-8,ln:Vector3.up,rn:Vector3.forward),
        // 1:57 turn with a circular palm sweep; fingers obscured -> relaxed palms.
        P(27.1f,.12f,V(0,0,0),V(-.25f,0,-.14f),V(.27f,0,.16f),V(-.12f,1.34f,.32f),V(.40f,1.24f,.38f),yaw:45,chest:6,ln:Vector3.forward,rn:Vector3.down),
        P(28.8f,.15f,V(.04f,0,0),V(-.28f,0,-.15f),V(.30f,0,.18f),V(-.18f,1.28f,.25f),V(.36f,1.38f,.39f),yaw:55,ln:Vector3.up,rn:Vector3.forward),
        P(30.2f,.15f,V(.04f,0,0),V(-.28f,0,-.15f),V(.30f,0,.18f),V(-.18f,1.28f,.25f),V(.36f,1.38f,.39f),yaw:55,ln:Vector3.up,rn:Vector3.forward),
        P(32.3f,.10f,V(0,0,0),V(-.24f,0,0),V(.24f,0,0),V(-.23f,1.15f,.23f),V(.23f,1.15f,.23f)),
        P(34.5f,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        P(36,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left)
    };
    [InitializeOnLoadMethod] static void Pending(){EditorApplication.delayCall+=()=>{if(!File.Exists(Output+"/generate.request"))return;File.Delete(Output+"/generate.request");try{Generate();}catch(Exception e){File.WriteAllText(Output+"/status.txt",e.ToString());Debug.LogException(e);}};}
    [MenuItem("Tools/Silat/Generate Jurus 4 VR Study")]
    public static void Generate(){GenerateStudy("Assets/Silat/Training/SilatJurus4VRStudy.anim",Output,36,Poses,"SilatJurus4VRStudy","Source: https://www.youtube.com/watch?v=tHZvw4P4OcI 1:36-2:00. Jurus 4 title around 1:38, action approximately 1:40-1:58. Hand-authored VR approximation: kneeling replaced by standing lunge, high kick reduced, travel compressed. Ambiguous gestures use palms. Not motion capture or certified instruction.");}
}
