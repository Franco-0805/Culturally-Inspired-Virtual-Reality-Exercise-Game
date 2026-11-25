using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class PagodaBaseCurrent
{
    const string Request = "Library/CulturalRoaming/pagoda-current-base.request";
    static PagodaBaseCurrent() { EditorApplication.update += Build; }
    static void Build()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var pagoda = root.transform.Find("Chinese Buddhist Pagoda");
            var renderer = pagoda.GetComponent<Renderer>();
            var bounds = renderer.bounds;
            var terrain = root.GetComponentInChildren<Terrain>();
            var position = bounds.center;
            float ground = terrain.SampleHeight(position) + terrain.transform.position.y;
            float top = bounds.min.y;
            float height = top - ground;
            if (height < .08f || height > 15f) throw new Exception("Unexpected height above terrain: " + height);
            var group = new GameObject("Pagoda fitted stone base");
            group.transform.SetParent(root.transform, true);
            Undo.RegisterCreatedObjectUndo(group, "Create pagoda base");
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Chinese/Colors/stone brick.mat");
            if (!stone) stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Chinese/ImperialBuilding/Colors/stone brick.mat");
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Stone foundation";
            cube.transform.SetParent(group.transform);
            cube.transform.position = new Vector3(bounds.center.x, ground + height / 2, bounds.center.z);
            cube.transform.localScale = new Vector3(bounds.size.x, height, bounds.size.z);
            if (stone) cube.GetComponent<Renderer>().sharedMaterial = stone;
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            Selection.activeGameObject = group;
            File.WriteAllText(Request + ".result", "OK ground=" + ground + " top=" + top + " bounds=" + bounds);
        } catch (Exception e) { File.WriteAllText(Request + ".result", e.ToString()); }
    }
}
