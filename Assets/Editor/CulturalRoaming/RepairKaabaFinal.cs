using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class RepairKaabaFinal {
[InitializeOnLoadMethod] static void Init(){ EditorApplication.delayCall+=Run; }
static void Run(){
const string marker="Library/CulturalRoaming/kaaba-repair-done.txt";
if(File.Exists(marker))return;
try {
var scene=EditorSceneManager.GetActiveScene();
if(scene.path!="Assets/Scenes_dst/Cultural Roaming.unity")return;
var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
var root=all.First(t=>t.name=="Kaaba AR new");
Directory.CreateDirectory("Library/CulturalRoaming/RepairBackup");
File.Copy(scene.path,"Library/CulturalRoaming/RepairBackup/before-repair.unity",true);
var materials=new Dictionary<string,Material>();
if(!AssetDatabase.IsValidFolder("Assets/kaaba-in-mecca/Materials"))AssetDatabase.CreateFolder("Assets/kaaba-in-mecca","Materials");
void Make(string name,string texture,Color color){
var path="Assets/kaaba-in-mecca/Materials/"+name.Trim()+".mat";
var m=AssetDatabase.LoadAssetAtPath<Material>(path);
if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
m.color=texture.Length>0?Color.white:color;
m.mainTexture=texture.Length>0?AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/kaaba-in-mecca/textures/"+texture):null;
m.SetFloat("_Metallic",0);m.SetFloat("_Glossiness",0.15f);m.SetColor("_EmissionColor",Color.black);m.DisableKeyword("_EMISSION");EditorUtility.SetDirty(m);materials[name]=m;
}
Make("Kabaa Wall","Kaaba_wall.png",new Color(0.8f,0.8f,0.8f));
Make("Kabaa Door","Kaaba_Door.png",new Color(0.8f,0.8f,0.8f));
Make("Kabaa Brick","seamless-brick-texture-png-1.png",new Color(0.8f,0.8f,0.8f));
Make("Kabaa Marble","White-Marble-Texture-Copy.jpg",new Color(0.8f,0.8f,0.8f));
Make("Kabaa Ornament","",new Color(0.8f,0.8f,0.8f));
Make("Material","Kaaba_Door_napkin.jpg",new Color(0.8f,0.8f,0.8f));
Make("Kabaa ring btm","",new Color(0.8f,0.8f,0.8f));
Make("Hajjar Aswad","ha.png",new Color(0.8f,0.8f,0.8f));
Make("Hajjar Aswad Metal","",new Color(0.8f,0.8f,0.8f));
Make("Material.001","White-Marble-Texture-Copy.jpg",new Color(0.8f,0.8f,0.8f));
Make("Material.003","",new Color(0.184475f,0.127438f,0.051269f));
Make("Material.002","",new Color(0.8f,0.8f,0.8f));
Make("Golden Gutter","gg.jpg",new Color(0.8f,0.8f,0.8f));
Make("Golden Gutter front","",new Color(0.8f,0.8f,0.8f));
Make("Material.004","",new Color(0.8f,0.8f,0.8f));
Make("Material.005","",new Color(0.8f,0.8f,0.8f));
Make("Material.006","",new Color(0.8f,0.8f,0.8f));
Make("SoI Marble Green","SoI_M.jpg",new Color(0.8f,0.8f,0.8f));
Make("SoI Marble Black","",new Color(0.8f,0.8f,0.8f));
Make("SoI Marble Yellow","",new Color(0.8f,0.8f,0.8f));
Make("SoI ornament","",new Color(0.8f,0.8f,0.8f));
Make("floor","floor.jpg",new Color(0.8f,0.8f,0.8f));
Make("wall inside.002","",new Color(0.8f,0.8f,0.8f));
Make("wall green top","Kaaba_wall.png",new Color(0.8f,0.8f,0.8f));
Make("roof inside","Kaaba_wall.png",new Color(0.8f,0.8f,0.8f));
Make("box inside","",new Color(0.8f,0.8f,0.8f));
Make("wall btm","",new Color(0.8f,0.8f,0.8f));
Make("gold.001","Metal035_2K_Color.jpg",new Color(0.8f,0.8f,0.8f));
Make("pillar","Wood018_2K_Color.jpg",new Color(0.8f,0.8f,0.8f));
Make("white","",new Color(0.8f,0.8f,0.8f));
Make("grey btm","",new Color(0.8f,0.8f,0.8f));
Make("gold.002","Metal035_2K_Color.jpg",new Color(0.8f,0.8f,0.8f));
Make("black top","",new Color(0.8f,0.8f,0.8f));
Make("plate","",new Color(0.8f,0.8f,0.8f));
Make("ring vase","Metal035_2K_Color.jpg",new Color(0.8f,0.8f,0.8f));
Make("ring ","Metal035_2K_Color.jpg",new Color(0.8f,0.8f,0.8f));
Make("vase silver","Metal032_2K_Color.jpg",new Color(0.8f,0.8f,0.8f));
Make("vase gold","Metal035_2K_Color.jpg",new Color(0.8f,0.8f,0.8f));
Make("gold","Metal035_2K_Color.jpg",new Color(0.8f,0.8f,0.8f));
Make("floor gold","Metal035_2K_Color.jpg",new Color(0.8f,0.8f,0.8f));
int slots=0;
foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
var src=PrefabUtility.GetCorrespondingObjectFromSource(r);
if(!src)throw new Exception("Missing original renderer "+r.name);
r.sharedMaterials=src.sharedMaterials.Select(m=>{slots++;return materials.ContainsKey(m.name)?materials[m.name]:m;}).ToArray();
PrefabUtility.RecordPrefabInstancePropertyModifications(r);
}
int lights=0;
foreach(var l in root.GetComponentsInChildren<Light>(true)){l.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(l);lights++;}
// The offset oversized plane is an imported presentation backdrop, not the building.
var backdrop=root.Find("Plane.002");
if(backdrop){backdrop.gameObject.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(backdrop.gameObject);}
var body=root.Find("Cube").GetComponent<Renderer>();
root.localScale*=5.5f/body.bounds.size.y;
var rs=root.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
Bounds b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
var surau=all.First(t=>t.name=="Surau");
var sr=surau.GetComponentsInChildren<Renderer>();var sb=sr[0].bounds;foreach(var r in sr.Skip(1))sb.Encapsulate(r.bounds);
root.position+=new Vector3(sb.max.x+1.5f-b.min.x,0,sb.center.z-b.center.z);
b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
float ground=0;
foreach(var terrain in Terrain.activeTerrains){var p=terrain.transform.position;var s=terrain.terrainData.size;if(b.center.x>=p.x&&b.center.x<=p.x+s.x&&b.center.z>=p.z&&b.center.z<=p.z+s.z)ground=terrain.SampleHeight(b.center)+p.y;}
root.position+=Vector3.up*(ground+0.02f-b.min.y);
PrefabUtility.RecordPrefabInstancePropertyModifications(root);
AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
var center=body.bounds.center;
if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(center,Quaternion.Euler(15,220,0),12f);
var cam=new GameObject("Repair Preview").AddComponent<Camera>();
cam.transform.position=center+new Vector3(10,6,12);cam.transform.LookAt(center);cam.farClipPlane=300;cam.fieldOfView=55;
var rt=new RenderTexture(1200,900,24);var old=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
var pic=new Texture2D(1200,900,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,1200,900),0,0);pic.Apply();Directory.CreateDirectory("Artifacts/CulturalRoaming");File.WriteAllBytes("Artifacts/CulturalRoaming/Kaaba-Repaired.png",pic.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(pic);
File.WriteAllText(marker,"Body bounds: "+body.bounds+"\nScale: "+root.localScale+"\nLights disabled: "+lights+"\nOriginal material slots restored: "+slots);
}catch(Exception e){File.WriteAllText("Library/CulturalRoaming/kaaba-repair-error.txt",e.ToString());Debug.LogException(e);}
}
}
