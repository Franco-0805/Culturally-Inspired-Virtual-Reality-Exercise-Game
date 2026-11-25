using FYP2.LocalData;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Retains the scene hook and serialized name; the game now uses the selected local player.
public class DragonBoatAuthPanel:MonoBehaviour
{
    public float leftOffset=1.6f,backOffset=1.8f,heightOffset=1.35f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Register()
    {SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;Create(SceneManager.GetActiveScene());}
    static void Loaded(Scene scene,LoadSceneMode mode)=>Create(scene);
    static void Create(Scene scene){if(scene.name=="DragonBoat"&&!FindObjectOfType<DragonBoatAuthPanel>())new GameObject("DragonBoat local player").AddComponent<DragonBoatAuthPanel>();}
    void Start()
    {
        if(FindObjectOfType<FYP2.Dragon.DragonBoatFestival>())return;
        var camera=Camera.main;if(!camera)return;
        var font=Resources.Load<TMP_FontAsset>("CulturalHubFont");if(!font)font=TMP_Settings.defaultFontAsset;
        var canvas=GardenUI.Canvas("Local player badge",transform,new Vector2(630,165),.0018f,camera,font);
        var forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;
        canvas.transform.position=camera.transform.position-camera.transform.right*leftOffset+forward*.3f;canvas.transform.position=new Vector3(canvas.transform.position.x,heightOffset,canvas.transform.position.z);
        canvas.transform.rotation=Quaternion.LookRotation(canvas.transform.position-camera.transform.position);
        GardenUI.Box("Badge",canvas.transform,Vector2.zero,new Vector2(630,165),new Color(.04f,.07f,.09f,.82f));
        GardenUI.Text("Player",canvas.transform,"LOCAL PLAYER · "+LocalGameDatabase.ActiveProfile.name+"\nResults are saved on this computer.",new Vector2(0,20),new Vector2(590,90),28,font,GardenUI.Paper);
        GardenUI.Button("Return",canvas.transform,"RETURN TO CULTURAL PARK",new Vector2(0,-48),new Vector2(570,42),font).onClick.AddListener(()=>FYP2.Hub.SceneTravel.ReturnToHub());
    }
}
