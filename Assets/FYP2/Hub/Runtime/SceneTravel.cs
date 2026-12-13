using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FYP2.Hub
{
    public sealed class SceneTravel:MonoBehaviour
    {
        public const string HubScene="Main Menu Scence";
        public const string CulturalRoamingScene="Cultural Roaming";
        public const string CulturalRoamingPortalId="cultural_roaming";
        static SceneTravel instance;
        public static bool IsBusy {get;private set;}
        public static string LastPortalId {get;private set;}
        public static string LastMessage {get;private set;}
#if UNITY_EDITOR
        public static Action<string> PreviewOverride;
#endif
        Canvas canvas;CanvasGroup group;TMP_Text message;
        public static void Load(string scene,string portal=null)
        {
            if(IsBusy)return;
            if(!Application.CanStreamedLevelBeLoaded(scene)){LastMessage="This experience is unavailable in this build.";return;}
            if(portal!=null)LastPortalId=portal;
#if UNITY_EDITOR
            if(PreviewOverride!=null){PreviewOverride(scene);return;}
#endif
            if(!instance){instance=new GameObject("Cultural Park scene transition").AddComponent<SceneTravel>();DontDestroyOnLoad(instance.gameObject);}
            instance.StartCoroutine(instance.Travel(scene, portal));
        }
        public static void ReturnToHub(){ReturnToMainMenuButton.ReturnDirectlyToMainMenu=true;Load(HubScene);}
        IEnumerator Travel(string scene, string portal)
        {
            IsBusy=true;LastMessage=null;double started=Time.realtimeSinceStartupAsDouble;
            if(!canvas)
            {
                var font=FindObjectOfType<CulturalHubController>()?.font??TMP_Settings.defaultFontAsset;
                canvas=GardenUI.Canvas("Loading view",transform,new Vector2(2400,2000),.001f,Camera.main,font);
                group=canvas.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=true;
                GardenUI.Box("Fade",canvas.transform,Vector2.zero,new Vector2(2400,2000),new Color(.025f,.035f,.04f,1),true);
                message=GardenUI.Text("Message",canvas.transform,"",Vector2.zero,new Vector2(800,180),35,font,GardenUI.Paper);
            }
            canvas.gameObject.SetActive(true);message.text=SessionLanguage.Text("Loading your next experience…","正在准备下一段体验……");
            for(float t=0;t<.18f;t+=Time.unscaledDeltaTime){group.alpha=Mathf.Clamp01(t/.18f);FollowHead();yield return null;}
            group.alpha=1;yield return null;
            // Retire the departing rig before input callbacks can reactivate its destroyed controller objects.
            foreach(var modality in FindObjectsOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>())modality.enabled=false;
            var pausedSimulators = FindObjectsOfType<XRDeviceSimulator>().Where(simulator => simulator.isActiveAndEnabled).ToArray();
            foreach (var simulator in pausedSimulators) simulator.enabled = false;
            yield return null;
            var op=SceneManager.LoadSceneAsync(scene,LoadSceneMode.Single);
            if(op!=null)while(!op.isDone){FollowHead();yield return null;}
            if(op != null && !string.IsNullOrEmpty(portal) && SceneManager.GetActiveScene().name == scene)
            {
                try { FYP2.LocalData.LocalGameDatabase.RecordModuleVisit(portal); }
                catch (Exception error) { Debug.LogWarning("Could not save module progress: " + error.Message); }
            }
            yield return null;
            foreach(var manager in FindObjectsOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager>())if(manager.isActiveAndEnabled)manager.EnableInput();
            // The editor simulator may survive scene loads; reconnect it to the new rig.
            foreach (var simulator in pausedSimulators)
            {
                if (!simulator || !simulator.gameObject.activeInHierarchy) continue;
                if (Camera.main) simulator.cameraTransform = Camera.main.transform;
                simulator.enabled = true;
            }
            double duration=Time.realtimeSinceStartupAsDouble-started;
            try{Directory.CreateDirectory(Path.Combine(Application.persistentDataPath,"CulturalPark"));File.AppendAllText(Path.Combine(Application.persistentDataPath,"CulturalPark","load-times.csv"),DateTime.UtcNow.ToString("o")+","+scene+","+duration.ToString("0.000",System.Globalization.CultureInfo.InvariantCulture)+"\n");}catch(IOException){}
            for(float t=0;t<.22f;t+=Time.unscaledDeltaTime){group.alpha=1-Mathf.Clamp01(t/.22f);FollowHead();yield return null;}
            canvas.gameObject.SetActive(false);IsBusy=false;
        }
        void FollowHead(){var cam=Camera.main;if(!cam)return;canvas.worldCamera=cam;canvas.transform.SetPositionAndRotation(cam.transform.position+cam.transform.forward*.38f,cam.transform.rotation);}
        void LateUpdate(){if(IsBusy&&canvas)FollowHead();}
        void OnApplicationQuit(){FYP2.LocalData.LocalGameDatabase.Close();}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){instance=null;IsBusy=false;LastPortalId=null;LastMessage=null;
#if UNITY_EDITOR
            PreviewOverride=null;
#endif
        }
    }
}
