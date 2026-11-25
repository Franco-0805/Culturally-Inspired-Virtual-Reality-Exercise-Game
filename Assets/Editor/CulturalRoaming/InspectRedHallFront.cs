using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class InspectRedHallFront {
 const string Req="Library/CulturalRoaming/inspect-redhall-front.request";
 static InspectRedHallFront(){EditorApplication.update+=Run;}
 static void Run(){if(!File.Exists(Req)||EditorApplication.isCompiling)return;File.Delete(Req);var selected=Selection.activeGameObject;var camera=SceneView.lastActiveSceneView.camera;var parent=selected.transform.parent;File.WriteAllText(Req+".result","selected="+selected.name+" cameraLocal="+parent.InverseTransformPoint(camera.transform.position)+" selectedLocal="+selected.transform.localPosition+" parent="+parent.name);}
}
