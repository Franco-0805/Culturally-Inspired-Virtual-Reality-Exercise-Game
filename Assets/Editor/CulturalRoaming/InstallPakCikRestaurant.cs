using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] public static class InstallPakCikRestaurant {
 static InstallPakCikRestaurant(){EditorApplication.update+=Run;}
 static AnimationClip Clip(string p){return AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));}
 static void Run(){
 const string req="Library/CulturalRoaming/install-pakcik-restaurant.request";
 if(!File.Exists(req)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 try{
 var m=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 var guide=m.malayArea.GetComponentInChildren<RestaurantFoodGuide>(true);if(!guide)throw new Exception("Restaurant guide missing");
 var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pakcik-malay-bargain/source/Talking.fbx");
 var standing=Clip("Assets/pakcik-malay-bargain/animation/Standing W_Briefcase Idle.fbx");var salute=Clip("Assets/pakcik-malay-bargain/animation/Salute.fbx");var talk=Clip("Assets/pakcik-malay-bargain/animation/Talking.fbx");var talk1=Clip("Assets/pakcik-malay-bargain/animation/Talking (1).fbx");
 if(!prefab||!standing||!salute||!talk||!talk1)throw new Exception("Character or animation clip unavailable");
 var existing=guide.transform.Find("PakCik Restaurant Model");
 if(existing){File.WriteAllText("Library/CulturalRoaming/install-pakcik-restaurant.result","Already installed");File.Delete(req);return;}
 var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab);model.name="PakCik Restaurant Model";model.transform.SetParent(guide.transform,false);Undo.RegisterCreatedObjectUndo(model,"Add restaurant character");
 var animator=model.GetComponent<Animator>();if(!animator)animator=model.AddComponent<Animator>();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
 foreach(var c in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
 foreach(var c in model.GetComponentsInChildren<Camera>(true))c.enabled=false;
 var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/pakcik-malay-bargain/textures/texture_0.png");
 const string materialPath="Assets/pakcik-malay-bargain/PakCik Restaurant.mat";
 var mat=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
 if(!mat&&texture){mat=new Material(Shader.Find("Standard"));mat.name="PakCik Restaurant";mat.mainTexture=texture;AssetDatabase.CreateAsset(mat,materialPath);}
 var rs=model.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)throw new Exception("Character mesh not found");
 if(mat)foreach(var r in rs){var materials=r.sharedMaterials;for(int i=0;i<materials.Length;i++)materials[i]=mat;r.sharedMaterials=materials;}
 var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
 float scale=1.75f/Mathf.Max(b.size.y,.01f);model.transform.localScale*=scale;
 b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
 model.transform.position+=new Vector3(guide.transform.position.x-b.center.x,.56f-b.min.y,guide.transform.position.z-b.center.z);
 var old=guide.transform.Find("Tunku Model");if(old){Undo.RecordObject(old.gameObject,"Hide old restaurant model");old.gameObject.SetActive(false);}
 Undo.RecordObject(guide,"Configure restaurant guide");
 guide.characterAnimator=animator;guide.standing=standing;guide.salute=salute;guide.talk=talk;guide.talk1=talk1;
 EditorUtility.SetDirty(guide);EditorSceneManager.MarkSceneDirty(m.gameObject.scene);EditorSceneManager.SaveScene(m.gameObject.scene);AssetDatabase.SaveAssets();
 File.WriteAllText("Library/CulturalRoaming/install-pakcik-restaurant.result","Installed at "+guide.transform.position+" height="+scale+" animator="+animator.name+" clips=4");File.Delete(req);
 }catch(Exception e){File.WriteAllText("Library/CulturalRoaming/install-pakcik-restaurant.result","ERROR "+e);File.Delete(req);Debug.LogException(e);}
 }
}
