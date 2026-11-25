using System.IO;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class InstallFancyPortal {
    const string Request = "Library/CulturalRoaming/install-fancy-portal.request";
    const string Result = "Library/CulturalRoaming/install-fancy-portal.result";
    static InstallFancyPortal() { EditorApplication.update += TryInstall; }
    static void TryInstall() {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        var module = Object.FindObjectOfType<CulturalRoamingModule>(true);
        if (!module || !module.malayGate) return;
        const string modelPath = "Assets/fancy-archway/source/Bogen.blend";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (!prefab) { File.WriteAllText(Result, "ERROR: Unity could not import Bogen.blend; inspect import errors."); File.Delete(Request); return; }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/fancy-archway/textures/Cylinder_t.jpeg");
        if (!tex) { File.WriteAllText(Result, "ERROR: arch texture missing."); File.Delete(Request); return; }
        var gate = module.malayGate.transform;
        var old = gate.Find("Fancy Archway Visual");
        if (old) { File.WriteAllText(Result, "Already installed"); File.Delete(Request); return; }
        var parent = new GameObject("Fancy Archway Visual");
        Undo.RegisterCreatedObjectUndo(parent, "Install fancy portal");
        parent.transform.SetParent(gate, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.transform.SetParent(parent.transform, false);
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) { Object.DestroyImmediate(parent); File.WriteAllText(Result, "ERROR: imported model contains no renderers."); File.Delete(Request); return; }
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        if (bounds.size.y < .001f) { Object.DestroyImmediate(parent); File.WriteAllText(Result, "ERROR: model bounds invalid " + bounds); File.Delete(Request); return; }
        const string matPath = "Assets/fancy-archway/FancyArchway.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!mat) { mat = new Material(Shader.Find("Standard")); mat.name = "Fancy Archway"; mat.mainTexture = tex; mat.SetFloat("_Glossiness", .3f); AssetDatabase.CreateAsset(mat, matPath); }
        foreach (var r in renderers) { var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = mat; r.sharedMaterials = mats; }
        foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        float factor = 2.9f / bounds.size.y;
        parent.transform.position = new Vector3(gate.position.x, gate.position.y, gate.position.z);
        parent.transform.localScale = Vector3.one;
        parent.transform.rotation = Quaternion.identity;
        parent.transform.localScale = new Vector3(factor / gate.lossyScale.x, factor / gate.lossyScale.y, factor / gate.lossyScale.z);
        Physics.SyncTransforms();
        bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        parent.transform.position += new Vector3(gate.position.x - bounds.center.x, gate.position.y - bounds.min.y, gate.position.z - bounds.center.z);
        foreach (Transform child in gate) {
            if (child == parent.transform || child.name == "Enter Here") continue;
            Undo.RecordObject(child.gameObject, "Hide old portal visual");
            child.gameObject.SetActive(false);
        }
        EditorSceneManager.MarkSceneDirty(module.gameObject.scene);
        EditorSceneManager.SaveScene(module.gameObject.scene);
        AssetDatabase.SaveAssets();
        File.WriteAllText(Result, "OK bounds=" + bounds + " gate=" + gate.position + " mesh=" + renderers.Length);
        File.Delete(Request);
    }
}
