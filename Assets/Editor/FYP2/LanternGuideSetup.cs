#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Lantern;
using FYP2.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class LanternGuideSetup
    {
        const string Root="Assets/FYP2/LanternGarden/Guide";
        const string Teacher="Assets/FYP2/TaiChi/Art/Teacher";
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before adding the guide.");
            var scene=EditorSceneManager.GetActiveScene();if(scene.isDirty)EditorSceneManager.SaveScene(scene);
            if(scene.path!=LanternSceneBuilder.ScenePath)EditorSceneManager.OpenScene(LanternSceneBuilder.ScenePath);
            Directory.CreateDirectory(Root);AssetDatabase.Refresh();
            var game=Object.FindObjectOfType<LanternGardenGame>();
            var old=GameObject.Find("Lantern festival guide and torch");if(old)Object.DestroyImmediate(old);
            var oldLogic=game.GetComponent<LanternFestivalGuide>();if(oldLogic)Object.DestroyImmediate(oldLogic);
            var logic=game.gameObject.AddComponent<LanternFestivalGuide>();logic.game=game;
            var root=new GameObject("Lantern festival guide and torch").transform;
            var npc=new GameObject("Festival host - Hipuff Village head adapted").transform;npc.SetParent(root,false);npc.position=new Vector3(-2f,0,-2.5f);logic.npc=npc;
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Teacher+"/WhiteMaster/TaiChiMasterWhite.fbx");
            var model=(GameObject)PrefabUtility.InstantiatePrefab(asset);model.transform.SetParent(npc,false);
            Transform Bone(string name)=>model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
            var lateral=Vector3.ProjectOnPlane(Bone("UpperArm_R").position-Bone("UpperArm_L").position,Vector3.up);
            model.transform.rotation=Quaternion.FromToRotation(lateral.normalized,Vector3.left)*model.transform.rotation;
            Bounds Bounds(){var rs=model.GetComponentsInChildren<SkinnedMeshRenderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
            model.transform.localScale*=1.76f/Bounds().size.y;var bounds=Bounds();model.transform.position+=npc.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            var cloth=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Indigo festival linen.mat");if(!cloth){cloth=new Material(AssetDatabase.LoadAssetAtPath<Material>(Teacher+"/WhiteMaster/White practice linen.mat"));AssetDatabase.CreateAsset(cloth,Root+"/Indigo festival linen.mat");}cloth.color=new Color(.13f,.24f,.29f);EditorUtility.SetDirty(cloth);
            var skin=AssetDatabase.LoadAssetAtPath<Material>(Teacher+"/Village head.mat");var scalp=AssetDatabase.LoadAssetAtPath<Material>(Teacher+"/WhiteMaster/Blended uncovered scalp.mat");
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()){r.sharedMaterials=r.sharedMaterials.Select(m=>m.name.Contains("White Cloth")?cloth:m.name.Contains("Scalp")?scalp:skin).ToArray();r.updateWhenOffscreen=true;var b=r.localBounds;b.Expand(1);r.localBounds=b;}
            foreach(string side in new[]{"L","R"})
            {
                var arm=Bone("UpperArm_"+side);var elbow=Bone("Forearm_"+side);var hand=Bone("Hand_"+side);
                var toward=new Vector3(arm.position.x<npc.position.x?-.13f:.13f,-.36f,-.10f);
                arm.rotation=Quaternion.FromToRotation(elbow.position-arm.position,toward.normalized)*arm.rotation;
                elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,new Vector3(0,-.26f,-.15f).normalized)*elbow.rotation;
            }
            foreach(string side in new[]{"L","R"})
            {
                var thigh=Bone("Thigh_"+side);var shin=Bone("Shin_"+side);var foot=Bone("Foot_"+side);
                if(thigh&&shin)thigh.rotation=Quaternion.FromToRotation(shin.position-thigh.position,Vector3.down)*thigh.rotation;
                if(shin&&foot)shin.rotation=Quaternion.FromToRotation(foot.position-shin.position,Vector3.down)*shin.rotation;
            }
            model.transform.localScale*=1.76f/Bounds().size.y;bounds=Bounds();model.transform.position+=npc.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            var idle=npc.gameObject.AddComponent<FestivalNpcIdle>();idle.head=Bone("Head");idle.spine=Bone("Spine");idle.rightArm=Bone("UpperArm_R");idle.player=game.head;
            logic.guidePanel=GardenUI.Canvas("Festival guide dialogue",root,new Vector2(1000,500),.00105f,game.head.GetComponent<Camera>(),game.font);logic.guidePanel.transform.position=new Vector3(-2f,2.1f,-2.95f);
            GardenUI.Box("Background",logic.guidePanel.transform,Vector2.zero,new Vector2(1000,500),new Color(.025f,.047f,.058f,.84f),true);
            GardenUI.Text("Guide title",logic.guidePanel.transform,"FESTIVAL GUIDE / 灯会引导员",new Vector2(0,190),new Vector2(920,60),38,game.font,GardenUI.Gold);
            logic.guidance=GardenUI.Text("Guide instruction",logic.guidePanel.transform,"",new Vector2(0,30),new Vector2(920,225),36,game.font,GardenUI.Paper);
            logic.takeButton=GardenUI.Button("Take torch",logic.guidePanel.transform,"TAKE TORCH",new Vector2(0,-166),new Vector2(920,70),game.font,true);
            logic.recallButton=GardenUI.Button("Return torch",logic.guidePanel.transform,"RETURN TORCH",new Vector2(0,-166),new Vector2(920,70),game.font);
            var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/LanternGarden/Art/Materials/Weathered cedar.mat");
            var brass=AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/LanternGarden/Art/Materials/Aged lantern brass.mat");
            Cube("Torch stand",root,new Vector3(-1.1f,.44f,-2.5f),new Vector3(.55f,.88f,.55f),wood);
            var torch=new GameObject("Festival hand torch");torch.transform.SetParent(root,false);torch.transform.position=new Vector3(-1.1f,.92f,-2.5f);
            var rb=torch.AddComponent<Rigidbody>();rb.mass=.22f;rb.isKinematic=true;rb.useGravity=false;
            var collider=torch.AddComponent<CapsuleCollider>();collider.radius=.055f;collider.height=.7f;collider.center=Vector3.up*.3f;
            var grab=torch.AddComponent<XRGrabInteractable>();grab.movementType=XRBaseInteractable.MovementType.Kinematic;grab.throwOnDetach=false;
            var grip=new GameObject("Natural hand grip").transform;grip.SetParent(torch.transform,false);grip.localPosition=Vector3.up*.18f;grab.attachTransform=grip;
            Lathe("Turned wood torch shaft",torch.transform,new[]{new Vector2(.025f,0),new Vector2(.035f,.03f),new Vector2(.023f,.45f),new Vector2(.036f,.50f)},wood);
            Lathe("Torch fire basket",torch.transform,new[]{new Vector2(.035f,.45f),new Vector2(.045f,.49f),new Vector2(.072f,.60f),new Vector2(.075f,.62f),new Vector2(.064f,.625f),new Vector2(.039f,.49f)},brass);
            var fire=new GameObject("Living torch flame");fire.transform.SetParent(torch.transform,false);fire.transform.localPosition=Vector3.up*.60f;fire.transform.localRotation=Quaternion.Euler(-90,0,0);
            var particles=fire.AddComponent<ParticleSystem>();var main=particles.main;main.startLifetime=new ParticleSystem.MinMaxCurve(.25f,.5f);main.startSpeed=new ParticleSystem.MinMaxCurve(.2f,.5f);main.startSize=new ParticleSystem.MinMaxCurve(.075f,.13f);main.startColor=new Color(1,.55f,.12f,.8f);main.maxParticles=35;main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var emission=particles.emission;emission.rateOverTime=55;var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=9;shape.radius=.035f;
            var colors=particles.colorOverLifetime;colors.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(1,.8f,.28f),0),new GradientColorKey(new Color(1,.2f,.02f),1)},new[]{new GradientAlphaKey(.8f,0),new GradientAlphaKey(0,1)});colors.color=gradient;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=FlameMaterial();
            var light=fire.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.58f,.19f);light.intensity=1.5f;light.range=3.6f;light.shadows=LightShadows.None;
            var component=torch.AddComponent<FestivalTorch>();component.grab=grab;component.fireLight=light;component.flame=fire.transform;logic.torch=component;
            game.sessionPanel.briefing=new LocalizedText("Meet the festival guide and take a torch.\\nCarry it to three lanterns and solve their riddles.\\nThree rounds, nine discoveries.","认识灯会引导员，领取一支火把。\\n带着火把寻找三盏灯笼，解开谜题。\\n共三轮、九道题。");
            game.sessionPanel.tutorial=new LocalizedText("1. Take the torch from the guide (left hand).\\n2. Walk close to a numbered lantern.\\n3. Use the other controller to choose an answer.\\nCorrect answers light the lantern. Keep your torch between rounds.","1. 在引导员处领取火把（左手）。\\n2. 走近带编号的灯笼。\\n3. 用另一只手柄点选答案。\\n答对点亮灯笼，下一轮无需重新领取。");
            // Keep real line breaks in serialized teaching copy.
            game.sessionPanel.briefing.english=game.sessionPanel.briefing.english.Replace("\\n","\n");game.sessionPanel.briefing.chinese=game.sessionPanel.briefing.chinese.Replace("\\n","\n");
            game.sessionPanel.tutorial.english=game.sessionPanel.tutorial.english.Replace("\\n","\n");game.sessionPanel.tutorial.chinese=game.sessionPanel.tutorial.chinese.Replace("\\n","\n");
            foreach(var c in model.GetComponentsInChildren<Component>(true))if(c&&PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);EditorSceneManager.SaveScene(game.gameObject.scene);AssetDatabase.SaveAssets();
        }
        static void Cube(string name,Transform parent,Vector3 at,Vector3 scale,Material material){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.position=at;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;}
        static void Lathe(string name,Transform parent,Vector2[] profile,Material material)
        {
            const int n=24;var v=new Vector3[profile.Length*(n+1)];var uv=new Vector2[v.Length];var t=new int[(profile.Length-1)*n*6];
            for(int y=0;y<profile.Length;y++)for(int x=0;x<=n;x++){int i=y*(n+1)+x;float a=x*Mathf.PI*2/n;v[i]=new Vector3(Mathf.Sin(a)*profile[y].x,profile[y].y,Mathf.Cos(a)*profile[y].x);uv[i]=new Vector2(x/(float)n,profile[y].y*3);if(y==profile.Length-1||x==n)continue;int k=(y*n+x)*6;t[k]=i;t[k+1]=i+1;t[k+2]=i+n+1;t[k+3]=i+1;t[k+4]=i+n+2;t[k+5]=i+n+1;}
            var mesh=new Mesh{name=name};mesh.vertices=v;mesh.uv=uv;mesh.triangles=t;mesh.RecalculateNormals();mesh.RecalculateBounds();string path=Root+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=material;
        }
        static Material FlameMaterial()
        {
            string path=Root+"/Torch flame.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);for(int y=0;y<32;y++)for(int x=0;x<32;x++){float a=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15.5f);texture.SetPixel(x,y,new Color(1,1,1,a*a));}texture.Apply();AssetDatabase.CreateAsset(texture,Root+"/Soft flame particle.asset");
            m=new Material(Shader.Find("Particles/Standard Unlit"));m.mainTexture=texture;m.SetFloat("_Mode",2);m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.One);m.SetInt("_ZWrite",0);m.EnableKeyword("_ALPHABLEND_ON");m.renderQueue=3000;AssetDatabase.CreateAsset(m,path);return m;
        }
    }
}
#endif
