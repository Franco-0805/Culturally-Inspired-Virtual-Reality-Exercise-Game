using System;
using System.IO;
using System.Linq;
using System.Text;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OrganizeMalayHierarchy
{
    const string Report = "Library/CulturalRoaming/malay-hierarchy-report.txt";
    static readonly string[] FoodNames =
    {
        "240317_Gado Gado", "SM_NasiLemak", "roti canai", "250331_Sotong Kangkung"
    };

    [InitializeOnLoadMethod]
    static void RunRequestedOrganization()
    {
        EditorApplication.delayCall += () =>
        {
            const string request = "Library/CulturalRoaming/organize-malay-hierarchy.request";
            if (!File.Exists(request)) return;
            File.Delete(request);
            Organize();
        };
    }

    [MenuItem("Cultural Roaming/Organize Malay Hierarchy")]
    public static void Organize()
    {
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity" ||
                EditorApplication.isPlayingOrWillChangePlaymode)
                throw new Exception("Open Cultural Roaming scene in Edit mode.");
            var module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
            if (!module || !module.malayArea) throw new Exception("Malay Area reference is missing.");
            var foods = scene.GetRootGameObjects()
                .Where(go => FoodNames.Any(name => go.name == name || go.name.StartsWith(name + " - serving ")))
                .ToArray();
            if (foods.Length != 12) throw new Exception("Expected 12 food roots; found " + foods.Length + ".");
            var existing = module.malayArea.transform.Find("Restaurant Food Servings");
            if (existing) throw new Exception("Restaurant Food Servings group already exists.");

            var group = new GameObject("Restaurant Food Servings").transform;
            Undo.RegisterCreatedObjectUndo(group.gameObject, "Organize Malay food");
            group.SetParent(module.malayArea.transform, false);
            group.localPosition = Vector3.zero;
            group.localRotation = Quaternion.identity;
            group.localScale = Vector3.one;
            foreach (var food in foods)
            {
                Vector3 before = food.transform.position;
                Quaternion rotation = food.transform.rotation;
                Vector3 scale = food.transform.lossyScale;
                Undo.SetTransformParent(food.transform, group, "Organize Malay food");
                if (Vector3.Distance(food.transform.position, before) > .0001f ||
                    Quaternion.Angle(food.transform.rotation, rotation) > .001f ||
                    Vector3.Distance(food.transform.lossyScale, scale) > .0001f)
                    throw new Exception("World transform changed for " + food.name);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save Cultural Roaming scene.");
            Inspect();
            File.AppendAllText(Report, "SUCCESS: Moved 12 food servings under Malay Area / Restaurant Food Servings.\n");
            Debug.Log("Organized 12 Malay food servings without moving them in the scene.");
        }
        catch (Exception e)
        {
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(Report, e.ToString());
            Debug.LogException(e);
        }
    }

    [MenuItem("Cultural Roaming/Inspect Malay Hierarchy")]
    public static void Inspect()
    {
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity") throw new Exception("Open Cultural Roaming scene first.");
            var module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
            if (!module || !module.malayArea) throw new Exception("Malay Area reference is missing.");
            var sb = new StringBuilder();
            sb.AppendLine("Malay Area: " + module.malayArea.name);
            sb.AppendLine("Direct children:");
            foreach (Transform child in module.malayArea.transform)
                sb.AppendLine("  " + child.name + " (" + child.childCount + " children)");
            sb.AppendLine("Scene roots:");
            foreach (var root in scene.GetRootGameObjects())
                sb.AppendLine("  " + root.name + " (" + root.transform.childCount + " children)");
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(Report, sb.ToString());
            Debug.Log("Malay hierarchy inventory written to " + Report);
        }
        catch (Exception e) { File.WriteAllText(Report, e.ToString()); Debug.LogException(e); }
    }
}
