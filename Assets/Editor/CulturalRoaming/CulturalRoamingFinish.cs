using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class CulturalRoamingFinish
{
 static double start; static int step; static CulturalRoamingModule module;
 static CulturalRoamingFinish(){EditorApplication.delayCall+=Run;EditorApplication.update+=Tick;}
 static void Run(){
 if(!File.Exists("Library/CulturalRoaming/finish.request"))return;File.Delete("Library/CulturalRoaming/finish.request");
 if(EditorSceneManager.GetActiveScene().path!="Assets/Scenes_dst/Cultural Roaming.unity")return;
 module=Object.FindObjectOfType<CulturalRoamingModule>();
 foreach(var t in Object.FindObjectsOfType<TextMeshProUGUI>(true))t.fontSize=52;
 foreach(var b in Object.FindObjectsOfType<Button>(true)){var colors=b.colors;colors.disabledColor=new Color(.65f,.65f,.65f,1);b.colors=colors;}
 var sea=module.malayArea.transform.Find("Sea");sea.localScale=new Vector3(450,.1f,320);sea.localPosition=new Vector3(0,-.35f,200);
 var hub=module.hubArea.transform;Add("Distant Sea",hub,new Vector3(0,-.4f,90),new Vector3(400,.1f,160),"Sea",false);
 var area=module.malayArea.transform;
 // Move edge palms out of the throwing enclosure.
 foreach(Transform t in area)if(t.name.StartsWith("Coastal Palm")&&t.localPosition.x>25&&t.localPosition.z<2)t.localPosition+=Vector3.right*3;
 for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++){
 var p=new Vector3(side*4,0,-10+i*7);Add("Garden Border",area,p+Vector3.up*.08f,new Vector3(2.5f,.16f,3),"Limestone",true);Add("Garden Bed",area,p+Vector3.up*.18f,new Vector3(2.25f,.2f,2.75f),"Garden",false);
 for(int k=0;k<3;k++){var shrub=GameObject.CreatePrimitive(PrimitiveType.Sphere);shrub.name="Coastal Shrub";shrub.transform.SetParent(area,false);shrub.transform.localPosition=p+new Vector3(0,.48f,k*.75f-.75f);shrub.transform.localScale=new Vector3(1.3f,.8f,1);shrub.GetComponent<Renderer>().sharedMaterial=Mat("Garden");Object.DestroyImmediate(shrub.GetComponent<Collider>());}
 }
 foreach(float x in new[]{-6f,6f})for(int i=0;i<4;i++){var p=new Vector3(x,.5f,-9+i*9);Add("Path Lantern Post",area,p,new Vector3(.13f,1,.13f),"Teak",true);Add("Lantern",area,p+Vector3.up*.65f,new Vector3(.3f,.35f,.3f),"Cream Plaster",false);Add("Lantern Cap",area,p+Vector3.up*.86f,new Vector3(.4f,.08f,.4f),"Terracotta",false);}
 Add("Restaurant Approach",area,new Vector3(-14,.026f,0),new Vector3(3,.05f,6),"Limestone",true);
 Add("Surau Approach",area,new Vector3(15,.026f,8),new Vector3(3,.05f,4),"Limestone",true);
 Add("Beach Walkway",area,new Vector3(0,.025f,33),new Vector3(4,.05f,16),"Limestone",true);
 foreach(var canvas in Object.FindObjectsOfType<Canvas>(true))canvas.worldCamera=module.origin.Camera;
 EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
 Capture("Hub",new Vector3(0,1.7f,-2),new Vector3(0,1.8f,5));module.hubArea.SetActive(false);module.malayArea.SetActive(true);Capture("MalayOverview",new Vector3(282,23,-27),new Vector3(250,0,12));Capture("MalayArrival",new Vector3(250,1.7f,-14),new Vector3(250,1.7f,14));module.hubArea.SetActive(true);module.malayArea.SetActive(false);EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
 SessionState.SetBool("CultureTest",true);EditorApplication.isPlaying=true;
 }
 static Material Mat(string name){return AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Materials/"+name+".mat");}
 static void Add(string name,Transform parent,Vector3 pos,Vector3 scale,string material,bool coll){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=Mat(material);if(!coll)Object.DestroyImmediate(g.GetComponent<Collider>());}
 static void Tick(){if(!SessionState.GetBool("CultureTest",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
 try{if(step==0){module=Object.FindObjectOfType<CulturalRoamingModule>();if(!module)return;start=EditorApplication.timeSinceStartup;step=1;return;}if(EditorApplication.timeSinceStartup-start<2)return;
 if(step==1){module.SelectMalay();if(!module.malayGate.activeSelf)throw new Exception("Gate did not activate");module.origin.MoveCameraToWorldLocation(module.gateThreshold.position+Vector3.up*1.65f);step=2;start=EditorApplication.timeSinceStartup;return;}
 if(step==2){if(!module.InMalay||!module.malayArea.activeSelf||module.hubArea.activeSelf)throw new Exception("Malay travel failed");if(Vector3.Distance(module.origin.Camera.transform.position,module.malaySpawn.position+Vector3.up*1.65f)>1)throw new Exception("Arrival incorrect");module.ReturnToHub();step=3;start=EditorApplication.timeSinceStartup;return;}
 if(step==3){if(module.InMalay||!module.hubArea.activeSelf||module.malayArea.activeSelf||module.malayGate.activeSelf)throw new Exception("Return failed");File.WriteAllText("Library/CulturalRoaming/playtest.txt","PASS: select Malay, gate activation, camera proximity entry, fade and travel, Malay spawn, return to hub, gate reset.\nHeadset input and performance require PICO device testing.");SessionState.SetBool("CultureTest",false);EditorApplication.isPlaying=false;}
 }catch(Exception e){File.WriteAllText("Library/CulturalRoaming/playtest.txt","FAIL: "+e);SessionState.SetBool("CultureTest",false);EditorApplication.isPlaying=false;}}
 static void Capture(string name,Vector3 pos,Vector3 look){var c=new GameObject("Preview").AddComponent<Camera>();c.transform.position=pos;c.transform.LookAt(look);c.fieldOfView=65;c.farClipPlane=500;var rt=new RenderTexture(1440,900,24);c.targetTexture=rt;c.Render();var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(1440,900,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1440,900),0,0);t.Apply();File.WriteAllBytes("Artifacts/CulturalRoaming/"+name+".png",t.EncodeToPNG());RenderTexture.active=old;c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(t);Object.DestroyImmediate(c.gameObject);}
}
