using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Linq;
[InitializeOnLoad] static class ApplyRedHallDoor {
 static ApplyRedHallDoor(){EditorApplication.update+=Run;}
 static void Run(){string p="Library/CulturalRoaming/apply-red-door.request";if(!File.Exists(p)||EditorApplication.isCompiling)return;File.Delete(p);try{var t=GameObject.Find("Chinese Mountain - Layout Prototype").transform.Find("Vegetarian Refectory").GetComponentsInChildren<Transform>(true).First(x=>x.name=="Cube.012");var f=t.GetComponent<MeshFilter>();var n=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CulturalRoaming/Chinese/ImperialBuilding/WallWithEntrance.fbx").GetComponentInChildren<MeshFilter>(true).sharedMesh;if((f.sharedMesh.bounds.center-n.bounds.center).magnitude>0.00001f||(f.sharedMesh.bounds.size-n.bounds.size).magnitude>0.00001f)throw new System.Exception("mesh bounds mismatch");Undo.RecordObject(f,"Open front doorway");f.sharedMesh=n;PrefabUtility.RecordPrefabInstancePropertyModifications(f);EditorSceneManager.MarkSceneDirty(t.gameObject.scene);Selection.activeGameObject=t.gameObject;File.WriteAllText(p+".result","applied mesh; vertices="+n.vertexCount+" materials="+n.subMeshCount); }catch(System.Exception e){File.WriteAllText(p+".result",e.ToString());}}
}
