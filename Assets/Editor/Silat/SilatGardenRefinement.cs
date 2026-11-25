using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
public static class SilatGardenRefinement
{
    const string Dir="Assets/Silat/Environment/Polish";
    public static string Build()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
        var ground=GameObject.Find("Garden Ground");if(!ground)throw new Exception("Garden ground missing.");
        string path=Dir+"/Garden Grass.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
        m.color=new Color(.77f,.88f,.68f);m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AQUAS-Lite/Demo/Textures/Grass.jpg");m.mainTextureScale=new Vector2(50,50);m.SetFloat("_Glossiness",.06f);m.SetFloat("_Metallic",0);
        string normal=Dir+"/GardenGrassNormal.jpg";if(!File.Exists(normal))AssetDatabase.CopyAsset("Assets/AQUAS-Lite/Demo/Textures/Grass_normal.jpg",normal);
        var importer=(TextureImporter)AssetImporter.GetAtPath(normal);importer.textureType=TextureImporterType.NormalMap;importer.anisoLevel=4;importer.SaveAndReimport();m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));m.SetTextureScale("_BumpMap",new Vector2(50,50));m.SetFloat("_BumpScale",.35f);m.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(m);
        Undo.RecordObject(ground.GetComponent<Renderer>(),"Refine garden grass");ground.GetComponent<Renderer>().sharedMaterial=m;
        {
            var group=GameObject.Find("Silat Garden Grass Tufts");if(!group){group=new GameObject("Silat Garden Grass Tufts");Undo.RegisterCreatedObjectUndo(group,"Add peripheral grass tufts");}group.transform.SetParent(GameObject.Find("Silat Environment Polish").transform);
            var rng=new System.Random(318);var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int i=0;i<1800;i++)
            {
                float x=(float)rng.NextDouble()*34-17,z=(float)rng.NextDouble()*34-13;
                // Keep the house footprint, entrance and all exercise space clear.
                if(x>-6.7f&&x<4.9f&&z>-10&&z<2.1f)continue;
                if(z<-6&&Mathf.Abs(x+.93f)<1.5f)continue;
                // Several short curved blades form each clump instead of isolated spikes.
                for(int blade=0;blade<3;blade++)
                {
                float height=.055f+(float)rng.NextDouble()*.13f,width=.008f+(float)rng.NextDouble()*.010f;
                float angle=(float)rng.NextDouble()*Mathf.PI*2;var side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));var bend=new Vector3(-side.z,0,side.x)*(.04f+(float)rng.NextDouble()*.07f);var origin=new Vector3(x+(float)rng.NextDouble()*.14f-.07f,2.73f,z+(float)rng.NextDouble()*.14f-.07f);int n=vertices.Count;
                vertices.Add(origin-side*width);vertices.Add(origin+side*width);vertices.Add(origin+Vector3.up*height*.55f+bend*.25f-side*width*.55f);vertices.Add(origin+Vector3.up*height*.55f+bend*.25f+side*width*.55f);vertices.Add(origin+Vector3.up*height+bend);
                triangles.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3,n+2,n+4,n+3});
                }
            }
            int count=vertices.Count;vertices.AddRange(vertices.ToArray());var front=triangles.ToArray();for(int i=0;i<front.Length;i+=3)triangles.AddRange(new[]{front[i+2]+count,front[i+1]+count,front[i]+count});
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"/GardenGrassTufts.asset");if(!mesh){mesh=new Mesh{name="Peripheral Grass Tufts"};AssetDatabase.CreateAsset(mesh,Dir+"/GardenGrassTufts.asset");}else mesh.Clear();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var material=AssetDatabase.LoadAssetAtPath<Material>(Dir+"/Grass Tuft Green.mat");if(!material){material=new Material(Shader.Find("Standard")){name="Grass Tuft Green",color=new Color(.27f,.37f,.13f)};AssetDatabase.CreateAsset(material,Dir+"/Grass Tuft Green.mat");}material.SetFloat("_Glossiness",.04f);var filter=group.GetComponent<MeshFilter>();if(!filter)filter=group.AddComponent<MeshFilter>();filter.sharedMesh=mesh;var renderer=group.GetComponent<MeshRenderer>();if(!renderer)renderer=group.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;group.isStatic=true;
        }
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(ground.scene);EditorSceneManager.SaveScene(ground.scene);SilatEnvironmentPolish.Capture("grass-after");return "Photographic grass and normal texture, 2m tiling, peripheral mesh tufts; no new colliders.";
    }
}
