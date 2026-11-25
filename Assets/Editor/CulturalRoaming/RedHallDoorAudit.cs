using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
[InitializeOnLoad] static class RedHallDoorAudit {
 static RedHallDoorAudit(){EditorApplication.update+=Run;}
 static void Run(){string p="Library/CulturalRoaming/red-door-audit.request"; if(!File.Exists(p)||EditorApplication.isCompiling)return; File.Delete(p); try {var root=GameObject.Find("Chinese Mountain - Layout Prototype"); var refectory=root.transform.Find("Vegetarian Refectory"); var t=refectory.GetComponentsInChildren<Transform>(true).First(x=>x.name=="Cube.012"); var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CulturalRoaming/Chinese/ImperialBuilding/WallWithEntrance.fbx"); var mf=model.GetComponentInChildren<MeshFilter>(true); var a=t.GetComponent<MeshFilter>().sharedMesh; var b=mf.sharedMesh; File.WriteAllText(p+".result", "scene="+t.name+" path="+AssetDatabase.GetAssetPath(a)+" bounds="+a.bounds+" verts="+a.vertexCount+"\nnew="+AssetDatabase.GetAssetPath(b)+" bounds="+b.bounds+" verts="+b.vertexCount+" bounds precise old="+a.bounds.min.ToString("F7")+" "+a.bounds.max.ToString("F7")+" new="+b.bounds.min.ToString("F7")+" "+b.bounds.max.ToString("F7")+" modelTransform="+mf.transform.localToWorldMatrix+"\nscene transform="+t.localToWorldMatrix); } catch(System.Exception e){File.WriteAllText(p+".result",e.ToString());}}
}
