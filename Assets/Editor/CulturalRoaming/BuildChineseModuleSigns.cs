using System;using System.IO;using TMPro;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.UI;
[InitializeOnLoad] static class BuildChineseModuleSigns
{
 static BuildChineseModuleSigns(){EditorApplication.update+=Run;}
 static void Run(){const string p="Library/CulturalRoaming/build-chinese-module-signs.request";if(!File.Exists(p)||EditorApplication.isCompiling||EditorApplication.isPlaying)return;File.Delete(p);
 try{
 var old=GameObject.Find("Chinese Module Entrance Signs");if(old)Undo.DestroyObjectImmediate(old);
 var root=new GameObject("Chinese Module Entrance Signs");Undo.RegisterCreatedObjectUndo(root,"Add Chinese entrance signs");
 var wood=Material("Chinese Sign Dark Timber",new Color(.12f,.065f,.035f));var gold=Material("Chinese Sign Brass",new Color(.6f,.43f,.17f));var stone=Material("Chinese Sign Stone",new Color(.30f,.31f,.28f));
 Sign(root.transform,"REFECTORY",new Vector3(515.7f,0,8.1f),Vector3.left,"NOURISH YOUR QI","1  Point at food and grab a serving.\n2  Hold it near your mouth briefly to eat.\n\nAll food restores Qi.\n\nCheck your Qi in the lower-left HUD.",wood,gold,stone);
 Sign(root.transform,"DEVOTIONAL HALL",new Vector3(490f,0,13f),Vector3.back,"MORNING 05:30–06:30\nEVENING 16:30–17:30","1  Enter the hall during these game-time windows.\n2  With empty hands, stand in the glowing area and press A / P to begin.\n3  Join palms, bow gently, and rise three times. Then step forward, take the mallet and strike the wooden fish.\n\nValid strike: Merit +1.\nMissing a session costs Karma.\n\nWatch the clock: no bells or reminders.",wood,gold,stone);
 Sign(root.transform,"BRONZE GUARDIAN ARENA",new Vector3(553.5f,0,-26.1f),Vector3.forward,"60-SECOND SWORD DUEL","1  Tap G / grip to take the sword. Tap again to release.\n2  Slash through the guardian for a melee hit.\n3  Draw X with two brisk crossing slashes to fire sword Qi (1.2s cooldown).\n4  Dodge attacks and stay inside the arena.\n\nA red flash confirms a hit. Finish with more energy than the guardian to win. Leaving immediately ends the duel as a loss.\n\nDropping the sword does not stop the timer. The sword returns to its rack automatically when the duel ends.",wood,gold,stone);
 Sign(root.transform,"HISTORY & CULTURE",new Vector3(491f,0,8.8f),Vector3.right,"EXPLORE THE PORTRAITS","1  Enter the hall and approach the portraits.\n2  Point your controller ray at Sun Yat-sen, Chiang Kai-shek or Chiang Ching-kuo.\n3  Read their historical introduction.\n\nPoint away to close the introduction.\n\nLee Teng-hui's portrait is display-only.",wood,gold,stone);
 EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);AssetDatabase.SaveAssets();if(SceneView.lastActiveSceneView){var sign=root.transform.GetChild(1);SceneView.lastActiveSceneView.LookAt(sign.position+Vector3.up*1.7f,Quaternion.LookRotation(Vector3.forward),3.5f);SceneView.lastActiveSceneView.Repaint();}File.WriteAllText(p+".result","PASS: 4 persistent entrance signs saved in scene; restaurant, devotional hall, arena and portrait hall");
 }catch(Exception e){File.WriteAllText(p+".result","FAIL "+e);}}
 static Material Material(string name,Color color){const string dir="Assets/CulturalRoaming/Chinese/ModuleSigns";if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets/CulturalRoaming/Chinese","ModuleSigns");var path=dir+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}m.color=color;m.SetFloat("_Glossiness",.15f);EditorUtility.SetDirty(m);return m;}
 static void Sign(Transform parent,string title,Vector3 position,Vector3 facing,string subtitle,string instructions,Material wood,Material trim,Material stone){
 var terrain=GameObject.Find("Editable Mountain Terrain").GetComponent<Terrain>();position.y=terrain.SampleHeight(position)+terrain.transform.position.y+.03f;
 var g=new GameObject(title+" Entrance Sign");g.transform.SetParent(parent,false);g.transform.position=position;g.transform.rotation=Quaternion.LookRotation(-facing,Vector3.up);
 Box(g.transform,"Stone footing",new Vector3(0,.10f,0),new Vector3(2.4f,.20f,.65f),stone);
 foreach(float x in new[]{-1.02f,1.02f})Box(g.transform,"Timber post",new Vector3(x,1.48f,.06f),new Vector3(.12f,2.76f,.16f),wood);
 Box(g.transform,"Timber backboard",new Vector3(0,1.83f,.04f),new Vector3(2.28f,1.98f,.13f),wood);
 Box(g.transform,"Top brass trim",new Vector3(0,2.78f,-.04f),new Vector3(2.28f,.045f,.035f),trim);
 Box(g.transform,"Lower brass trim",new Vector3(0,.88f,-.04f),new Vector3(2.28f,.045f,.035f),trim);
 var ui=new GameObject("Fixed instruction panel",typeof(RectTransform),typeof(Canvas));var r=(RectTransform)ui.transform;r.SetParent(g.transform,false);r.localPosition=new Vector3(0,1.83f,-.04f);r.localScale=Vector3.one*.003f;r.sizeDelta=new Vector2(700,620);ui.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
 Text(r,title,new Vector2(0,250),new Vector2(660,65),31,new Color(.98f,.82f,.47f),TextAlignmentOptions.Center);
 Text(r,subtitle,new Vector2(0,175),new Vector2(660,85),23,new Color(.88f,.82f,.64f),TextAlignmentOptions.Center);
 Text(r,instructions,new Vector2(0,-70),new Vector2(620,380),22,new Color(.96f,.94f,.86f),TextAlignmentOptions.TopLeft);
 }
 static void Box(Transform parent,string name,Vector3 pos,Vector3 scale,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;}
 static void Text(Transform parent,string text,Vector2 pos,Vector2 size,float font,Color color,TextAlignmentOptions alignment){var g=new GameObject("Sign text",typeof(RectTransform),typeof(TextMeshProUGUI));var r=(RectTransform)g.transform;r.SetParent(parent,false);r.anchoredPosition=pos;r.sizeDelta=size;var t=g.GetComponent<TextMeshProUGUI>();t.font=TMP_Settings.defaultFontAsset;t.text=text;t.fontSize=font;t.color=color;t.alignment=alignment;t.raycastTarget=false;t.enableAutoSizing=true;t.fontSizeMin=18;t.fontSizeMax=font;t.ForceMeshUpdate(true,true);}
}
