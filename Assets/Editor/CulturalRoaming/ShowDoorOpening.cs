using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class ShowDoorOpening {
 static ShowDoorOpening(){EditorApplication.update+=Run;}
 static void Run(){const string req="Library/CulturalRoaming/show-door-opening.request";if(!File.Exists(req)||EditorApplication.isCompiling)return;File.Delete(req);var house=GameObject.Find("Low Big House");if(!house)return;var view=SceneView.lastActiveSceneView;if(!view)return;var center=house.transform.TransformPoint(new Vector3(0,9f,18f));view.LookAt(center,Quaternion.LookRotation(Vector3.back,Vector3.up),12);view.Repaint();}
}
