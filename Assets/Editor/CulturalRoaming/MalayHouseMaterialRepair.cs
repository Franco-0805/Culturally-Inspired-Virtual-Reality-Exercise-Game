using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Text;using CulturalRoaming;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using Object=UnityEngine.Object;
[InitializeOnLoad]public static class MalayHouseMaterialRepair{
 const string Source="Assets/external resource/3d-traditional-malay-housing-model/source/3D traditional Malay housing model.fbx";
 static MalayHouseMaterialRepair(){EditorApplication.delayCall+=Run;}
 static void Run(){if(!File.Exists("Library/CulturalRoaming/repair-house-materials.request"))return;File.Delete("Library/CulturalRoaming/repair-house-materials.request");try{Repair();}catch(Exception e){File.WriteAllText("Library/CulturalRoaming/repair-house-materials.txt",e.ToString());Debug.LogException(e);}}
 [MenuItem("Tools/Cultural Roaming/Repair Malay House Materials")]public static void Repair(){
 var scene=EditorSceneManager.GetActiveScene();var model=GameObject.Find("Traditional Malay House - Restaurant");if(!model)throw new Exception("Installed Malay house is missing.");
 var sources=AssetDatabase.LoadAllAssetsAtPath(Source).OfType<Material>().Where(m=>m).ToArray();var map=sources.GroupBy(m=>m.name).ToDictionary(g=>g.Key,g=>g.First());var log=new StringBuilder("Source FBX materials:\\n");foreach(var m in sources)log.AppendLine(m.name+" | "+(m.shader?m.shader.name:"null")+" | "+(m.mainTexture?m.mainTexture.name:"no texture")+" | color="+m.color);
 int replaced=0;foreach(var r in model.GetComponentsInChildren<Renderer>(true)){var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)if(mats[i]&&map.TryGetValue(mats[i].name,out var original)){log.AppendLine("Mapped "+mats[i].name+" => "+(original.mainTexture?original.mainTexture.name:"no texture"));mats[i]=original;replaced++;}r.sharedMaterials=mats;}
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 var bounds=Bounds(model);var c=new GameObject("Malay House Closeup Preview").AddComponent<Camera>();c.transform.position=bounds.center+new Vector3(20,12,-25);c.transform.LookAt(bounds.center);c.farClipPlane=400;c.fieldOfView=55;var rt=new RenderTexture(1440,900,24);c.targetTexture=rt;c.Render();var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(1440,900,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1440,900),0,0);t.Apply();File.WriteAllBytes("Artifacts/CulturalRoaming/MalayHouse-Unity.png",t.EncodeToPNG());RenderTexture.active=old;c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(t);Object.DestroyImmediate(c.gameObject);
 log.AppendLine("Rebound slots="+replaced+"\nScene="+scene.path+"\nBounds="+bounds);File.WriteAllText("Library/CulturalRoaming/repair-house-materials.txt",log.ToString());
 }
 static Bounds Bounds(GameObject g){var rs=g.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
}
