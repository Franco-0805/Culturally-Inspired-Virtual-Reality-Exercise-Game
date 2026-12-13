using System.IO;
using System.Reflection;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using CulturalRoaming;

[InitializeOnLoad] public static class VerifyGuardianRefinement
{
    const string Key = "VerifyGuardianRefinement";
    const BindingFlags Private = BindingFlags.Instance|BindingFlags.NonPublic;
    static int step;
    static float at, before, returnStarted;
    static bool returnSalute;
    static Vector3 start;
    static bool healthChecked;
    static string observedAction;
    static Vector3[] lastJoints;
    static int riseShot;
    static float riseStarted;
    static double began;
    static float maximumJointStep;
    static int lastFrame;
    static VerifyGuardianRefinement() => EditorApplication.update += Tick;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes_dst/Cultural Roaming.unity");
        SessionState.SetBool(Key,true);
        began=EditorApplication.timeSinceStartup;
        EditorApplication.isPlaying = true;
    }

    static void Require(bool ok, string what)
    {
        if (!ok) throw new System.InvalidOperationException(what);
    }

    static void Shot(Transform actor,string name)
    {
        var c = new GameObject("Test photo camera").AddComponent<Camera>();
        c.transform.position = actor.position+actor.forward*3.35f+actor.right*.42f+Vector3.up*1.5f;
        c.transform.LookAt(actor.position+Vector3.up*1.09f);
        c.fieldOfView = 46;
        if (name.StartsWith("face"))
        {
            var head=actor.GetComponentsInChildren<Transform>().First(t=>t.name=="Head");
            c.transform.position=head.position+actor.forward*.74f+actor.right*.10f+Vector3.up*.13f;
            c.transform.LookAt(head.position+Vector3.up*.12f);
            c.fieldOfView=38;
        }
        var rt = RenderTexture.GetTemporary(500,620,24);
        var canvas = Object.FindObjectsOfType<Canvas>().Where(x => x.enabled).ToArray();
        foreach (var item in canvas) if(item.name!="Bronze Guardian overhead health") item.enabled = false;
        var hands = Object.FindObjectsOfType<ControllerHandVisuals>().SelectMany(v=>v.GetComponentsInChildren<SkinnedMeshRenderer>())
            .Where(m=>m.enabled && (m.transform.IsChildOf(vHand("Left Virtual Hand")) || m.transform.IsChildOf(vHand("Right Virtual Hand")))).ToArray();
        Transform vHand(string name) => GameObject.Find(name)?.transform;
        foreach(var hand in hands) hand.enabled = false;
        c.targetTexture = rt;
        c.Render();
        foreach(var hand in hands) hand.enabled = true;
        foreach (var item in canvas) item.enabled = true;
        RenderTexture.active = rt;
        var image = new Texture2D(500,620,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,500,620),0,0);
        image.Apply();
        File.WriteAllBytes("Library/guardian-custom-"+name+".png",image.EncodeToPNG());
        RenderTexture.active = null;
        c.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(image);
        Object.Destroy(c.gameObject);
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||Time.frameCount<8) return;
        if(EditorApplication.timeSinceStartup-began>240 && began>0) { Debug.LogError("REFINEMENT timeout");EditorApplication.Exit(1);return; }
        try
        {
            var module = Object.FindObjectOfType<CulturalRoamingModule>();
            var guardian = Object.FindObjectOfType<BronzeGuardian>();
            var duel = module.GetComponent<ArenaDuel>();
            object motion = typeof(BronzeGuardian).GetProperty("Motion",Private).GetValue(guardian);
            string Action() => motion.GetType().GetProperty("CurrentAction").GetValue(motion).ToString();
            bool AtStrike(string name)
            {
                float phase=(float)motion.GetType().GetProperty("NormalizedTime").GetValue(motion);
                return Action()==name&&phase>=.44f&&phase<=.65f;
            }
            void Hit(float value) => typeof(ArenaDuel).GetMethod("DamageMonk",Private).Invoke(duel,new object[]{value});
            void Wait(float delay) { at=Time.time+delay; step++; }
            void EnsureFacing()
            {
                var position = guardian.transform.position + guardian.transform.forward*1.03f + Vector3.up*1.63f;
                position.x = Mathf.Clamp(position.x,540f,554.5f);
                position.z = Mathf.Clamp(position.z,-43.8f,-29.3f);
                module.origin.MoveCameraToWorldLocation(position);
            }

            var currentAction=Action();
            var rig=guardian.transform.Find("Authored Shaolin Guardian");
            var points=rig.GetComponentsInChildren<Transform>().Where(t=>t.name=="Head"||t.name=="Hand.L"||t.name=="Hand.R"||t.name=="Foot.L"||t.name=="Foot.R").Select(j=>j.position-guardian.transform.position).ToArray();
            if(lastJoints!=null && step>1 && Time.frameCount==lastFrame+1)
            {
                for(int i=0;i<points.Length;i++)
                {
                    float jump=Vector3.Distance(points[i],lastJoints[i]);
                    if(jump>maximumJointStep) { maximumJointStep=jump; if(jump>.09f) Debug.Log("MOTION STEP "+i.ToString()+" "+observedAction+" -> "+currentAction+" "+jump); }
                    Require(jump<.35f,"Joint discontinuity "+i.ToString()+" "+observedAction+" -> "+currentAction+" "+jump);
                }
            }
            lastJoints=points;lastFrame=Time.frameCount;
            if(currentAction=="Rise" && observedAction!="Rise") {riseStarted=Time.time;riseShot=0;}
            if(currentAction=="Rise" && riseShot<5 && Time.time-riseStarted>=riseShot*.39f)
            {Shot(guardian.transform,"rise-"+riseShot);riseShot++;}
            observedAction=currentAction;
            if(duel.Active)
            {
                var bar=GameObject.Find("Bronze Guardian overhead health");
                Require(bar!=null,"Overhead bar not visible");
                var head=rig.GetComponentsInChildren<Transform>().First(t=>t.name=="Head");
                Require(Vector3.Distance(bar.transform.position,head.position+Vector3.up*.51f)<.1f,"Health bar not above animated head");
                Require(GameObject.Find("Arena Duel HUD").transform.Find("Monk energy background")==null,"Duplicate side health bar");
                var fill=bar.GetComponentsInChildren<RectTransform>().First(r=>r.name=="Guardian energy");
                Require(Mathf.Abs(fill.sizeDelta.x-170*duel.MonkEnergy/100f)<.1f,"Overhead bar not synced with damage");
                healthChecked=true;
            }
            if(Time.time<at)return;
            switch (step)
            {
                case 0:
                    Require(!guardian.GetComponentsInChildren<Animator>().Any(x=>x.enabled), "Imported Animator still active");
                    module.GetComponent<ChineseSimulatorGrounding>().enabled = false;
                    typeof(CulturalRoamingModule).GetProperty("InChinese").SetValue(module,true);
                    module.ChineseScore.Begin();
                    Time.captureFramerate = 60;
                    var skin=guardian.GetComponentsInChildren<SkinnedMeshRenderer>().First(x=>x.enabled);
                    Debug.Log("GUARDIAN MESH vertices="+skin.sharedMesh.vertexCount+" triangles="+skin.sharedMesh.triangles.Length/3+" materials="+skin.sharedMaterials.Length);
                    Require(skin.sharedMesh.vertexCount<100000 && skin.sharedMaterials.Length==1,"Guardian mesh exceeded geometry/material budget");
                    start = guardian.transform.position;
                    var target = new Vector3(547,8,-37);
                    module.origin.MoveCameraToWorldLocation(target);
                    Debug.Log("ORIGINAL PLAYERS start="+start+" target="+module.origin.Camera.transform.position);
                    Wait(.80f);
                    break;
                case 1:
                    Require(Action()=="Salute","Missing salute");
                    float gap=(float)motion.GetType().GetProperty("HandGap").GetValue(motion);
                    Require(gap < .31f,"Salute gap "+gap);
                    Shot(guardian.transform,"salute");
                    Shot(guardian.transform,"face");
                    Random.InitState(70421);
                    typeof(ArenaDuel).GetMethod("SwordPickedUp",Private).Invoke(duel,new object[]{null});
                    Wait(.90f);
                    break;
                case 2:
                    Require(Action()=="Run" && Vector3.Distance(start,guardian.transform.position)>.32f,"Original run did not move: "+Action()+" delta="+Vector3.Distance(start,guardian.transform.position)+" camera="+module.origin.Camera.transform.position+" root="+guardian.transform.position+" active="+duel.Active+" elapsed="+duel.Elapsed);
                    Shot(guardian.transform,"run");
                    Wait(.05f);
                    break;
                case 3:
                    if (AtStrike("Mountain"))
                    {
                        Shot(guardian.transform,"mountain");
                        Wait(.20f);
                    }
                    break;
                case 4:
                    Require(duel.PlayerEnergy<100,"Mountain did not make actual hand contact");
                    Shot(guardian.transform,"face-upright");
                    Hit(30);
                    Require(duel.MonkEnergy==70 && Action()=="Recoil","70% recoil");
                    EnsureFacing();
                    Wait(.28f);
                    break;
                case 5:
                    if (AtStrike("Wind"))
                    {
                        Shot(guardian.transform,"wind");
                        Hit(35);
                        Require(duel.MonkEnergy==35,"35% energy");
                        Wait(.28f);
                    }
                    break;
                case 6:
                    EnsureFacing();
                    Wait(.14f);
                    break;
                case 7:
                    if (AtStrike("Awakened"))
                    {
                        Shot(guardian.transform,"awakened");
                        Hit(12);
                        Require(Action()=="Fall","Missing third strike fall");
                        Wait(.86f);
                    }
                    break;
                case 8:
                    Shot(guardian.transform,"fall");
                    Wait(.70f);
                    break;
                case 9:
                    Require(Action()=="Rise","Missing original rise");
                    Shot(guardian.transform,"rise");
                    before = module.ChineseScore.Karma;
                    typeof(ArenaDuel).GetField("elapsed",Private).SetValue(duel,60f);
                    returnStarted=Time.time;
                    returnSalute=false;
                    Wait(0);
                    break;
                case 10:
                    // Time expires mid-rise. The shuffled preceding attacks change
                    // the return distance. Check the actual salute, not a timer.
                    if(!duel.Active && Action()=="Salute")returnSalute=true;
                    float homeDistance=Vector3.Distance(duel.MonkHome,guardian.transform.position);
                    if(duel.Active||duel.Resetting||!returnSalute)
                    {
                        Require(Time.time-returnStarted<9f,$"Missing return: {Action()}, {homeDistance:F2}m away, resetting={duel.Resetting}");
                        break;
                    }
                    Require(duel.ReadyForRound,"Return did not unlock next duel");
                    Debug.Log($"REFINEMENT salute observed and next round ready after {Time.time-returnStarted:F3}s");
                    Require(Vector3.Distance(duel.MonkHome,guardian.transform.position)<.03f,"Home position");
                    Require(module.ChineseScore.ArenaWon && Mathf.Abs(module.ChineseScore.Karma-before-30)<.01f,"Victory Karma");
                    Shot(guardian.transform,"return");
                    Require(healthChecked,"Health bar not checked");
                    Require(!Object.FindObjectsOfType<Canvas>().Any(c=>c.name=="Bronze Guardian overhead health"&&c.isActiveAndEnabled),"Health bar remains after finish");
                    Debug.Log("REFINEMENT maximum joint step "+maximumJointStep+" m/frame; overhead health follows damage and head, side opponent bar removed, result bar hidden.");
                    Debug.Log("ORIGINAL GUARDIAN PASS: imported Animator disabled; salute, run, three distinct moves, aligned damage cue, recoil, fall, rise, return, and +30 Karma.");
                    SessionState.SetBool(Key,false);
                    EditorApplication.Exit(0);
                    break;
            }
            if (Time.time>41f) throw new System.TimeoutException("Step "+step+" stuck on "+Action());
        }
        catch(System.Exception error)
        {
            Debug.LogError("ORIGINAL GUARDIAN FAIL: "+error);
            SessionState.SetBool(Key,false);
            EditorApplication.Exit(1);
        }
    }
}
