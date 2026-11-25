using System.Collections;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace FYP2.Hub
{
    // Entry/return support owned by the hub; the existing Silat scene and gameplay are left untouched.
    public sealed class HubPrototypeReturn:MonoBehaviour
    {
        TMP_FontAsset font;
        public static void Begin(TMP_FontAsset font)
        {
            var existing=FindObjectOfType<HubPrototypeReturn>();if(existing)return;
            var go=new GameObject("Hub prototype return navigation");DontDestroyOnLoad(go);var bridge=go.AddComponent<HubPrototypeReturn>();bridge.font=font;
        }
        void OnEnable(){SceneManager.sceneLoaded+=Loaded;}
        void OnDisable(){SceneManager.sceneLoaded-=Loaded;}
        void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name==SceneTravel.HubScene){Destroy(gameObject);return;}
            if(scene.name=="Silat scene")StartCoroutine(PlaceReturnButton());
        }
        IEnumerator PlaceReturnButton()
        {
            yield return null;yield return null;
            while(SceneTravel.IsBusy)yield return null;
            var camera=Camera.main;if(!camera)yield break;
            var forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;if(forward.sqrMagnitude<.01f)forward=Vector3.forward;
            var canvas=GardenUI.Canvas("Silat prototype return to park",transform,new Vector2(720,150),.0014f,camera,font);
            canvas.transform.SetPositionAndRotation(camera.transform.position+forward*1.65f-camera.transform.right*.8f+Vector3.up*.65f,Quaternion.LookRotation(forward));
            var button=GardenUI.Button("Return to cultural park",canvas.transform,"RETURN TO PARK / 返回游园",Vector2.zero,new Vector2(700,130),font);button.onClick.AddListener(SceneTravel.ReturnToHub);
        }
        void Update()
        {
            if(SceneManager.GetActiveScene().name!="Silat scene"||SceneTravel.IsBusy)return;
            bool pressed=Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame;
            var device=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);if(device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton,out bool menu)&&menu)pressed=true;
            if(pressed)SceneTravel.ReturnToHub();
        }
    }
}
