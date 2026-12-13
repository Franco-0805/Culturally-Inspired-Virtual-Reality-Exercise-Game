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
        const string BlenderArt="Assets/FYP2/DragonBoat/Art/Blender";
        const string Tai="Assets/FYP2/TaiChi/Art";
        const string Garden="Assets/FYP2/LanternGarden/Art";
        const string PolyAAA="Assets/FYP2/Shared/Art/PolyHavenAAA";
        const string HubPoly="Assets/FYP2/Hub/Art/PolyHaven";
        static Material wood,red,gold,dark,ivory,soil,glowLantern,bambooMat,roofMat,mountainRockMat,linenBannerMat;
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
            race.quayGuideModel=AssetDatabase.LoadAssetAtPath<GameObject>(DragonBaldCrewSetup.ModelPath);
            race.quayGuideHat=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonCrewHat_Bamboo.fbx");
            race.quayGuideLinen=Material("Quay guide woven linen",new Color(.32f,.48f,.66f),0,.18f,PolyAAA+"/Textures/rough_linen/rough_linen_diffuse_1k.jpg",PolyAAA+"/Textures/rough_linen/rough_linen_nor_gl_1k.jpg");race.quayGuideLinen.mainTextureScale=Vector2.one*4;EditorUtility.SetDirty(race.quayGuideLinen);
            race.quayGuideSkin=AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Teacher/Village head.mat");
            race.quayGuideScalp=DragonBaldCrewSetup.ScalpMaterial;
            // Permanently hide the legacy eyeless 'china comp' NPC even in Edit Mode while preserving its dock anchor for runtime guide placement!
            var legacyMerchant=EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g=>g.name=="china comp");
            if(legacyMerchant)
            {
                bool wasActive=legacyMerchant.activeSelf;
                if(!wasActive)legacyMerchant.SetActive(true);
                var bodyR=legacyMerchant.GetComponentsInChildren<Renderer>(true).OrderByDescending(item=>item.bounds.size.y).FirstOrDefault();
                if(bodyR)race.quayGuideAnchor=new Vector3(bodyR.bounds.center.x,bodyR.bounds.min.y,bodyR.bounds.center.z);
                legacyMerchant.SetActive(false);
                EditorUtility.SetDirty(legacyMerchant);
            }
            // Wire Poly Haven 2K Pure-Sky HDRIs and Casual_Hit AAA VFX textures
            race.skyDay=SkyMaterial("Dragon Day Sky",PolyAAA+"/HDRIs/kloofendal_48d_partly_cloudy_puresky_2k.hdr",1.18f,42f);
            race.skyMorning=SkyMaterial("Dragon Morning Sky",PolyAAA+"/HDRIs/qwantani_morning_puresky_2k.hdr",1.22f,18f);
            race.skyDusk=SkyMaterial("Dragon Dusk Sky",PolyAAA+"/HDRIs/qwantani_dusk_2_puresky_2k.hdr",0.38f,115f);
            race.vfxRingTex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Ring_1.png");
            race.vfxStarTex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/star_1.png");
            race.vfxMistTex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Mist_1.png");
            race.vfxHitTex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Hit_1.png");
            race.vfxTrailTex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Trail_1.png");
            var origin=Object.FindObjectOfType<XROrigin>();race.head=origin.Camera.transform;race.head.GetComponent<Camera>().farClipPlane=1200;
            var controllers=origin.GetComponentsInChildren<ActionBasedController>(true);race.leftHand=controllers.First(c=>c.name.Contains("Left")).transform;race.rightHand=controllers.First(c=>c.name.Contains("Right")).transform;
            foreach(var vignette in origin.GetComponentsInChildren<TunnelingVignetteController>(true)){vignette.enabled=false;vignette.gameObject.SetActive(false);}
            driver.seatedCameraHeight=1.22f;driver.boardButtonObject.SetActive(false);foreach(var label in driver.boardButtonObject.GetComponentsInChildren<TMP_Text>(true)){label.font=race.font;label.text="BOARD";}
            wood=Material("Cedar wood",new Color(.76f,.54f,.30f),0,.28f,Garden+"/Surfaces/wood_planks_diff_1k.png",Garden+"/Surfaces/wood_planks_nor_gl_1k.png");
            red=Material("Vermilion lacquer",new Color(.82f,.18f,.08f),.08f,.48f,Garden+"/Surfaces/wood_planks_diff_1k.png",Garden+"/Surfaces/wood_planks_nor_gl_1k.png");
            gold=Material("Aged brass",new Color(.84f,.62f,.22f),.78f,.62f);dark=Material("Onyx",new Color(.04f,.05f,.05f),.2f,.48f);
            ivory=Material("Ivory drum hide",new Color(.88f,.84f,.70f),0,.22f,PolyAAA+"/Textures/rough_linen/rough_linen_diffuse_1k.jpg",PolyAAA+"/Textures/rough_linen/rough_linen_nor_gl_1k.jpg");
            soil=Material("River bank moss",new Color(.88f,.92f,.82f),0,.10f,PolyAAA+"/Textures/grass_path_3/grass_path_3_diffuse_1k.jpg",PolyAAA+"/Textures/grass_path_3/grass_path_3_nor_gl_1k.jpg");soil.mainTextureScale=new Vector2(46,3);
            bambooMat=Material("Woven bamboo hat",new Color(.84f,.72f,.44f),0,.20f,Garden+"/Surfaces/wood_planks_diff_1k.png",Garden+"/Surfaces/wood_planks_nor_gl_1k.png");
            roofMat=Material("Carved slate roof tiles",new Color(.34f,.38f,.42f),.06f,.36f,PolyAAA+"/Textures/roof_slates_03/roof_slates_03_diffuse_1k.jpg",PolyAAA+"/Textures/roof_slates_03/roof_slates_03_nor_gl_1k.jpg");roofMat.mainTextureScale=new Vector2(3,3);
            mountainRockMat=Material("Mountain valley rock",new Color(.42f,.56f,.48f),0,.08f,PolyAAA+"/Textures/mossy_rock/mossy_rock_diffuse_1k.jpg",PolyAAA+"/Textures/mossy_rock/mossy_rock_nor_gl_1k.jpg");mountainRockMat.mainTextureScale=new Vector2(3.5f,3.5f);EditorUtility.SetDirty(mountainRockMat);
            linenBannerMat=Material("Festival crimson linen",new Color(.86f,.16f,.10f),0,.16f,PolyAAA+"/Textures/rough_linen/rough_linen_diffuse_1k.jpg",PolyAAA+"/Textures/rough_linen/rough_linen_nor_gl_1k.jpg");linenBannerMat.mainTextureScale=new Vector2(2,4);
            glowLantern=Material("Festival lantern glow",new Color(1f,.72f,.26f),0,.35f,PolyAAA+"/CustomPBR/KongmingPaper_diff.png");glowLantern.EnableKeyword("_EMISSION");glowLantern.SetColor("_EmissionColor",new Color(1.5f,.68f,.18f));EditorUtility.SetDirty(glowLantern);
            var buoyancy=boat.GetComponent<BoatBuoyancy>();buoyancy.useManualPivotY=true;buoyancy.manualPivotY=10.01f;buoyancy.mass=180;buoyancy.linearDrag=.26f;buoyancy.enableWaveHydrodynamics=true;buoyancy.comfortMode=true;
            var oldWater=GameObject.Find("WaterPlane");if(oldWater){oldWater.transform.localScale=new Vector3(65,1,65);var wr=oldWater.GetComponent<Renderer>();if(wr&&wr.sharedMaterial){if(wr.sharedMaterial.HasProperty("_MainColor"))wr.sharedMaterial.SetColor("_MainColor",new Color(.18f,.58f,.66f,1f));if(wr.sharedMaterial.HasProperty("_DeepWaterColor"))wr.sharedMaterial.SetColor("_DeepWaterColor",new Color(.08f,.34f,.46f,1f));EditorUtility.SetDirty(wr.sharedMaterial);}}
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
            var drumAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonDrum_Refined.fbx");
            if(drumAsset)
            {
                var drumVisual=(GameObject)PrefabUtility.InstantiatePrefab(drumAsset);drumVisual.name="Sculpted dragon drum";drumVisual.transform.SetParent(race.drum,false);
                StyleBlenderMaterials(drumVisual,red);
                race.drumTop=drumVisual.transform.Find("DrumHideTop");
            }
            if(!race.drumTop)
            {
                Primitive("Lacquer drum barrel",PrimitiveType.Cylinder,race.drum,new Vector3(0,-.20f,0),new Vector3(.66f,.20f,.66f),red,false);
                Primitive("Brass drum rim",PrimitiveType.Cylinder,race.drum,new Vector3(0,-.016f,0),new Vector3(.72f,.022f,.72f),gold,false);
                race.drumTop=Primitive("Responsive hide",PrimitiveType.Cylinder,race.drum,Vector3.zero,new Vector3(.665f,.012f,.665f),ivory,false).transform;
            }
            race.leftStick=Stick(equipment,"Left drumstick");race.rightStick=Stick(equipment,"Right drumstick");race.drum.gameObject.SetActive(false);race.leftStick.gameObject.SetActive(false);race.rightStick.gameObject.SetActive(false);
            var finish=new GameObject("Championship finish gate").transform;finish.SetParent(rootGo.transform,false);finish.position=new Vector3(boat.position.x+180,10,boat.position.z);race.finishGate=finish;
            var archAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonFinishArch_Refined.fbx");
            if(archAsset)
            {
                var arch=(GameObject)PrefabUtility.InstantiatePrefab(archAsset);arch.name="Chinese finish archway";arch.transform.SetParent(finish,false);
                StyleBlenderMaterials(arch,red);
            }
            else
            {
                foreach(int side in new[]{-1,1})Primitive("Finish tower",PrimitiveType.Cube,finish,new Vector3(0,2,side*21),new Vector3(.7f,4,.7f),red,false);
                for(int i=0;i<44;i++)Primitive("Finish checkered banner",PrimitiveType.Cube,finish,new Vector3(0,4.2f,-21.5f+i),new Vector3(.06f,.65f,1),i%2==0?ivory:dark,false);
            }
            var trophyAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonTrophy_Refined.fbx");
            if(trophyAsset)
            {
                race.prize=(GameObject)PrefabUtility.InstantiatePrefab(trophyAsset);race.prize.name="Dragon trophy";race.prize.transform.SetParent(equipment,false);
                StyleBlenderMaterials(race.prize,gold);race.prize.SetActive(false);
            }
            else
            {
                race.prize=Boat("Dragon trophy",equipment,Vector3.zero,gold);race.prize.transform.localScale=Vector3.one*.045f;race.prize.SetActive(false);
            }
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
                float x=1.2f+row*(player?1.4f:3f);var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DragonBaldCrewSetup.ModelPath));model.name="Seated paddler "+row+" "+side;model.transform.SetParent(vessel,false);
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
                var team=vessel.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).FirstOrDefault(m=>m&&(m.name.StartsWith("Team ")||m==red));
                Color uniformCol=team?Color.Lerp(team.color*1.25f,Color.white,.12f):new Color(.35f,.42f,.52f);
                var cloth=Material(player?"Player rowing linen":vessel.name+" linen",uniformCol,0,.18f,PolyAAA+"/Textures/rough_linen/rough_linen_diffuse_1k.jpg",PolyAAA+"/Textures/rough_linen/rough_linen_nor_gl_1k.jpg");cloth.mainTextureScale=Vector2.one*4;EditorUtility.SetDirty(cloth);
                var skin=AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Teacher/Village head.mat");var scalp=DragonBaldCrewSetup.ScalpMaterial;
                foreach(var r in rs){r.sharedMaterials=r.sharedMaterials.Select(m=>m.name.Contains("White Cloth")?cloth:m.name.Contains("Scalp")?scalp:skin).ToArray();r.updateWhenOffscreen=false;var b=r.localBounds;b.Expand(.008f);r.localBounds=b;}
                var motion=model.AddComponent<DragonCrewRowing>();motion.race=race;motion.side=side;motion.phaseOffset=row*.02f;motion.paddle=Paddle(vessel,"Crew wooden paddle");DragonCrewFootingSetup.Fit(motion);
                AttachCrewHeadwear(Bone("Head"),player,row,team??red);
            }
        }
        static void AttachCrewHeadwear(Transform headBone,bool player,int row,Material teamMat)
        {
            if(!headBone)return;
            // Equip every paddler with a woven bamboo conical hat (eliminating recycled bald heads across all 6 boats)
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonCrewHat_Bamboo.fbx");
            if(!prefab)return;
            var item=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            item.name="Crew bamboo hat";
            item.transform.position=headBone.position+Vector3.up*0.132f;
            float tilt=(row%2==0?-4f:3f);
            item.transform.rotation=Quaternion.LookRotation(Vector3.right,Vector3.up)*Quaternion.Euler(tilt,0f,0f);
            item.transform.localScale=Vector3.one*(row==0?1.02f:0.96f);
            item.transform.SetParent(headBone,true);
            StyleBlenderMaterials(item,teamMat);
        }
        static Transform Paddle(Transform parent,string name)
        {
            var root=new GameObject(name).transform;root.SetParent(parent,false);
            var shaft=Primitive("Cedar shaft",PrimitiveType.Cylinder,root,new Vector3(0,-.25f,0),new Vector3(.034f,.55f,.034f),wood,false);
            var grip=Primitive("Grip",PrimitiveType.Sphere,root,new Vector3(0,.28f,0),new Vector3(.12f,.04f,.045f),wood,false);
            var blade=Primitive("Water blade",PrimitiveType.Sphere,root,new Vector3(0,-.86f,0),new Vector3(.22f,.53f,.045f),wood,false);
            if(name.StartsWith("Player")){var c=blade.AddComponent<BoxCollider>();c.isTrigger=true;}
            var paddleAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonPaddle_Refined.fbx");
            if(paddleAsset)
            {
                // Keep original anchor transforms exact for VerifyLivePaddleGeometry and PaddlePropulsion while rendering sculpted Blender geometry.
                shaft.GetComponent<Renderer>().enabled=false;
                grip.GetComponent<Renderer>().enabled=false;
                blade.GetComponent<Renderer>().enabled=false;
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(paddleAsset);
                visual.name="Refined cedar paddle visual";
                visual.transform.SetParent(root,false);
                StyleBlenderMaterials(visual,red);
            }
            return root;
        }
        static Transform Stick(Transform parent,string name)
        {
            var root=new GameObject(name).transform;root.SetParent(parent,false);
            var stickAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonStick_Refined.fbx");
            if(stickAsset)
            {
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(stickAsset);visual.name="Sculpted drumstick";visual.transform.SetParent(root,false);
                StyleBlenderMaterials(visual,red);
                return root;
            }
            Primitive("Wooden stick",PrimitiveType.Cylinder,root,Vector3.zero,new Vector3(.025f,.21f,.025f),wood,false);Primitive("Wrapped beater",PrimitiveType.Sphere,root,Vector3.up*.20f,Vector3.one*.06f,red,false);return root;
        }
        static void BuildRiver(Transform parent,Vector3 start)
        {
            // High-resolution smooth sculpted valley mountain ridge with genuine Poly Haven mossy-rock PBR texture + normal map
            var mountainsAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonValleyMountains_HiRes.fbx");
            if(mountainsAsset)
            {
                var mountains=(GameObject)PrefabUtility.InstantiatePrefab(mountainsAsset);mountains.name="PBR Textured river valley mountains";
                mountains.transform.SetParent(parent,false);
                mountains.transform.position=new Vector3(start.x+110f,8.8f,start.z);
                foreach(var col in mountains.GetComponentsInChildren<Collider>(true))col.enabled=false;
                foreach(var mr in mountains.GetComponentsInChildren<Renderer>(true))mr.sharedMaterial=mountainRockMat;
            }
            var bannerAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonFestivalBanner.fbx");
            var realPavilionAsset=AssetDatabase.LoadAssetAtPath<GameObject>(Tai+"/Pavilion/ChinesePavilion.fbx");
            var palmSingle=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Yughues Free Palm Trees/Prefabs/PalmTreeSingleBendedTwoSided.prefab");
            var palmDual=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Yughues Free Palm Trees/Prefabs/PalmTreeDualBendedTwoSided.prefab");
            var mossRockAsset=AssetDatabase.LoadAssetAtPath<GameObject>(Tai+"/Rocks/MossRocks.fbx");
            var mossRockMat=AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Materials/Moss stone.mat")??mountainRockMat;
            var fernAsset=AssetDatabase.LoadAssetAtPath<GameObject>(HubPoly+"/fern_02/fern_02_b.fbx");
            var fernMat=Material("Riverside fern foliage",Color.white,0,.18f,HubPoly+"/fern_02/fern_02_diff_1k_rgba.png",HubPoly+"/fern_02/fern_02_nor_gl_1k.jpg");
            fernMat.SetFloat("_Mode",1f);fernMat.SetFloat("_Cutoff",0.45f);fernMat.EnableKeyword("_ALPHATEST_ON");fernMat.renderQueue=2450;EditorUtility.SetDirty(fernMat);

            foreach(int side in new[]{-1,1})
            {
                Primitive("Continuous raised river bank",PrimitiveType.Cube,parent,new Vector3(177,8.5f,start.z+side*34),new Vector3(410,4.5f,19),soil,true);
                for(int i=0;i<20;i++)
                {
                    // Mix AAA Book-of-the-Dead Conifers with photorealistic tropical riverside palms
                    GameObject treeSrc=(i%3==1&&palmSingle)?(i%2==0?palmSingle:palmDual):AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer "+(i%3==0?"Tall":i%3==1?"Medium":"Small")+" BOTD.prefab");
                    if(!treeSrc)continue;
                    var tree=(GameObject)PrefabUtility.InstantiatePrefab(treeSrc);tree.name="Riverbank tree "+side+" "+i;tree.transform.SetParent(parent,false);
                    Place(tree,new Vector3(-18+i*19,10.72f,start.z+side*(28.5f+i%3*2.8f)),9.5f+i%4*1.4f,i*63);
                    foreach(var t in tree.GetComponentsInChildren<Tree>(true))Object.DestroyImmediate(t);foreach(var r in tree.GetComponentsInChildren<BillboardRenderer>(true))r.gameObject.SetActive(false);foreach(var g in tree.GetComponentsInChildren<LODGroup>()){var levels=g.GetLODs().Where(l=>l.renderers.Any(r=>r is MeshRenderer)).Take(2).ToArray();if(levels.Length>0){levels[0].screenRelativeTransitionHeight=.14f;if(levels.Length>1)levels[1].screenRelativeTransitionHeight=.008f;g.SetLODs(levels);g.RecalculateBounds();}}
                }
                // Festival crimson linen banner poles fluttering along both riverbanks
                if(bannerAsset)
                {
                    for(int i=0;i<11;i++)
                    {
                        var banner=(GameObject)PrefabUtility.InstantiatePrefab(bannerAsset);banner.name="Festival banner "+side+" "+i;
                        banner.transform.SetParent(parent,false);
                        banner.transform.position=new Vector3(start.x-2f+i*28f,10.72f,start.z+side*25.3f);
                        banner.transform.rotation=Quaternion.Euler(0,side>0?180f:0f,0);
                        foreach(var col in banner.GetComponentsInChildren<Collider>(true))col.enabled=false;
                        StyleBlenderMaterials(banner,linenBannerMat);
                    }
                }
                // Authentic AAA multi-textured ChinesePavilion.fbx riverside grandstands (replacing bent flat-sheet placeholder!)
                if(realPavilionAsset)
                {
                    float[] pavXs={18f,172f};
                    foreach(float px in pavXs)
                    {
                        var pav=(GameObject)PrefabUtility.InstantiatePrefab(realPavilionAsset);pav.name="Authentic Chinese viewing pavilion "+side+" "+px;
                        pav.transform.SetParent(parent,false);
                        foreach(var r in pav.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(Tai+"/Materials/Pavilion "+m.name.Split('.')[0]+".mat")??wood).ToArray();
                        Place(pav,new Vector3(start.x+px,10.72f,start.z+side*29.5f),6.8f,side>0?180f:0f);
                        foreach(var col in pav.GetComponentsInChildren<Collider>(true))col.enabled=false;
                    }
                }
                // Photogrammetry mossy boulders & ferns softening the straight shoreline edge
                for(int i=0;i<15;i++)
                {
                    float rx=start.x-12f+i*21f;
                    if(mossRockAsset)
                    {
                        var rock=(GameObject)PrefabUtility.InstantiatePrefab(mossRockAsset);rock.name="Shoreline moss boulder "+side+" "+i;
                        rock.transform.SetParent(parent,false);
                        var rs=rock.GetComponentsInChildren<Renderer>();
                        for(int k=0;k<rs.Length;k++){rs[k].gameObject.SetActive(k==(i%rs.Length));rs[k].sharedMaterial=mossRockMat;}
                        Place(rock,new Vector3(rx,10.15f,start.z+side*24.2f),1.15f+(i%3)*0.45f,i*71);
                        foreach(var col in rock.GetComponentsInChildren<Collider>(true))col.enabled=false;
                    }
                    if(fernAsset)
                    {
                        var fern=(GameObject)PrefabUtility.InstantiatePrefab(fernAsset);fern.name="Shoreline fern "+side+" "+i;
                        fern.transform.SetParent(parent,false);
                        foreach(var r in fern.GetComponentsInChildren<Renderer>())r.sharedMaterial=fernMat;
                        Place(fern,new Vector3(rx+3.2f,10.68f,start.z+side*25.0f),1.05f+(i%2)*0.35f,i*47);
                        foreach(var col in fern.GetComponentsInChildren<Collider>(true))col.enabled=false;
                    }
                }
                // Buoys describe all six racing lanes without constraining the tracked player.
                var buoyAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonBuoy_Lantern.fbx");
                for(int i=0;i<31;i++)
                {
                    Vector3 bPos=new Vector3(start.x+i*10,10.02f,start.z+side*18);
                    if(buoyAsset)
                    {
                        var buoy=(GameObject)PrefabUtility.InstantiatePrefab(buoyAsset);buoy.name="Course buoy";buoy.transform.SetParent(parent,false);buoy.transform.localPosition=bPos;
                        StyleBlenderMaterials(buoy,i%2==0?red:gold);
                    }
                    else Primitive("Course buoy",PrimitiveType.Sphere,parent,bPos,new Vector3(.35f,.45f,.35f),i%2==0?red:ivory,false);
                }
            }
            var dock=Primitive("Boarding platform",PrimitiveType.Cube,parent,new Vector3(21.2f,10.97f,-27),new Vector3(9,.5f,5.5f),wood,true);
            foreach(float z in new[]{-30f,-24.6f})for(int i=0;i<7;i++){Primitive("Dock post",PrimitiveType.Cylinder,parent,new Vector3(17+i,11.5f,z),new Vector3(.13f,.55f,.13f),wood,true);}
            RenderSettings.skybox=race.skyDay;
            var sun=Object.FindObjectsOfType<Light>().FirstOrDefault(l=>l.type==LightType.Directional);if(sun){sun.intensity=1.40f;sun.color=new Color(1,.97f,.90f);sun.transform.rotation=Quaternion.Euler(38,52,0);}
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.62f,.78f,.94f);RenderSettings.ambientEquatorColor=new Color(.58f,.68f,.70f);RenderSettings.ambientGroundColor=new Color(.28f,.34f,.28f);RenderSettings.reflectionIntensity=1.0f;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=185;RenderSettings.fogEndDistance=620;RenderSettings.fogColor=new Color(.74f,.85f,.94f);DynamicGI.UpdateEnvironment();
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
                        var yarraAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonLandmark_YarraPavilion.fbx");
                        if(yarraAsset)
                        {
                            var pav=(GameObject)PrefabUtility.InstantiatePrefab(yarraAsset);pav.name="Yarra timber arch pavilion";pav.transform.SetParent(group.transform,false);
                            StyleBlenderMaterials(pav,wood);Place(pav,p,5.2f,j%2==0?0:180);
                        }
                        else { Primitive("Yarra timber viewing deck",PrimitiveType.Cube,group.transform,p,new Vector3(16,.7f,5),wood,false);for(int n=0;n<6;n++)Primitive("Viewing deck fence post",PrimitiveType.Cube,group.transform,p+new Vector3(-7+n*2.8f,.9f,2.2f),new Vector3(.15f,1.6f,.15f),wood,false); }
                    }
                    else
                    {
                        var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/Hub/Materials/Dark stone.mat")??dark;
                        var thamesAsset=AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt+"/DragonLandmark_ThamesBridge.fbx");
                        if(thamesAsset)
                        {
                            var emb=(GameObject)PrefabUtility.InstantiatePrefab(thamesAsset);emb.name="Thames stone embankment";emb.transform.SetParent(group.transform,false);
                            StyleBlenderMaterials(emb,stone);Place(emb,p,6.2f,j%2==0?0:180);
                        }
                        else { Primitive("Thames embankment",PrimitiveType.Cube,group.transform,p+Vector3.up*.3f,new Vector3(23,1.2f,5),stone,false);for(int n=0;n<9;n++)Primitive("Thames balustrade",PrimitiveType.Cylinder,group.transform,p+new Vector3(-10+n*2.5f,1.5f,-2),new Vector3(.2f,.7f,.2f),stone,false);Primitive("Thames parapet",PrimitiveType.Cube,group.transform,p+new Vector3(0,2.2f,-2),new Vector3(23,.15f,.4f),stone,false); }
                    }
                }
                group.SetActive(i==0);
            }
        }
        static void StyleBlenderMaterials(GameObject go,Material accent)
        {
            var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/Hub/Materials/Dark stone.mat")??dark;
            var nearHill=Material("Mountain near foothills",new Color(.18f,.32f,.25f),0,.08f);
            var farPeak=Material("Mountain far karst",new Color(.26f,.31f,.39f),0,.05f);
            var mistPeak=Material("Mountain mist horizon",new Color(.46f,.42f,.44f),0,.03f);
            var reedMat=Material("Lakeside reed foliage",new Color(.20f,.44f,.18f),0,.16f);
            var lotusMat=Material("Lakeside lotus pink",new Color(.96f,.52f,.64f),0,.35f);
            foreach(var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials=r.sharedMaterials.Select(m=>{
                    string n=m?m.name:"";
                    if(n.Contains("MountainNear"))return nearHill;
                    if(n.Contains("MountainFar"))return farPeak;
                    if(n.Contains("MountainMist"))return mistPeak;
                    if(n.Contains("BambooLeaf")||n.Contains("LotusPad"))return reedMat;
                    if(n.Contains("LotusPink"))return lotusMat;
                    if(n.Contains("Flame")||n.Contains("Glow")||n.Contains("OrbCore"))return glowLantern;
                    if(n.Contains("Brass")||n.Contains("Gold"))return gold;
                    if(n.Contains("Bamboo"))return bambooMat;
                    if(n.Contains("Roof"))return roofMat;
                    if(n.Contains("Stone")||n.Contains("Iron")||n.Contains("Onyx"))return stone;
                    if(n.Contains("Hide")||n.Contains("Ivory"))return ivory;
                    if(n.Contains("Cedar"))return wood;
                    if(n.Contains("Banner")||n.Contains("TeamHeadband")||n.Contains("Crimson")||n.Contains("Vermilion"))return accent?accent:red;
                    return wood;
                }).ToArray();
            }
        }
        static GameObject Primitive(string name,PrimitiveType type,Transform parent,Vector3 at,Vector3 scale,Material mat,bool collider)
        {var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=at;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;if(!collider)Object.DestroyImmediate(go.GetComponent<Collider>());return go;}
        static Material SkyMaterial(string name,string hdrPath,float exposure,float rotation)
        {
            string path=Root+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Skybox/Panoramic"));AssetDatabase.CreateAsset(mat,path);}
            var tex=AssetDatabase.LoadAssetAtPath<Texture>(hdrPath);
            if(tex)mat.SetTexture("_MainTex",tex);
            mat.SetFloat("_Exposure",exposure);mat.SetFloat("_Rotation",rotation);mat.SetFloat("_Mapping",1);
            EditorUtility.SetDirty(mat);return mat;
        }
        static Material Material(string name,Color color,float metallic,float smooth,string texture="",string normal="")
        {
            string path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}mat.color=color;mat.SetFloat("_Metallic",metallic);mat.SetFloat("_Glossiness",smooth);if(texture!="")mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
            if(normal!="")
            {
                var imp=AssetImporter.GetAtPath(normal) as TextureImporter;
                if(imp&&imp.textureType!=TextureImporterType.NormalMap){imp.textureType=TextureImporterType.NormalMap;imp.SaveAndReimport();}
                mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.65f);
            }
            EditorUtility.SetDirty(mat);return mat;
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
