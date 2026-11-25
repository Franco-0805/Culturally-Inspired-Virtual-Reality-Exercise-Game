using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class PlaceAncientStaircase
{
    const string Request = "Library/CulturalRoaming/ancient-staircase.request";
    static PlaceAncientStaircase() { EditorApplication.update += Run; }
    static void Run()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CulturalRoaming/Chinese/ancient-stone-staircase/source/stairsculpt.obj");
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CulturalRoaming/Chinese/ancient-stone-staircase/textures/diffuse.png");
        if (!prefab || !texture) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var foundation = root.transform.Find("Pagoda fitted stone base/Stone foundation");
            if (!foundation) throw new Exception("Pagoda foundation missing");
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Chinese/ancient-stone-staircase/Ancient Stair Stone.mat");
            if (!material) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material,"Assets/CulturalRoaming/Chinese/ancient-stone-staircase/Ancient Stair Stone.mat"); }
            material.mainTexture=texture; material.color=Color.white; material.SetFloat("_Glossiness",.08f); EditorUtility.SetDirty(material);
            var stair=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
            Undo.RegisterCreatedObjectUndo(stair,"Place ancient staircase");
            stair.name="Ancient stone staircase";
            foreach(var r in stair.GetComponentsInChildren<Renderer>()) { var mats=r.sharedMaterials; for(int i=0;i<mats.Length;i++)mats[i]=material; r.sharedMaterials=mats; }
            var renderer=stair.GetComponentInChildren<Renderer>();
            var b=renderer.bounds; var platform=foundation.GetComponent<Renderer>().bounds;
            stair.transform.localScale *= platform.size.y / b.size.y;
            Physics.SyncTransforms(); b=renderer.bounds;
            var pos=new Vector3(platform.center.x,platform.min.y,platform.min.z+.1f);
            stair.transform.position+=new Vector3(pos.x-b.center.x,pos.y-b.min.y,pos.z-b.max.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(stair.transform);
            foreach(var r in stair.GetComponentsInChildren<Renderer>()) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(root.scene); EditorSceneManager.SaveScene(root.scene);
            Selection.activeGameObject=stair;
            File.WriteAllText(Request+".result","OK "+renderer.bounds);
        } catch(Exception e){File.WriteAllText(Request+".result",e.ToString());}
    }
}
