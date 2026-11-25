using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class InspectAxeGrip
{
 [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Run;}
 static void Run(){const string request="Library/CulturalRoaming/inspect-axe-grip.request";if(!File.Exists(request))return;File.Delete(request);
 var axe=Object.FindObjectsOfType<Transform>(true).First(t=>t.name=="Axe (1)"&&t.parent&&t.parent.name=="Malay Area");
 var mesh=axe.GetComponentInChildren<MeshFilter>();var renderer=mesh.GetComponent<MeshRenderer>();var b=renderer.bounds;
 var camera=new GameObject("Temporary Axe Inspection").AddComponent<Camera>();camera.transform.position=b.center+new Vector3(0,1.2f,-.35f);camera.transform.LookAt(b.center);camera.orthographic=true;camera.orthographicSize=.43f;camera.nearClipPlane=.01f;camera.farClipPlane=20;
 var rt=new RenderTexture(1200,1000,24);var previous=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
 var texture=new Texture2D(1200,1000,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1200,1000),0,0);texture.Apply();
 Directory.CreateDirectory("Artifacts/CulturalRoaming");File.WriteAllBytes("Artifacts/CulturalRoaming/Axe-Grip-Inspection.png",texture.EncodeToPNG());
 RenderTexture.active=previous;camera.targetTexture=null;Object.DestroyImmediate(texture);Object.DestroyImmediate(rt);Object.DestroyImmediate(camera.gameObject);
 File.WriteAllText("Library/CulturalRoaming/inspect-axe-grip.txt","root="+axe.position+" rotation="+axe.rotation+" mesh bounds="+mesh.sharedMesh.bounds+" renderer="+b+" grip="+axe.Find("Axe grip point").position);
 }
}
