using System;using System.IO;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using CulturalRoaming;
[InitializeOnLoad]
public static class MalayOceanSceneViewFix
{
    static MalayOceanSceneViewFix(){EditorApplication.delayCall+=Apply;}
    static void Apply(){
        if(!File.Exists("Library/CulturalRoaming/fix-scene-view.request"))return;
        File.Delete("Library/CulturalRoaming/fix-scene-view.request");
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes_dst/Cultural Roaming.unity")return;
        var module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
        var ocean=module.malayArea.transform.Find("Island Ocean - NVJOB");
        var terrain=module.malayArea.GetComponentInChildren<Terrain>(true);
        ocean.localScale=new Vector3(32,1,32);
        ocean.localPosition=new Vector3(0,-1.6f,7);
        var water=ocean.GetComponent<Renderer>();water.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;water.receiveShadows=false;
        module.hubArea.SetActive(false);module.malayArea.SetActive(true);
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var center=module.malayArea.transform.position+new Vector3(0,0,7);
        foreach(var view in SceneView.sceneViews){var sv=view as SceneView;if(sv!=null){sv.pivot=center;sv.rotation=Quaternion.Euler(35,-35,0);sv.size=170;sv.orthographic=false;sv.Repaint();}}
        File.WriteAllText("Library/CulturalRoaming/fix-scene-view.status.txt","UPDATED\nscene="+scene.path+"\nocean scale="+ocean.localScale+"\nocean center="+ocean.position+"\nterrain="+(terrain?terrain.name:"MISSING")+"\narea position="+module.malayArea.transform.position+"\narea active in editor for scene inspection");
    }
}
