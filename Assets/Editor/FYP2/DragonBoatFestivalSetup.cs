#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Dragon;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class DragonBoatFestivalSetup
    {
        const string Root="Assets/FYP2/DragonBoat";
        const string Tai="Assets/FYP2/TaiChi/Art";
        const string Garden="Assets/FYP2/LanternGarden/Art";
        static Material wood,red,gold,dark,ivory,soil;
        static DragonBoatFestival race;
        [MenuItem("Tools/FYP2/Build Dragon Boat Championship")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before preparing Dragon Boat.");
            var current=EditorSceneManager.GetActiveScene();if(current.isDirty)EditorSceneManager.SaveScene(current);
            EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            var previous=GameObject.Find("Dragon Boat Championship expansion");if(previous)Object.DestroyImmediate(previous);
            var driver=Object.FindObjectOfType<BoatDriving>();var boat=driver.GetComponent<Rigidbody>();var oldVisual=boat.transform.Find("Player racing dragon boat");if(oldVisual)Object.DestroyImmediate(oldVisual.gameObject);
            foreach(var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if(root.GetComponent<Terrain>()||root.name=="HZ116"||root.name=="china street models"||root.name=="Paddle"||root.name=="FinishLine"||root.name.Contains("streetmodels"))Object.DestroyImmediate(root);
            foreach(var r in boat.GetComponentsInChildren<Renderer>())r.enabled=false;
            foreach(var c in boat.GetComponentsInChildren<Collider>())c.enabled=false;
            // Seat and propulsion remain on the original rigidbody; new graphics use metre units.
            var rootGo=new GameObject("Dragon Boat Championship expansion");race=rootGo.AddComponent<DragonBoatFestival>();race.driver=driver;race.boat=boat;
            race.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/FYP2/Shared/Fonts/NotoSansCJKsc SDF.asset");
            var origin=Object.FindObjectOfType<XROrigin>();race.head=origin.Camera.transform;race.head.GetComponent<Camera>().farClipPlane=480;
            var controllers=origin.GetComponentsInChildren<ActionBasedController>(true);race.leftHand=controllers.First(c=>c.name.Contains("Left")).transform;race.rightHand=controllers.First(c=>c.name.Contains("Right")).transform;
            foreach(var vignette in origin.GetComponentsInChildren<TunnelingVignetteController>(true)){vignette.enabled=false;vignette.gameObject.SetActive(false);}
            driver.seatedCameraHeight=1.22f;driver.boardButtonObject.SetActive(false);foreach(var label in driver.boardButtonObject.GetComponentsInChildren<TMP_Text>(true)){label.font=race.font;label.text="BOARD";}
            wood=Material("Cedar wood",new Color(.72f,.5f,.27f),0,.28f,Garden+"/Surfaces/wood_planks_diff_1k.png",Garden+"/Surfaces/wood_planks_nor_gl_1k.png");
            red=Material("Vermilion lacquer",new Color(.75f,.17f,.06f),.08f,.55f,Garden+"/Surfaces/wood_planks_diff_1k.png");
            gold=Material("Aged brass",new Color(.72f,.49f,.14f),.75f,.6f);dark=Material("Onyx",new Color(.018f,.025f,.024f),.2f,.48f);ivory=Material("Ivory drum hide",new Color(.83f,.78f,.61f),0,.25f);
            soil=Material("River bank moss",new Color(.78f,.83f,.66f),0,.12f,Tai+"/Boundary/forrest_ground_01_diff_1k.png",Tai+"/Boundary/forrest_ground_01_nor_gl_1k.png");soil.mainTextureScale=new Vector2(50,3);
            var buoyancy=boat.GetComponent<BoatBuoyancy>();buoyancy.useManualPivotY=true;buoyancy.manualPivotY=10.01f;buoyancy.mass=180;buoyancy.linearDrag=.55f;
            var oldWater=GameObject.Find("WaterPlane");if(oldWater){oldWater.transform.localScale=new Vector3(65,1,65);}
            var playerVisual=Boat("Player racing dragon boat",boat.transform,boat.position,red);Crew(playerVisual.transform,true);
            var rivals=new Transform[5];float[] lanes={-10,-5,5,10,15};
            for(int i=0;i<5;i++)
            {
                var color=new[]{new Color(.12f,.23f,.32f),new Color(.22f,.32f,.16f),new Color(.53f,.35f,.1f),new Color(.31f,.12f,.13f),new Color(.15f,.28f,.27f)}[i];
                var team=Material("Team "+(i+2),color,.08f,.45f,Garden+"/Surfaces/wood_planks_diff_1k.png");var rival=Boat("Rival team "+(i+2),rootGo.transform,boat.position+Vector3.forward*lanes[i],team);rivals[i]=rival.transform;Crew(rival.transform,false);
            }
            race.rivals=rivals;
            var equipment=new GameObject("Race equipment").transform;equipment.SetParent(rootGo.transform,false);
            race.playerPaddle=Paddle(equipment,"Player cedar paddle");var blade=race.playerPaddle.Find("Water blade");var propulsion=blade.gameObject.AddComponent<PaddlePropulsion>();propulsion.boatRigidbody=boat;propulsion.waterTransform=buoyancy.waterTransform;propulsion.waterSurfaceY=10;propulsion.forcePerPullSpeed=1000;propulsion.minPullSpeed=.12f;propulsion.inputEnabled=false;race.paddles=new[]{propulsion};
            race.drum=new GameObject("Crew command drum").transform;race.drum.SetParent(equipment,false);
            Primitive("Lacquer drum barrel",PrimitiveType.Cylinder,race.drum,new Vector3(0,-.20f,0),new Vector3(.66f,.20f,.66f),red,false);
            Primitive("Brass drum rim",PrimitiveType.Cylinder,race.drum,new Vector3(0,-.016f,0),new Vector3(.72f,.022f,.72f),gold,false);
            race.drumTop=Primitive("Responsive hide",PrimitiveType.Cylinder,race.drum,Vector3.zero,new Vector3(.665f,.012f,.665f),ivory,false).transform;
            for(int i=0;i<20;i++){float a=i*Mathf.PI*2/20;Primitive("Drum brass stud",PrimitiveType.Sphere,race.drum,new Vector3(Mathf.Sin(a)*.338f,-.055f,Mathf.Cos(a)*.338f),Vector3.one*.023f,gold,false);}
            race.leftStick=Stick(equipment,"Left drumstick");race.rightStick=Stick(equipment,"Right drumstick");race.drum.gameObject.SetActive(false);race.leftStick.gameObject.SetActive(false);race.rightStick.gameObject.SetActive(false);
            var finish=new GameObject("Championship finish gate").transform;finish.SetParent(rootGo.transform,false);finish.position=new Vector3(boat.position.x+180,10,boat.position.z);race.finishGate=finish;
            foreach(int side in new[]{-1,1})Primitive("Finish tower",PrimitiveType.Cube,finish,new Vector3(0,2,side*21),new Vector3(.7f,4,.7f),red,false);
            for(int i=0;i<44;i++)Primitive("Finish checkered banner",PrimitiveType.Cube,finish,new Vector3(0,4.2f,-21.5f+i),new Vector3(.06f,.65f,1),i%2==0?ivory:dark,false);
            race.prize=Boat("Dragon trophy",equipment,Vector3.zero,gold);race.prize.transform.localScale=Vector3.one*.045f;race.prize.SetActive(false);
            race.trophyMaterials=new[]{gold,Material("Silver trophy",new Color(.67f,.72f,.74f),.85f,.65f),Material("Bronze trophy",new Color(.57f,.29f,.12f),.8f,.5f)};
            BuildRiver(rootGo.transform,boat.position);BuildLandmarks(rootGo.transform,boat.position);
            foreach(var r in rootGo.GetComponentsInChildren<Renderer>(true))if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            foreach(var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())foreach(var component in root.GetComponentsInChildren<Component>(true))if(component&&PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();ValidateArt();Audit();Capture();
        }
        static GameObject Boat(string name,Transform parent,Vector3 at,Material team)
        {
            // Keep authored FBX axis conversion inside a child; crew/equipment use +X metre coordinates.
            var wrapper=new GameObject(name);wrapper.transform.SetParent(parent,true);wrapper.transform.SetPositionAndRotation(at,Quaternion.identity);wrapper.transform.localScale=Vector3.one/parent.lossyScale.x;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Art/FestivalDragonBoat.fbx"));model.name="Authored dragon canoe";model.transform.SetParent(wrapper.transform,false);model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one;
            var eyes=model.GetComponentsInChildren<Renderer>().First(r=>r.name.Contains("EyeOnyx"));
            Vector3 facing=Vector3.ProjectOnPlane(eyes.bounds.center-at,Vector3.up);model.transform.rotation=Quaternion.FromToRotation(facing.normalized,Vector3.right)*model.transform.rotation;
            // The eye pair is centered on the boat axis; its direction from the export origin fixes handedness.
            foreach(var renderer in model.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>m.name.Contains("Vermilion")?team:m.name.Contains("Cedar")?wood:m.name.Contains("Brass")?gold:m.name.Contains("Ivory")?ivory:dark).ToArray();return wrapper;
        }
        static void Crew(Transform vessel,bool player)
        {
            int rows=player?4:2;for(int row=0;row<rows;row++)foreach(int side in new[]{-1,1})
            {
                float x=1.2f+row*(player?1.4f:3f);var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Tai+"/Teacher/WhiteMaster/TaiChiMasterWhite.fbx"));model.name="Seated paddler "+row+" "+side;model.transform.SetParent(vessel,false);
                Transform Bone(string name)=>model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
                Vector3 lateral=Vector3.ProjectOnPlane(Bone("UpperArm_R").position-Bone("UpperArm_L").position,Vector3.up);model.transform.rotation=Quaternion.FromToRotation(lateral.normalized,Vector3.back)*model.transform.rotation;
                var rs=model.GetComponentsInChildren<SkinnedMeshRenderer>();var bounds=rs[0].bounds;foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);model.transform.localScale*=1.65f/bounds.size.y;
                // Knees bend forward and calves return down to the floor, giving a seated rowing silhouette.
                foreach(string legSide in new[]{"L","R"})
                {
                    var thigh=Bone("Thigh_"+legSide);if(!thigh)thigh=Bone("UpperLeg_"+legSide);var calf=Bone("Shin_"+legSide);if(!calf)calf=Bone("LowerLeg_"+legSide);var foot=Bone("Foot_"+legSide);
                    if(thigh&&calf)thigh.rotation=Quaternion.FromToRotation(calf.position-thigh.position,new Vector3(.86f,-.15f,0))*thigh.rotation;
                    if(calf&&foot)calf.rotation=Quaternion.FromToRotation(foot.position-calf.position,Vector3.down)*calf.rotation;
                }
                model.transform.position+=vessel.TransformPoint(new Vector3(x,.37f,side*.34f))-Bone("Hips").position;
                string uniformPath=Root+"/Materials/"+(player?"Player rowing linen":vessel.name+" linen")+".mat";
                var cloth=AssetDatabase.LoadAssetAtPath<Material>(uniformPath);if(!cloth){cloth=new Material(AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Teacher/WhiteMaster/White practice linen.mat"));AssetDatabase.CreateAsset(cloth,uniformPath);}
                var team=vessel.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).FirstOrDefault(m=>m&&(m.name.StartsWith("Team ")||m==red));cloth.color=team?team.color*1.35f:new Color(.35f,.40f,.44f);EditorUtility.SetDirty(cloth);var skin=AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Teacher/Village head.mat");var scalp=AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Teacher/WhiteMaster/Blended uncovered scalp.mat");
                foreach(var r in rs){r.sharedMaterials=r.sharedMaterials.Select(m=>m.name.Contains("White Cloth")?cloth:m.name.Contains("Scalp")?scalp:skin).ToArray();r.updateWhenOffscreen=false;var b=r.localBounds;b.Expand(.008f);r.localBounds=b;}
                var motion=model.AddComponent<DragonCrewRowing>();motion.race=race;motion.side=side;motion.phaseOffset=row*.02f;motion.paddle=Paddle(vessel,"Crew wooden paddle");
            }
        }
        static Transform Paddle(Transform parent,string name)
        {
            var root=new GameObject(name).transform;root.SetParent(parent,false);
            Primitive("Cedar shaft",PrimitiveType.Cylinder,root,new Vector3(0,-.25f,0),new Vector3(.034f,.55f,.034f),wood,false);
            Primitive("Grip",PrimitiveType.Sphere,root,new Vector3(0,.28f,0),new Vector3(.12f,.04f,.045f),wood,false);
            var blade=Primitive("Water blade",PrimitiveType.Sphere,root,new Vector3(0,-.86f,0),new Vector3(.22f,.53f,.045f),wood,false);if(name.StartsWith("Player")){var c=blade.AddComponent<BoxCollider>();c.isTrigger=true;}return root;
        }
        static Transform Stick(Transform parent,string name){var root=new GameObject(name).transform;root.SetParent(parent,false);Primitive("Wooden stick",PrimitiveType.Cylinder,root,Vector3.zero,new Vector3(.025f,.21f,.025f),wood,false);Primitive("Wrapped beater",PrimitiveType.Sphere,root,Vector3.up*.20f,Vector3.one*.06f,red,false);return root;}
        static void BuildRiver(Transform parent,Vector3 start)
        {
            foreach(int side in new[]{-1,1})
            {
                Primitive("Continuous raised river bank",PrimitiveType.Cube,parent,new Vector3(177,8.5f,start.z+side*34),new Vector3(410,4.5f,19),soil,true);
                for(int i=0;i<18;i++)
                {
                    var tree=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer "+(i%3==0?"Tall":i%3==1?"Medium":"Small")+" BOTD.prefab"));tree.name="Riverbank pine "+side+" "+i;tree.transform.SetParent(parent,false);Place(tree,new Vector3(-20+i*23,10.7f,start.z+side*(30+i%3*3)),10+i%4*1.5f,i*63);
                    foreach(var t in tree.GetComponentsInChildren<Tree>(true))Object.DestroyImmediate(t);foreach(var r in tree.GetComponentsInChildren<BillboardRenderer>(true))r.gameObject.SetActive(false);foreach(var g in tree.GetComponentsInChildren<LODGroup>()){var levels=g.GetLODs().Where(l=>l.renderers.Any(r=>r is MeshRenderer)).Take(2).ToArray();if(levels.Length>0){levels[0].screenRelativeTransitionHeight=.14f;if(levels.Length>1)levels[1].screenRelativeTransitionHeight=.008f;g.SetLODs(levels);g.RecalculateBounds();}}
                }
                // Buoys describe all six racing lanes without constraining the tracked player.
                for(int i=0;i<31;i++)Primitive("Course buoy",PrimitiveType.Sphere,parent,new Vector3(start.x+i*10,10.05f,start.z+side*18),new Vector3(.35f,.45f,.35f),i%2==0?red:ivory,false);
            }
            var dock=Primitive("Boarding platform",PrimitiveType.Cube,parent,new Vector3(21.2f,10.97f,-27),new Vector3(9,.5f,5.5f),wood,true);
            foreach(float z in new[]{-30f,-24.6f})for(int i=0;i<7;i++){Primitive("Dock post",PrimitiveType.Cylinder,parent,new Vector3(17+i,11.5f,z),new Vector3(.13f,.55f,.13f),wood,true);}
            var sun=Object.FindObjectsOfType<Light>().FirstOrDefault(l=>l.type==LightType.Directional);if(sun){sun.intensity=1.25f;sun.color=new Color(1,.94f,.81f);sun.transform.rotation=Quaternion.Euler(35,-55,0);}
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.61f,.71f,.81f);RenderSettings.ambientEquatorColor=new Color(.42f,.50f,.48f);RenderSettings.ambientGroundColor=new Color(.25f,.29f,.24f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=165;RenderSettings.fogEndDistance=440;RenderSettings.fogColor=new Color(.61f,.73f,.77f);
        }
        static void BuildLandmarks(Transform parent,Vector3 start)
        {
            race.stageLandmarks=new GameObject[5];for(int i=0;i<5;i++)
            {
                var group=new GameObject(DragonRaceRules.Stages[i].english+" cultural river set");group.transform.SetParent(parent,false);race.stageLandmarks[i]=group;
                for(int j=0;j<3;j++)
                {
                    Vector3 p=new Vector3(start.x+40+j*75,10.7f,start.z+(j%2==0?-27:27));
                    if(i==0||i==3)
                    {
                        var house=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/external resource/3d-traditional-malay-housing-model/source/3D traditional Malay housing model.fbx"));house.name=i==0?"Sarawak timber stilt house":"Mekong timber riverside house";house.transform.SetParent(group.transform,false);Place(house,p,6,90);var houseBounds=Bounds(house);var roof=AssetDatabase.LoadAssetAtPath<Material>(Garden+"/Materials/Charcoal roof tile.mat");
                        foreach(var renderer in house.GetComponentsInChildren<Renderer>())
                        {
                            var mesh=renderer.GetComponent<MeshFilter>()?.sharedMesh;var vertices=mesh?mesh.vertices:null;var mats=renderer.sharedMaterials;
                            for(int slot=0;slot<mats.Length;slot++)
                            {
                                float height=renderer.bounds.center.y;if(mesh&&slot<mesh.subMeshCount){var indices=mesh.GetIndices(slot);if(indices.Length>0)height=indices.Average(n=>renderer.transform.TransformPoint(vertices[n]).y);}
                                string materialName=mats[slot]?mats[slot].name:"";mats[slot]=materialName.StartsWith("Window")?dark:materialName.StartsWith("Clothe")?ivory:height>houseBounds.min.y+houseBounds.size.y*.68f?roof:wood;
                            }renderer.sharedMaterials=mats;
                        }
                    }
                    else if(i==1)
                    {
                        var pavilion=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Tai+"/Pavilion/ChinesePavilion.fbx"));pavilion.transform.SetParent(group.transform,false);foreach(var r in pavilion.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Materials/Pavilion "+m.name+".mat")??wood).ToArray();Place(pavilion,p,7,90);
                    }
                    else if(i==2)
                    {
                        Primitive("Yarra timber viewing deck",PrimitiveType.Cube,group.transform,p,new Vector3(16,.7f,5),wood,false);for(int n=0;n<6;n++)Primitive("Viewing deck fence post",PrimitiveType.Cube,group.transform,p+new Vector3(-7+n*2.8f,.9f,2.2f),new Vector3(.15f,1.6f,.15f),wood,false);
                    }
                    else
                    {
                        var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/Hub/Materials/Dark stone.mat")??dark;
                        Primitive("Thames embankment",PrimitiveType.Cube,group.transform,p+Vector3.up*.3f,new Vector3(23,1.2f,5),stone,false);for(int n=0;n<9;n++)Primitive("Thames balustrade",PrimitiveType.Cylinder,group.transform,p+new Vector3(-10+n*2.5f,1.5f,-2),new Vector3(.2f,.7f,.2f),stone,false);Primitive("Thames parapet",PrimitiveType.Cube,group.transform,p+new Vector3(0,2.2f,-2),new Vector3(23,.15f,.4f),stone,false);
                    }
                }
                group.SetActive(i==0);
            }
        }
        static GameObject Primitive(string name,PrimitiveType type,Transform parent,Vector3 at,Vector3 scale,Material mat,bool collider)
        {var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=at;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;if(!collider)Object.DestroyImmediate(go.GetComponent<Collider>());return go;}
        static Material Material(string name,Color color,float metallic,float smooth,string texture="",string normal="")
        {
            string path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}mat.color=color;mat.SetFloat("_Metallic",metallic);mat.SetFloat("_Glossiness",smooth);if(texture!="")mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texture);if(normal!=""){mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.45f);}EditorUtility.SetDirty(mat);return mat;
        }
        static Bounds Bounds(GameObject go){var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
        static void Place(GameObject go,Vector3 at,float height,float yaw){go.transform.rotation=Quaternion.Euler(0,yaw,0)*go.transform.rotation;go.transform.localScale*=height/Mathf.Max(.001f,Bounds(go).size.y);var b=Bounds(go);go.transform.position+=at-new Vector3(b.center.x,b.min.y,b.center.z);}
        public static void ValidateArt()
        {
            var game=Object.FindObjectOfType<DragonBoatFestival>();var visual=game.boat.transform.Find("Player racing dragon boat");var model=visual.Find("Authored dragon canoe");var bounds=Bounds(model.gameObject);
            var eyes=model.GetComponentsInChildren<Renderer>().First(r=>r.name.Contains("EyeOnyx"));if(eyes.bounds.center.x<game.boat.position.x+7)throw new InvalidOperationException("Dragon head must face along the +X race course.");
            foreach(var crew in visual.GetComponentsInChildren<DragonCrewRowing>())
            {
                var hips=crew.GetComponentsInChildren<Transform>().First(t=>t.name=="Hips");if(hips.position.x<bounds.min.x||hips.position.x>bounds.max.x||Mathf.Abs(hips.position.z-game.boat.position.z)>.7f)throw new InvalidOperationException("Crew seat is outside the racing hull: "+hips.position);
            }
            File.WriteAllText("Library/FYP2/dragon-art-validation.txt","PASS: dragon faces the finish; all eight player crew seats lie inside the visible hull.\nHull bounds: "+bounds+"\nEye bounds: "+eyes.bounds);
        }
        public static void Capture()
        {
            const string output="Documentation/FYP2/DragonBoat";Directory.CreateDirectory(output);var game=Object.FindObjectOfType<DragonBoatFestival>();if(!game)throw new InvalidOperationException("Open the dragon scene first.");
            var p=game.boat.position;FYP2ExpansionCapture.Shot(p+new Vector3(-1.2f,1.55f,-1.6f),Quaternion.LookRotation(p+new Vector3(5,.45f,0)-(p+new Vector3(-1.2f,1.55f,-1.6f))),80,output+"/04-dragon-boat-and-crew.png");
            FYP2ExpansionCapture.Shot(p+new Vector3(-12,15,-22),Quaternion.LookRotation(p+new Vector3(10,0,2)-(p+new Vector3(-12,15,-22))),75,output+"/05-six-boats-overview.png");
        }
        public static void Audit()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before the dragon boat audit.");
            var current=EditorSceneManager.GetActiveScene();if(current.isDirty)EditorSceneManager.SaveScene(current);if(current.path!="Assets/Scenes_dst/DragonBoat.unity")EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");
            var b=new System.Text.StringBuilder();foreach(var root in EditorSceneManager.GetActiveScene().GetRootGameObjects()){b.AppendLine(root.name+" active="+root.activeSelf+" position="+root.transform.position);var rs=root.GetComponentsInChildren<Renderer>();if(rs.Length>0){var bounds=rs[0].bounds;foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);b.AppendLine("  render bounds: "+bounds);}}
            File.WriteAllText("Library/FYP2/dragon-audit.txt",b.ToString());FYP2ExpansionCapture.Shot(new Vector3(23,12.5f,-31),Quaternion.Euler(8,38,0),85,"Library/FYP2/dragon-before.png");
        }
    }
}
#endif
