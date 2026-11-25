using System;using System.IO;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
[InitializeOnLoad] static class PlacePagodaPlatform {
 static PlacePagodaPlatform(){EditorApplication.update+=Run;}
 static void Run(){string req="Library/CulturalRoaming/pagoda-platform.request";if(!File.Exists(req)||EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(req);try{
 var root=GameObject.Find("Chinese Mountain - Layout Prototype");if(!root)throw new Exception("Chinese root missing");var pagoda=root.transform.Find("Chinese Buddhist Pagoda");var old=root.transform.Find("Grand Meditation Hall");if(!pagoda||!old)throw new Exception("Pagoda or placeholder missing");
 var center=old.position;Undo.DestroyObjectImmediate(old.gameObject);var prev=root.transform.Find("Meditation platform");if(prev)Undo.DestroyObjectImmediate(prev.gameObject);
 var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Chinese/Stone.mat");var group=new GameObject("Pagoda Stone Terrace and Steps");Undo.RegisterCreatedObjectUndo(group,"Create terrace");group.transform.SetParent(root.transform,false);
 Action<string,Vector3,Vector3> box=(name,pos,size)=>{var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(group.transform);g.transform.position=pos;g.transform.localScale=size;if(material)g.GetComponent<Renderer>().sharedMaterial=material;};
 box("Raised stone terrace",center+new Vector3(0,.45f,0),new Vector3(16,.9f,15));
 for(int i=0;i<6;i++){float height=(i+1)*.15f;box("Approach step "+(i+1),center+new Vector3(0,height/2,-10.5f+i*.5f),new Vector3(5,height,.52f));}
 Undo.RecordObject(pagoda,"Move pagoda onto terrace");var renderer=pagoda.GetComponentInChildren<Renderer>();var b=renderer.bounds;var desired=center+new Vector3(0,.9f,0);pagoda.position+=new Vector3(desired.x-b.center.x,desired.y-b.min.y,desired.z-b.center.z);
 EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);Selection.activeGameObject=group;File.WriteAllText("Library/CulturalRoaming/pagoda-platform.result","OK " + renderer.bounds); }catch(Exception e){File.WriteAllText("Library/CulturalRoaming/pagoda-platform.result",e.ToString());Debug.LogException(e);}}
}
