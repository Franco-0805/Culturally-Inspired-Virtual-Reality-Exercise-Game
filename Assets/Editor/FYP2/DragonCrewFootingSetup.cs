#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using FYP2.Dragon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class DragonCrewFootingSetup
    {
        internal static Transform Vessel(DragonCrewRowing crew)=>crew.GetComponentsInParent<Transform>().First(t=>t.name.StartsWith("Rival team ")||t.name=="Player racing dragon boat");
        static Transform Bone(Transform model,string name)=>model.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
        const string Master="Assets/FYP2/TaiChi/Art/Teacher/WhiteMaster/TaiChiMasterWhite.fbx";
        public static float FloorHeight(Transform vessel,float x,float z)
        {
            float top=float.NegativeInfinity;
            foreach(var filter in vessel.Find("Authored dragon canoe").GetComponentsInChildren<MeshFilter>().Where(m=>m.name.Contains("CedarWood")))
            {
                var vertices=filter.sharedMesh.vertices;var triangles=filter.sharedMesh.triangles;
                var matrix=vessel.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                for(int i=0;i<vertices.Length;i++)vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);
                for(int i=0;i<triangles.Length;i+=3)
                {
                    var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];
                    float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);if(Mathf.Abs(d)<1e-9f)continue;
                    float u=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/d,v=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/d;
                    if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                    float y=u*a.y+v*b.y+(1-u-v)*c.y;
                    // The canoe floor is below the .36m thwarts; measure it rather than a bench top.
                    if(y<.30f)top=Mathf.Max(top,y);
                }
            }
            if(float.IsInfinity(top))throw new InvalidOperationException("No inner floor below foot at "+x+", "+z);
            return top;
        }
        public static Vector3[] FootSurface(DragonCrewRowing crew,string leg)
        {
            var vessel=Vessel(crew);var result=new List<Vector3>();
            foreach(var renderer in crew.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var source=renderer.sharedMesh;var vertices=source.vertices;var weights=source.boneWeights;var binds=source.bindposes;
                var matrices=renderer.bones.Select((b,i)=>vessel.worldToLocalMatrix*b.localToWorldMatrix*binds[i]).ToArray();
                for(int i=0;i<vertices.Length;i++)
                {
                    var w=weights[i];float influence=0;var p=Vector3.zero;
                    for(int j=0;j<4;j++)
                    {
                        int index=j==0?w.boneIndex0:j==1?w.boneIndex1:j==2?w.boneIndex2:w.boneIndex3;
                        float value=j==0?w.weight0:j==1?w.weight1:j==2?w.weight2:w.weight3;if(value<=0)continue;
                        if(renderer.bones[index].name=="Foot_"+leg)influence+=value;
                        p+=matrices[index].MultiplyPoint3x4(vertices[i])*value;
                    }
                    if(influence>.15f)result.Add(p);
                }
            }
            if(result.Count==0)throw new InvalidOperationException("No skinned shoe vertices for "+crew.name+" "+leg);
            return result.ToArray();
        }
        static void SolveLeg(Transform upper,Transform lower,Transform foot,Vector3 target,Vector3 kneeDirection)
        {
            var root=upper.position;float a=Vector3.Distance(root,lower.position),b=Vector3.Distance(lower.position,foot.position);
            var direction=target-root;float distance=Mathf.Clamp(direction.magnitude,Mathf.Abs(a-b)+.002f,a+b-.002f);direction.Normalize();
            float along=(a*a-b*b+distance*distance)/(2*distance),height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var pole=Vector3.ProjectOnPlane(kneeDirection,direction).normalized;var knee=root+direction*along+pole*height;
            upper.rotation=Quaternion.FromToRotation(lower.position-root,knee-root)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(foot.position-lower.position,root+direction*distance-lower.position)*lower.rotation;
        }
        public static void Fit(DragonCrewRowing crew)
        {
            var model=crew.transform;var vessel=Vessel(crew);var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Master).transform;
            foreach(string leg in new[]{"L","R"})
            {
                var thigh=Bone(model,"Thigh_"+leg);var shin=Bone(model,"Shin_"+leg);var foot=Bone(model,"Foot_"+leg);
                var flat=model.rotation*Quaternion.Inverse(prefab.rotation)*Bone(prefab,"Foot_"+leg).rotation;
                foot.rotation=flat;
                var ankle=vessel.InverseTransformPoint(foot.position);float soleDepth=ankle.y-FootSurface(crew,leg).Min(v=>v.y);
                var thighAt=vessel.InverseTransformPoint(thigh.position);float x=thighAt.x+.44f,z=Mathf.Clamp(thighAt.z,-.36f,.36f);
                float floor=FloorHeight(vessel,x,z);var target=new Vector3(x,floor+soleDepth+.006f,z);
                for(int iteration=0;iteration<3;iteration++)
                {
                    SolveLeg(thigh,shin,foot,vessel.TransformPoint(target),vessel.TransformDirection(Vector3.right+Vector3.up*.3f));foot.rotation=flat;
                    float error=floor+.006f-FootSurface(crew,leg).Min(v=>v.y);target.y+=error;
                    if(Mathf.Abs(error)<.001f)break;
                }
            }
        }
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
            if(EditorSceneManager.GetActiveScene().path!="Assets/Scenes_dst/DragonBoat.unity")EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");
            foreach(var crew in Object.FindObjectsOfType<DragonCrewRowing>())
            {
                Fit(crew);
                foreach(var bone in crew.GetComponentsInChildren<Transform>(true))if(PrefabUtility.IsPartOfPrefabInstance(bone))PrefabUtility.RecordPrefabInstancePropertyModifications(bone);
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Inspect();Capture();
        }
        public static void Capture()
        {
            var game=Object.FindObjectOfType<DragonBoatFestival>();var p=game.boat.position;
            Directory.CreateDirectory("Documentation/FYP2/DragonBoat");
            FYP2ExpansionCapture.Shot(p+new Vector3(2.1f,2.1f,-.1f),Quaternion.LookRotation(p+new Vector3(1.65f,.20f,0)-(p+new Vector3(2.1f,2.1f,-.1f))),67,"Documentation/FYP2/DragonBoat/11-feet-inside-canoe.png");
        }
        public static void Inspect()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
            if(EditorSceneManager.GetActiveScene().path!="Assets/Scenes_dst/DragonBoat.unity")EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");
            var rows=Object.FindObjectsOfType<DragonCrewRowing>();var text=new StringBuilder("Rowers: "+rows.Length+"\n");
            foreach(var crew in rows.Take(3))
            {
                var vessel=Vessel(crew);text.AppendLine(vessel.name+" / "+crew.name+" model scale "+crew.transform.lossyScale);
                foreach(string n in new[]{"Hips","Thigh_L","Shin_L","Foot_L","Thigh_R","Shin_R","Foot_R"}){var b=Bone(crew.transform,n);text.AppendLine(n+": local-to-boat="+vessel.InverseTransformPoint(b.position).ToString("F4")+" rotation="+b.rotation.eulerAngles);}
                foreach(string leg in new[]{"L","R"}){var points=FootSurface(crew,leg);text.AppendLine("CPU shoe "+leg+" minY="+points.Min(p=>p.y)+" maxY="+points.Max(p=>p.y)+" X="+points.Min(p=>p.x)+".."+points.Max(p=>p.x)+" Z="+points.Min(p=>p.z)+".."+points.Max(p=>p.z));}
                text.AppendLine("Actual floor="+FloorHeight(vessel,vessel.InverseTransformPoint(Bone(crew.transform,"Hips").position).x+.44f,.34f));
                var hull=vessel.Find("Authored dragon canoe");foreach(var mf in hull.GetComponentsInChildren<MeshFilter>())text.AppendLine("Hull part "+mf.name+" vertices="+mf.sharedMesh.vertexCount);
            }
            File.WriteAllText("Library/FYP2/dragon-footing-inspection.txt",text.ToString());
        }
    }
}
#endif
