using System.Linq;
using CulturalRoaming;
using TMPro;
using UnityEditor;
using UnityEngine;
public static class BuildPagodaFortuneStation
{
    const string Folder="Assets/CulturalRoaming/Chinese/PagodaFortune/";
    static Transform root;static TMP_FontAsset font;
    [MenuItem("Cultural Roaming/Environment/Build Pagoda Fortune Station")]
    public static void Build()
    {
        var old=GameObject.Find("Pagoda Fortune Stick Station");if(old)Undo.DestroyObjectImmediate(old);
        var group=new GameObject("Pagoda Fortune Stick Station");root=group.transform;root.SetParent(GameObject.Find("Chinese track").transform,true);Undo.RegisterCreatedObjectUndo(group,"Build pagoda prayer and fortune station");
        font=Object.FindObjectsOfType<BuddhistPrayerZone>().First(z=>z.scriptureFont).scriptureFont;
        var wood=Mat("Altar Dark Wood",new Color(.20f,.085f,.034f),.2f);var bamboo=Mat("Warm Bamboo Slips",new Color(.67f,.44f,.21f),.14f);
        var lacquer=Mat("Fortune Cylinder Red Lacquer",new Color(.36f,.045f,.022f),.22f);var gold=Mat("Fortune Bronze Bands",new Color(.58f,.36f,.10f),.3f);var cloth=Mat("Altar Green Runner",new Color(.07f,.14f,.10f),.08f);
        var table=new GameObject("Pagoda offering table").transform;table.SetParent(root,false);table.position=new Vector3(501.65f,3.35f,49.35f);
        Box(table,"Solid tabletop",new Vector3(0,.81f,0),new Vector3(1.48f,.09f,.58f),wood,true);
        Box(table,"Table apron",new Vector3(0,.69f,0),new Vector3(1.32f,.16f,.45f),wood,false);
        Box(table,"Green altar runner",new Vector3(0,.86f,0),new Vector3(.72f,.008f,.57f),cloth,false);
        foreach(float x in new[]{-.62f,.62f})foreach(float z in new[]{-.19f,.19f})Box(table,"Altar table leg",new Vector3(x,.38f,z),new Vector3(.075f,.76f,.075f),wood,true);
        foreach(float x in new[]{-.61f,.61f})Box(table,"Leg stretcher",new Vector3(x,.18f,0),new Vector3(.045f,.045f,.39f),wood,false);
        Box(table,"Front brass inlay",new Vector3(0,.71f,-.232f),new Vector3(.60f,.008f,.005f),gold,false);
        var cylinder=new GameObject("Pagoda fortune-stick cylinder",typeof(BoxCollider),typeof(Rigidbody)).transform;cylinder.SetParent(root,false);cylinder.position=new Vector3(502.03f,4.365f,49.35f);
        cylinder.GetComponent<BoxCollider>().size=new Vector3(.206f,.30f,.206f);var body=cylinder.GetComponent<Rigidbody>();body.mass=.32f;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.drag=.4f;body.angularDrag=1.5f;
        for(int i=0;i<32;i++){
            float a=i*Mathf.PI*2/32;var stave=Box(cylinder,"Cylinder wooden stave",new Vector3(Mathf.Sin(a)*.095f,0,Mathf.Cos(a)*.095f),new Vector3(.0198f,.30f,.014f),lacquer,false);stave.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
            foreach(float y in new[]{-.128f,.128f}){var band=Box(cylinder,"Bronze rim band",new Vector3(Mathf.Sin(a)*.104f,y,Mathf.Cos(a)*.104f),new Vector3(.0208f,.014f,.005f),gold,false);band.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);}
        }
        var baseDisc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);baseDisc.name="Closed wooden base";baseDisc.transform.SetParent(cylinder,false);baseDisc.transform.localPosition=new Vector3(0,-.145f,0);baseDisc.transform.localScale=new Vector3(.202f,.006f,.202f);baseDisc.GetComponent<Renderer>().sharedMaterial=lacquer;Object.DestroyImmediate(baseDisc.GetComponent<Collider>());
        var random=new System.Random(36);for(int i=0;i<21;i++){float a=i*2.39996f;float radius=.065f*Mathf.Sqrt((i+.5f)/21f);var slip=Box(cylinder,"Bamboo slip "+(i+1),new Vector3(Mathf.Cos(a)*radius,.065f+(float)random.NextDouble()*.025f,Mathf.Sin(a)*radius),new Vector3(.012f,.40f,.006f),bamboo,false);slip.localRotation=Quaternion.Euler((float)random.NextDouble()*7-3.5f,i*23,0);}
        var label=new GameObject("求籤 cylinder lettering",typeof(TextMeshPro));label.transform.SetParent(cylinder,false);label.transform.localPosition=new Vector3(0,0,-.108f);var t=label.GetComponent<TextMeshPro>();t.font=font;t.text="求\n籤";t.fontSize=.55f;t.rectTransform.sizeDelta=new Vector2(.11f,.16f);t.alignment=TextAlignmentOptions.Center;t.color=new Color(.97f,.77f,.35f);
        for(int i=0;i<3;i++){var slip=Box(table,"Resting bamboo slip "+(i+1),new Vector3(-.43f+i*.065f,.87f,-.025f),new Vector3(.018f,.008f,.32f),bamboo,true);slip.localRotation=Quaternion.Euler(0,-16+i*12,0);}
        var prayer=new GameObject("Pagoda prayer position").transform;prayer.SetParent(root,false);prayer.position=new Vector3(501.65f,3.36f,48.02f);
        var border=new GameObject("Golden prayer rectangle",typeof(LineRenderer)).GetComponent<LineRenderer>();border.transform.SetParent(prayer,false);border.useWorldSpace=false;border.loop=true;border.positionCount=4;border.widthMultiplier=.017f;border.SetPositions(new[]{new Vector3(-.66f,.012f,-.49f),new Vector3(-.66f,.012f,.49f),new Vector3(.66f,.012f,.49f),new Vector3(.66f,.012f,-.49f)});var line=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Golden Prayer Marker.mat");if(!line){line=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(line,Folder+"Golden Prayer Marker.mat");}border.sharedMaterial=line;border.startColor=border.endColor=new Color(.9f,.69f,.23f,.8f);border.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var target=new GameObject("Pagoda Buddha focus").transform;target.SetParent(root,false);target.position=new Vector3(501.66f,4.07f,50.2f);
        var activity=group.AddComponent<PagodaFortuneInteraction>();activity.cylinder=cylinder;activity.prayerAnchor=prayer;activity.altarTarget=target;activity.font=font;
        var warm=new GameObject("Pagoda warm altar illumination",typeof(Light)).GetComponent<Light>();warm.transform.SetParent(root,false);warm.transform.position=new Vector3(501.6f,5.15f,49.0f);warm.type=LightType.Point;warm.range=5;warm.color=new Color(1,.77f,.45f);warm.intensity=1.3f;warm.shadows=LightShadows.None;
        AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(group.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Selection.activeGameObject=group;
    }
    static Material Mat(string name,Color colour,float gloss){var path=Folder+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}mat.color=colour;mat.SetFloat("_Glossiness",gloss);EditorUtility.SetDirty(mat);return mat;}
    static Transform Box(Transform parent,string name,Vector3 position,Vector3 size,Material mat,bool solid){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;if(!solid)Object.DestroyImmediate(g.GetComponent<Collider>());return g.transform;}
}
