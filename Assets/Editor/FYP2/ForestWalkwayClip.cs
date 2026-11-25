#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.Editor
{
    // Static Editor geometry: subtract existing walk footprints so junctions never contain two coplanar timber surfaces.
    internal static class ForestWalkwayClip
    {
        internal sealed class Footprint
        {
            public Vector2[] points;
            public Vector2 min,max;
            public Footprint(params Vector3[] vertices)
            {
                points=vertices.Select(v=>new Vector2(v.x,v.z)).ToArray();
                float area=0;for(int i=0;i<points.Length;i++)area+=Cross(points[i],points[(i+1)%points.Length]);
                if(area<0)Array.Reverse(points);
                min=new Vector2(points.Min(v=>v.x),points.Min(v=>v.y));max=new Vector2(points.Max(v=>v.x),points.Max(v=>v.y));
            }
        }
        struct Vertex
        {
            public Vector3 position,normal;public Vector2 uv;
            public static Vertex Lerp(Vertex a,Vertex b,float t)=>new Vertex{position=Vector3.Lerp(a.position,b.position,t),normal=Vector3.Lerp(a.normal,b.normal,t).normalized,uv=Vector2.Lerp(a.uv,b.uv,t)};
        }
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static float Distance(Vertex v,Vector2 a,Vector2 b)=>Cross(b-a,new Vector2(v.position.x,v.position.z)-a);
        static List<Vertex> HalfPlane(List<Vertex> input,Vector2 a,Vector2 b,bool inside)
        {
            var output=new List<Vertex>();if(input.Count==0)return output;
            var previous=input[input.Count-1];float dp=Distance(previous,a,b);bool was=inside?dp>=0:dp<=0;
            foreach(var current in input)
            {
                float dc=Distance(current,a,b);bool now=inside?dc>=0:dc<=0;
                if(now!=was)output.Add(Vertex.Lerp(previous,current,Mathf.Clamp01(dp/(dp-dc))));
                if(now)output.Add(current);previous=current;dp=dc;was=now;
            }
            return output;
        }
        static bool Overlaps(List<Vertex> polygon,Footprint clip)
        {
            float minX=float.MaxValue,minZ=float.MaxValue,maxX=float.MinValue,maxZ=float.MinValue;
            foreach(var v in polygon){minX=Mathf.Min(minX,v.position.x);minZ=Mathf.Min(minZ,v.position.z);maxX=Mathf.Max(maxX,v.position.x);maxZ=Mathf.Max(maxZ,v.position.z);}
            return minX<clip.max.x-.00001f&&maxX>clip.min.x+.00001f&&minZ<clip.max.y-.00001f&&maxZ>clip.min.y+.00001f;
        }
        public static Mesh KeepInside(Mesh source,Footprint footprint)
        {
            var positions=source.vertices;var normals=source.normals;var uv=source.uv;var triangles=source.triangles;var result=new List<Vertex>();var indices=new List<int>();
            for(int i=0;i<triangles.Length;i+=3)
            {
                var polygon=new List<Vertex>();for(int j=0;j<3;j++){int k=triangles[i+j];polygon.Add(new Vertex{position=positions[k],normal=normals.Length==positions.Length?normals[k]:Vector3.up,uv=uv.Length==positions.Length?uv[k]:Vector2.zero});}
                for(int edge=0;edge<footprint.points.Length&&polygon.Count>=3;edge++)polygon=HalfPlane(polygon,footprint.points[edge],footprint.points[(edge+1)%footprint.points.Length],true);
                for(int j=1;j+1<polygon.Count;j++){int k=result.Count;result.Add(polygon[0]);result.Add(polygon[j]);result.Add(polygon[j+1]);indices.Add(k);indices.Add(k+1);indices.Add(k+2);}
            }
            var mesh=new Mesh{name=source.name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(result.Select(v=>v.position).ToList());mesh.SetNormals(result.Select(v=>v.normal).ToList());mesh.SetUVs(0,result.Select(v=>v.uv).ToList());mesh.SetTriangles(indices,0);mesh.RecalculateBounds();if(uv.Length==positions.Length)mesh.RecalculateTangents();UnityEngine.Object.DestroyImmediate(source);return mesh;
        }
        public static Mesh Subtract(Mesh source,List<Footprint> footprints)
        {
            if(footprints.Count==0)return source;
            var vertices=source.vertices;var normals=source.normals;var uv=source.uv;var triangles=source.triangles;
            var output=new List<Vertex>();var indices=new List<int>();
            for(int i=0;i<triangles.Length;i+=3)
            {
                var polygons=new List<List<Vertex>>{new List<Vertex>()};
                for(int j=0;j<3;j++){int k=triangles[i+j];polygons[0].Add(new Vertex{position=vertices[k],normal=normals.Length==vertices.Length?normals[k]:Vector3.up,uv=uv.Length==vertices.Length?uv[k]:Vector2.zero});}
                foreach(var footprint in footprints)
                {
                    var next=new List<List<Vertex>>();
                    foreach(var polygon in polygons)
                    {
                        if(!Overlaps(polygon,footprint)){next.Add(polygon);continue;}
                        var remaining=polygon;
                        for(int edge=0;edge<footprint.points.Length&&remaining.Count>=3;edge++)
                        {
                            var a=footprint.points[edge];var b=footprint.points[(edge+1)%footprint.points.Length];
                            var outside=HalfPlane(remaining,a,b,false);if(outside.Count>=3)next.Add(outside);
                            remaining=HalfPlane(remaining,a,b,true);
                        }
                    }
                    polygons=next;if(polygons.Count==0)break;
                }
                foreach(var polygon in polygons)
                    for(int j=1;j+1<polygon.Count;j++)
                    {
                        var a=polygon[0];var b=polygon[j];var c=polygon[j+1];
                        if(Vector3.Cross(b.position-a.position,c.position-a.position).sqrMagnitude<1e-12f)continue;
                        int k=output.Count;output.Add(a);output.Add(b);output.Add(c);indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                    }
            }
            var mesh=new Mesh{name=source.name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(output.Select(v=>v.position).ToList());mesh.SetNormals(output.Select(v=>v.normal).ToList());mesh.SetUVs(0,output.Select(v=>v.uv).ToList());mesh.SetTriangles(indices,0);mesh.RecalculateBounds();if(uv.Length==vertices.Length)mesh.RecalculateTangents();
            UnityEngine.Object.DestroyImmediate(source);return mesh;
        }
    }
}
#endif
