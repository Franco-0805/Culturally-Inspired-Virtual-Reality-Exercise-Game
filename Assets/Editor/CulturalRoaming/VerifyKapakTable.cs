using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class VerifyKapakTable
{
 [MenuItem("Cultural Roaming/Legacy Table Preview")] static void Init(){EditorApplication.delayCall+=Run;}
 static void Run(){
 if(File.Exists("Library/CulturalRoaming/kapak-preview-fixed.done"))return;
 var table=UnityEngine.Object.FindObjectsOfType<Transform>(true).FirstOrDefault(t=>t.name=="Kapak Kecil Table");if(!table)return;
 Undo.RecordObject(table,"Orient Kapak table");
 table.localRotation=Quaternion.Euler(-90,90,0);
 var rb=table.GetComponentsInChildren<Renderer>()[0].bounds;
 // Model axes: X is tabletop depth, Y is tabletop length, Z is leg height.
 table.localScale=Vector3.Scale(table.localScale,new Vector3(1.0f/rb.size.z,1.8f/rb.size.x,0.8f/rb.size.y));
 rb=table.GetComponentsInChildren<Renderer>()[0].bounds;
 var dest=table.parent.TransformPoint(new Vector3(0,.025f,-4.5f));
 table.position+=new Vector3(dest.x-rb.center.x,dest.y-rb.min.y,dest.z-rb.center.z);
 const string mp="Assets/external resource/table/Materials/Kapak Table Wood.mat";
 var mat=AssetDatabase.LoadAssetAtPath<Material>(mp);
 if(!mat){mat=new Material(Shader.Find("Standard"));mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/external resource/table/textures/kayu.jpeg");mat.SetFloat("_Glossiness",.2f);AssetDatabase.CreateAsset(mat,mp);}
 foreach(var r in table.GetComponentsInChildren<Renderer>()){Undo.RecordObject(r,"Table wood material");r.sharedMaterial=mat;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
 PrefabUtility.RecordPrefabInstancePropertyModifications(table);
 AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(table.gameObject.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(table.gameObject.scene);
 var c=new GameObject("Temporary Table Preview").AddComponent<Camera>();
 var b=table.GetComponentsInChildren<Renderer>()[0].bounds;
 c.transform.position=b.center+new Vector3(3f,2.2f,-4f);c.transform.LookAt(b.center);c.nearClipPlane=.01f;c.farClipPlane=100;c.fieldOfView=45;
 var rt=new RenderTexture(1000,800,24);var prev=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
 var tex=new Texture2D(1000,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1000,800),0,0);tex.Apply();
 Directory.CreateDirectory("Artifacts/CulturalRoaming");File.WriteAllBytes("Artifacts/CulturalRoaming/KapakTable.png",tex.EncodeToPNG());
 RenderTexture.active=prev;c.targetTexture=null;Object.DestroyImmediate(tex);Object.DestroyImmediate(rt);Object.DestroyImmediate(c.gameObject);File.WriteAllText("Library/CulturalRoaming/kapak-preview-fixed.done","ok");
 }
}
