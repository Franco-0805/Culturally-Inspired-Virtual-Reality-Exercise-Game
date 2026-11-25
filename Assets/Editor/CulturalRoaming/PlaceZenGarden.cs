using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] static class PlaceZenGarden {
 const string Req="Library/CulturalRoaming/place-zen-garden.request";
 static PlaceZenGarden(){EditorApplication.update+=Run;}
 static void Run(){if(!File.Exists(Req)||EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
 var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CulturalRoaming/Chinese/zen-garden/ZenGarden.fbx");if(!prefab)return;File.Delete(Req);
 try{
 var root=GameObject.Find("Chinese Mountain - Layout Prototype");if(!root)throw new Exception("Chinese area missing");
 var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);Undo.RegisterCreatedObjectUndo(g,"Place Zen Garden");g.name="Zen Garden";
 var renderers=g.GetComponentsInChildren<Renderer>();if(renderers.Length==0)throw new Exception("No model renderer");
 var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
 float factor=10f/Mathf.Max(bounds.size.x,bounds.size.z);g.transform.localScale*=factor;Physics.SyncTransforms();bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
 var terrain=root.GetComponentInChildren<Terrain>();var target=root.transform.TransformPoint(new Vector3(-32,0,-24));target.y=terrain.SampleHeight(target)+terrain.transform.position.y;
 g.transform.position+=new Vector3(target.x-bounds.center.x,target.y-bounds.min.y,target.z-bounds.center.z);
 PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);Selection.activeGameObject=g;
 var view=SceneView.lastActiveSceneView;if(view){view.LookAt(g.transform.position+Vector3.up,Quaternion.Euler(32,35,0),16);view.Repaint();}
 File.WriteAllText(Req+".result","OK bounds="+renderers[0].bounds+" material="+(renderers[0].sharedMaterial?renderers[0].sharedMaterial.name:"null"));
 }catch(Exception e){File.WriteAllText(Req+".result",e.ToString());}}
}
