using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
[InitializeOnLoad] static class ShowRedHallDoor {
 static ShowRedHallDoor(){EditorApplication.update+=Run;}
 static void Run(){var p="Library/CulturalRoaming/show-red-door.request";if(!File.Exists(p)||EditorApplication.isCompiling)return;File.Delete(p);try{var t=GameObject.Find("Chinese Mountain - Layout Prototype").transform.Find("Vegetarian Refectory").GetComponentsInChildren<Transform>(true).First(x=>x.name=="Cube.012");var b=t.GetComponent<Renderer>().bounds;var sv=SceneView.lastActiveSceneView;sv.LookAt(b.center,Quaternion.LookRotation(new Vector3(1,-0.12f,0)),b.size.magnitude*0.22f);sv.Repaint();File.WriteAllText(p+".result",b.ToString());}catch(System.Exception e){File.WriteAllText(p+".result",e.ToString());}}
}
