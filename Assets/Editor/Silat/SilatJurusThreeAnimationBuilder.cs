using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static SilatJurusOneAnimationBuilder;
using Pose = SilatJurusOneAnimationBuilder.Pose;

public static class SilatJurusThreeAnimationBuilder
{
    const string Output="Library/SilatJurus3Preview";
    const string Request=Output+"/generate.request";
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

    // VR adaptation approved by the user: low kicks and a low lunge replace
    // the source's high kick and seated leg extension. Palms replace ambiguity.
    static readonly Pose[] Poses=
    {
        P(0,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        P(1.2f,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        // 1:19: descend into a lunge and open the arms.
        P(3.2f,.30f,V(-.08f,0,0),V(-.38f,0,.12f),V(.33f,0,-.12f),V(-.45f,1.12f,.25f),V(.45f,1.18f,.08f),yaw:-55,chest:-8,ln:Vector3.up,rn:Vector3.back),
        P(4.2f,.30f,V(-.08f,0,0),V(-.38f,0,.12f),V(.33f,0,-.12f),V(-.45f,1.12f,.25f),V(.45f,1.18f,.08f),yaw:-55,chest:-8,ln:Vector3.up,rn:Vector3.back),
        // 1:20: rise into a diagonal high guard.
        P(5.8f,.12f,V(-.04f,0,0),V(-.32f,0,.10f),V(.28f,0,-.09f),V(-.52f,1.61f,.20f),V(.13f,1.03f,.20f),yaw:-55,chest:-5,ln:Vector3.left,rn:Vector3.up),
        // 1:21: crossed forearms, then the double high guard at 1:22.
        P(7.4f,.12f,V(0,0,0),V(-.29f,0,.10f),V(.27f,0,-.08f),V(.10f,1.30f,.27f),V(-.10f,1.18f,.35f),yaw:-40,ln:Vector3.forward,rn:Vector3.up),
        P(9.2f,.10f,V(0,0,0),V(-.28f,0,.09f),V(.26f,0,-.07f),V(-.28f,1.70f,.22f),V(.18f,1.62f,.35f),yaw:-35,ln:Vector3.forward,rn:Vector3.forward),
        // 1:23–1:24: lead palm extends, opposite hand remains high.
        P(10.8f,.12f,V(-.03f,0,0),V(-.30f,0,.09f),V(.27f,0,-.07f),V(-.60f,1.35f,.20f),V(.10f,1.66f,.16f),yaw:-40,chest:-8,ln:Vector3.left,rn:Vector3.forward),
        P(12.1f,.09f,V(0,0,0),V(-.23f,0,.06f),V(.21f,0,-.03f),V(-.24f,1.58f,.24f),V(.47f,1.10f,.14f),yaw:-10,ln:Vector3.up,rn:Vector3.down),
        // 1:25–1:28: knee lift, then a reduced forward leg extension.
        P(13.7f,.01f,V(.10f,0,0),V(-.13f,.40f,.26f),V(.13f,0,0),V(-.33f,1.60f,.25f),V(.17f,1.05f,.30f),ln:Vector3.up,rn:Vector3.down),
        P(14.7f,.01f,V(.10f,0,0),V(-.13f,.40f,.26f),V(.13f,0,0),V(-.33f,1.60f,.25f),V(.17f,1.05f,.30f),ln:Vector3.up,rn:Vector3.down),
        P(15.6f,.01f,V(.09f,0,0),V(-.12f,.38f,.57f),V(.13f,0,0),V(-.44f,1.50f,.22f),V(.24f,1.11f,.20f),ln:Vector3.forward,rn:Vector3.down),
        // 1:29: step down before moving into the wide stance.
        P(16.5f,.10f,V(0,0,0),V(-.22f,0,.18f),V(.20f,0,-.04f),V(-.28f,1.08f,.25f),V(.16f,1.18f,.28f)),
        P(17.8f,.24f,V(0,0,0),V(-.44f,0,.09f),V(.44f,0,-.07f),V(-.20f,1.05f,.32f),V(.17f,1.20f,.28f),yaw:-8,ln:Vector3.up,rn:Vector3.forward),
        // 1:30: the fist is clearly visible, with the other hand guarding below.
        P(19.0f,.18f,V(.02f,0,.02f),V(-.27f,0,-.18f),V(.25f,0,.22f),V(.12f,1.20f,.28f),V(.18f,1.43f,.47f),yaw:8,rc:1,rn:Vector3.down),
        // 1:31–1:32 high kick adapted to a moderate knee and low kick.
        P(20.4f,.02f,V(-.10f,0,0),V(-.13f,0,0),V(.13f,.42f,.26f),V(-.18f,1.23f,.25f),V(.24f,1.36f,.35f),yaw:8,rc:1),
        P(21.4f,.02f,V(-.10f,0,0),V(-.13f,0,0),V(.14f,.40f,.56f),V(-.18f,1.23f,.25f),V(.27f,1.38f,.35f),yaw:8,rc:1),
        P(22.3f,.10f,V(0,0,0),V(-.20f,0,-.04f),V(.24f,0,.18f),V(-.18f,1.30f,.27f),V(.20f,1.17f,.26f),yaw:20,rc:1),
        // 1:33–1:35: turn and lower; retain the arm arc, replace sitting with a lunge.
        P(23.8f,.20f,V(.06f,0,0),V(-.34f,0,-.10f),V(.36f,0,.12f),V(-.15f,1.28f,.30f),V(.48f,1.20f,.22f),yaw:45,chest:8),
        P(25.4f,.32f,V(.12f,0,0),V(-.39f,0,-.12f),V(.43f,0,.12f),V(-.10f,1.68f,.25f),V(.48f,1.03f,.30f),yaw:55,chest:8,ln:Vector3.forward,rn:Vector3.down),
        P(27.0f,.32f,V(.12f,0,0),V(-.39f,0,-.12f),V(.43f,0,.12f),V(-.10f,1.68f,.25f),V(.48f,1.03f,.30f),yaw:55,chest:8,ln:Vector3.forward,rn:Vector3.down),
        P(28.7f,.12f,V(0,0,0),V(-.29f,0,0),V(.29f,0,0),V(-.24f,1.16f,.24f),V(.24f,1.16f,.24f)),
        P(30.5f,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        P(32,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left)
    };

    [InitializeOnLoadMethod]
    static void Pending()
    {
        EditorApplication.delayCall+=()=>
        {
            if(!File.Exists(Request))return;
            File.Delete(Request);
            try{Generate();}
            catch(Exception e){File.WriteAllText(Output+"/status.txt",e.ToString());Debug.LogException(e);}
        };
    }
    [MenuItem("Tools/Silat/Generate Jurus 3 VR Adaptation Preview")]
    public static void Generate()
    {
        GenerateStudy("Assets/Silat/Training/SilatJurus3VRStudy.anim",Output,32,Poses,"SilatJurus3VRStudy",
            "Source: i kade suka wiadnyana, Seni Tunggal tangan kosong Pencak Silat | Jurus 1–7 | Tutorial\nhttps://www.youtube.com/watch?v=tHZvw4P4OcI&t=76s\nJurus 3 footage approximately 1:18–1:35.\nUser-approved VR adaptation: reduced kicks, seated extension replaced by a low standing lunge. Ambiguous hands use relaxed palms. Hand-authored approximation, not motion capture or certified instruction.\n32 seconds including relaxed lead-in and return. The approved Jurus 1 training remains installed.\n");
    }
}
