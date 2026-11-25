using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FinishCleanupProps
{
    [InitializeOnLoadMethod]
    static void Init() { EditorApplication.delayCall += Run; }
    static void Run()
    {
        const string request="Library/CulturalRoaming/finish-cleanup.request";
        if(!File.Exists(request))return;
        File.Delete(request);
        try
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes_dst/Cultural Roaming.unity")throw new Exception("Wrong active scene.");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            var area=all.First(t=>t.name=="Beach Cleanup Area");
            var old=area.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Sorting Bin" || t.name=="Litter Placeholder").ToArray();
            foreach(var t in old)Undo.DestroyObjectImmediate(t.gameObject);
            var report=new StringBuilder($"Removed {old.Length} placeholder objects.\n");
            const string dir="Assets/CulturalRoaming/Imported/Cans/textures/";
            var normalImporter=(TextureImporter)AssetImporter.GetAtPath(dir+"Can_normal.jpg");
            if(normalImporter.textureType!=TextureImporterType.NormalMap){normalImporter.textureType=TextureImporterType.NormalMap;normalImporter.SaveAndReimport();}
            var cans=area.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Cans - Imported");
            foreach(var r in cans.GetComponentsInChildren<Renderer>(true))
            {
                var materials=r.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    string key=((materials[i]?materials[i].name:"")+" "+r.name).ToLowerInvariant();
                    string texture=key.Contains("pepsi")?"Pepsi_Diffuse.jpeg":key.Contains("redbull") || key.Contains("red_bull")?"RedBull_Diffuse.jpeg":key.Contains("coke") || key.Contains("cola")?"Cola_Diffuse.jpg":key.Contains("baltica")?"Baltica0_diffuse.jpeg":key.Contains("borjomi") || key.Contains("borgomi")?"Borgomi_Diffuse.jpg":key.Contains("akcan")?"AKcan_Diffuse.jpeg":"Can_diffuse.jpg";
                    string path="Assets/CulturalRoaming/Materials/Can - "+Path.GetFileNameWithoutExtension(texture)+".mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}
                    mat.color=Color.white;mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+texture);
                    if(!mat.mainTexture)throw new Exception("Missing can texture: "+texture);
                    mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Can_normal.jpg"));mat.EnableKeyword("_NORMALMAP");
                    mat.SetFloat("_Metallic",.35f);mat.SetFloat("_Glossiness",.35f);
                    EditorUtility.SetDirty(mat);materials[i]=mat;
                    report.AppendLine(r.name+" slot "+i+" -> "+texture+" enabled="+r.enabled);
                }
                r.sharedMaterials=materials;PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            bool active=area.parent.gameObject.activeSelf;area.parent.gameObject.SetActive(true);
            Capture("Cleanup-Props-Fixed",area.TransformPoint(new Vector3(7,3.6f,-5)),area.TransformPoint(new Vector3(2.5f,.25f,.5f)));
            Capture("Cans-Materials-Fixed",area.TransformPoint(new Vector3(1.55f,1.2f,-.2f)),area.TransformPoint(new Vector3(1.55f,.06f,1.35f)));
            area.parent.gameObject.SetActive(active);
            report.AppendLine("Remaining area children: "+string.Join(", ",area.Cast<Transform>().Select(t=>t.name)));
            report.AppendLine("SUCCESS: saved scene and verification renders.");
            File.WriteAllText("Library/CulturalRoaming/finish-cleanup.txt",report.ToString());
        }
        catch(Exception e){File.WriteAllText("Library/CulturalRoaming/finish-cleanup.txt",e.ToString());Debug.LogException(e);}
    }
    static void Capture(string name,Vector3 position,Vector3 target)
    {
        var c=new GameObject("Cleanup Verification Camera").AddComponent<Camera>();c.transform.position=position;c.transform.LookAt(target);c.fieldOfView=60;c.farClipPlane=500;c.nearClipPlane=.02f;
        var rt=new RenderTexture(1400,1000,24);var previous=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1400,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1400,1000),0,0);tex.Apply();
        File.WriteAllBytes("Artifacts/CulturalRoaming/"+name+".png",tex.EncodeToPNG());RenderTexture.active=previous;c.targetTexture=null;
        UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(c.gameObject);
    }
}
