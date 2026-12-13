#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using FYP2.Hub;
using FYP2.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    public static partial class CulturalHubBuilder
    {
        const string RoamingScenePath = "Assets/Scenes_dst/Cultural Roaming.unity";
        const string WalkingPlanPath = "Documentation/FYP2/CulturalHub/walking-plan.json";

        public static void ValidateRoamingModelImports()
        {
            const string report = "Library/FYP2/roaming-model-import.txt";
            var source = File.ReadAllText(RoamingScenePath);
            var results = new List<string>();
            bool complete = true;
            foreach (var asset in new[]
            {
                "Assets/CulturalRoaming/Imported/PersianMalayerCarpet/source/Persian Malayer Rug",
                "Assets/CulturalRoaming/Imported/SmallMosque/source/Small Mosque"
            })
            {
                string oldGuid = AssetDatabase.AssetPathToGUID(asset + ".blend");
                string newPath = asset + ".fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(newPath);
                if (!model) throw new InvalidOperationException("Portable model not imported: " + newPath);
                var objects = model.GetComponentsInChildren<Transform>(true).Select(t => (Object)t.gameObject)
                    .Concat(model.GetComponentsInChildren<Component>(true)).Concat(AssetDatabase.LoadAllAssetsAtPath(newPath));
                var ids = new HashSet<long> { 100100000 };
                foreach (var obj in objects)
                    if (obj && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out _, out long id)) ids.Add(id);
                string newGuid = AssetDatabase.AssetPathToGUID(newPath);
                var references = Regex.Matches(source, @"fileID: (-?\d+), guid: (?:" + oldGuid + "|" + newGuid + ")")
                    .Cast<Match>().Select(m => long.Parse(m.Groups[1].Value)).Distinct().ToArray();
                var missing = references.Where(id => !ids.Contains(id)).ToArray();
                results.Add($"Asset {newPath} GUID {newGuid}: {references.Length} references, {missing.Length} missing");
                if (missing.Length > 0) results.Add("Missing IDs: " + string.Join(", ", missing));
                complete &= references.Length > 0 && missing.Length == 0;
            }
            File.WriteAllLines(report, results);
            if (!complete) throw new InvalidOperationException("Cultural Roaming model references are incomplete. See " + report);
        }

        [MenuItem("Tools/FYP2/Apply Headset Park Refinements")]
        public static void ApplyHeadsetRefinements()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play before refining the park.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(RoamingScenePath))
                throw new InvalidOperationException("The Cultural Roaming scene is missing.");

            var previousScene = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            if (scene.isDirty) throw new InvalidOperationException("Save the park scene before refining it.");
            try
            {
                SceneManager.SetActiveScene(scene);
                var roots = scene.GetRootGameObjects();
                var environment = roots.Single(root => root.name == "Forest Cultural Park - sculpted woodland terraces").transform;
                var hub = roots.SelectMany(root => root.GetComponentsInChildren<CulturalHubController>(true)).Single();
                var result = UpgradeHeadsetPark(environment, hub);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save the refined park scene.");
                RegisterRoamingScene();
                Directory.CreateDirectory("Library/FYP2");
                File.WriteAllText("Library/FYP2/headset-park-upgrade.txt", result);
            }
            finally
            {
                if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void RegisterRoamingScene()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            var existing = scenes.Find(scene => scene.path == RoamingScenePath);
            if (existing == null) scenes.Add(new EditorBuildSettingsScene(RoamingScenePath, true));
            else existing.enabled = true;
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }

        static string UpgradeHeadsetPark(Transform environment, CulturalHubController hub)
        {
            var plan = JsonUtility.FromJson<WalkingPlan>(File.ReadAllText(WalkingPlanPath));
            AttachRoamingPortal(environment, hub);
            var existing = environment.Find("Continuous walkway joins");
            if (existing) Object.DestroyImmediate(existing.gameObject);
            var joins = new GameObject("Continuous walkway joins").transform;
            joins.SetParent(environment, false);
            var joinCount = 0;
            foreach (var route in plan.routes)
            {
                // The visual clipping removes overlaps. Keep a solid, thin contact patch under
                // each branch joint so the capsule can cross from either approach.
                if (route.points.Length < 2 || route.name == "Winding main boardwalk") continue;
                AddWalkwayJoin(joins, route, false);
                AddWalkwayJoin(joins, route, true);
                joinCount += 2;
            }

            FitWauEntrance(environment, hub);
            int joinedRails = SeatRailEnds(environment);
            Physics.SyncTransforms();
            var walkable = environment.GetComponentsInChildren<Collider>().Where(IsWalkingSurface).ToArray();
            foreach (var spawn in hub.portals.Select(portal => portal.returnSpawn).Prepend(hub.entranceSpawn))
            {
                if (!TryFindWalkableFloor(walkable, spawn.position, out var floor))
                    throw new InvalidOperationException("No timber landing was found under " + spawn.parent.name);
                spawn.position = new Vector3(spawn.position.x, floor + .035f, spawn.position.z);
            }
            var controller = hub.rig.GetComponent<CharacterController>();
            if (!controller) throw new InvalidOperationException("The park XR origin has no CharacterController.");
            controller.radius = .18f;
            controller.skinWidth = .018f;
            controller.stepOffset = .18f;
            controller.minMoveDistance = 0;
            var center = controller.center;
            center.y = controller.height * .5f + controller.skinWidth;
            controller.center = center;
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            return $"{joinCount} continuous branch joins, {joinedRails} rail spans seated, {hub.portals.Length + 1} landings fitted.\n";
        }

        static void AttachRoamingPortal(Transform environment, CulturalHubController hub)
        {
            var exhibit = environment.GetComponentsInChildren<Transform>(true)
                .First(t => t.name == "Cultural Free Roaming preview exhibit" || t.name == "Cultural Free Roaming exhibit");
            exhibit.name = "Cultural Free Roaming exhibit";
            foreach (var label in exhibit.GetComponentsInChildren<TMP_Text>(true).Where(t => t.name == "Availability"))
            {
                bool malay = label.transform.parent.GetComponentsInChildren<TMP_Text>(true).Any(
                    text => text.name == "Culture" && text.text.Contains("MALAY HERITAGE"));
                label.text = malay ? "CULTURAL FREE ROAMING\nENTER FROM THE PATH\n文化漫游 · 从木栈道进入"
                    : "CHINESE HERITAGE PREVIEW\n中华文化展示";
            }
            if (hub.portals.Any(portal => portal.gameId == SceneTravel.CulturalRoamingPortalId)) return;
            font = hub.font;
            var approach = new Vector3(-7.15f, .43f, -11.4f);
            var entry = Portal(hub, environment, SceneTravel.CulturalRoamingPortalId, SceneTravel.CulturalRoamingScene,
                approach, "Cultural Free Roaming", "文化漫游",
                "Explore the Malay coastal village and its cultural activities.",
                "探索马来海滨村落和其中的文化活动。", "8 min", false);
            entry.confirmation.transform.SetParent(entry.transform, true);
            entry.approach.position = approach;
            entry.returnSpawn.SetPositionAndRotation(new Vector3(-6.05f, .43f, -11.5f), Quaternion.Euler(0, 91, 0));
            entry.activationDistance = 1.8f;
            hub.portals = hub.portals.Concat(new[] { entry }).ToArray();
        }

        static void AddWalkwayJoin(Transform parent, RoutePlan route, bool end)
        {
            Vector3 a = route.points[end ? route.points.Length - 1 : 0];
            int otherIndex = end ? route.points.Length - 2 : 1;
            while (otherIndex > 0 && otherIndex < route.points.Length - 1 &&
                   Vector3.Distance(a, route.points[otherIndex]) < .65f)
                otherIndex += end ? -1 : 1;
            Vector3 b = route.points[otherIndex];
            if ((b - a).sqrMagnitude < .001f) return;
            var orientation = Quaternion.LookRotation(b - a, Vector3.up);
            var patch = new GameObject(route.name + (end ? " landing join" : " junction join"), typeof(BoxCollider));
            patch.transform.SetParent(parent, false);
            patch.transform.SetPositionAndRotation((a + b) * .5f + Vector3.up * .085f - orientation * (Vector3.up * .035f), orientation);
            patch.GetComponent<BoxCollider>().size = new Vector3(route.width * .91f, .07f, Vector3.Distance(a, b) + .13f);
            patch.isStatic = true;
        }

        internal static bool IsWalkingSurface(Collider collider)
        {
            string name = collider.name;
            return name == "Winding main boardwalk" || name.EndsWith(" approach", StringComparison.Ordinal) ||
                   name.EndsWith(" join", StringComparison.Ordinal) || name == "Welcome kiosk landing" ||
                   name == "Welcome platform joining threshold" || name.StartsWith("Raised attraction terrace ", StringComparison.Ordinal);
        }

        internal static bool TryFindWalkableFloor(Collider[] surfaces, Vector3 point, out float height)
        {
            height = float.NegativeInfinity;
            var ray = new Ray(point + Vector3.up * .65f, Vector3.down);
            foreach (var surface in surfaces)
                if (surface.Raycast(ray, out var hit, 1.3f) && hit.normal.y >= .75f)
                    height = Mathf.Max(height, hit.point.y);
            return !float.IsNegativeInfinity(height);
        }

        static int SeatRailEnds(Transform environment)
        {
            var posts = environment.GetComponentsInChildren<BoxCollider>().Where(collider => collider.name == "Joined fence bearing post").ToArray();
            int changed = 0;
            foreach (var mesh in environment.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.name != "Boardwalk handrail" && mesh.name != "Terrace edge timber rail" && mesh.name != "Woodland outer fence") continue;
                var rail = mesh.transform;
                float extra = .02f;
                var bounds = mesh.sharedMesh.bounds;
                var min = rail.TransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.min.z));
                var max = rail.TransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.max.z));
                var axis = (max - min).normalized;
                // Only the endpoints near their assigned bearing posts receive the added depth.
                bool embedMin = posts.Any(post => (post.ClosestPoint(min) - min).sqrMagnitude < .0009f &&
                                                  (post.ClosestPoint(min - axis * extra) - (min - axis * extra)).sqrMagnitude < .0001f);
                bool embedMax = posts.Any(post => (post.ClosestPoint(max) - max).sqrMagnitude < .0009f &&
                                                  (post.ClosestPoint(max + axis * extra) - (max + axis * extra)).sqrMagnitude < .0001f);
                if (!(embedMin || embedMax) || posts.Any(post => (post.ClosestPoint(min) - min).sqrMagnitude < .000001f) &&
                                              posts.Any(post => (post.ClosestPoint(max) - max).sqrMagnitude < .000001f)) continue;
                float minShift = embedMin ? extra : 0;
                float maxShift = embedMax ? extra : 0;
                rail.position += axis * ((maxShift - minShift) * .5f);
                var scale = rail.localScale;
                scale.z *= 1 + (maxShift + minShift) / Vector3.Distance(min, max);
                rail.localScale = scale;
                changed++;
            }
            return changed;
        }

        static void FitWauEntrance(Transform environment, CulturalHubController hub)
        {
            var frame = environment.GetComponentsInChildren<Transform>().Single(t => t.name == "Wau open Malay timber pavilion");
            var roof = frame.GetComponentsInChildren<MeshFilter>().Single(m => m.name == "Malay carved timber canopy").transform;
            var posts = frame.GetComponentsInChildren<MeshFilter>().Where(m => m.name == "Roof bearing column").ToArray();
            foreach (var post in posts)
            {
                var transform = post.transform;
                var bounds = post.sharedMesh.bounds;
                var low = frame.InverseTransformPoint(transform.TransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)));
                var top = frame.InverseTransformPoint(transform.TransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z)));
                float fit = RoofUnderside(frame, roof, top.x, top.z) + .028f;
                if (top.y >= fit - .005f) continue;
                var scale = transform.localScale;
                scale.y *= (fit - low.y) / (top.y - low.y);
                transform.localScale = scale;
                transform.localPosition += Vector3.up * (low.y - frame.InverseTransformPoint(
                    transform.TransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z))).y);
            }
            var fascia = frame.Find("Wau timber entrance lintel");
            if (!fascia)
            {
                var lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lintel.name = "Wau timber entrance lintel";
                lintel.transform.SetParent(frame, false);
                lintel.transform.localPosition = new Vector3(0, 2.23f, -2.50f);
                lintel.transform.localScale = new Vector3(3.65f, .32f, .20f);
                lintel.GetComponent<Renderer>().sharedMaterial = posts[0].GetComponent<Renderer>().sharedMaterial;
                Object.DestroyImmediate(lintel.GetComponent<Collider>());
                lintel.isStatic = true;
            }
            var routeSide = frame.TransformPoint(new Vector3(0, 2.23f, -2.611f));
            var existingSign = frame.Find("Wau Flying pavilion sign");
            if (existingSign)
            {
                existingSign.position = routeSide;
                existingSign.localScale = Vector3.one * .00172f;
                return;
            }
            font = hub.font;
            var sign = Board("Wau Flying pavilion sign", routeSide, frame.rotation, new Vector2(740, 180), .00172f);
            sign.transform.SetParent(frame, true);
            GardenUI.Text("Pavilion title", sign.transform, "WAU FLYING\n马来风筝", Vector2.zero, new Vector2(690, 160), 39, font, GardenUI.Paper);
        }
    }
}
#endif
