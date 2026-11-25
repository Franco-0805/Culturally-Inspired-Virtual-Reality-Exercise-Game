using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class ShowRestaurantEntrance {
 static ShowRestaurantEntrance(){EditorApplication.update+=Run;}
 static void Run(){const string req="Library/CulturalRoaming/show-restaurant-entrance.request";if(!File.Exists(req)||EditorApplication.isCompiling)return;File.Delete(req);var house=GameObject.Find("Low Big House");if(!house)return;Selection.activeGameObject=house;var view=SceneView.lastActiveSceneView;if(view){view.LookAt(house.transform.position+Vector3.up*3,Quaternion.Euler(15,90,0),20);view.Repaint();}}
}
