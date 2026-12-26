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
        Canvas canvas;
        CanvasGroup group;
        TMP_Text destination, message;
        Image progress;
        Material fadeMaterial, labelMaterial;

        // Keep the transition readable even with hands or the guide between the
        // eye and the canvas. Only these private copies ignore the scene depth.
        static Material Overlay(Material source)
        {
            var material = new Material(source);
            material.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            return material;
        }

        void OnDestroy()
        {
            if (fadeMaterial) Destroy(fadeMaterial);
            if (labelMaterial) Destroy(labelMaterial);
        }

        static string DestinationName(string scene, CulturalHubController hub)
        {
            if (scene == HubScene) return SessionLanguage.Text("Cultural Park", "文化园");
            if (scene == "Change clothes scene") return SessionLanguage.Text("Changing Room", "更衣室");
            if (hub && hub.portals != null)
                foreach (var entry in hub.portals)
                    if (entry && entry.sceneName == scene)
                    {
                        string title = SessionLanguage.Text(entry.titleEn, entry.titleZh);
                        if (!string.IsNullOrWhiteSpace(title)) return title;
                    }
            return scene switch
            {
                CulturalRoamingScene => SessionLanguage.Text("Cultural Roaming", "文化漫游"),
                "Silat scene" => SessionLanguage.Text("Silat Training", "马来武术"),
                "Wau Flying Scence" => SessionLanguage.Text("Wau Flying", "马来风筝"),
                "DragonBoat" => SessionLanguage.Text("Dragon Boat", "龙舟竞渡"),
                "LanternRiddles" => SessionLanguage.Text("Lantern Riddles", "灯谜庭院"),
                "TaiChiPractice" => SessionLanguage.Text("Tai Chi Practice", "太极庭院"),
                _ => scene
            };
        }

        void PrepareView(string scene)
        {
            var hub = FindObjectOfType<CulturalHubController>();
            if (!canvas)
            {
                var font = hub && hub.font ? hub.font : TMP_Settings.defaultFontAsset;
                var size = new Vector2(2900, 2700);
                canvas = GardenUI.Canvas("Loading view",transform,size,.001f,Camera.main,font);
                canvas.sortingOrder = 1000;
                group = canvas.gameObject.AddComponent<CanvasGroup>();
                var root = canvas.transform;
                var background = GardenUI.Box("Fade",root,Vector2.zero,size,new Color(.024f,.058f,.064f,1f),true);
                destination = GardenUI.Text("Destination",root,"",new Vector2(0,34),
                    new Vector2(620,68),39,font,GardenUI.Paper);
                destination.enableAutoSizing = true;
                destination.fontSizeMin = 25;
                destination.fontSizeMax = 39;
                var track = GardenUI.Box("Load track",root,new Vector2(0,-10),new Vector2(360,5),new Color(.15f,.24f,.24f));
                progress = GardenUI.Box("Load progress",track.transform,Vector2.zero,new Vector2(360,5),GardenUI.Gold);
                progress.rectTransform.pivot = progress.rectTransform.anchorMin =
                    progress.rectTransform.anchorMax = new Vector2(0, .5f);
                progress.rectTransform.anchoredPosition = Vector2.zero;
                message = GardenUI.Text("Message",root,"",new Vector2(0,-50),new Vector2(600,42),23,font,GardenUI.Muted);
                fadeMaterial = Overlay(background.material);
                background.material = track.material = progress.material = fadeMaterial;
                labelMaterial = Overlay(destination.fontSharedMaterial);
                destination.fontSharedMaterial = message.fontSharedMaterial = labelMaterial;
            }
            canvas.gameObject.SetActive(true);
            group.alpha = 0f;
            destination.text = DestinationName(scene, hub);
            message.text = SessionLanguage.Text("Loading…", "正在加载…");
            progress.rectTransform.localScale = new Vector3(0f, 1f, 1f);
        }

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
            PrepareView(scene);
            for(float t=0;t<.18f;t+=Time.unscaledDeltaTime){group.alpha=Mathf.Clamp01(t/.18f);yield return null;}
            group.alpha=1;yield return null;
            // Retire the departing rig before input callbacks can reactivate its destroyed controller objects.
            foreach(var modality in FindObjectsOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>())modality.enabled=false;
            var pausedSimulators = FindObjectsOfType<XRDeviceSimulator>().Where(simulator => simulator.isActiveAndEnabled).ToArray();
            foreach (var simulator in pausedSimulators) simulator.enabled = false;
            yield return null;
            var op=SceneManager.LoadSceneAsync(scene,LoadSceneMode.Single);
            if (op != null)
            {
                // Report the actual scene operation. Never hold up activation to animate the bar.
                while (!op.isDone)
                {
                    progress.rectTransform.localScale = new Vector3(op.progress, 1f, 1f);
                    yield return null;
                }
                progress.rectTransform.localScale = Vector3.one;
                message.text = SessionLanguage.Text("Preparing controls…", "正在准备操控…");
            }
            if(op != null && !string.IsNullOrEmpty(portal) && SceneManager.GetActiveScene().name == scene)
            {
                try { FYP2.LocalData.LocalGameDatabase.RecordModuleVisit(portal); }
                catch (Exception error) { Debug.LogWarning("Could not save module progress: " + error.Message); }
            }
            yield return null;
            RestoreRigInput();
            message.text = SessionLanguage.Text("Ready", "已就绪");
            // The editor simulator may survive scene loads; reconnect it to the new rig.
            foreach (var simulator in pausedSimulators)
            {
                if (!simulator || !simulator.gameObject.activeInHierarchy) continue;
                if (Camera.main) simulator.cameraTransform = Camera.main.transform;
                simulator.enabled = true;
            }
            double duration=Time.realtimeSinceStartupAsDouble-started;
            try{Directory.CreateDirectory(Path.Combine(Application.persistentDataPath,"CulturalPark"));File.AppendAllText(Path.Combine(Application.persistentDataPath,"CulturalPark","load-times.csv"),DateTime.UtcNow.ToString("o")+","+scene+","+duration.ToString("0.000",System.Globalization.CultureInfo.InvariantCulture)+"\n");}catch(IOException){}
            for(float t=0;t<.22f;t+=Time.unscaledDeltaTime){group.alpha=1-Mathf.Clamp01(t/.22f);yield return null;}
            canvas.gameObject.SetActive(false);IsBusy=false;
        }
        static void RestoreRigInput()
        {
            // A departing rig can disable actions on the shared asset. Restore hand
            // tracking first, then restore each controller's intended locomotion mode.
            foreach (var manager in FindObjectsOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager>())
                if (manager.isActiveAndEnabled) manager.EnableInput();
            foreach (var controller in FindObjectsOfType<UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets.ActionBasedControllerManager>())
            {
                if (!controller.isActiveAndEnabled) continue;
                // The XRI setter re-evaluates move, turn and teleport bindings after EnableInput.
                bool continuous = controller.smoothMotionEnabled;
                controller.smoothMotionEnabled = continuous;
            }
        }
        void FollowHead()
        {
            var cam = Camera.main;
            if (!cam) return;
            if (canvas.worldCamera != cam) canvas.worldCamera = cam;
            // Keep the same angular size across rigs, clear of the near clipping plane.
            float depth = Mathf.Max(.78f, cam.nearClipPlane + .1f);
            canvas.transform.localScale = Vector3.one * (depth / 780f);
            canvas.transform.SetPositionAndRotation(cam.transform.position + cam.transform.forward * depth, cam.transform.rotation);
        }
        void LateUpdate(){if(IsBusy&&canvas)FollowHead();}
        void OnApplicationQuit(){FYP2.LocalData.LocalGameDatabase.Close();}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){instance=null;IsBusy=false;LastPortalId=null;LastMessage=null;
#if UNITY_EDITOR
            PreviewOverride=null;
#endif
        }
    }
}
