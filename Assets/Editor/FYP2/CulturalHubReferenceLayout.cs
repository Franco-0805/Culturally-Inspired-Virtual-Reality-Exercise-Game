#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using FYP2.Hub;
using FYP2.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FYP2.Editor
{
    public static partial class CulturalHubBuilder
    {
        internal static Vector3 ReferenceViewPosition=>new Vector3(0,28,-32);
        internal static Quaternion ReferenceViewRotation=>Quaternion.LookRotation(new Vector3(0,0,1)-ReferenceViewPosition);
        internal static Vector3 ReferencePoint(float u,float v,float height)
        {
            float tangent=Mathf.Tan(26*Mathf.Deg2Rad);
            var direction=ReferenceViewRotation*new Vector3((u/334f-.5f)*2*(334f/484)*tangent,(.5f-v/484)*2*tangent,1);
            return ReferenceViewPosition+direction*((height-ReferenceViewPosition.y)/direction.y);
        }
        [Serializable]internal sealed class RoutePlan {public string name;public float width;public Vector3[] points;}
        [Serializable]internal sealed class WalkingPlan {public RoutePlan[] routes;}
        static void WriteWalkingPlan()
        {
            File.WriteAllText("Documentation/FYP2/CulturalHub/walking-plan.json",JsonUtility.ToJson(new WalkingPlan{routes=woodlandRoutes.Select(r=>new RoutePlan{name=r.name,width=r.width,points=r.samples}).ToArray()},true));
        }
        static void SolidRail(Transform parent,Vector3 a,Vector3 b)
        {
            var go=new GameObject("Solid timber railing volume",typeof(BoxCollider));go.transform.SetParent(parent,false);
            go.transform.position=(a+b)*.5f+Vector3.up*.61f;go.transform.rotation=Quaternion.LookRotation(b-a,Vector3.up);
            go.GetComponent<BoxCollider>().size=new Vector3(.16f,1.22f,Vector3.Distance(a,b)+.035f);go.isStatic=true;
        }
        static Vector3[] DeckOutline(int index)
        {
            var center=deckCenters[index];var half=deckSizes[index]*.5f;
            if(index==2)return Enumerable.Range(0,48).Select(i=>center+new Vector3(Mathf.Cos(i*Mathf.PI/24)*half.x,0,Mathf.Sin(i*Mathf.PI/24)*half.y)).ToArray();
            return new[]{center+new Vector3(-half.x,0,-half.y),center+new Vector3(half.x,0,-half.y),center+new Vector3(half.x,0,half.y),center+new Vector3(-half.x,0,half.y)};
        }
        static void RoundedDeckCollider(GameObject go,int index)
        {
            Object.DestroyImmediate(go.GetComponent<BoxCollider>());var edge=DeckOutline(index);var vertices=new Vector3[edge.Length+1];vertices[0]=deckCenters[index]+Vector3.up*.09f;var triangles=new int[edge.Length*3];
            for(int i=0;i<edge.Length;i++){vertices[i+1]=edge[i]+Vector3.up*.09f;triangles[i*3]=0;triangles[i*3+1]=(i+1)%edge.Length+1;triangles[i*3+2]=i+1;}
            var mesh=new Mesh{name="Curved Tai Chi terrace walking surface"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh=ForestWalkwayClip.Subtract(mesh,coveredWalkways);go.AddComponent<MeshCollider>().sharedMesh=SaveMesh(mesh,mesh.name);
        }
        static void DeckEdgeRails(Transform parent,int index)
        {
            var center=deckCenters[index];var half=deckSizes[index]*.5f;
            var corners=DeckOutline(index);
            for(int edge=0;edge<corners.Length;edge++)
            {
                var a=corners[edge];var b=corners[(edge+1)%corners.Length];int count=Mathf.CeilToInt(Vector3.Distance(a,b)/1.1f);
                for(int i=0;i<count;i++)
                {
                    var p=Vector3.Lerp(a,b,i/(float)count);var q=Vector3.Lerp(a,b,(i+1f)/count);var mid=(p+q)*.5f;
                    bool opening=woodlandRoutes.Any(r=>r.samples.Any(s=>Vector2.Distance(new Vector2(mid.x,mid.z),new Vector2(s.x,s.z))<r.width*.5f+.6f));
                    if(opening||index==6)continue;
                    FenceSection(parent,p,q,"Terrace edge timber rail",.43f,.91f,.075f);
                }
            }
        }
        static void ReferenceFlowerBeds(Transform parent,System.Random random)
        {
            for(int i=0,attempt=0;i<120&&attempt<6000;attempt++,i++)
            {
                float x=Range(random,-13.5f,13.5f),z=Range(random,-18,28);float distance=Clearance(x,z);
                if(distance<.5f||distance>2.6f||InsideBuilding(x,z)||InPond(x,z,1.08f)){i--;continue;}
                var flower=Spawn(ForestReferenceArt.Flowers[Mathf.Abs(i)%ForestReferenceArt.Flowers.Length],"Reference garden yellow flowers",parent);ForestReferenceArt.Assign(flower);Place(flower,new Vector3(x,GroundY(x,z)-.02f,z),Range(random,.18f,.35f),random.Next(360));
                foreach(var renderer in flower.GetComponentsInChildren<Renderer>())renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach(var at in new[]{new Vector3(-10.6f,.69f,-2.8f),new Vector3(8.9f,1.01f,3),new Vector3(-9.4f,1.13f,13.6f),new Vector3(-6.5f,.43f,-9.3f)})
            {
                var box=Spawn(ForestReferenceArt.Planter,"Scanned cultural garden planter",parent);ForestReferenceArt.Assign(box);Place(box,at,.38f,0);
                for(int i=0;i<3;i++){var flower=Spawn(ForestReferenceArt.Flowers[i],"Planter flowers",parent);ForestReferenceArt.Assign(flower);Place(flower,at+new Vector3((i-1)*.3f,.3f,0),.28f,i*37);}
            }
        }
        static Transform LocalFrame(Transform parent,string name,Vector3 at,float yaw)
        {var go=new GameObject(name).transform;go.SetParent(parent,false);go.position=at;go.rotation=Quaternion.Euler(0,yaw,0);return go;}
        static void FramedTimber(Transform frame,Vector3 a,Vector3 b,float thickness=.16f)
        {
            var go=new GameObject("Scanned structural timber",typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));go.transform.SetParent(frame,false);var direction=b-a;go.transform.localPosition=a-direction.normalized*.025f;
            go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,direction.normalized);var size=scanPost.bounds.size;
            go.transform.localScale=new Vector3(thickness/size.x,(direction.magnitude+.05f)/size.y,thickness/size.z);go.GetComponent<MeshFilter>().sharedMesh=scanPost;go.GetComponent<MeshRenderer>().sharedMaterial=scanPosts;go.GetComponent<BoxCollider>().center=scanPost.bounds.center;go.GetComponent<BoxCollider>().size=size;go.isStatic=true;
        }
        static Mesh canonicalRoof;
        static Transform CarvedRoof(Transform parent,Vector3 at,float width,float depth,float height,float yaw)
        {
            // Imported FBX roots may rotate axes. Bake their matrices before applying non-uniform dimensions.
            if(!canonicalRoof)canonicalRoof=ScanMesh(ForestReferenceArt.Roof,"Canonical carved Malay canopy",false);
            var go=new GameObject("Malay carved timber canopy",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);
            var size=canonicalRoof.bounds.size;go.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));go.transform.localScale=new Vector3(width/size.x,height/size.y,depth/size.z);
            go.GetComponent<MeshFilter>().sharedMesh=canonicalRoof;
            var roofing=Mat("Reference wooden roof shingles",Lantern+"/Surfaces/wood_planks_diff_1k.png",Lantern+"/Surfaces/wood_planks_nor_gl_1k.png",new Color(.78f,.53f,.29f));roofing.shader=Shader.Find("FYP2/Forest Foliage");roofing.SetFloat("_Cutoff",.01f);EditorUtility.SetDirty(roofing);go.GetComponent<MeshRenderer>().sharedMaterial=roofing;return go.transform;
        }
        // Contact is measured on the actual roof triangles, rather than its lowest bounding-box edge.
        internal static float RoofUnderside(Transform frame,Transform roof,float x,float z)
        {
            var mesh=roof.GetComponent<MeshFilter>().sharedMesh;var point=roof.InverseTransformPoint(frame.TransformPoint(new Vector3(x,0,z)));
            var vertices=mesh.vertices;var triangles=mesh.triangles;float lowest=float.PositiveInfinity;
            for(int i=0;i<triangles.Length;i+=3)
            {
                var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];
                float denominator=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);if(Mathf.Abs(denominator)<.0000001f)continue;
                float u=((b.z-c.z)*(point.x-c.x)+(c.x-b.x)*(point.z-c.z))/denominator;
                float v=((c.z-a.z)*(point.x-c.x)+(a.x-c.x)*(point.z-c.z))/denominator;
                if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                lowest=Mathf.Min(lowest,u*a.y+v*b.y+(1-u-v)*c.y);
            }
            if(float.IsInfinity(lowest))throw new InvalidOperationException("No roof above timber at "+frame.name+" "+x+", "+z);
            return frame.InverseTransformPoint(roof.TransformPoint(new Vector3(point.x,lowest,point.z))).y;
        }
        static void RoofColumn(Transform frame,Transform roof,float x,float z,float thickness)
        {
            FramedTimber(frame,new Vector3(x,0,z),new Vector3(x,RoofUnderside(frame,roof,x,z)+.025f,z),thickness);
            frame.GetChild(frame.childCount-1).name="Roof bearing column";
        }
        static void RoofTruss(Transform frame,Transform roof,float x,float front,float rear)
        {
            float middle=(front+rear)*.5f;var a=new Vector3(x,RoofUnderside(frame,roof,x,front)-.045f,front);
            var b=new Vector3(x,RoofUnderside(frame,roof,x,middle)-.045f,middle);var c=new Vector3(x,RoofUnderside(frame,roof,x,rear)-.045f,rear);
            FramedTimber(frame,a,b,.15f);FramedTimber(frame,b,c,.15f);
            float tie=Mathf.Min(a.y,c.y);FramedTimber(frame,new Vector3(x,tie,front),new Vector3(x,tie,rear),.16f);
            if(b.y-tie>.12f)FramedTimber(frame,new Vector3(x,tie,middle),b,.13f);
        }
        static void WauOpenPavilion(Transform parent)
        {
            var root=LocalFrame(parent,"Wau open Malay timber pavilion",new Vector3(-8,.69f,0),-25);
            var roof=CarvedRoof(root,root.TransformPoint(new Vector3(0,2.8f,0)),8.8f,6.6f,1.65f,-25);
            foreach(float x in new[]{-3.5f,-1.75f,1.75f,3.5f})
            {
                foreach(float z in new[]{-2.5f,2.5f})
                {
                    RoofColumn(root,roof,x,z,.19f);float top=RoofUnderside(root,roof,x,z)-.05f;
                    FramedTimber(root,new Vector3(x,top-.68f,z),new Vector3(x+Mathf.Sign(-x)*.55f,top,z),.10f);
                }
                RoofTruss(root,roof,x,-2.5f,2.5f);
            }
            foreach(float z in new[]{-2.5f,2.5f})
            {
                float top=RoofUnderside(root,roof,0,z)-.05f;FramedTimber(root,new Vector3(-3.8f,top,z),new Vector3(3.8f,top,z),.21f);
            }
            foreach(float x in new[]{-3.5f,3.5f})
            {
                FramedTimber(root,new Vector3(x,.90f,-1.2f),new Vector3(x,.90f,2.5f),.10f);
                foreach(float z in new[]{-1.2f,0,1.2f,2.5f})FramedTimber(root,new Vector3(x,.05f,z),new Vector3(x,.90f,z),.075f);
            }
            FramedTimber(root,new Vector3(-3.5f,.25f,2.5f),new Vector3(3.5f,.25f,2.5f),.10f);
            for(int i=0;i<14;i++){float x=-3.4f+i*.52f;FramedTimber(root,new Vector3(x,.25f,2.5f),new Vector3(x,RoofUnderside(root,roof,x,2.5f)-.05f,2.5f),.065f);}
            WauDisplay(parent,root.TransformPoint(new Vector3(-2.8f,1.4f,-2.8f)));
        }
        static void CulturalExhibit(Transform parent)
        {
            var root=LocalFrame(parent,"Cultural Free Roaming preview exhibit",new Vector3(-7.4f,.43f,-10.0f),-20);
            var roof=CarvedRoof(root,root.TransformPoint(new Vector3(0,2.7f,0)),5.9f,1.9f,.72f,-20);
            foreach(float x in new[]{-2.5f,0,2.5f}){RoofColumn(root,roof,x,0,.20f);RoofTruss(root,roof,x,-.7f,.7f);}
            float ridge=RoofUnderside(root,roof,0,0)-.05f;
            FramedTimber(root,new Vector3(-2.7f,ridge,0),new Vector3(2.7f,ridge,0),.22f);
            FramedTimber(root,new Vector3(-2.5f,.38f,0),new Vector3(2.5f,.38f,0),.12f);
            FramedTimber(root,new Vector3(-2.5f,2.58f,0),new Vector3(2.5f,2.58f,0),.12f);
            foreach(int side in new[]{-1,1})
            {
                var at=root.TransformPoint(new Vector3(side*1.25f,1.47f,-.10f));var canvas=Board("Cultural trails preview plaque",at,root.rotation,new Vector2(760,850),.0026f);
                GardenUI.Text("Culture",canvas.transform,side<0?"CHINESE HERITAGE\n中华文化":"MALAY HERITAGE\n马来文化",new Vector2(0,300),new Vector2(700,150),41,font,GardenUI.Gold);
                GardenUI.Text("Activities",canvas.transform,side<0?"Temple customs\nFood traditions\nCultural activities\n\n寺庙礼俗 · 饮食文化\n文化活动":"Community traditions\nFood customs\nCoastal activities\n\n社区习俗 · 饮食文化\n海滨活动",new Vector2(0,30),new Vector2(680,370),33,font,GardenUI.Paper);
                GardenUI.Text("Availability",canvas.transform,"CULTURAL FREE ROAMING\nPREVIEW · NOT CONNECTED\n文化漫游展示 · 场景待接入",new Vector2(0,-285),new Vector2(700,170),29,font,GardenUI.Muted);
            }
        }
        static void SilatExhibit(Transform parent)
        {
            var root=LocalFrame(parent,"Silat training pavilion exhibit",new Vector3(-7.4f,1.13f,12.6f),-25);
            var roof=CarvedRoof(root,root.TransformPoint(new Vector3(0,2.6f,.15f)),5.3f,3.7f,1.0f,-25);
            foreach(float x in new[]{-2.1f,2.1f}){foreach(float z in new[]{-.9f,1.2f})RoofColumn(root,roof,x,z,.19f);RoofTruss(root,roof,x,-.9f,1.2f);}
            foreach(float z in new[]{-.9f,1.2f}){float top=RoofUnderside(root,roof,0,z)-.05f;FramedTimber(root,new Vector3(-2.1f,top,z),new Vector3(2.1f,top,z),.20f);}
            var sign=Board("Silat cultural plaque",root.TransformPoint(new Vector3(0,1.6f,.8f)),root.rotation,new Vector2(1100,850),.0027f);
            GardenUI.Text("Silat title",sign.transform,"SILAT\n马来武术",new Vector2(0,260),new Vector2(1000,180),64,font,GardenUI.Gold);
            GardenUI.Text("Silat content",sign.transform,"MEET THE COACH\nWATCH · MIMIC · PRACTISE\n\n观察教练 · 模仿动作 · 练习姿势\n\nPLAYABLE PROTOTYPE / 现有原型",new Vector2(0,-60),new Vector2(1000,410),38,font,GardenUI.Paper);
        }
        static void ReferenceWelcome(Transform parent,CulturalHubController hub)
        {
            var spawn=ReferencePoint(147,446,.24f);var baseAt=deckCenters[6];
            var facing=Quaternion.Euler(0,-90,0);
            var root=LocalFrame(parent,"Reference Welcome display facing spawn",baseAt,facing.eulerAngles.y);
            var roof=CarvedRoof(root,root.TransformPoint(Vector3.up*2.6f),4.6f,1.6f,.65f,facing.eulerAngles.y);
            foreach(float x in new[]{-1.85f,1.85f}){RoofColumn(root,roof,x,0,.20f);RoofTruss(root,roof,x,-.57f,.57f);}
            float ridge=RoofUnderside(root,roof,0,0)-.05f;
            foreach(float y in new[]{.32f,2.28f,ridge})FramedTimber(root,new Vector3(-1.85f,y,.04f),new Vector3(1.85f,y,.04f),.14f);
            var at=root.TransformPoint(new Vector3(0,1.30f,-.13f));var board=Board("Welcome desk",at,facing,new Vector2(1250,1050),.0018f);
            var backing=Primitive("Solid Welcome display backing",PrimitiveType.Cube,parent,at+facing*Vector3.forward*.12f,new Vector3(2.35f,1.95f,.1f),timber,true);backing.transform.rotation=facing;
            GardenUI.Text("Welcome title",board.transform,"WELCOME",new Vector2(0,340),new Vector2(1160,145),94,font,GardenUI.Paper);
            hub.playerText=GardenUI.Text("Current player",board.transform,"",new Vector2(0,100),new Vector2(1140,240),38,font,GardenUI.Paper);
            UnityEventTools.AddPersistentListener(GardenUI.Button("Select player",board.transform,"SELECT PLAYER / 选择玩家",new Vector2(0,-180),new Vector2(1120,135),font,true).onClick,hub.ShowProfiles);hub.welcomeAnchor=board.transform;
            UnityEventTools.AddPersistentListener(GardenUI.Button("History",board.transform,"HISTORY / 成绩",new Vector2(-285,-360),new Vector2(540,115),font).onClick,hub.ShowHistory);
            UnityEventTools.AddPersistentListener(GardenUI.Button("Settings",board.transform,"SETTINGS / 设置",new Vector2(285,-360),new Vector2(540,115),font).onClick,hub.ShowSettings);
            hub.entranceSpawn.position=spawn;hub.entranceSpawn.rotation=Quaternion.identity;
            var guide=Board("Park route guide",new Vector3(3.2f,1.75f,-14.4f),Quaternion.Euler(0,-20,0),new Vector2(1000,1050),.0013f);
            hub.guideText=GardenUI.Text("Guidance",guide.transform,"",Vector2.zero,new Vector2(920,950),36,font,GardenUI.Paper);
            DirectionSign(parent,new Vector3(.593f,.45f,-8.038f),"DRAGON BOAT  ↑\n龙舟竞渡","TAI CHI · LANTERN  →\n太极 · 灯谜","WAU · SILAT  ←\n风筝 · 马来武术");
        }
        static void BuildReferenceLandmarks(Transform parent,CulturalHubController hub)
        {
            WauOpenPavilion(parent);
            var gate=Spawn(Lantern+"/Props/GardenGate.fbx","Reference lantern gateway",parent);PropMaterials(gate);Place(gate,new Vector3(7.6f,.51f,-7.3f),3.7f,30);LanternDisplay(parent,new Vector3(7.8f,.51f,-7.95f));
            var pavilion=Spawn(Tai+"/Pavilion/ChinesePavilion.fbx","Reference Tai Chi octagonal pavilion",parent);AssignByName(pavilion,Tai+"/Materials","Pavilion ");Place(pavilion,new Vector3(7.0f,1.01f,8.7f),5.5f,25);Taiji(parent,ReferencePoint(238,212,1.012f));
            var boat=Spawn("Assets/FYP2/DragonBoat/Art/FestivalDragonBoat.fbx","Reference dragon boat pond landmark",parent);
            foreach(var renderer in boat.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/DragonBoat/Materials/"+(m.name.Contains("Vermilion")?"Vermilion lacquer":m.name.Contains("Cedar")?"Cedar wood":m.name.Contains("Brass")?"Aged brass":m.name.Contains("Ivory")?"Ivory drum hide":"Onyx")+".mat")).ToArray();
            Place(boat,ReferencePoint(212,105,1.05f),1.4f,0);
            SilatExhibit(parent);CulturalExhibit(parent);ReferenceWelcome(parent,hub);
            void Landing(string id,Vector3 approach,Vector3 returning,float yaw)
            {var portal=hub.portals.Single(p=>p.gameId==id);portal.approach.position=approach;portal.returnSpawn.position=returning;portal.returnSpawn.rotation=Quaternion.Euler(0,yaw,0);}
            Landing("wau_flying",new Vector3(-5.2f,.6f,-3),new Vector3(-4.5f,.72f,-2.8f),-65);
            Landing("lantern_riddle",new Vector3(5.9f,.42f,-7.9f),new Vector3(5.4f,.54f,-8.3f),35);
            Landing("tai_chi",new Vector3(4.7f,.92f,4.7f),new Vector3(3.4f,1.04f,4.9f),40);
            Landing("dragonboat",deckCenters[3]+new Vector3(-1.4f,0,-.3f),deckCenters[3]+new Vector3(-3.1f,.12f,-.5f),35);
            Landing("silat",new Vector3(-5.0f,1.04f,11.9f),new Vector3(-3.9f,1.16f,11.7f),-60);
        }
    }
}
#endif
