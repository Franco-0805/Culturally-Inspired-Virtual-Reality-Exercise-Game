#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Hub;
using FYP2.Shared;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Object=UnityEngine.Object;

namespace FYP2.Editor
{
    public static partial class CulturalHubBuilder
    {
        public const string ScenePath="Assets/Scenes_dst/Main Menu Scence.unity";
        const string Root="Assets/FYP2/Hub";
        const string Tai="Assets/FYP2/TaiChi/Art";
        const string Lantern="Assets/FYP2/LanternGarden/Art";
        static Material stone,timber,dark,gold,leaf,water,red;
        static TMP_FontAsset font;
        [MenuItem("Tools/FYP2/Build Approved Cultural Park")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before applying the approved hub.");
            if(!File.Exists("Documentation/FYP2/BeforeCulturalHub-20261019/Assets/Scenes_dst/Main Menu Scence.unity"))throw new InvalidOperationException("Back up the original main scene before building the approved replacement.");
            var active=EditorSceneManager.GetActiveScene();if(active.isDirty)EditorSceneManager.SaveScene(active);
            Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Prefabs");Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory("Documentation/FYP2/CulturalHub");AssetDatabase.Refresh();
            string keyboardPath=Root+"/Prefabs/Original virtual keyboard.prefab";
            if(!File.Exists(keyboardPath))
            {
                EditorSceneManager.OpenScene(Root+"/Development/KeyboardOnly.unity");
                var original=Object.FindObjectOfType<VirtualKeyboard>(true);if(!original)throw new InvalidOperationException("The preserved virtual keyboard is missing.");
                PrefabUtility.SaveAsPrefabAsset(original.gameObject,keyboardPath);
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/FYP2/Shared/Fonts/NotoSansCJKsc SDF.asset");
            stone=Mat("Warm courtyard stone",Tai+"/Ground/slate_floor_02_diff_1k.png",Tai+"/Ground/slate_floor_02_nor_gl_1k.png",new Color(.77f,.75f,.68f));stone.mainTextureScale=new Vector2(12,15);
            timber=Mat("Weathered cedar",Lantern+"/Surfaces/wood_planks_diff_1k.png",Lantern+"/Surfaces/wood_planks_nor_gl_1k.png",new Color(.52f,.36f,.24f));
            dark=Mat("Dark stone","","",new Color(.07f,.11f,.12f));gold=Mat("Warm brass","","",new Color(.66f,.46f,.20f));gold.SetFloat("_Metallic",.55f);
            leaf=Mat("Garden green","","",new Color(.15f,.26f,.18f));water=Mat("Still reflecting water","","",new Color(.12f,.28f,.30f));water.SetFloat("_Glossiness",.85f);
            red=Mat("Festival red","","",new Color(.55f,.12f,.07f));
            var lamp=Mat("Route lamp glow","","",new Color(1,.72f,.33f));lamp.EnableKeyword("_EMISSION");lamp.SetColor("_EmissionColor",new Color(1,.60f,.20f)*1.5f);
            var environment=new GameObject("Forest Cultural Park - sculpted woodland terraces").transform;
            ForestEnvironment(environment, lamp);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=50;RenderSettings.fogEndDistance=120;RenderSettings.fogColor=new Color(.62f,.65f,.51f);
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.62f,.70f,.78f);RenderSettings.ambientEquatorColor=new Color(.50f,.52f,.37f);RenderSettings.ambientGroundColor=new Color(.30f,.29f,.20f);
            var sky=Mat("Golden hour sky","","",Color.white,"Skybox/Procedural");sky.SetFloat("_Exposure",1.1f);sky.SetFloat("_AtmosphereThickness",1.05f);sky.SetColor("_SkyTint",new Color(.53f,.58f,.62f));RenderSettings.skybox=sky;
            var sun=new GameObject("Forest afternoon sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.65f;sun.color=new Color(1,.84f,.60f);sun.shadows=LightShadows.Soft;sun.shadowStrength=.88f;sun.shadowResolution=LightShadowResolution.High;sun.transform.rotation=Quaternion.Euler(24,-135,0);RenderSettings.sun=sun;
            var setup=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/2.6.5/Starter Assets/Prefabs/XR Interaction Setup.prefab"));setup.name="Cultural Park native XR setup";
            foreach(var v in setup.GetComponentsInChildren<TunnelingVignetteController>(true)){v.enabled=false;v.gameObject.SetActive(false);}
            var origin=setup.GetComponentInChildren<XROrigin>();origin.transform.position=new Vector3(0,.16f,-15.7f);origin.CameraYOffset=1.65f;origin.CameraFloorOffsetObject.transform.localPosition=Vector3.up*1.65f;origin.Camera.transform.localPosition=Vector3.zero;origin.Camera.nearClipPlane=.05f;origin.Camera.farClipPlane=135;
            var root=new GameObject("Cultural Park session");var hub=root.AddComponent<CulturalHubController>();hub.rig=origin.transform;hub.head=origin.Camera.transform;hub.font=font;var entrance=new GameObject("Park entrance spawn").transform;entrance.SetParent(root.transform,false);entrance.position=new Vector3(0,.16f,-15.7f);hub.entranceSpawn=entrance;
            var keyboard=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(keyboardPath));keyboard.name="VR virtual keyboard";hub.keyboard=keyboard.GetComponent<VirtualKeyboard>();
            foreach(var text in keyboard.GetComponentsInChildren<TMP_Text>(true)){text.font=font;text.fontSize=Mathf.Max(24,text.fontSize);}
            keyboard.SetActive(false);
            hub.portals=new[]{
                Portal(hub,environment,"lantern_riddle","LanternRiddles",new Vector3(7.6f,.42f,-7.8f),"Lantern Riddles","灯谜庭院","Explore a lantern courtyard and solve three rounds of riddles.","漫步灯会庭院，完成三轮灯谜。","3–5 min"),
                Portal(hub,environment,"tai_chi","TaiChiPractice",new Vector3(6.8f,.92f,5.7f),"Tai Chi Practice","太极庭院","Follow six Tai Chi drills. Enable the PC webcam to measure your footwork.","跟随六段太极动作，可开启电脑摄像头测量步法。","3 min"),
                Portal(hub,environment,"dragonboat","DragonBoat",deckCenters[3]+new Vector3(.3f,0,0),"Dragon Boat","龙舟竞渡","Choose rowing or drumming. Race six boats and unlock five rivers.","选择划桨或击鼓，与六艘龙舟竞渡，逐站解锁五条河流。","1–3 min / race"),
                Portal(hub,environment,"wau_flying","Wau Flying Scence",new Vector3(-7f,.6f,-3.2f),"Wau Flying","马来风筝","Meet the Wau guide and fly through targets in a timed round.","认识马来风筝，在限时挑战中飞过目标。","1–2 min"),
                Portal(hub,environment,"silat","Silat scene",new Vector3(-7.4f,1.04f,12),"Silat Training","马来武术","Meet the coach and practise the existing Silat prototype. This entrance does not add new Silat gameplay.","进入现有 Silat 原型，观察教练并模仿动作。本轮仅接入入口。","Prototype")};
            BuildReferenceLandmarks(environment,hub);UpgradeHeadsetPark(environment,hub);origin.transform.SetPositionAndRotation(hub.entranceSpawn.position,hub.entranceSpawn.rotation);
            foreach(var renderer in environment.GetComponentsInChildren<Renderer>(true))renderer.gameObject.isStatic=true;
            foreach(var sceneRoot in scene.GetRootGameObjects())foreach(var component in sceneRoot.GetComponentsInChildren<Component>(true))if(component&&PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
            const string silatScene="Assets/Scenes_dst/Silat scene.unity";var buildScenes=EditorBuildSettings.scenes.ToList();
            if(!buildScenes.Any(item=>item.path==silatScene))buildScenes.Add(new EditorBuildSettingsScene(silatScene,true));else buildScenes.Single(item=>item.path==silatScene).enabled=true;
            EditorBuildSettings.scenes=buildScenes.ToArray();
            RegisterRoamingScene();
            var deps=AssetDatabase.GetDependencies(ScenePath,true).Where(File.Exists).ToArray();double bytes=deps.Sum(p=>(double)new FileInfo(p).Length);
            File.WriteAllText("Documentation/FYP2/CulturalHub/setup.txt","Approved compact Cultural Park created "+DateTime.Now.ToString("s")+"\n32 x 57 m bounded forest park with a reference layout, forward-facing Welcome sign, Wau pavilion, clipped boardwalks and solid rails.\nThe XR rig and virtual keyboard support six entrances, including Silat and the Malay Cultural Free Roaming experience.\nLocal player profiles and results use SQLite.\nReferenced source files: "+deps.Length+"; total source MiB: "+(bytes/1048576).ToString("0.0")+".\nOriginal scene and scripts: Documentation/FYP2/BeforeCulturalHub-20261019.\n");
        }
        static void ForestEnvironment(Transform parent,Material lamp){BuildConceptForest(parent,lamp);}
        static void GroundPlant(Transform parent,Vector3 at,string variant,float height,float yaw)
        {
            var go=Spawn("Assets/TerrainSampleAssets/Prefabs/"+variant+".prefab","Forest understory "+variant,parent);
            foreach(var r in go.GetComponentsInChildren<Renderer>())
            {
                var source=r.sharedMaterial;string name=variant.StartsWith("Fern")?"Fern":"Bush";
                var m=Mat("Forest "+name,"","",new Color(.9f,.95f,.78f),"FYP2/Forest Foliage");
                m.mainTexture=source.GetTexture("Base_Map");m.SetTexture("_BumpMap",source.GetTexture("Normal_Map"));m.SetFloat("_Cutoff",.4f);r.sharedMaterial=m;
            }
            Place(go,at,height,yaw);
        }
        static void Tree(Transform parent,Vector3 at,float height,float yaw,int index)
        {
            string variant=index%3==0?"Tall":index%3==1?"Medium":"Small";
            var go=Spawn("Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer "+variant+" BOTD.prefab","Forest conifer "+index,parent);Place(go,at,height,yaw);
            foreach(var tree in go.GetComponentsInChildren<UnityEngine.Tree>(true))Object.DestroyImmediate(tree);
            foreach(var billboard in go.GetComponentsInChildren<BillboardRenderer>(true))billboard.gameObject.SetActive(false);
            foreach(var group in go.GetComponentsInChildren<LODGroup>(true))
            {
                var levels=group.GetLODs().Where(l=>l.renderers.Any(r=>r is MeshRenderer)).Take(2).ToArray();
                if(levels.Length>0){levels[0].screenRelativeTransitionHeight=.14f;if(levels.Length>1)levels[1].screenRelativeTransitionHeight=.008f;group.SetLODs(levels);group.RecalculateBounds();}
            }
        }
        static void Boardwalk(Transform parent,string name,Vector3 at,float width,float length,float yaw,Material material)
        {
            var group=new GameObject(name).transform;group.SetParent(parent,false);group.position=at;group.rotation=Quaternion.Euler(0,yaw,0);
            var pieces=new System.Collections.Generic.List<CombineInstance>();int count=Mathf.CeilToInt(length/.28f);var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            for(int i=0;i<count;i++)pieces.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(new Vector3(0,.015f,-length*.5f+(i+.5f)*length/count),Quaternion.identity,new Vector3(width,.045f,length/count-.009f))});
            var mesh=new Mesh{name=name};mesh.CombineMeshes(pieces.ToArray(),true,true);mesh.RecalculateBounds();var view=group.gameObject.AddComponent<MeshFilter>();view.sharedMesh=SaveMesh(mesh,name.Replace(" ","_"));group.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            var floor=group.gameObject.AddComponent<BoxCollider>();floor.center=new Vector3(0,.015f,0);floor.size=new Vector3(width,.045f,length);
        }
        static void Fence(Transform parent,Vector3 at,float length,float yaw)
        {
            var root=new GameObject("Timber forest boundary").transform;root.SetParent(parent,false);root.position=at;root.rotation=Quaternion.Euler(0,yaw,0);
            int posts=Mathf.CeilToInt(length/2.5f);for(int i=0;i<=posts;i++){var go=Primitive("Timber fence post",PrimitiveType.Cube,root,Vector3.zero,new Vector3(.16f,1.1f,.16f),timber);go.transform.localPosition=new Vector3(0,.55f,-length*.5f+i*length/posts);go.transform.localRotation=Quaternion.identity;}
            foreach(float h in new[]{.40f,.88f}){var rail=Primitive("Timber horizontal rail",PrimitiveType.Cube,root,Vector3.zero,new Vector3(.1f,.12f,length),timber);rail.transform.localPosition=new Vector3(0,h,0);rail.transform.localRotation=Quaternion.identity;}
        }
        static void WelcomeKiosk(Transform parent,Vector3 at)
        {
            foreach(int side in new[]{-1,1})Primitive("Welcome kiosk pillar",PrimitiveType.Cube,parent,at+new Vector3(side*.85f,1.15f,.2f),new Vector3(.13f,2.3f,.13f),timber);
            Primitive("Welcome desk counter",PrimitiveType.Cube,parent,at+new Vector3(0,.8f,.15f),new Vector3(2,.12f,.65f),timber);
            foreach(int side in new[]{-1,1}){var roof=Primitive("Welcome timber roof",PrimitiveType.Cube,parent,at+new Vector3(0,2.4f,side*.37f+.2f),new Vector3(2.5f,.12f,.88f),timber);roof.transform.rotation=Quaternion.Euler(side*22,0,0);}
        }
        static void DirectionSign(Transform parent,Vector3 at,string first,string second,string third)
        {
            var root=new GameObject("Park direction signpost").transform;root.SetParent(parent,false);root.position=at;
            Primitive("Wayfinding timber post",PrimitiveType.Cube,root,at+Vector3.up*.85f,new Vector3(.13f,1.7f,.13f),timber);
            var labels=new[]{first,second,third};for(int i=0;i<3;i++){var sign=Board("Forest direction "+i,at+new Vector3(0,1.7f-i*.29f,-.08f),Quaternion.identity,new Vector2(610,160),.0013f);sign.transform.SetParent(root,true);GardenUI.Text("Destination",sign.transform,labels[i],Vector2.zero,new Vector2(570,145),32,font,GardenUI.Paper);}
        }
        static CulturalPortal Portal(CulturalHubController hub,Transform parent,string id,string scene,Vector3 center,string en,string zh,string descriptionEn,string descriptionZh,string duration,bool createSign=true)
        {
            var root=new GameObject(en+" entry").transform;root.SetParent(parent,false);root.position=center;
            var portal=root.gameObject.AddComponent<CulturalPortal>();portal.gameId=id;portal.sceneName=scene;portal.titleEn=en;portal.titleZh=zh;portal.descriptionEn=descriptionEn;portal.descriptionZh=descriptionZh;portal.durationEn=duration;portal.hub=hub;
            var approach=new GameObject("Approach point").transform;approach.SetParent(root,false);approach.localPosition=new Vector3(id=="wau_flying"?1.7f:-1.7f,0,-.1f);portal.approach=approach;
            var spawn=new GameObject("Return landing").transform;spawn.SetParent(root,false);spawn.localPosition=new Vector3(id=="wau_flying"?2.2f:-2.2f,.12f,id=="dragonboat"?-.5f:-1.3f);spawn.rotation=Quaternion.Euler(0,id=="wau_flying"?-35:35,0);portal.returnSpawn=spawn;
            if(createSign)
            {
                var sign=Board("Theme sign",center+new Vector3(0,1.3f,-.85f),Quaternion.Euler(0,id=="wau_flying"?-60:60,0),new Vector2(780,250),.00165f);
                GardenUI.Text("Station name",sign.transform,en+"\n"+zh,Vector2.zero,new Vector2(710,210),38,font,GardenUI.Paper);
                Primitive("Sign support",PrimitiveType.Cube,parent,center+new Vector3(0,.55f,-.7f),new Vector3(.12f,1.1f,.14f),timber);
            }
            var view=Board("Confirm entry",center+new Vector3(id=="wau_flying"?1:-1,1.75f,-1.1f),Quaternion.Euler(0,id=="wau_flying"?25:-25,0),new Vector2(900,640),.0018f);portal.confirmation=view;
            portal.title=GardenUI.Text("Title",view.transform,en,new Vector2(0,242),new Vector2(820,85),40,font,GardenUI.Paper);
            portal.description=GardenUI.Text("Description",view.transform,"",new Vector2(0,75),new Vector2(810,235),29,font,GardenUI.Paper);
            portal.status=GardenUI.Text("Visit status",view.transform,"",new Vector2(0,-99),new Vector2(810,65),27,font,GardenUI.Gold);
            portal.enterButton=GardenUI.Button("Enter",view.transform,"ENTER EXPERIENCE",new Vector2(0,-185),new Vector2(810,66),font,true);
            portal.cancelButton=GardenUI.Button("Cancel",view.transform,"KEEP EXPLORING",new Vector2(0,-269),new Vector2(810,58),font);
            view.gameObject.SetActive(false);return portal;
        }
        static Canvas Board(string name,Vector3 position,Quaternion rotation,Vector2 size,float scale)
        {var canvas=GardenUI.Canvas(name,null,size,scale,Camera.main,font);canvas.transform.SetPositionAndRotation(position,rotation);GardenUI.Box("Glass backing",canvas.transform,Vector2.zero,size,new Color(.035f,.065f,.07f,.84f),true);GardenUI.Box("Gold rule",canvas.transform,new Vector2(0,size.y*.5f-3),new Vector2(size.x,6),GardenUI.Gold);return canvas;}
        static void Bamboo(Transform parent,Vector3 at,float height,float yaw){var go=Spawn(Tai+"/Bamboo/PottedBamboo.fbx","Garden bamboo",parent);AssignByName(go,Tai+"/Materials","Bamboo ");Place(go,at,height,yaw);}
        static void LanternDisplay(Transform parent,Vector3 at)
        {
            for(int i=-1;i<=1;i++){var go=Spawn(Lantern+"/Lantern/FestivalLantern.fbx","Festival lantern landmark",parent);foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Lantern+"/Materials/Lantern Chinese Lantern.mat");Place(go,at+new Vector3(i*.85f,2.05f+Mathf.Abs(i)*.25f,0),.7f,0);}
            foreach(int side in new[]{-1,1})Primitive("Lantern stand",PrimitiveType.Cylinder,parent,at+new Vector3(side*1.4f,1.65f,0),new Vector3(.12f,1.65f,.12f),timber);
            Primitive("Lantern beam",PrimitiveType.Cube,parent,at+new Vector3(0,3.22f,0),new Vector3(3.2f,.12f,.16f),timber);LightAt(parent,at+Vector3.up*2,1.8f,6);
        }
        static void WauDisplay(Transform parent,Vector3 center)
        {
            var go=Spawn("Assets/external resource/pre-oderhiasan-wau-kucing/source/(PRE-ODER)HIASAN WAU KUCING.fbx","Traditional Wau landmark",parent);
            foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/external resource/pre-oderhiasan-wau-kucing/textures/WauKite_Mat.mat");
            Place(go,center-Vector3.up*.8f,1.8f,0);
            Primitive("Wau support",PrimitiveType.Cylinder,parent,new Vector3(center.x,1,center.z+.15f),new Vector3(.10f,1,.10f),timber);
        }
        static void Taiji(Transform parent,Vector3 at)
        {var inlay=new GameObject("Taiji cultural inlay").transform;inlay.SetParent(parent,false);inlay.position=at;inlay.localScale=Vector3.one*1.35f;var names=new[]{"White base","Dark half","Upper curve","Lower curve","Dark eye","Light eye"};for(int i=0;i<names.Length;i++){var go=new GameObject("Taiji "+names[i],typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(inlay,false);go.transform.localPosition=new Vector3(0,i*.001f,i>=2?(i%2==0?.625f:-.625f):0);go.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Tai+"/Materials/Inlay "+names[i]+".asset");go.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Materials/Taiji "+(i==1||i==3||i==4?"dark":"light")+" stone.mat");}}
        static void HouseMaterials(GameObject house)
        {
            var roof=AssetDatabase.LoadAssetAtPath<Material>(Lantern+"/Materials/Charcoal roof tile.mat");var glass=Mat("House dark glass","","",new Color(.10f,.18f,.19f));glass.SetFloat("_Glossiness",.75f);
            var cloth=Mat("House ivory curtains","","",new Color(.78f,.75f,.67f));var bounds=Bounds(house);
            foreach(var r in house.GetComponentsInChildren<Renderer>())
            {
                var filter=r.GetComponent<MeshFilter>();var mesh=filter?filter.sharedMesh:null;var vertices=mesh?mesh.vertices:null;var materials=r.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    string name=materials[i]?materials[i].name:"";float height=r.bounds.center.y;
                    if(mesh&&i<mesh.subMeshCount){var indices=mesh.GetIndices(i);if(indices.Length>0){double sum=0;foreach(int index in indices)sum+=r.transform.TransformPoint(vertices[index]).y;height=(float)(sum/indices.Length);}}
                    materials[i]=name.StartsWith("Clothe")?cloth:name.StartsWith("Window")?glass:height>bounds.min.y+bounds.size.y*.68f?roof:timber;
                }
                r.sharedMaterials=materials;
            }
        }
        static void LightAt(Transform parent,Vector3 at,float intensity,float range){var go=new GameObject("Warm exhibit light");go.transform.SetParent(parent,false);go.transform.position=at;var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.65f,.32f);light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;}
        static Material Mat(string name,string albedo,string normal,Color tint,string shader="Standard")
        {string path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(mat,path);}if(mat.HasProperty("_Color"))mat.color=tint;if(mat.HasProperty("_Glossiness"))mat.SetFloat("_Glossiness",.22f);if(albedo!="")mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(albedo);if(normal!=""){mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");}mat.enableInstancing=true;return mat;}
        static Mesh SaveMesh(Mesh mesh,string name){var path=Root+"/Meshes/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);return existing;}AssetDatabase.CreateAsset(mesh,path);return mesh;}
        static GameObject Primitive(string name,PrimitiveType type,Transform parent,Vector3 at,Vector3 scale,Material material,bool collision=false){var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.position=at;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;if(!collision)Object.DestroyImmediate(go.GetComponent<Collider>());return go;}
        static GameObject Spawn(string path,string name,Transform parent){var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!asset)throw new InvalidOperationException("Required existing art is missing: "+path);var go=(GameObject)PrefabUtility.InstantiatePrefab(asset);go.name=name;go.transform.SetParent(parent,false);foreach(var c in go.GetComponentsInChildren<Camera>(true))c.enabled=false;foreach(var a in go.GetComponentsInChildren<AudioListener>(true))a.enabled=false;foreach(var l in go.GetComponentsInChildren<Light>(true))l.enabled=false;return go;}
        static void AssignByName(GameObject go,string folder,string prefix="")
        {foreach(var r in go.GetComponentsInChildren<Renderer>(true))r.sharedMaterials=r.sharedMaterials.Select(m=>m?(AssetDatabase.LoadAssetAtPath<Material>(folder+"/"+prefix+m.name+".mat")??AssetDatabase.LoadAssetAtPath<Material>(folder+"/"+prefix+m.name.Split('.')[0]+".mat")??m):timber).ToArray();}
        static void PropMaterials(GameObject go){foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(Lantern+"/Materials/"+(m.name.Contains("Cedar")?"Weathered cedar":m.name.Contains("RoofTile")?"Charcoal roof tile":m.name.Contains("Brass")?"Aged lantern brass":m.name.Contains("Brick")?"Grey courtyard brick":"Carved stone")+".mat")).ToArray();}
        static Bounds Bounds(GameObject go)
        {
            // Mesh bounds are deterministic immediately after scaling; Renderer.bounds can still be cached.
            var result=new Bounds();bool found=false;
            foreach(var filter in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if(!filter.sharedMesh)continue;var b=filter.sharedMesh.bounds;
                for(int i=0;i<8;i++){var v=filter.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(!found){result=new Bounds(v,Vector3.zero);found=true;}else result.Encapsulate(v);}
            }
            return found?result:new Bounds(go.transform.position,Vector3.one);
        }
        public static void AuditArt(){var lines=new System.Collections.Generic.List<string>();foreach(string name in new[]{"Traditional Malay house landmark","Traditional Wau landmark"}){var go=GameObject.Find(name);if(!go)continue;lines.Add(name+" bounds "+Bounds(go));foreach(var r in go.GetComponentsInChildren<Renderer>(true))lines.Add(r.name+" :: "+string.Join(" | ",r.sharedMaterials.Select(m=>m?m.name+" @ "+AssetDatabase.GetAssetPath(m)+" texture="+AssetDatabase.GetAssetPath(m.mainTexture):"null")));}File.WriteAllLines("Documentation/FYP2/CulturalHub/art-audit.txt",lines);}
        static void Place(GameObject go,Vector3 at,float height,float yaw){go.transform.rotation=Quaternion.Euler(0,yaw,0)*go.transform.rotation;go.transform.localScale*=height/Mathf.Max(.001f,Bounds(go).size.y);var b=Bounds(go);go.transform.position+=at-new Vector3(b.center.x,b.min.y,b.center.z);foreach(var r in go.GetComponentsInChildren<Renderer>())r.receiveShadows=true;}
    }
}
#endif
