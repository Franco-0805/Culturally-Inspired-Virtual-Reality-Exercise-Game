#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static partial class CulturalHubBuilder
    {
        sealed class WoodlandRoute
        {
            public string name;public float width;public Vector3[] controls;public Vector3[] samples;
            public WoodlandRoute(string label,float w,params Vector3[] p){name=label;width=w;controls=p;var dense=new List<Vector3>();for(int i=0;i<p.Length-1;i++)for(int j=0;j<30;j++){float t=j/30f;Vector3 a=p[Mathf.Max(0,i-1)],b=p[i],c=p[i+1],d=p[Mathf.Min(p.Length-1,i+2)];dense.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t));}dense.Add(p.Last());var spaced=new List<Vector3>{dense[0]};float remaining=.24f;for(int i=1;i<dense.Count;i++){Vector3 from=dense[i-1],to=dense[i];float length=Vector3.Distance(from,to);while(length>=remaining){from=Vector3.MoveTowards(from,to,remaining);spaced.Add(from);length=Vector3.Distance(from,to);remaining=.24f;}remaining-=length;}spaced.Add(p.Last());samples=spaced.ToArray();}
        }
        static List<WoodlandRoute> woodlandRoutes;
        static Mesh scanPlank,scanPost;
        static Material scanTimber,scanPosts;
        static FastNoiseLite woodlandNoise;
        static readonly Vector3[] deckCenters={new Vector3(-8,.60f,0),new Vector3(7.6f,.42f,-7.8f),new Vector3(6.8f,.92f,7.3f),ReferencePoint(185,126,1.35f),new Vector3(-7.4f,1.04f,12),new Vector3(-7.4f,.34f,-10.8f),ReferencePoint(147,446,.20f)+Vector3.left*4.2f};
        static readonly Vector2[] deckSizes={new Vector2(9,8),new Vector2(5.8f,4.3f),new Vector2(8.4f,10.8f),new Vector2(11,3.2f),new Vector2(5.6f,5),new Vector2(6,4.4f),new Vector2(2.4f,5.2f)};
        static readonly List<ForestWalkwayClip.Footprint> coveredWalkways=new List<ForestWalkwayClip.Footprint>();
        static Vector3 pondCenter=>ReferencePoint(210,108,1.05f);
        static Vector2 pondRadii=>new Vector2(7.2f,5.2f);
        static void BuildConceptForest(Transform parent,Material lamp)
        {
            ForestDownloadedArt.Prepare();ForestReferenceArt.Prepare();coveredWalkways.Clear();joinedFencePosts.Clear();
            woodlandNoise=new FastNoiseLite(1020);woodlandNoise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);woodlandNoise.SetFrequency(.085f);woodlandNoise.SetFractalType(FastNoiseLite.FractalType.FBm);woodlandNoise.SetFractalOctaves(3);
            woodlandRoutes=new List<WoodlandRoute>{
                new WoodlandRoute("Winding main boardwalk",2.6f,ReferencePoint(147,469,.10f),ReferencePoint(147,441,.16f),ReferencePoint(147,405,.22f),ReferencePoint(147,371,.28f),ReferencePoint(155,331,.38f),ReferencePoint(161,289,.51f),ReferencePoint(160,250,.65f),ReferencePoint(157,213,.82f),ReferencePoint(152,176,1.0f),ReferencePoint(148,143,1.18f),ReferencePoint(150,116,1.35f)),
                new WoodlandRoute("Wau garden approach",2.1f,ReferencePoint(160,250,.65f),new Vector3(-3.2f,.61f,-1.6f),new Vector3(-4.7f,.6f,-2.8f),new Vector3(-6.7f,.6f,-2.8f)),
                new WoodlandRoute("Lantern garden approach",2.1f,ReferencePoint(155,331,.38f),new Vector3(2,.40f,-9),new Vector3(4.3f,.42f,-8.6f),new Vector3(6.1f,.42f,-7.8f),new Vector3(7.6f,.42f,-7.8f)),
                new WoodlandRoute("Tai Chi garden approach",2.1f,ReferencePoint(157,213,.82f),new Vector3(1.9f,.88f,4.3f),new Vector3(4.5f,.92f,4.9f),new Vector3(6.6f,.92f,4.8f)),
                new WoodlandRoute("Dragon boat dock approach",2.2f,ReferencePoint(150,116,1.35f),deckCenters[3]+new Vector3(-2,0,-.3f),deckCenters[3]+new Vector3(1.8f,0,-.3f)),
                new WoodlandRoute("Silat pavilion approach",2.1f,ReferencePoint(152,176,1.0f),new Vector3(-3.7f,1.03f,11.8f),new Vector3(-5.3f,1.04f,11.9f),new Vector3(-7.4f,1.04f,12)),
                new WoodlandRoute("Cultural trails exhibit approach",2.1f,ReferencePoint(147,371,.28f),new Vector3(-4.1f,.33f,-11.7f),new Vector3(-5.9f,.34f,-11.4f),new Vector3(-7.4f,.34f,-11.4f)),
                new WoodlandRoute("Welcome kiosk landing",2.0f,ReferencePoint(147,446,.16f),deckCenters[6]+Vector3.right*2.6f,deckCenters[6]+Vector3.right*.85f)};
            WriteWalkingPlan();
            var soil=Mat("Sculpted moss woodland floor",Tai+"/Boundary/forrest_ground_01_diff_1k.png",Tai+"/Boundary/forrest_ground_01_nor_gl_1k.png",new Color(.76f,.81f,.64f));soil.mainTextureScale=Vector2.one;
            SculptedGround(parent,soil);
            scanTimber=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/PH modular_wooden_pier_planks.mat");scanPosts=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/PH modular_wooden_pier_poles.mat");
            scanTimber.color=new Color(1.6f,1.20f,.76f);scanPosts.color=new Color(.80f,.62f,.42f);EditorUtility.SetDirty(scanTimber);EditorUtility.SetDirty(scanPosts);
            scanPlank=ScanMesh(ForestDownloadedArt.Plank,"Scanned woodland plank",true);scanPost=ScanMesh(ForestDownloadedArt.Post,"Scanned woodland post",false);
            foreach(var route in woodlandRoutes)CurvedBoardwalk(parent,route,lamp);
            for(int i=0;i<deckCenters.Length;i++)Deck(parent,i);
            Boundary(parent);
            var random=new System.Random(1020);int treeIndex=0;
            foreach(int side in new[]{-1,1})for(int layer=0;layer<3;layer++)for(int i=0;i<16;i++)
            {float x=side*(14.7f+layer*6+(float)random.NextDouble()*2),z=-24+i*4+(float)random.NextDouble()*2;Tree(parent,new Vector3(x,GroundY(x,z),z),11+random.Next(7),random.Next(360),treeIndex++);}
            foreach(int side in new[]{-1,1})for(int layer=0;layer<2;layer++)for(int i=0;i<12;i++)
            {float x=-26+i*4.6f,z=(side<0?-26-layer*6:37+layer*6)+(float)random.NextDouble()*2;Tree(parent,new Vector3(x,GroundY(x,z),z),12+random.Next(7),random.Next(360),treeIndex++);}
            foreach(var p in new[]{new Vector2(-6.8f,-13.8f),new Vector2(5.5f,-14),new Vector2(-10.8f,-10.5f),new Vector2(15.4f,-2),new Vector2(-12.8f,5.8f),new Vector2(-12.8f,17),new Vector2(13.4f,16.2f),new Vector2(10.9f,-12),new Vector2(-11.3f,-7),new Vector2(14.0f,6.2f)})Tree(parent,new Vector3(p.x,GroundY(p.x,p.y),p.y),10+random.Next(5),random.Next(360),treeIndex++);
            int added=0;
            for(int attempt=0;attempt<2000&&added<70;attempt++)
            {
                float x=Range(random,-15.5f,15.5f),z=Range(random,-20,35);if(Clearance(x,z)<2||InPond(x,z,1.1f)||InsideBuilding(x,z))continue;
                var p=new Vector3(x,GroundY(x,z)-.02f,z);NewPlant(parent,ForestDownloadedArt.Pines[added%3],"Detailed pine sapling "+added,p,Range(random,1.3f,4.2f),random.Next(360));added++;
            }
            int fernCount=0,sorrelCount=0,bushCount=0;
            for(int attempt=0;attempt<10000&&(fernCount<450||sorrelCount<300||bushCount<85);attempt++)
            {
                float x=Range(random,-14.5f,14.5f),z=Range(random,-20,34);float d=Clearance(x,z);if(d<.36f||InPond(x,z,1.06f)||InsideBuilding(x,z))continue;
                var p=new Vector3(x,GroundY(x,z)-.035f,z);
                if(fernCount<450&&(attempt%3==0||d<1.5f)){NewPlant(parent,ForestDownloadedArt.Ferns[fernCount%4],"Scanned woodland fern "+fernCount,p,Range(random,.25f,.72f),random.Next(360));fernCount++;}
                else if(sorrelCount<300){NewPlant(parent,ForestDownloadedArt.Sorrel[sorrelCount%ForestDownloadedArt.Sorrel.Length],"Scanned ground sorrel "+sorrelCount,p,Range(random,.12f,.25f),random.Next(360));sorrelCount++;}
                else if(bushCount<85&&d>.9f){GroundPlant(parent,p,bushCount%2==0?"Bush_A":"Bush_B",Range(random,.65f,1.25f),random.Next(360));bushCount++;}
            }
            for(int i=0;i<38;i++)
            {
                Vector3 p;int attempts=0;do{float x=Range(random,-14,14),z=Range(random,-18,33);p=new Vector3(x,GroundY(x,z),z);attempts++;}while((Clearance(p.x,p.z)<1.1f||InsideBuilding(p.x,p.z)||InPond(p.x,p.z,1.12f))&&attempts<100);
                if(attempts>=100)continue;Rock(parent,p,Range(random,.55f,1.4f),i*47);
            }
            ReferenceFlowerBeds(parent,random);Pond(parent,lamp);
            foreach(var p in new[]{new Vector3(-5.1f,0,-11.5f),new Vector3(4.9f,0,-11.5f),new Vector3(-4.1f,0,1),new Vector3(5.1f,0,6.5f),new Vector3(-4.1f,0,8.5f)})Rock(parent,new Vector3(p.x,GroundY(p.x,p.z),p.z),1.35f,32);
        }
        static float Range(System.Random r,float a,float b)=>a+(b-a)*(float)r.NextDouble();
        static bool InPond(float x,float z,float expand=1)=>Mathf.Pow((x-pondCenter.x)/(pondRadii.x*expand),2)+Mathf.Pow((z-pondCenter.z)/(pondRadii.y*expand),2)<1;
        static bool InsideBuilding(float x,float z)=>(x<-4.4f&&x>-12.5f&&z>-2.5f&&z<4.5f)||(x>4.7f&&x<10&&z>7&&z<12.5f)||(x<-5.8f&&x>-10.2f&&z>11.3f&&z<14.5f)||(x<-5.5f&&x>-10.4f&&z>-10.3f&&z<-9);
        static float Clearance(float x,float z)
        {
            float d=float.MaxValue;Vector2 p=new Vector2(x,z);
            foreach(var route in woodlandRoutes)for(int i=0;i<route.samples.Length;i+=2){var s=route.samples[i];d=Mathf.Min(d,Vector2.Distance(p,new Vector2(s.x,s.z))-route.width*.5f);}
            for(int i=0;i<deckCenters.Length;i++){var c=deckCenters[i];var h=deckSizes[i]*.5f;float qx=Mathf.Abs(x-c.x)-h.x,qz=Mathf.Abs(z-c.z)-h.y;d=Mathf.Min(d,Mathf.Max(qx,qz));}return d;
        }
        static float GroundY(float x,float z)
        {
            float y=.1f+(z+15)*.027f+(woodlandNoise.GetNoise(x,z)+.25f)*.68f;
            y+=3.1f*Mathf.Exp(-((x+14)*(x+14)+(z-3)*(z-3))*.018f)+2.9f*Mathf.Exp(-((x-15)*(x-15)+(z-10)*(z-10))*.02f);
            y+=2.8f*Mathf.Exp(-((x+1)*(x+1)+(z-40)*(z-40))*.009f);
            for(int i=0;i<deckCenters.Length;i++){var c=deckCenters[i];float dx=Mathf.Max(0,Mathf.Abs(x-c.x)-deckSizes[i].x*.5f),dz=Mathf.Max(0,Mathf.Abs(z-c.z)-deckSizes[i].y*.5f);float t=1-Mathf.SmoothStep(0,1,Mathf.Sqrt(dx*dx+dz*dz)/1.8f);y=Mathf.Lerp(y,c.y-.38f,t);}
            float nearest=100,roadY=0;foreach(var route in woodlandRoutes)for(int i=0;i<route.samples.Length;i+=3){var p=route.samples[i];float d=Vector2.Distance(new Vector2(x,z),new Vector2(p.x,p.z))-route.width*.5f;if(d<nearest){nearest=d;roadY=p.y-.4f;}}
            y=Mathf.Lerp(y,roadY,1-Mathf.SmoothStep(0,1,Mathf.Max(0,nearest-.9f)/1.8f));
            float pond=Mathf.Sqrt(Mathf.Pow((x-pondCenter.x)/pondRadii.x,2)+Mathf.Pow((z-pondCenter.z)/pondRadii.y,2));if(pond<1.25f)y=Mathf.Lerp(.45f,y,Mathf.SmoothStep(0,1,(pond-.86f)/.39f));return y;
        }
        static void SculptedGround(Transform parent,Material material)
        {
            const int n=192;const float size=96;var verts=new Vector3[(n+1)*(n+1)];var uv=new Vector2[verts.Length];var tri=new int[n*n*6];for(int z=0;z<=n;z++)for(int x=0;x<=n;x++){int k=z*(n+1)+x;float px=(x/(float)n-.5f)*size,pz=(z/(float)n-.5f)*size;verts[k]=new Vector3(px,GroundY(px,pz),pz);uv[k]=new Vector2(px/3,pz/3);if(x==n||z==n)continue;int t=(z*n+x)*6;tri[t]=k;tri[t+1]=k+n+1;tri[t+2]=k+1;tri[t+3]=k+1;tri[t+4]=k+n+1;tri[t+5]=k+n+2;}
            var mesh=new Mesh{name="Sculpted continuous woodland ground"};mesh.vertices=verts;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();mesh.RecalculateBounds();var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=SaveMesh(mesh,"Sculpted woodland ground");go.GetComponent<Renderer>().sharedMaterial=material;go.GetComponent<MeshCollider>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;go.isStatic=true;
        }
        static Mesh ScanMesh(string path,string label,bool flat)
        {
            var go=Spawn(path,"Temporary scanned geometry",null);go.transform.position=Vector3.zero;
            var pieces=go.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh).Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=f.transform.localToWorldMatrix}).ToArray();
            var mesh=new Mesh{name=label};mesh.CombineMeshes(pieces,true,true);mesh.RecalculateBounds();
            // Baking a reflected FBX transform must keep imported outward normals and winding consistent.
            var sourceNormals=mesh.normals;var sourceTriangles=mesh.triangles;var sourcePositions=mesh.vertices;float orientation=0;
            if(sourceNormals.Length==sourcePositions.Length)for(int i=0;i<sourceTriangles.Length;i+=3){int indexA=sourceTriangles[i],indexB=sourceTriangles[i+1],indexC=sourceTriangles[i+2];orientation+=Vector3.Dot(Vector3.Cross(sourcePositions[indexB]-sourcePositions[indexA],sourcePositions[indexC]-sourcePositions[indexA]),sourceNormals[indexA]+sourceNormals[indexB]+sourceNormals[indexC]);}
            if(orientation<0){for(int i=0;i<sourceTriangles.Length;i+=3){int swap=sourceTriangles[i+1];sourceTriangles[i+1]=sourceTriangles[i+2];sourceTriangles[i+2]=swap;}mesh.triangles=sourceTriangles;}

            var rotation=flat&&mesh.bounds.size.z>mesh.bounds.size.x?Quaternion.Euler(0,90,0):Quaternion.identity;
            var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=rotation*vertices[i];mesh.vertices=vertices;mesh.RecalculateBounds();
            var b=mesh.bounds;var offset=new Vector3(b.center.x,b.min.y,b.center.z);for(int i=0;i<vertices.Length;i++)vertices[i]-=offset;
            mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();Object.DestroyImmediate(go);return SaveMesh(mesh,label);
        }
        static bool RailClear(WoodlandRoute current,Vector3 at)
        {
            // Keep junctions and attraction landings fully open rather than running a branch rail across the main path.
            foreach(var route in woodlandRoutes)
                if(route!=current)for(int i=0;i<route.samples.Length;i+=2)
                    if(Vector2.Distance(new Vector2(at.x,at.z),new Vector2(route.samples[i].x,route.samples[i].z))<route.width*.5f+.25f)return false;
            for(int i=0;i<deckCenters.Length;i++)if(Mathf.Abs(at.x-deckCenters[i].x)<deckSizes[i].x*.5f+.15f&&Mathf.Abs(at.z-deckCenters[i].z)<deckSizes[i].y*.5f+.15f)return false;
            return true;
        }
        static void CurvedBoardwalk(Transform parent,WoodlandRoute route,Material lamp)
        {
            var p=route.samples;var pieces=new List<CombineInstance>();var source=scanPlank.bounds.size;var vertices=new Vector3[p.Length*2];var triangles=new int[(p.Length-1)*6];
            for(int i=0;i<p.Length;i++)
            {
                Vector3 forward=(p[Mathf.Min(i+1,p.Length-1)]-p[Mathf.Max(0,i-1)]).normalized;Vector3 across=Vector3.Cross(Vector3.up,forward).normalized;var rotation=Quaternion.LookRotation(forward,Vector3.up);
                if(i<p.Length-1)
                {
                    var delta=p[i+1]-p[i];float lead=i==0?.04f:0,trail=i==p.Length-2?.04f:0;
                    var middle=(p[i]+p[i+1])*.5f+delta.normalized*(trail-lead)*.5f;
                    pieces.Add(new CombineInstance{mesh=scanPlank,transform=Matrix4x4.TRS(middle,Quaternion.LookRotation(delta,Vector3.up),new Vector3(route.width/source.x,.08f/Mathf.Max(.01f,source.y),(delta.magnitude+lead+trail+.008f)/source.z))});
                }
                var cap=i==0?-forward*.04f:i==p.Length-1?forward*.04f:Vector3.zero;vertices[i*2]=p[i]+cap-across*route.width*.5f+Vector3.up*.09f;vertices[i*2+1]=p[i]+cap+across*route.width*.5f+Vector3.up*.09f;
                if(i<p.Length-1){int k=i*6,j=i*2;triangles[k]=j;triangles[k+1]=j+2;triangles[k+2]=j+1;triangles[k+3]=j+1;triangles[k+4]=j+2;triangles[k+5]=j+3;}
            }
            // Rail spans and their bearing posts share exactly the same curve nodes, including open ends.
            for(int i=0;i<p.Length-1;i+=6)
            {
                int end=Mathf.Min(i+6,p.Length-1);
                Vector3 Across(int k)=>Vector3.Cross(Vector3.up,(p[Mathf.Min(k+1,p.Length-1)]-p[Mathf.Max(0,k-1)]).normalized).normalized;
                foreach(int side in new[]{-1,1})
                {
                    var a=p[i]+Across(i)*side*(route.width*.5f+.08f);var b=p[end]+Across(end)*side*(route.width*.5f+.08f);
                    if(!RailClear(route,a)||!RailClear(route,b)||!RailClear(route,(a+b)*.5f))continue;
                    FenceSection(parent,a,b,"Boardwalk handrail",.43f,.86f,.075f);
                    if(i%18==0&&side==1)LanternPost(parent,a+Across(i)*side*.12f);
                }
            }
            var mesh=new Mesh{name=route.name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pieces.ToArray(),true,true);mesh.RecalculateBounds();mesh=ForestWalkwayClip.Subtract(mesh,coveredWalkways);var go=new GameObject(route.name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=SaveMesh(mesh,route.name);go.GetComponent<Renderer>().sharedMaterial=scanTimber;
            var collider=new Mesh{name=route.name+" smooth walking surface"};collider.vertices=vertices;collider.triangles=triangles;collider.RecalculateNormals();collider=ForestWalkwayClip.Subtract(collider,coveredWalkways);go.GetComponent<MeshCollider>().sharedMesh=SaveMesh(collider,route.name+" collision");go.isStatic=true;
            for(int i=0;i<p.Length-1;i++)coveredWalkways.Add(new ForestWalkwayClip.Footprint(vertices[i*2],vertices[i*2+1],vertices[i*2+3],vertices[i*2+2]));
        }
        static void Deck(Transform parent,int index)
        {
            Vector3 at=deckCenters[index];var size=deckSizes[index];var pieces=new List<CombineInstance>();var s=scanPlank.bounds.size;int n=Mathf.CeilToInt(size.y/.24f);for(int i=0;i<n;i++)pieces.Add(new CombineInstance{mesh=scanPlank,transform=Matrix4x4.TRS(at+new Vector3(0,0,-size.y*.5f+(i+.5f)*size.y/n),Quaternion.identity,new Vector3(size.x/s.x,.07f/Mathf.Max(.01f,s.y),(size.y/n-.008f)/s.z))});var m=new Mesh{name="Raised attraction terrace "+index,indexFormat=IndexFormat.UInt32};m.CombineMeshes(pieces.ToArray(),true,true);if(index==2)m=ForestWalkwayClip.KeepInside(m,new ForestWalkwayClip.Footprint(DeckOutline(index)));m=ForestWalkwayClip.Subtract(m,coveredWalkways);var go=new GameObject(m.name,typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=SaveMesh(m,m.name);go.GetComponent<Renderer>().sharedMaterial=scanTimber;go.GetComponent<BoxCollider>().center=at+Vector3.up*.04f;go.GetComponent<BoxCollider>().size=new Vector3(size.x,.10f,size.y);go.isStatic=true;
            foreach(int side in new[]{-1,1})for(int i=0;i<3;i++)Post(parent,at+new Vector3(side*(size.x*.5f-.1f),-.45f,-size.y*.4f+i*size.y*.4f),.5f);
            if(index==2)RoundedDeckCollider(go,index);
            if(index==6)Primitive("Welcome platform joining threshold",PrimitiveType.Cube,parent,at+new Vector3(.85f,.10f,0),new Vector3(.50f,.05f,2.04f),scanTimber,true);
            DeckEdgeRails(parent,index);
            coveredWalkways.Add(new ForestWalkwayClip.Footprint(DeckOutline(index)));

        }
        static void Post(Transform parent,Vector3 at,float height){var go=new GameObject("Scanned timber rail post",typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));go.transform.SetParent(parent,false);go.transform.position=at;var s=scanPost.bounds.size;go.transform.localScale=new Vector3(.12f/s.x,height/s.y,.12f/s.z);go.GetComponent<MeshFilter>().sharedMesh=scanPost;go.GetComponent<Renderer>().sharedMaterial=scanPosts;go.GetComponent<BoxCollider>().center=scanPost.bounds.center;go.GetComponent<BoxCollider>().size=scanPost.bounds.size;go.isStatic=true;}
        static void Beam(Transform parent,string name,Vector3 a,Vector3 b,float thickness,Material material){var go=Primitive(name,PrimitiveType.Cube,parent,(a+b)*.5f,new Vector3(thickness,thickness,Vector3.Distance(a,b)+.05f),material);go.transform.rotation=Quaternion.LookRotation(b-a,Vector3.up);go.isStatic=true;}
        static readonly HashSet<Vector3Int> joinedFencePosts=new HashSet<Vector3Int>();
        static void FenceSection(Transform parent,Vector3 a,Vector3 b,string label,float lower,float upper,float thickness)
        {
            foreach(var point in new[]{a,b})
            {
                var key=Vector3Int.RoundToInt(point*1000);
                if(joinedFencePosts.Add(key)){Post(parent,point-Vector3.up*.025f,1.075f);parent.GetChild(parent.childCount-1).name="Joined fence bearing post";}
            }
            SolidRail(parent,a,b);foreach(float height in new[]{lower,upper})Beam(parent,label,a+Vector3.up*height,b+Vector3.up*height,thickness,scanPosts);
        }
        static void LanternPost(Transform parent,Vector3 at)
        {
            Post(parent,at,.48f);var go=Spawn(ForestDownloadedArt.Lantern,"Scanned warm wooden lantern",parent);ForestDownloadedArt.Assign(go);Place(go,at+Vector3.up*.48f,.52f,0);go.isStatic=true;LightAt(parent,at+Vector3.up*.73f,.9f,2.6f);
        }
        static void NewPlant(Transform parent,string asset,string name,Vector3 at,float height,float yaw){var go=Spawn(asset,name,parent);ForestDownloadedArt.Assign(go);Place(go,at,height,yaw);foreach(var renderer in go.GetComponentsInChildren<Renderer>()){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;}go.isStatic=true;}
        static void Rock(Transform parent,Vector3 at,float height,float yaw)
        {
            // The source FBX is a sheet of six separate rocks, not a single boulder.
            var go=Spawn(Tai+"/Rocks/MossRocks.fbx","Individual mossy woodland boulder",parent);
            PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);var parts=go.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh).ToArray();
            int pick=Mathf.Abs(Mathf.RoundToInt(yaw/47))%parts.Length;
            for(int i=0;i<parts.Length;i++)if(i!=pick)Object.DestroyImmediate(parts[i].gameObject);
            foreach(var renderer in go.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Materials/Moss stone.mat");
            Place(go,at,height,yaw);var bounds=Bounds(go);float diameter=Mathf.Max(bounds.size.x,bounds.size.z);
            if(diameter>1.65f){go.transform.localScale*=1.65f/diameter;bounds=Bounds(go);go.transform.position+=at-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);}
            go.isStatic=true;
        }
        static void Boundary(Transform parent)
        {
            foreach(int side in new[]{-1,1})
            {
                var barrier=new GameObject("Solid side boundary",typeof(BoxCollider));barrier.transform.SetParent(parent,false);barrier.transform.position=new Vector3(side*16,2,7);barrier.GetComponent<BoxCollider>().size=new Vector3(.3f,9,58);
                for(int i=0;i<28;i++){float z=-21+i*2;var a=new Vector3(side*15.8f,GroundY(side*15.8f,z),z);var b=new Vector3(side*15.8f,GroundY(side*15.8f,z+2),z+2);FenceSection(parent,a,b,"Woodland outer fence",.45f,.9f,.09f);}
            }
            foreach(float z in new[]{-21.5f,35.5f}){var barrier=new GameObject("Solid end boundary",typeof(BoxCollider));barrier.transform.SetParent(parent,false);barrier.transform.position=new Vector3(0,2,z);barrier.GetComponent<BoxCollider>().size=new Vector3(32,9,.3f);}
        }
        static void Pond(Transform parent,Material lamp)
        {
            var go=new GameObject("Natural dragon boat pond",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);const int n=80;var vertices=new Vector3[n+1];var uv=new Vector2[n+1];var tri=new int[n*3];vertices[0]=pondCenter;uv[0]=new Vector2(.5f,.5f);
            for(int i=0;i<n;i++){float a=i*Mathf.PI*2/n;float irregular=1+.035f*Mathf.Sin(a*5)+.025f*Mathf.Cos(a*9);vertices[i+1]=pondCenter+new Vector3(Mathf.Cos(a)*pondRadii.x*irregular,0,Mathf.Sin(a)*pondRadii.y*irregular);uv[i+1]=new Vector2((Mathf.Cos(a)+1)*.5f,(Mathf.Sin(a)+1)*.5f);tri[i*3]=0;tri[i*3+1]=(i+1)%n+1;tri[i*3+2]=i+1;}
            var mesh=new Mesh{name="Forest pond surface"};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();go.GetComponent<MeshFilter>().sharedMesh=SaveMesh(mesh,mesh.name);go.GetComponent<Renderer>().sharedMaterial=water;
            for(int i=0;i<30;i++){float a=i*Mathf.PI*2/30;var at=pondCenter+new Vector3(Mathf.Cos(a)*pondRadii.x,0,Mathf.Sin(a)*pondRadii.y);if(at.z<pondCenter.z-3.5f)continue;at.y=GroundY(at.x,at.z)-.18f;Rock(parent,at,.75f+(i%3)*.22f,i*63);}
            for(int i=0;i<n;i++)
            {
                var a=vertices[i+1];var b=vertices[(i+1)%n+1];
                if(a.z<pondCenter.z-3.5f&&b.z<pondCenter.z-3.5f)continue;
                var barrier=new GameObject("Pond edge safety",typeof(BoxCollider));barrier.transform.SetParent(parent,false);barrier.transform.position=(a+b)*.5f+Vector3.up*.55f;barrier.transform.rotation=Quaternion.LookRotation(b-a);barrier.GetComponent<BoxCollider>().size=new Vector3(.25f,2.6f,Vector3.Distance(a,b)+.15f);
            }
        }
    }
}
#endif
