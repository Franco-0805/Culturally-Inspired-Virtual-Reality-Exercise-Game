using System;using System.IO;using System.Linq;using System.Text;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
[InitializeOnLoad] static class UpgradeChineseTemple
{
 const string Root="Assets/CulturalRoaming/Chinese/";
 static UpgradeChineseTemple(){EditorApplication.update+=Run;}
 static void Run(){const string req="Library/CulturalRoaming/upgrade-chinese-temple.request";if(!File.Exists(req)||EditorApplication.isPlaying||EditorApplication.isCompiling)return;File.Delete(req);try{
  Directory.CreateDirectory("Library/CulturalRoaming/TempleUpgradeBackup");var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(!string.IsNullOrEmpty(scene.path))File.Copy(scene.path,"Library/CulturalRoaming/TempleUpgradeBackup/BeforeTempleUpgrade.unity",true);
  Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Upgrade Chinese mountain gate and temple incense");int group=Undo.GetCurrentGroup();
  var gateParent=GameObject.Find("Mountain Gate");if(!gateParent)throw new Exception("Mountain Gate placeholder not found");
  var gate=Instance("Chinese Archway",Root+"chinese-archway/source/chinese_archway.fbx",gateParent.transform);
  gate.transform.rotation=Quaternion.Euler(0,90,0);gate.transform.localScale=Vector3.one;ScaleHeight(gate,6.4f);Place(gate,new Vector3(500,.16f,-27));
  var gateMat=Pbr("chinese-archway","Archway Gate", "textures/chinese_archway_gate_BaseColor.png","textures/chinese_archway_gate_Normal.png","UnityMaterials/gate_MetallicSmoothness.png","UnityMaterials/gate_Occlusion.png");
  var roofMat=Pbr("chinese-archway","Archway Roof", "textures/chinese_archway_roof_BaseColor.png","textures/chinese_archway_roof_Normal.png","UnityMaterials/roof_MetallicSmoothness.png","UnityMaterials/roof_Occlusion.png");
  foreach(var r in gate.GetComponentsInChildren<Renderer>())r.sharedMaterial=r.name.Contains("33")?roofMat:gateMat;
  foreach(var f in gate.GetComponentsInChildren<MeshFilter>())if(f.sharedMesh&&!f.GetComponent<Collider>()){var c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;}
  foreach(Transform child in gateParent.transform)if(child.gameObject!=gate&&(child.name=="Gate post"||child.name=="Gate beam"||child.name=="Gate roof")){Undo.RecordObject(child.gameObject,"Replace primitive mountain gate");child.gameObject.SetActive(false);}
  var props=GameObject.Find("Chinese Temple Incense");if(!props){props=new GameObject("Chinese Temple Incense");Undo.RegisterCreatedObjectUndo(props,"Temple incense group");}
  var dragon=Instance("Dragon Incense Urn - Hall Centre",Root+"bronze-dragon-incense-urn-scaniverse/source/241118_Dragon Incense Urn.fbx",props.transform);
  dragon.transform.rotation=Quaternion.identity;dragon.transform.localScale=Vector3.one;ScaleHeight(dragon,1.45f);
  float floor=HallFloor();Place(dragon,new Vector3(499.3f,floor,23.5f));
  var dm=Simple("bronze-dragon-incense-urn-scaniverse","Dragon Urn Bronze",Texture(Root+"bronze-dragon-incense-urn-scaniverse/textures/texture.jpeg"));dm.SetFloat("_Metallic",.28f);dm.SetFloat("_Glossiness",.24f);foreach(var r in dragon.GetComponentsInChildren<Renderer>())r.sharedMaterial=dm;Solid(dragon);
  var altar=GameObject.Find("chinese_commode (1)");if(!altar)throw new Exception("Bodhisattva altar table not found");var table=BoundsOf(altar);
  var burner=Instance("Incense Burner - Bodhisattva Altar",Root+"chinese-incense-burner-lowpory-material-test/source/xianglu_low.fbx",props.transform);
  burner.transform.rotation=Quaternion.Euler(0,180,0);burner.transform.localScale=Vector3.one;float width=Mathf.Max(BoundsOf(burner).size.x,BoundsOf(burner).size.z);burner.transform.localScale*=.58f/width;Place(burner,new Vector3(table.center.x,table.max.y+.008f,29.46f));
  var bm=Pbr("chinese-incense-burner-lowpory-material-test","Altar Incense Bronze","textures/xianglu_t_albedo.jpg","textures/xianglu_t_normal.png","UnityMaterials/Burner_MetallicSmoothness.png","textures/xianglu_t_AO.jpg");bm.SetFloat("_GlossMapScale",.6f);foreach(var r in burner.GetComponentsInChildren<Renderer>())r.sharedMaterial=bm;Solid(burner);
  Physics.SyncTransforms();
  var report=new StringBuilder();report.AppendLine("Gate "+BoundsOf(gate));report.AppendLine("Dragon "+BoundsOf(dragon)+" floor="+floor);report.AppendLine("Altar burner "+BoundsOf(burner)+" tableTop="+table.max.y);
  var hits=Physics.CapsuleCastAll(new Vector3(500,.5f,-31),new Vector3(500,1.7f,-31),.28f,Vector3.forward,8,~0,QueryTriggerInteraction.Ignore);
  if(hits.Any(h=>h.collider&&h.collider.transform.IsChildOf(gate.transform)))throw new Exception("New archway blocks the central walking route");
  if(Mathf.Abs(BoundsOf(burner).min.y-table.max.y)>.025f)throw new Exception("Altar burner is floating or intersecting table");
  var b=BoundsOf(burner);if(b.min.x<table.min.x||b.max.x>table.max.x||b.min.z<table.min.z||b.max.z>table.max.z)throw new Exception("Altar burner extends beyond table");
  var fish=GameObject.Find("muyu");if(fish&&b.Intersects(BoundsOf(fish)))throw new Exception("Incense burner overlaps wooden fish");
  foreach(var g in new[]{gate,dragon,burner})foreach(var r in g.GetComponentsInChildren<Renderer>())if(!r.sharedMaterial||!r.sharedMaterial.mainTexture)throw new Exception("Missing material texture on "+r.name);
  report.AppendLine("PASS: centre gate passage clear; tabletop contact verified; wooden fish clear; all renderers textured");
  Undo.CollapseUndoOperations(group);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(req+".result",report.ToString());
 }catch(Exception e){File.WriteAllText(req+".result","FAIL "+e);}}
 static GameObject Instance(string name,string path,Transform parent){var g=GameObject.Find(name);if(!g){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!prefab)throw new Exception("Missing asset "+path);g=(GameObject)PrefabUtility.InstantiatePrefab(prefab);g.name=name;Undo.RegisterCreatedObjectUndo(g,"Place "+name);}Undo.RecordObject(g.transform,"Position "+name);g.transform.SetParent(parent,true);return g;}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();if(rs.Length==0)throw new Exception("No renderers "+g.name);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static void ScaleHeight(GameObject g,float height){g.transform.localScale*=height/BoundsOf(g).size.y;}
 static void Place(GameObject g,Vector3 bottomCentre){var b=BoundsOf(g);g.transform.position+=bottomCentre-new Vector3(b.center.x,b.min.y,b.center.z);}
 static float HallFloor(){var hits=Physics.RaycastAll(new Vector3(499.3f,2.5f,23.5f),Vector3.down,4,~0,QueryTriggerInteraction.Ignore);var floors=hits.Where(h=>h.collider&&!h.collider.transform.IsChildOf(GameObject.Find("Chinese Temple Incense").transform)&&h.normal.y>.9f&&h.point.y<.8f).OrderByDescending(h=>h.point.y).ToArray();return floors.Length>0?floors[0].point.y:.02f;}
 static void Solid(GameObject g){var c=g.GetComponent<BoxCollider>();if(!c)c=g.AddComponent<BoxCollider>();var b=BoundsOf(g);var min=Vector3.one*float.PositiveInfinity;var max=-min;for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++){var p=g.transform.InverseTransformPoint(new Vector3(x==0?b.min.x:b.max.x,y==0?b.min.y:b.max.y,z==0?b.min.z:b.max.z));min=Vector3.Min(min,p);max=Vector3.Max(max,p);}c.center=(min+max)*.5f;c.size=max-min;}
 static Texture2D Texture(string path,bool normal=false,bool linear=false){var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(!importer)throw new Exception("Missing texture "+path);bool changed=false;var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;if(importer.textureType!=type){importer.textureType=type;changed=true;}if(!normal&&importer.sRGBTexture==linear){importer.sRGBTexture=!linear;changed=true;}if(changed)importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
 static Material Simple(string folder,string name,Texture2D albedo){var dir=Root+folder+"/UnityMaterials";if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder(Root+folder,"UnityMaterials");var path=dir+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}m.color=Color.white;m.mainTexture=albedo;EditorUtility.SetDirty(m);return m;}
 static Material Pbr(string folder,string name,string albedo,string normal,string packed,string ao){var p=Root+folder+"/";var m=Simple(folder,name,Texture(p+albedo));m.SetTexture("_BumpMap",Texture(p+normal,true));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.65f);m.SetTexture("_MetallicGlossMap",Texture(p+packed,false,true));m.EnableKeyword("_METALLICGLOSSMAP");m.SetFloat("_GlossMapScale",.75f);m.SetTexture("_OcclusionMap",Texture(p+ao,false,true));m.SetFloat("_OcclusionStrength",.8f);return m;}
}
