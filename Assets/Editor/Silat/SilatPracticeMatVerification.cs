using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Silat;
using FYP2.LocalData;
using Newtonsoft.Json.Linq;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// File requests are limited to these install/test/stop operations, for editors
// without a connected Unity tool. Test assertions exercise the actual scene.
public static class SilatPracticeMatVerification
{
    const string Dir="Artifacts/Silat/PracticeMatFix";
    const string Request="Library/SilatPracticeMatFix/request.txt";
    static double nextRequest,started,nextStep;
    static SilatActivation station;
    static SilatScoringTestDriver driver;
    static int phase;
    static Vector3 originalHead,guideL,guideR;
    static Quaternion originalRotation;
    static float stoppedTime,stoppedScored;
    static PlayerProfile scorePlayer, otherPlayer;
    static string originalDatabasePath;
    static readonly List<string> checks=new List<string>();
    [InitializeOnLoadMethod]static void Init(){EditorApplication.update+=Requests;EditorApplication.playModeStateChanged+=Changed;}
    static void Requests()
    {
        if(EditorApplication.timeSinceStartup<nextRequest)return;nextRequest=EditorApplication.timeSinceStartup+.5;
        if(!File.Exists(Request))return;string command=File.ReadAllText(Request).Trim();if(command.Length==0)return;File.WriteAllText(Request,"");
        try{if(command=="install")Install();else if(command=="test")Begin();else if(command=="stop")EditorApplication.ExitPlaymode();}
        catch(Exception e){Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"/status.txt","FAIL "+e);Debug.LogException(e);}
    }
    [MenuItem("Tools/Silat/Install Player Mat And Contact Fix")]
    public static void Install()
    {
        if(EditorApplication.isPlaying||EditorSceneManager.GetActiveScene().path!="Assets/Scenes_dst/Silat scene.unity")throw new Exception("Open Silat scene in Edit mode.");
        Directory.CreateDirectory(Dir);station=Object.FindObjectOfType<SilatActivation>();
        if(!File.Exists(Dir+"/BeforeMat.unity"))EditorSceneManager.SaveScene(station.gameObject.scene,Dir+"/BeforeMat.unity",true);
        var group=GameObject.Find("Player Practice Mat");
        if(!group)
        {
            group=new GameObject("Player Practice Mat");Undo.RegisterCreatedObjectUndo(group,"Add player practice mat");
            float floor=4.215132f;var ray=new Ray(station.head.position+Vector3.up*2,Vector3.down);
            foreach(var c in GameObject.Find("floor").GetComponentsInChildren<Collider>())if(c.Raycast(ray,out var hit,8))floor=Mathf.Max(floor,hit.point.y);
            group.transform.SetPositionAndRotation(new Vector3(station.head.position.x,floor+.004f,station.head.position.z),Quaternion.Euler(0,station.head.eulerAngles.y,0));
            var mat=GameObject.CreatePrimitive(PrimitiveType.Plane);mat.name="Player Woven Mat";mat.transform.SetParent(group.transform,false);mat.transform.localScale=new Vector3(.2f,1,.2f);Object.DestroyImmediate(mat.GetComponent<Collider>());
            string asset="Assets/Silat/Environment/Polish/Player Woven Mat.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(asset);
            if(!material){material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Silat/Environment/Polish/Woven Coach Mat.mat"));material.color=new Color(.78f,.84f,.77f);AssetDatabase.CreateAsset(material,asset);}mat.GetComponent<Renderer>().sharedMaterial=material;
            var border=new Material(Shader.Find("Standard")){name="Player Mat Boundary",color=new Color(.25f,.65f,.55f)};border.SetFloat("_Glossiness",.05f);
            string borderPath="Assets/Silat/Environment/Polish/Player Mat Boundary.mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(borderPath);if(existing){Object.DestroyImmediate(border);border=existing;}else AssetDatabase.CreateAsset(border,borderPath);
            foreach(var p in new[]{new Vector3(-.99f,.003f,0),new Vector3(.99f,.003f,0),new Vector3(0,.003f,-.99f),new Vector3(0,.003f,.99f)})
            {var line=GameObject.CreatePrimitive(PrimitiveType.Cube);line.name="Mat Boundary";line.transform.SetParent(group.transform,false);line.transform.localPosition=p;line.transform.localScale=Mathf.Abs(p.x)>.5f?new Vector3(.015f,.004f,2):new Vector3(2,.004f,.015f);Object.DestroyImmediate(line.GetComponent<Collider>());line.GetComponent<Renderer>().sharedMaterial=border;}
        }
        var area=group.GetComponent<SilatPracticeArea>();if(!area)area=Undo.AddComponent<SilatPracticeArea>(group);area.station=station;area.size=new Vector2(2,2);area.border=group.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Mat Boundary").ToArray();station.practiceArea=area;
        station.leftPalmContact=station.handVisuals.leftHand.GetComponentsInChildren<Transform>(true).First(t=>t.name=="L_Palm");
        station.rightPalmContact=station.handVisuals.rightHand.GetComponentsInChildren<Transform>(true).First(t=>t.name=="R_Palm");
        station.training.contactRadius=.11f;
        foreach(var target in new[]{station.leftTarget,station.rightTarget})
        {
            foreach(var graphic in target.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))graphic.raycastTarget=false;
            if(!target.contactLabel)
            {
                var go=new GameObject("Contact Feedback",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(target.transform,false);var label=go.GetComponent<TextMeshProUGUI>();label.font=station.progressLabel.font;label.fontSize=28;label.alignment=TextAlignmentOptions.Center;label.color=target.color;label.raycastTarget=false;label.text="REACH";label.rectTransform.sizeDelta=new Vector2(240,42);label.rectTransform.anchoredPosition=new Vector2(0,-124);target.contactLabel=label;
            }
            EditorUtility.SetDirty(target);
        }
        EditorUtility.SetDirty(area);EditorUtility.SetDirty(station);EditorUtility.SetDirty(station.training);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(group.scene);EditorSceneManager.SaveScene(group.scene);
        var report=new{matCenter=group.transform.position.ToString(),size=area.size.ToString(),colliders=group.GetComponentsInChildren<Collider>().Length,leftPalmOffset=Vector3.Distance(station.leftPalmContact.position,station.leftController.transform.position),rightPalmOffset=Vector3.Distance(station.rightPalmContact.position,station.rightController.transform.position),contactRadius=station.training.contactRadius,mainPractice=station.training.PracticeDuration};
        File.WriteAllText(Dir+"/install.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));File.WriteAllText(Dir+"/status.txt","INSTALLED");Capture("mat-installed",true);Debug.Log("Silat practice mat and palm contact installed.");
    }
    static string Hierarchy(Transform t){var text="";for(int i=0;i<10&&t;i++,t=t.parent)text+=t.name+"(self="+t.gameObject.activeSelf+") / ";return text;}
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks.Add(text);}
    public static void Begin()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
        SessionState.SetBool("Silat.Mat.Verify",true);File.WriteAllText(Dir+"/status.txt","STARTING");EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("Silat.Mat.Verify",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){station=null;driver=null;phase=0;checks.Clear();started=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update-=Tick;
            SessionState.SetBool("Silat.Mat.Verify",false);
            LocalGameDatabase.Close();
            LocalGameDatabase.VerificationPath=originalDatabasePath;
        }
    }
    static void SetPhase(int value,float delay=.20f){phase=value;nextStep=EditorApplication.timeSinceStartup+delay;}
    static void MovePalm(bool left,Vector3 desired){var controller=left?station.leftController:station.rightController;controller.transform.position+=desired-(left?station.LeftHandPosition:station.RightHandPosition);}
    static float Scored => (float)typeof(SilatTrainingSession).GetField("scoredSeconds",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(station.training);
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup-started>100)throw new Exception("Verification timed out.");
            if(!station){station=Object.FindObjectOfType<SilatActivation>();return;}
            station.SendMessage("OnApplicationFocus",true);
            if(EditorApplication.timeSinceStartup<nextStep)return;
            if(phase==0)
            {
                foreach(var b in Object.FindObjectsOfType<MonoBehaviour>())if(b is SilatDesktopPreview||b.GetType().Name=="XRDeviceSimulator"||b.GetType().Name=="TrackedPoseDriver"||b.GetType().Name=="XRInputModalityManager")b.enabled=false;
                station.DesktopPreview=true;station.leftController.gameObject.SetActive(true);station.rightController.gameObject.SetActive(true);station.leftController.enableInputTracking=false;station.rightController.enableInputTracking=false;station.leftController.currentControllerState.inputTrackingState=UnityEngine.XR.InputTrackingState.None;station.rightController.currentControllerState.inputTrackingState=UnityEngine.XR.InputTrackingState.None;originalHead=station.head.position;originalRotation=station.head.rotation;
                Check(station.practiceArea.Contains(originalHead),"Player starts inside the visible mat.");Check(!station.practiceArea.Contains(originalHead+station.practiceArea.Facing*new Vector3(1.2f,0,0)),"Mat rejects a head projection beyond its edge.");
                originalDatabasePath=LocalGameDatabase.VerificationPath;
                LocalGameDatabase.Close();
                LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/SilatPracticeMatFix/history-"+Guid.NewGuid().ToString("N")+".db");
                otherPlayer=LocalGameDatabase.CreateProfile("Other Player");
                scorePlayer=LocalGameDatabase.CreateProfile("Silat Test Player");
                SeedScore(otherPlayer.id,"Other player’s result",98);
                for(int i=0;i<5;i++)SeedScore(scorePlayer.id,"Earlier Silat Trial",65+i);
                station.handVisuals.SetHandsVisible(true);station.training.Prepare();SetPhase(1);return;
            }
            if(phase==1)
            {
                station.GetComponent<SilatSidestepTrial>().SelectCombination();station.coach.HoldPose(1.9f);
                typeof(SilatTrainingSession).GetProperty("CurrentStage").SetValue(station.training,SilatTrainingSession.Stage.Following,null);SetPhase(2);return;
            }
            if(phase==2)
            {
                guideL=station.leftTarget.transform.position;guideR=station.rightTarget.transform.position;MovePalm(true,guideL);MovePalm(false,guideR);SetPhase(3);return;
            }
            if(phase==3)
            {
                Check(station.leftTarget.IsContacting&&station.rightTarget.IsContacting,"Visible palms touch both reticles without trigger/ray interaction.");
                Check(station.leftTarget.ContactCount>0&&station.rightTarget.ContactCount>0,"Both contact-entry feedback events fired.");
                Check(station.leftTarget.contactLabel.text=="HIT"&&station.rightTarget.contactLabel.text=="HIT","Both targets display HIT.");
                var leftMesh=station.handVisuals.leftHand.GetComponentsInChildren<Renderer>(true);var rightMesh=station.handVisuals.rightHand.GetComponentsInChildren<Renderer>(true);
                File.WriteAllText(Dir+"/hand-visibility.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{showing=station.handVisuals.ShowingHands,leftModel=station.leftController.model?station.leftController.model.name:"none",rightModel=station.rightController.model?station.rightController.model.name:"none",left=leftMesh.Select(r=>new{r.name,r.enabled,active=r.gameObject.activeInHierarchy,hierarchy=Hierarchy(r.transform),bounds=r.bounds.ToString()}).ToArray(),right=rightMesh.Select(r=>new{r.name,r.enabled,active=r.gameObject.activeInHierarchy,hierarchy=Hierarchy(r.transform),bounds=r.bounds.ToString()}).ToArray()},Newtonsoft.Json.Formatting.Indented));
                Check(leftMesh.Any(r=>r.enabled&&r.gameObject.activeInHierarchy)&&rightMesh.Any(r=>r.enabled&&r.gameObject.activeInHierarchy),"Both rendered hand meshes are enabled while palm contacts are tested.");
                File.WriteAllText(Dir+"/grip-offset.txt","Left grip distance at palm hit: "+Vector3.Distance(station.leftController.transform.position,guideL)+"\nRight grip distance at palm hit: "+Vector3.Distance(station.rightController.transform.position,guideR));Capture("both-palms-hit");
                station.head.position+=new Vector3(.14f,0,.14f);station.head.rotation=originalRotation*Quaternion.Euler(0,18,0);SetPhase(4);return;
            }
            if(phase==4)
            {
                Check(Vector3.Distance(guideL,station.leftTarget.transform.position)<.001f&&Vector3.Distance(guideR,station.rightTarget.transform.position)<.001f,"Leaning/turning inside the mat does not drag targets away.");
                station.head.SetPositionAndRotation(originalHead,originalRotation);MovePalm(true,guideL+Vector3.left*.30f);SetPhase(5,.3f);return;
            }
            if(phase==5)
            {
                Check(!station.leftTarget.IsContacting&&station.rightTarget.IsContacting,"Left miss and right hit are evaluated independently.");Capture("left-miss-right-hit");
                MovePalm(true,guideL+station.practiceArea.Facing*new Vector3(.09f,0,0));SetPhase(51);return;
            }
            if(phase==51)
            {
                Check(station.leftTarget.IsContacting,"Palm touching the visible ring edge (9 cm from center) receives feedback.");
                station.rightTarget.CheckContact(station.RightHandPosition,false,.11f);Check(!station.rightTarget.IsContacting,"Lost tracking cannot produce a contact.");
                station.coach.PlayClip(station.GetComponent<SilatSidestepTrial>().combinationTrial.animation,1);station.head.position=station.practiceArea.transform.position+Vector3.up*(originalHead.y-station.practiceArea.transform.position.y)+station.practiceArea.Facing*new Vector3(1.3f,0,0);SetPhase(6);return;
            }
            if(phase==6)
            {
                Check(station.practiceArea.IsPaused&&station.coach.Paused,"Leaving the mat pauses coach and practice.");Check(!station.leftTarget.gameObject.activeSelf&&!station.rightTarget.gameObject.activeSelf,"Guides hidden while outside.");
                stoppedTime=station.coach.ClipTime;stoppedScored=Scored;Capture("outside-paused");SetPhase(7,.35f);return;
            }
            if(phase==7)
            {
                Check(Mathf.Abs(station.coach.ClipTime-stoppedTime)<.001f&&Mathf.Abs(Scored-stoppedScored)<.001f,"Outside time neither advances the clip nor accumulates score.");
                station.head.SetPositionAndRotation(originalHead,originalRotation);SetPhase(8,.3f);return;
            }
            if(phase==8)
            {
                Check(!station.practiceArea.IsPaused&&!station.coach.Paused&&station.coach.ClipTime>stoppedTime+.05f,"Returning inside resumes the same exercise.");station.ResetSession();SetPhase(9);return;
            }
            if(phase==9){Check(Mathf.Abs(station.training.PracticeDuration-180)<.01f,"Reset restores main 180-second sequence.");station.training.Prepare();SetPhase(10);return;}
            if(phase==10){station.GetComponent<SilatSidestepTrial>().SelectCombination();driver=station.gameObject.AddComponent<SilatScoringTestDriver>();driver.station=station;SetPhase(11,0);return;}
            if(phase==11&&station.training.CurrentStage==SilatTrainingSession.Stage.Complete)
            {
                Check(station.training.LastAccuracy>98&&station.training.LastSynchronization>95,"Complete combo scores correctly from palm-following input: "+station.training.LastAccuracy+" / "+station.training.LastSynchronization);
                Check(station.training.LastCoverage>.9f,"Palm-following tracking coverage exceeds 90%.");Capture("full-combo-results");VerifyHistory();Object.DestroyImmediate(driver);station.ResetSession();SetPhase(12);return;
            }
            if(phase==12){Check(Mathf.Abs(station.training.PracticeDuration-180)<.01f,"Final reset retains original main training.");Finish("PASS");return;}
            File.WriteAllText(Dir+"/status.txt","RUNNING phase "+phase+" / "+station.training.CurrentStage+"\n"+string.Join("\n",checks));
        }
        catch(Exception e){Finish("FAIL "+e);}
    }
    static void Finish(string status)
    {
        EditorApplication.update-=Tick;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=originalDatabasePath;SessionState.SetBool("Silat.Mat.Verify",false);if(driver)Object.DestroyImmediate(driver);File.WriteAllText(Dir+"/status.txt",status+"\n"+string.Join("\n",checks));if(status!="PASS")Debug.LogError(status);else Debug.Log("Practice mat / palm contact verification PASS");EditorApplication.ExitPlaymode();
    }
    static void SeedScore(string playerId,string routine,int score)
    {
        LocalGameDatabase.Save(new GameRecord
        {
            sessionId=Guid.NewGuid().ToString("N"),profileId=playerId,gameId="silat",culture="Malay",
            completedAt=DateTime.UtcNow.AddDays(-1).ToString("o"),score=score,completionRate=1,
            details=new JObject { ["routine"]=routine, ["accuracy"]=score }
        });
    }
    static void VerifyHistory()
    {
        LocalGameDatabase.Close();
        var records=LocalGameDatabase.History("silat");
        Check(records.Count==6 && records[0].score==100 &&
            (string)records[0].details["routine"]=="Sidestep and Punch" &&
            (float)records[0].details["synchronization"]>95,
            "A real combo completion adds one newest score with details, readable after the database reopens.");
        var results=station.GetComponentInChildren<SilatResultsPanel>(true);
        var history=results.root.transform.Find("SCORE HISTORY").GetComponent<Button>();
        history.onClick.Invoke();
        var panel=results.root.transform.Find("Score History Panel");
        bool Shows(string text)=>panel.GetComponentsInChildren<TMP_Text>().Any(t=>t.text==text);
        Check(panel.gameObject.activeInHierarchy && Shows("100/100") && Shows("Page 1 / 2") &&
            Shows("Silat Test Player  /  6 sessions"),"History opens from results and displays the active player's score.");
        Capture("score-history");
        panel.Find("NEXT").GetComponent<Button>().onClick.Invoke();
        Check(Shows("Page 2 / 2") && Shows("Earlier Silat Trial") && Shows("--"),"Older scores and unavailable synchronization display correctly.");
        panel.Find("BACK TO RESULTS").GetComponent<Button>().onClick.Invoke();
        Check(!panel.gameObject.activeSelf && results.root.activeSelf,"Back returns to the current result.");
        LocalGameDatabase.SelectProfile(otherPlayer.id);
        history.onClick.Invoke();
        Check(Shows("Other Player  /  1 session") && Shows("98/100") && !Shows("100/100"),
            "A different player profile sees only its own scores.");
        LocalGameDatabase.SelectProfile(scorePlayer.id);
        panel.Find("BACK TO RESULTS").GetComponent<Button>().onClick.Invoke();
        Check(LocalGameDatabase.History("silat").Count==6,"Viewing and paging history never creates duplicate scores.");
    }
    static void Capture(string name,bool mat=false)
    {
        var camera=new GameObject("Practice mat verification camera").AddComponent<Camera>();camera.CopyFrom(station.head.GetComponent<Camera>());camera.enabled=false;camera.stereoTargetEye=StereoTargetEyeMask.None;camera.transform.SetPositionAndRotation(station.head.position,station.head.rotation);if(mat)camera.transform.rotation=station.practiceArea.Facing*Quaternion.Euler(53,0,0);
        var rt=new RenderTexture(1280,800,24);var texture=new Texture2D(1280,800,TextureFormat.RGB24,false);var old=RenderTexture.active;camera.targetTexture=rt;
        try{Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1280,800),0,0);texture.Apply();File.WriteAllBytes(Dir+"/"+name+".png",texture.EncodeToPNG());}
        finally{RenderTexture.active=old;camera.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(texture);Object.DestroyImmediate(camera.gameObject);}
    }
}
