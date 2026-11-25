using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
public static class InstallCoastalAnimals {
 static InstallCoastalAnimals(){EditorApplication.update+=Run;}
 static void Run(){
  const string rq="Library/CulturalRoaming/install-coastal-animals.request";
  if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
  try {
   var m=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
   var area=m.malayArea.transform;if(area.Find("Coastal Wildlife")){File.WriteAllText("Library/CulturalRoaming/install-coastal-animals.result","Already installed");File.Delete(rq);return;}
   string[] paths={"Assets/chicken-rigged.fbx","Assets/seagull/source/Sketchfab_2022_02_14_15_08_30.blend"};
   var assets=paths.Select(p=>AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToArray();
   if(assets.Any(x=>!x))throw new Exception("Missing animal model");
   var clips=paths.Select(p=>AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray()).ToArray();
   var chicken=clips[0].FirstOrDefault(x=>x.name.Contains("pecking")); var bird=clips[1].FirstOrDefault();
   if(!chicken||!bird)throw new Exception("Animal animation missing");
   var parent=new GameObject("Coastal Wildlife").transform;parent.SetParent(area,false);Undo.RegisterCreatedObjectUndo(parent.gameObject,"Add wildlife");
   var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/seagull/textures/Seagull-Base_Color.png");
   const string materialPath="Assets/seagull/Seagull Coastal.mat";
   var mat=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
   if(!mat&&texture){mat=new Material(Shader.Find("Standard"));mat.mainTexture=texture;mat.name="Seagull Coastal";AssetDatabase.CreateAsset(mat,materialPath);}
   for(int i=0;i<5;i++){
    bool flying=i>=3;var root=new GameObject(flying?"Seagull "+(i-2):"Village Chicken "+(i+1));root.transform.SetParent(parent,false);
    var model=(GameObject)PrefabUtility.InstantiatePrefab(assets[flying?1:0]);model.transform.SetParent(root.transform,false);
    var renderers=model.GetComponentsInChildren<Renderer>(true); if(renderers.Length==0)throw new Exception("Animal has no renderer");
    var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
    float scale=(flying?1.05f:.55f)/Mathf.Max(flying?bounds.size.x:bounds.size.y,.01f);
    model.transform.localScale*=scale;
    bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
    model.transform.localPosition+=new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
    foreach(var collider in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(collider);
    if(flying&&mat)foreach(var r in renderers){var ms=r.sharedMaterials;for(int j=0;j<ms.Length;j++)ms[j]=mat;r.sharedMaterials=ms;}
    root.transform.position=flying?new Vector3(i==3?231:272,7+i,32):new Vector3(229+i*1.15f,.02f,-20+i*.6f);
    root.transform.rotation=Quaternion.Euler(0,i*65,0);
    var motion=root.AddComponent<CoastalAnimalMotion>();motion.animator=model.GetComponentInChildren<Animator>();if(!motion.animator)motion.animator=model.AddComponent<Animator>();
    motion.clip=flying?bird:chicken;motion.flying=flying;motion.radius=5+i;motion.speed=1.8f;motion.phase=i*2.3f;
   }
   EditorSceneManager.MarkSceneDirty(m.gameObject.scene);EditorSceneManager.SaveScene(m.gameObject.scene);AssetDatabase.SaveAssets();
   File.WriteAllText("Library/CulturalRoaming/install-coastal-animals.result","Installed 3 chickens and 2 gulls. Chicken clip="+chicken.name+" gull clip="+bird.name);File.Delete(rq);
  }catch(Exception e){File.WriteAllText("Library/CulturalRoaming/install-coastal-animals.result",e.ToString());File.Delete(rq);Debug.LogException(e);}
 }
}
