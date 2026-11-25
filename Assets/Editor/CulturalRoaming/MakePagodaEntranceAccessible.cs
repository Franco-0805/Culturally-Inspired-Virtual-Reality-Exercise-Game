using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class MakePagodaEntranceAccessible
{
    const string Folder="Assets/CulturalRoaming/Chinese/PagodaFortune/";
    struct V {public Vector3 p,w,n;public Vector2 uv,uv2;public Vector4 tangent;public Color colour;public static V Lerp(V a,V b,float t){return new V{p=Vector3.Lerp(a.p,b.p,t),w=Vector3.Lerp(a.w,b.w,t),n=Vector3.Lerp(a.n,b.n,t).normalized,uv=Vector2.Lerp(a.uv,b.uv,t),uv2=Vector2.Lerp(a.uv2,b.uv2,t),tangent=Vector4.Lerp(a.tangent,b.tangent,t),colour=Color.Lerp(a.colour,b.colour,t)};}}
    static readonly Bounds Opening=new Bounds(new Vector3(501.65f,4.535f,47.7f),new Vector3(1.6f,2.23f,2.5f));
    [MenuItem("Cultural Roaming/Environment/Open Accessible Pagoda Entrance")]
    public static void Build()
    {
        var pagoda=GameObject.Find("Chinese Buddhist Pagoda");var filter=pagoda.GetComponent<MeshFilter>();
        var original=PrefabUtility.GetCorrespondingObjectFromOriginalSource(pagoda);var source=original?original.GetComponent<MeshFilter>().sharedMesh:filter.sharedMesh;
        var vv=source.vertices;var uv=source.uv;var uv2=source.uv2;var nn=source.normals;var tt=source.tangents;var colours=source.colors;
        var output=new List<V>();for(int j=0;j<vv.Length;j++)output.Add(new V{p=vv[j],w=filter.transform.TransformPoint(vv[j]),n=nn.Length>j?nn[j]:Vector3.up,uv=uv.Length>j?uv[j]:Vector2.zero,uv2=uv2.Length>j?uv2[j]:Vector2.zero,tangent=tt.Length>j?tt[j]:Vector4.zero,colour=colours.Length>j?colours[j]:Color.white});var subs=new List<int[]>();int changed=0;
        for(int s=0;s<source.subMeshCount;s++){
            var indices=source.GetIndices(s);var triangles=new List<int>();
            for(int i=0;i<indices.Length;i+=3){
                var poly=new List<V>();for(int k=0;k<3;k++){int j=indices[i+k];poly.Add(new V{p=vv[j],w=filter.transform.TransformPoint(vv[j]),n=nn.Length>j?nn[j]:Vector3.up,uv=uv.Length>j?uv[j]:Vector2.zero,uv2=uv2.Length>j?uv2[j]:Vector2.zero,tangent=tt.Length>j?tt[j]:Vector4.zero,colour=colours.Length>j?colours[j]:Color.white});}
                var b=new Bounds(poly[0].w,Vector3.zero);b.Encapsulate(poly[1].w);b.Encapsulate(poly[2].w);
                if(!Opening.Intersects(b)){triangles.AddRange(new[]{indices[i],indices[i+1],indices[i+2]});continue;}
                changed++;for(int plane=0;plane<6&&poly.Count>0;plane++){Append(Clip(poly,plane,false),output,triangles);poly=Clip(poly,plane,true);}
            }subs.Add(triangles.ToArray());
        }
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Pagoda Accessible Entrance.asset");if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Folder+"Pagoda Accessible Entrance.asset");}
        mesh.Clear();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(output.Select(v=>v.p).ToList());mesh.SetNormals(output.Select(v=>v.n).ToList());mesh.SetUVs(0,output.Select(v=>v.uv).ToList());if(uv2.Length>0)mesh.SetUVs(1,output.Select(v=>v.uv2).ToList());if(tt.Length>0)mesh.SetTangents(output.Select(v=>v.tangent).ToList());if(colours.Length>0)mesh.SetColors(output.Select(v=>v.colour).ToList());mesh.subMeshCount=subs.Count;for(int s=0;s<subs.Count;s++)mesh.SetTriangles(subs[s],s);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);Undo.RecordObject(filter,"Open pagoda doorway");filter.sharedMesh=mesh;
        BuildCollision(filter);AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(pagoda.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Debug.Log("Opened pagoda entrance: clipped "+changed+" intersecting triangles.");
    }
    static float Distance(V v,int p){var min=Opening.min;var max=Opening.max;switch(p){case 0:return v.w.x-min.x;case 1:return max.x-v.w.x;case 2:return v.w.y-min.y;case 3:return max.y-v.w.y;case 4:return v.w.z-min.z;default:return max.z-v.w.z;}}
    static List<V> Clip(List<V> poly,int plane,bool inside){var output=new List<V>();if(poly.Count==0)return output;var a=poly[poly.Count-1];float da=Distance(a,plane)*(inside?1:-1);foreach(var b in poly){float db=Distance(b,plane)*(inside?1:-1);bool ain=da>=0,bin=db>=0;if(ain!=bin)output.Add(V.Lerp(a,b,da/(da-db)));if(bin)output.Add(b);a=b;da=db;}return output;}
    static void Append(List<V> poly,List<V> vertices,List<int> triangles){if(poly.Count<3)return;int i=vertices.Count;vertices.AddRange(poly);for(int k=1;k<poly.Count-1;k++)triangles.AddRange(new[]{i,i+k,i+k+1});}
    static void BuildCollision(MeshFilter filter)
    {
        var source=filter.sharedMesh;var vv=source.vertices;var world=vv.Select(filter.transform.TransformPoint).ToArray();var vertices=new List<Vector3>();var triangles=new List<int>();
        for(int s=0;s<source.subMeshCount;s++){if(s==2)continue;var inds=source.GetIndices(s);for(int j=0;j<inds.Length;j+=3){var a=world[inds[j]];var b=world[inds[j+1]];var c=world[inds[j+2]];if(Mathf.Max(a.y,Mathf.Max(b.y,c.y))>6.1f)continue;int k=vertices.Count;vertices.AddRange(new[]{a,b,c});triangles.AddRange(new[]{k,k+1,k+2});}}
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"PagodaLowerCollision.asset");if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Folder+"PagodaLowerCollision.asset");}mesh.Clear();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        var obj=GameObject.Find("Pagoda Lower Architecture Collisions");if(!obj){obj=new GameObject("Pagoda Lower Architecture Collisions",typeof(MeshCollider));obj.transform.SetParent(GameObject.Find("Chinese track").transform,true);}obj.GetComponent<MeshCollider>().sharedMesh=null;obj.GetComponent<MeshCollider>().sharedMesh=mesh;obj.isStatic=true;Physics.SyncTransforms();
    }
}
