using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CulturalRoaming;
using System.IO;

[InitializeOnLoad]
public static class FixWelcomeFloorAndGate {
    static FixWelcomeFloorAndGate() { EditorApplication.delayCall += Apply; }
    static void Apply() {
        var request = "Library/CulturalRoaming/fix-welcome-floor.request";
        if (!File.Exists(request) || EditorApplication.isPlaying) return;
        var module = Object.FindObjectOfType<CulturalRoamingModule>(true);
        if (!module || !module.hubArea || !module.malayGate) return;
        var hub = module.hubArea.transform;
        var building = hub.Find("Mema Welcome Pavilion");
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/Hub/Materials/PH modular_wooden_pier_planks.mat");
        if (!building || !material) { Debug.LogError("Welcome building or floor material missing"); return; }
        var mesh = building.GetComponent<MeshFilter>();
        if (!mesh) { Debug.LogError("Welcome mesh missing"); return; }
        var collider = building.gameObject.AddComponent<MeshCollider>();
        collider.sharedMesh = mesh.sharedMesh;
        Physics.SyncTransforms();
        var hits = Physics.RaycastAll(new Vector3(0, 3, 2), Vector3.down, 4);
        float floor = 0f;
        foreach (var hit in hits) if (hit.collider == collider && hit.point.y < 0.8f && hit.point.y > floor) floor = hit.point.y;
        Object.DestroyImmediate(collider);
        var tile = hub.Find("Welcome Interior Timber Floor");
        if (!tile) {
            tile = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            tile.name = "Welcome Interior Timber Floor";
            tile.SetParent(hub, false);
            Undo.RegisterCreatedObjectUndo(tile.gameObject, "Add welcome floor");
        }
        tile.localPosition = new Vector3(0, floor + 0.015f, 2);
        tile.localScale = new Vector3(5.1f, 0.025f, 5.1f);
        tile.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(tile.GetComponent<Collider>());
        Undo.RecordObject(module.malayGate.transform, "Move portal outside");
        module.malayGate.transform.localPosition = new Vector3(0, 0, 7.5f);
        EditorSceneManager.MarkSceneDirty(module.gameObject.scene);
        EditorSceneManager.SaveScene(module.gameObject.scene);
        File.WriteAllText("Library/CulturalRoaming/fix-welcome-floor.result", "floor=" + floor + " gate=" + module.malayGate.transform.position);
        File.Delete(request);
    }
}
