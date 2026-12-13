#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FYP2.Hub;
using FYP2.LocalData;
using FYP2.Shared;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class CulturalHubVerification
    {
        const string Pending="FYP2.HubVerification.Pending",Output="Documentation/FYP2/CulturalHub";
        static IEnumerator steps;static int frame;static bool oldBackground,oldLanguage;static string oldPath;
        static readonly List<string> checks=new List<string>();
        [InitializeOnLoadMethod]static void Install(){EditorApplication.playModeStateChanged-=OnPlay;EditorApplication.playModeStateChanged+=OnPlay;}
        public static void Run()
        {
            if(steps!=null)throw new InvalidOperationException("Hub verification is already running.");
            if(!EditorApplication.isPlaying){var scene=EditorSceneManager.GetActiveScene();if(scene.isDirty)EditorSceneManager.SaveScene(scene);EditorSceneManager.OpenScene(CulturalHubBuilder.ScenePath);SessionState.SetBool(Pending,true);SessionState.SetBool(EditorXRInputMode.ForceSimulation,true);EditorApplication.isPlaying=true;return;}Begin();
        }
        static void OnPlay(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);Begin();}}
        static void Begin(){checks.Clear();oldBackground=Application.runInBackground;oldLanguage=SessionLanguage.IsChinese;oldPath=LocalGameDatabase.VerificationPath;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/FYP2/HubVerification/"+Guid.NewGuid().ToString("N")+"/test.db");Application.runInBackground=true;frame=-1;steps=Steps();EditorApplication.update+=Tick;}
        static void Tick(){EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.isPaused||frame==Time.frameCount)return;frame=Time.frameCount;try{if(steps.MoveNext())return;Finish(null);}catch(Exception e){Finish(e);}}
        static void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);checks.Add("PASS "+label);Directory.CreateDirectory(Output);File.WriteAllLines(Output+"/hub-progress.txt",checks);}
        static IEnumerator Wait(Func<bool> ready,string label,float seconds=35){double until=EditorApplication.timeSinceStartup+seconds;while(!ready()){if(EditorApplication.timeSinceStartup>until)throw new TimeoutException(label);yield return null;}}
        static IEnumerator Steps()
        {
            var wait=Wait(()=>Object.FindObjectOfType<CulturalHubController>()&&Object.FindObjectOfType<CulturalHubController>().HasModal,"Hub profile menu initializes");while(wait.MoveNext())yield return null;
            var hub=Object.FindObjectOfType<CulturalHubController>();
            var profile=LocalGameDatabase.CreateProfile("Integration player");hub.Refresh();SessionLanguage.SetChinese(false);yield return null;
            Check(!Object.FindObjectOfType<Terrain>(),"The forest hub retains a compact prefab layout without the old large Terrain");
            Check(Object.FindObjectsOfType<XROrigin>().Length==1&&Object.FindObjectsOfType<AudioListener>().Length==1&&Camera.allCameras.Count(c=>c.isActiveAndEnabled)==1,"Only one native XR rig, active camera and audio listener are present: rigs="+Object.FindObjectsOfType<XROrigin>().Length+", listeners="+Object.FindObjectsOfType<AudioListener>().Length+", cameras="+string.Join(",",Camera.allCameras.Select(c=>c.name)));
            Check(Mathf.Approximately(hub.rig.GetComponentInChildren<ActionBasedContinuousMoveProvider>().moveSpeed,2f),"The park continuous movement speed is 2 metres per second");
            Check(hub.rig.GetComponentsInChildren<ActionBasedController>().Count(c=>c.name=="Left Controller"||c.name=="Right Controller")==2&&Object.FindObjectOfType<XRDeviceSimulator>(),"Both native XR controllers and the original simulator are retained");
            Check(!hub.rig.GetComponentsInChildren<TunnelingVignetteController>(true).Any(c=>c.isActiveAndEnabled),"Movement vignette remains disabled");
            Check(hub.portals.Length==6&&hub.portals.All(p=>Application.CanStreamedLevelBeLoaded(p.sceneName)),"All six theme stations reference enabled build scenes");
            Check(hub.guideText&&hub.guideText.GetComponentsInParent<Canvas>().Length==1,"The park guide text is assigned and available in world space");
            hub.ShowProfiles();yield return null;yield return null;
            var input=hub.GetComponentsInChildren<TMP_InputField>().Single();input.onSelect.Invoke("");yield return null;
            Check(hub.keyboard.gameObject.activeInHierarchy,"Selecting the player-name field opens the preserved VR keyboard");
            hub.keyboard.OnKeyPress("A");Check(input.text=="A","Virtual keyboard input reaches the new player-name field");
            FYP2ExpansionCapture.Shot(hub.head.position,hub.head.rotation,75,Output+"/01-local-player-menu.png");
            hub.CloseMenu();yield return null;Check(!hub.HasModal&&!hub.keyboard.gameObject.activeSelf,"Closing the menu dismisses the keyboard too");
            SessionLanguage.SetChinese(true);Check(hub.guideText.text.Contains("建议"),"Language switching updates the park guide");SessionLanguage.SetChinese(false);
            Check(Object.FindObjectsOfType<BoxCollider>().Any(c=>c.name=="Solid side boundary"&&c.Raycast(new Ray(new Vector3(14.8f,2,0),Vector3.right),out var boundaryHit,2)),"A physical boundary blocks walking beyond the playable courtyard");
            Check(Physics.Raycast(hub.portals.Single(p=>p.gameId=="dragonboat").returnSpawn.position+Vector3.up,Vector3.down,3),"The ground continues beneath the far end of the route");
            FYP2ExpansionCapture.Shot(new Vector3(-.5f,1.7f,-11.7f),Quaternion.Euler(0,18,0),80,Output+"/02-park-entry.png");
            FYP2ExpansionCapture.Shot(new Vector3(-17,16,-20),Quaternion.LookRotation(new Vector3(0,0,1)-new Vector3(-17,16,-20)),65,Output+"/03-park-overview.png");
            Check(LocalGameDatabase.History().Count==0,"Visiting the park creates no false completion record");
            var progress = hub.welcomeAnchor.Find("Game progress board");
            Check(progress && progress.GetComponentsInChildren<TMP_Text>().Count(t => t.name == "Play count" && t.text == "Not played") == 6,
                "The welcome desk progress board shows six unplayed modules for a new profile");
            foreach(string id in new[]{"lantern_riddle","tai_chi","dragonboat","wau_flying","silat",SceneTravel.CulturalRoamingPortalId})
            {
                hub=Object.FindObjectOfType<CulturalHubController>();hub.CloseMenu();var portal=hub.portals.Single(p=>p.gameId==id);
                SessionRig.Recenter(hub.rig,hub.head,portal.approach.position+Vector3.up*.12f,hub.head.eulerAngles.y);yield return null;yield return null;yield return null;
                Check(portal.IsOpen&&!SceneTravel.IsBusy&&SceneManager.GetActiveScene().name==SceneTravel.HubScene,"Approaching "+id+" opens confirmation without automatically loading");
                portal.Cancel();yield return null;yield return null;Check(!portal.IsOpen,"Cancel dismisses "+id+" while the player stays nearby");
                hub.rig.position+=Vector3.left*8;yield return null;yield return null;SessionRig.Recenter(hub.rig,hub.head,portal.approach.position+Vector3.up*.12f,hub.head.eulerAngles.y);yield return null;yield return null;
                Check(portal.IsOpen,"Walking away and returning re-enables "+id+" confirmation");
                var scene=portal.sceneName;double start=Time.realtimeSinceStartupAsDouble;portal.enterButton.onClick.Invoke();
                wait=Wait(()=>SceneManager.GetActiveScene().name==scene&&!SceneTravel.IsBusy,"Travel to "+scene,70);while(wait.MoveNext())yield return null;
                Check(true,"Async travel enters "+scene+" in "+(Time.realtimeSinceStartupAsDouble-start).ToString("0.00")+" s (warm Unity Editor measurement)");
                Check(Object.FindObjectsOfType<AudioListener>().Count(a=>a.isActiveAndEnabled)==1,"No duplicate audio listener after entering "+scene);
                if(id=="lantern_riddle"||id=="tai_chi")Check(Object.FindObjectOfType<SessionFlow>().Phase==SessionPhase.Briefing,"The "+id+" tutorial remains the entry flow");
                if(id=="dragonboat")
                {
                    var service=Object.FindObjectOfType<DragonBoatFirestoreService>();service.UploadRaceResult(137,3,67,"01:07");service.UploadRaceResult(137,3,67,"01:07");
                    var rows=LocalGameDatabase.History("dragonboat");Check(rows.Count==1&&rows[0].score==137&&(int)rows[0].details["stars"]==3,"The real dragon-boat save adapter retains raw score/stars and deduplicates result delivery");
                }
                if(id=="wau_flying")
                {
                    var stats=Object.FindObjectOfType<WauGameStats>();stats.StartGameStats();stats.AddScore(735,null);stats.roundTime=60;stats.StopGameStats();stats.StopGameStats();
                    var rows=LocalGameDatabase.History("wau_flying");Check(rows.Count==1&&rows[0].score==735&&Mathf.Abs(rows[0].durationSeconds-60)<.01f,"The real Wau completion adapter saves one original-score round for the selected local player");
                }
                if(id==SceneTravel.CulturalRoamingPortalId)
                {
                    var roaming=Object.FindObjectOfType<CulturalRoaming.CulturalRoamingModule>();
                    Check(roaming&&roaming.origin&&roaming.hubArea.activeSelf,"Cultural Free Roaming opens its own lobby and XR rig");
                    roaming.SelectMalay();
                    roaming.origin.MoveCameraToWorldLocation(roaming.gateThreshold.position+Vector3.up*1.65f);
                    wait=Wait(()=>roaming.InMalay&&!roaming.IsTravelling,"Enter the Malay coast");while(wait.MoveNext())yield return null;
                    Check(roaming.malayArea.activeSelf&&!roaming.hubArea.activeSelf,"The Cultural Roaming entrance reaches the playable Malay coast");
                    roaming.ReturnToHub();
                    wait=Wait(()=>!roaming.InMalay&&!roaming.IsTravelling,"Return to the roaming lobby");while(wait.MoveNext())yield return null;
                    Check(roaming.hubArea.activeSelf&&!roaming.malayArea.activeSelf,"The Malay coast can be left before returning to the main park");
                }
                if(id=="silat"||id==SceneTravel.CulturalRoamingPortalId)
                {
                    for(int i=0;i<5;i++)yield return null;
                    var back=Object.FindObjectsOfType<Button>().SingleOrDefault(b=>b.name=="Return to cultural park");Check(back,"The hub supplies a return button for "+id);back.onClick.Invoke();
                }
                else SceneTravel.ReturnToHub();
                wait=Wait(()=>SceneManager.GetActiveScene().name==SceneTravel.HubScene&&!SceneTravel.IsBusy&&Object.FindObjectOfType<CulturalHubController>(),"Return from "+scene,70);while(wait.MoveNext())yield return null;
                for(int i=0;i<5;i++)yield return null;hub=Object.FindObjectOfType<CulturalHubController>();var returned=hub.portals.Single(p=>p.gameId==id);
                Check(Vector2.Distance(new Vector2(hub.head.position.x,hub.head.position.z),new Vector2(returned.returnSpawn.position.x,returned.returnSpawn.position.z))<.3f&&!hub.HasModal,"Returning from "+id+" lands near its original entrance without another login menu");
                Check(Mathf.Abs(hub.rig.position.y-returned.returnSpawn.position.y)<.35f&&Physics.Raycast(new Vector3(hub.head.position.x,hub.rig.position.y+.3f,hub.head.position.z),Vector3.down,1),"Returning from "+id+" has a supported landing on the raised walkway");
                Check(LocalGameDatabase.ActiveProfile.id==profile.id,"The selected local player survives travel from "+id);
            }
            hub.ShowSettings();yield return null;
            var clothingButton=hub.GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name=="Clothing");
            Check(clothingButton&&clothingButton.interactable,"The settings menu exposes the clothing experience button");
            clothingButton.onClick.Invoke();
            wait=Wait(()=>SceneManager.GetActiveScene().name=="Change clothes scene"&&!SceneTravel.IsBusy,"Travel to clothing",70);while(wait.MoveNext())yield return null;
            Check(true,"The settings button enters Change clothes scene");
            var clothingBack=Object.FindObjectsOfType<Button>().SingleOrDefault(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentMethodName(i)=="GoBack"));
            Check(clothingBack&&clothingBack.interactable,"The clothing scene exposes its return button");
            clothingBack.onClick.Invoke();
            wait=Wait(()=>SceneManager.GetActiveScene().name==SceneTravel.HubScene&&!SceneTravel.IsBusy&&Object.FindObjectOfType<CulturalHubController>(),"Return from clothing",70);while(wait.MoveNext())yield return null;
            for(int i=0;i<5;i++)yield return null;
            hub=Object.FindObjectOfType<CulturalHubController>();
            Check(!hub.HasModal&&LocalGameDatabase.ActiveProfile.id==profile.id,"Returning from clothing restores the park and selected player");
            progress = hub.welcomeAnchor.Find("Game progress board");
            Check(progress && progress.GetComponentsInChildren<TMP_Text>().Count(t => t.name == "Play count" && t.text == "1 play") == 6,
                "All six successful entries appear once on the progress board");
            LocalGameDatabase.RecordModuleVisit("clothing");
            Check(progress.GetComponentsInChildren<TMP_Text>().Any(t => t.name == "Play count" && t.text == "2 plays"),
                "The progress board refreshes when a module is played again");
            LocalGameDatabase.CreateProfile("Second integration player");
            Check(progress.GetComponentsInChildren<TMP_Text>().Count(t => t.name == "Play count" && t.text == "Not played") == 6,
                "Switching players refreshes the board with their own progress");
            LocalGameDatabase.SelectProfile(profile.id);
            hub.ShowHistory();yield return null;FYP2ExpansionCapture.Shot(hub.head.position,hub.head.rotation,75,Output+"/04-local-history.png");hub.CloseMenu();
            Check(LocalGameDatabase.History().Count==2&&LocalGameDatabase.History("lantern_riddle").Count==0&&LocalGameDatabase.History("tai_chi").Count==0,"Only the two deliberately completed adapter-test rounds are stored; tutorial-only visits create no result");
            checks.Add("Headset tracking, controller mapping, comfort, cold build loads and frame rate require physical hardware testing.");
        }
        static void Finish(Exception failure)
        {
            EditorApplication.update-=Tick;steps=null;SceneTravel.PreviewOverride=null;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=oldPath;SessionLanguage.SetChinese(oldLanguage);Application.runInBackground=oldBackground;
            Directory.CreateDirectory(Output);File.WriteAllText(Output+"/hub-verification.txt",(failure==null?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\n"+string.Join("\n",checks)+(failure==null?"":"\n"+failure));
            if(failure!=null)Debug.LogError(failure);EditorApplication.isPlaying=false;
        }
    }
}
#endif
