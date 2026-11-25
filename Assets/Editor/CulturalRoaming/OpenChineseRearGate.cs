using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class OpenChineseRearGate
{
    const string Folder="Assets/CulturalRoaming/Chinese/CourtyardWalls/";
    static Bounds cut;
    struct V{public Vector3 p,w;public Vector2 uv;public static V Lerp(V a,V b,float t)=>new V{p=Vector3.Lerp(a.p,b.p,t),w=Vector3.Lerp(a.w,b.w,t),uv=Vector2.Lerp(a.uv,b.uv,t)};}
    [MenuItem("Cultural Roaming/Environment/Open Rear Courtyard Passage")]
    public static void Build()
    {
        var wall=GameObject.Find("White Walls - Three Building Courtyard");var terrain=Terrain.activeTerrains.First(t=>t.name=="Editable Mountain Terrain");float ground=terrain.SampleHeight(new Vector3(520.5f,0,43))+terrain.transform.position.y;
        cut=new Bounds(new Vector3(520.5f,(ground+2.5f-5)/2,43),new Vector3(2.8f,ground+2.5f+5,1.4f));
        foreach(var name in new[]{"Warm White Plaster","Grey Stone Plinth"}){
            var filter=wall.transform.Find(name).GetComponent<MeshFilter>();var source=filter.sharedMesh;var vv=source.vertices;var uv=source.uv;var indices=source.triangles;var verts=new List<V>();var tris=new List<int>();
            for(int i=0;i<indices.Length;i+=3){var poly=new List<V>();for(int k=0;k<3;k++){int j=indices[i+k];poly.Add(new V{p=vv[j],w=filter.transform.TransformPoint(vv[j]),uv=uv[j]});}var bounds=new Bounds(poly[0].w,Vector3.zero);bounds.Encapsulate(poly[1].w);bounds.Encapsulate(poly[2].w);if(!cut.Intersects(bounds)){Append(poly,verts,tris);continue;}for(int p=0;p<6&&poly.Count>0;p++){Append(Clip(poly,p,false),verts,tris);poly=Clip(poly,p,true);}}
            string path=Folder+"Rear Passage "+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(verts.Select(v=>v.p).ToList());mesh.SetUVs(0,verts.Select(v=>v.uv).ToList());mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);Undo.RecordObject(filter,"Open rear wall");filter.sharedMesh=mesh;
        }
        foreach(var collider in wall.GetComponents<BoxCollider>().ToArray()){
            var bounds=collider.bounds;if(!cut.Intersects(bounds))continue;var remaining=bounds;
            for(int axis=0;axis<3;axis++){
                var low=remaining.min;var high=remaining.max;var holeMin=cut.min;var holeMax=cut.max;
                if(low[axis]<holeMin[axis]){var max=high;max[axis]=Mathf.Min(high[axis],holeMin[axis]);AddCollider(wall,low,max);low[axis]=Mathf.Min(high[axis],holeMin[axis]);}
                if(high[axis]>holeMax[axis]){var min=low;min[axis]=Mathf.Max(low[axis],holeMax[axis]);AddCollider(wall,min,high);high[axis]=Mathf.Max(low[axis],holeMax[axis]);}
                remaining.SetMinMax(low,high);
            }
            Undo.DestroyObjectImmediate(collider);
        }
        var old=wall.transform.Find("Rear passage stone jambs");if(old)Undo.DestroyObjectImmediate(old.gameObject);var frame=new GameObject("Rear passage stone jambs");frame.transform.SetParent(wall.transform,true);var stone=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Grey Stone Plinth.mat");foreach(float x in new[]{519.02f,521.98f}){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Rear gate stone jamb";go.transform.SetParent(frame.transform,true);go.transform.position=new Vector3(x,ground+1.25f,43);go.transform.localScale=new Vector3(.15f,2.5f,.47f);go.GetComponent<Renderer>().sharedMaterial=stone;}
        Physics.SyncTransforms();AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(wall.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    }
    static void AddCollider(GameObject wall,Vector3 min,Vector3 max){if((max-min).x<.001f||(max-min).y<.001f||(max-min).z<.001f)return;var c=Undo.AddComponent<BoxCollider>(wall);c.center=wall.transform.InverseTransformPoint((min+max)*.5f);c.size=max-min;}
    static float D(V v,int axis){var min=cut.min;var max=cut.max;switch(axis){case 0:return v.w.x-min.x;case 1:return max.x-v.w.x;case 2:return v.w.y-min.y;case 3:return max.y-v.w.y;case 4:return v.w.z-min.z;default:return max.z-v.w.z;}}
    static List<V> Clip(List<V> input,int plane,bool inside){var output=new List<V>();if(input.Count==0)return output;var a=input.Last();float da=D(a,plane)*(inside?1:-1);foreach(var b in input){float db=D(b,plane)*(inside?1:-1);if((da>=0)!=(db>=0))output.Add(V.Lerp(a,b,da/(da-db)));if(db>=0)output.Add(b);a=b;da=db;}return output;}
    static void Append(List<V> poly,List<V> verts,List<int> tris){if(poly.Count<3)return;int i=verts.Count;verts.AddRange(poly);for(int k=1;k<poly.Count-1;k++)tris.AddRange(new[]{i,i+k,i+k+1});}
}
