using System.Collections;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace FYP2.Hub
{
    // Entry/return support for scenes that own their gameplay but use the park as their entry point.
    public sealed class HubPrototypeReturn:MonoBehaviour
    {
        TMP_FontAsset font;
        string destinationScene;
        public static void Begin(string sceneName,TMP_FontAsset font)
        {
            if(!Application.CanStreamedLevelBeLoaded(sceneName))return;
            var existing=FindObjectOfType<HubPrototypeReturn>();if(existing)return;
            var go=new GameObject("Return-to-park navigation");
            DontDestroyOnLoad(go);
            var bridge=go.AddComponent<HubPrototypeReturn>();
            bridge.font=font;
            bridge.destinationScene=sceneName;
        }
        void OnEnable(){SceneManager.sceneLoaded+=Loaded;}
        void OnDisable(){SceneManager.sceneLoaded-=Loaded;}
        void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!=destinationScene){Destroy(gameObject);return;}
            StartCoroutine(PlaceReturnButton());
        }
        IEnumerator PlaceReturnButton()
        {
            yield return null;yield return null;
            while(SceneTravel.IsBusy)yield return null;
            var camera=Camera.main;if(!camera)yield break;
            var forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;if(forward.sqrMagnitude<.01f)forward=Vector3.forward;
            var canvas=GardenUI.Canvas("Return to cultural park",transform,new Vector2(720,150),.0014f,camera,font);
            canvas.transform.SetPositionAndRotation(camera.transform.position+forward*1.65f-camera.transform.right*.8f+Vector3.up*.65f,Quaternion.LookRotation(forward));
            var button=GardenUI.Button("Return to cultural park",canvas.transform,"RETURN TO PARK / 返回游园",Vector2.zero,new Vector2(700,130),font);button.onClick.AddListener(SceneTravel.ReturnToHub);
        }
        void Update()
        {
            if(SceneManager.GetActiveScene().name!=destinationScene||SceneTravel.IsBusy)return;
            bool pressed=Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame;
            var device=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);if(device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton,out bool menu)&&menu)pressed=true;
            if(pressed)SceneTravel.ReturnToHub();
        }
    }
}
