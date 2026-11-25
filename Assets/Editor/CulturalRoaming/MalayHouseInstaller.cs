using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class MalayHouseInstaller
{
 const string ScenePath="Assets/Scenes_dst/Cultural Roaming.unity";
 const string ModelPath="Assets/CulturalRoaming/Environment/MalayHouse-VR.fbx";
 static MalayHouseInstaller(){EditorApplication.delayCall+=Run;}
 static void Run(){if(!File.Exists("Library/CulturalRoaming/install-house.request"))return;File.Delete("Library/CulturalRoaming/install-house.request");try{Install();}catch(Exception e){File.WriteAllText("Library/CulturalRoaming/install-house.status.txt",e.ToString());Debug.LogException(e);}}
 [MenuItem("Tools/Cultural Roaming/Install Traditional Malay House")]
 public static void Install(){
  if(EditorApplication.isPlaying)throw new Exception("Exit Play mode first.");
  var scene=EditorSceneManager.GetActiveScene();if(scene.path!=ScenePath)throw new Exception("Open Cultural Roaming scene first.");
  var module=Object.FindObjectOfType<CulturalRoamingModule>();if(!module)throw new Exception("Cultural Roaming manager missing.");
  var area=module.malayArea.transform;
  var existing=area.Find("Traditional Malay House - Restaurant");if(existing)throw new Exception("Traditional house is already installed.");
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);if(!model)throw new Exception("Optimized Malay house FBX is missing.");
  var sourceRenderers=model.GetComponentsInChildren<Renderer>(true);if(sourceRenderers.Length==0)throw new Exception("House model has no renderers.");
  var sourceBounds=sourceRenderers[0].bounds;foreach(var r in sourceRenderers)sourceBounds.Encapsulate(r.bounds);
  const float scale=.55f;var center=new Vector3(-14,0,8);
  var instance=(GameObject)PrefabUtility.InstantiatePrefab(model,scene);instance.name="Traditional Malay House - Restaurant";instance.transform.SetParent(area,false);
  instance.transform.localScale=Vector3.one*scale;
  var targetRotation=Quaternion.Euler(0,90,0);instance.transform.localRotation=targetRotation;
  var rotatedCenter=targetRotation*(sourceBounds.center*scale);
  instance.transform.localPosition=new Vector3(center.x-rotatedCenter.x,-sourceBounds.min.y*scale,center.z-rotatedCenter.z);
  foreach(var mf in instance.GetComponentsInChildren<MeshFilter>(true))if(mf.sharedMesh&&mf.gameObject.GetComponent<Collider>()==null){var mc=mf.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=mf.sharedMesh;}
  foreach(var r in instance.GetComponentsInChildren<Renderer>(true)){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;r.receiveShadows=true;}
  instance.isStatic=true;
  var old=area.Find("Coastal Restaurant");if(old)old.gameObject.SetActive(false);
  var sc=instance.GetComponentsInChildren<MeshFilter>(true).Sum(x=>x.sharedMesh?x.sharedMesh.triangles.Length/3:0);
  var mats=instance.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().ToArray();
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  module.hubArea.SetActive(false);module.malayArea.SetActive(true);Physics.SyncTransforms();
  foreach(var view in SceneView.sceneViews){var sv=view as SceneView;if(sv!=null){sv.pivot=new Vector3(250,3,8);sv.rotation=Quaternion.Euler(23,25,0);sv.size=50;sv.orthographic=false;sv.Repaint();}}
  Capture(module.origin.Camera.transform.position,module.origin.Camera.transform.position+module.origin.Camera.transform.forward*12);
  File.WriteAllText("Library/CulturalRoaming/install-house.status.txt","SUCCESS\nScene: "+scene.path+"\nModel: "+ModelPath+"\nOptimized triangles: "+sc+"\nRenderers: "+instance.GetComponentsInChildren<Renderer>(true).Length+"\nMaterials: "+string.Join(", ",mats.Select(m=>m.name+" ["+(m.shader?m.shader.name:"missing shader")+"]"))+"\nHouse bounds: "+Bounds(instance)+"\nLegacy restaurant shell hidden. Dining props retained.");
 }
 static Bounds Bounds(GameObject g){var rs=g.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static void Capture(Vector3 pos,Vector3 look){var c=new GameObject("Malay House Verification Camera").AddComponent<Camera>();c.transform.position=pos;c.transform.LookAt(look);c.farClipPlane=500;c.fieldOfView=60;c.depthTextureMode=DepthTextureMode.Depth;var rt=new RenderTexture(1440,900,24);c.targetTexture=rt;c.Render();var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(1440,900,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1440,900),0,0);t.Apply();File.WriteAllBytes("Artifacts/CulturalRoaming/MalayHouse-Unity.png",t.EncodeToPNG());RenderTexture.active=old;c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(t);Object.DestroyImmediate(c.gameObject);}
}
