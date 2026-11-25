using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlaceKaabaBySurau
{
    const string Request = "Library/CulturalRoaming/place-kaaba.request";
    const string Result = "Library/CulturalRoaming/place-kaaba.txt";

    [InitializeOnLoadMethod]
    static void Init() { EditorApplication.delayCall += Run; }

    static void Run()
    {
        if (!File.Exists(Request)) return;
        File.Delete(Request);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity")
                throw new Exception("Cultural Roaming scene is not active.");

            var all = scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Transform>(true)).ToArray();
            var kaaba = all.First(t => t.name == "Kaaba AR new");
            var area = all.First(t => t.name == "Malay Area");
            var surau = all.First(t => t.name == "Surau");
            var kaabaRenderers = kaaba.GetComponentsInChildren<Renderer>(true);
            var surauRenderers = surau.GetComponentsInChildren<Renderer>(true);
            if (kaabaRenderers.Length == 0 || surauRenderers.Length == 0)
                throw new Exception("Could not measure the Kaaba or Surau renderers.");

            Bounds kaabaBounds = kaabaRenderers[0].bounds;
            foreach (var r in kaabaRenderers.Skip(1)) kaabaBounds.Encapsulate(r.bounds);
            Bounds surauBounds = surauRenderers[0].bounds;
            foreach (var r in surauRenderers.Skip(1)) surauBounds.Encapsulate(r.bounds);

            Vector3 previousPosition = kaaba.position;
            Vector3 centerOffset = kaabaBounds.center - previousPosition;
            float scaleFactor = Mathf.Min(1f,
                Mathf.Min(4.5f / Mathf.Max(kaabaBounds.size.x, kaabaBounds.size.z),
                          5.5f / Mathf.Max(kaabaBounds.size.y, 0.01f)));

            Undo.SetTransformParent(kaaba, area, "Place Kaaba beside Surau");
            Undo.RecordObject(kaaba, "Place Kaaba beside Surau");
            Vector3 worldScale = kaaba.lossyScale * scaleFactor;
            kaaba.localScale = new Vector3(
                worldScale.x / Mathf.Max(area.lossyScale.x, .0001f),
                worldScale.y / Mathf.Max(area.lossyScale.y, .0001f),
                worldScale.z / Mathf.Max(area.lossyScale.z, .0001f));

            float finalWidth = kaabaBounds.size.x * scaleFactor;
            Vector3 desiredCenter = new Vector3(
                surauBounds.max.x + 1.25f + finalWidth * .5f,
                kaabaBounds.extents.y * scaleFactor,
                surauBounds.center.z + 1.0f);
            kaaba.position = desiredCenter - centerOffset * scaleFactor;
            Physics.SyncTransforms();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Result,
                "SUCCESS\n" +
                "Kaaba world position: " + kaaba.position.ToString("F2") + "\n" +
                "Surau bounds: " + surauBounds.ToString() + "\n" +
                "Kaaba original bounds: " + kaabaBounds.ToString() + "\n" +
                "Applied scale factor: " + scaleFactor.ToString("F3") + "\n" +
                "New Kaaba bounds: " + Measure(kaaba).ToString() + "\n" +
                "Parent: " + kaaba.parent.name);

            var camera = new GameObject("Kaaba Placement Preview Camera").AddComponent<Camera>();
            camera.transform.position = desiredCenter + new Vector3(10f, 7f, -13f);
            camera.transform.LookAt(desiredCenter + Vector3.up * 1.2f);
            camera.fieldOfView = 55f;
            camera.farClipPlane = 300f;
            var rt = new RenderTexture(1400, 900, 24);
            var previous = RenderTexture.active;
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(1400, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0);
            image.Apply();
            Directory.CreateDirectory("Artifacts/CulturalRoaming");
            File.WriteAllBytes("Artifacts/CulturalRoaming/Kaaba-By-Surau.png", image.EncodeToPNG());
            RenderTexture.active = previous;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
        catch (Exception e)
        {
            File.WriteAllText(Result, e.ToString());
            Debug.LogException(e);
        }
    }

    static Bounds Measure(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        var bounds = renderers[0].bounds;
        foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
        return bounds;
    }
}
