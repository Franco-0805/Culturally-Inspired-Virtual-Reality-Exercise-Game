using System.IO;
using System.Linq;
using Silat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class SilatHandTrailSetup
{
    [MenuItem("Tools/Silat/Set Up Hand Trails")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes_dst/Silat scene.unity") return;
        var station = Object.FindObjectOfType<SilatActivation>();
        var hands = station ? station.GetComponent<SilatHandVisuals>() : null;
        if (!hands || !hands.leftHand || !hands.rightHand) { Debug.LogError("Set up Silat hands first."); return; }
        if (!File.Exists("Library/SilatBeforeHandTrails.unity")) EditorSceneManager.SaveScene(scene, "Library/SilatBeforeHandTrails.unity", true);
        var trails = station.GetComponent<SilatHandTrails>();
        if (!trails) trails = Undo.AddComponent<SilatHandTrails>(station.gameObject);
        Undo.RecordObject(trails, "Configure hand trails");
        Undo.RecordObject(hands, "Connect shared hand trails");
        trails.station = station;
        trails.leftAnchor = Anchor(hands.leftHand);
        trails.rightAnchor = Anchor(hands.rightHand);
        hands.trails = trails;
        var path = "Assets/Silat/Hands/HandTrail.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            var shader = Shader.Find("Silat/Hand Trail");
            if (!shader) { Debug.LogError("Hand trail shader has not imported."); return; }
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        if (!trails.leftTrail) trails.leftTrail = Create("Left Hand Trail", station.transform, material, new Color(.25f,.88f,1));
        if (!trails.rightTrail) trails.rightTrail = Create("Right Hand Trail", station.transform, material, new Color(.73f,.5f,1));
        trails.lifetime = 2;
        trails.width = .012f;
        EditorUtility.SetDirty(trails);
        EditorUtility.SetDirty(hands);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = station.gameObject;
        Debug.Log("Shared Silat hand trails saved: two-second lifetime, cyan left hand and violet right hand.");
    }
    static Transform Anchor(GameObject hand)
    {
        return hand.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith("_Palm")) ?? hand.transform;
    }
    static TrailRenderer Create(string name, Transform parent, Material material, Color color)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create hand trail");
        go.transform.SetParent(parent, false);
        var trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = material;
        trail.time = 2;
        trail.widthMultiplier = .012f;
        trail.widthCurve = AnimationCurve.Linear(0, 1, 1, .15f);
        trail.minVertexDistance = .006f;
        trail.numCornerVertices = 3;
        trail.numCapVertices = 3;
        trail.alignment = LineAlignment.View;
        trail.textureMode = LineTextureMode.Stretch;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.emitting = false;
        trail.autodestruct = false;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.Lerp(color, Color.white, .3f), 0), new GradientColorKey(color, 1) },
            new[] { new GradientAlphaKey(.85f, 0), new GradientAlphaKey(.6f, .5f), new GradientAlphaKey(0, 1) });
        trail.colorGradient = gradient;
        return trail;
    }
}
