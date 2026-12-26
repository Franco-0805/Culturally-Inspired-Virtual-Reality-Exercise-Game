using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Reduce only visual meshes in the Android player scene. Authoring meshes and
// MeshColliders retain their original references. No native code ships on Quest.
public sealed class QuestTrackMeshes : IProcessSceneWithReport
{
    const string Library = "/Applications/Blender.app/Contents/Resources/lib/libmeshoptimizer.dylib";
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern UIntPtr meshopt_simplify([Out] int[] output, int[] input, UIntPtr count,
        Vector3[] vertices, UIntPtr vertexCount, UIntPtr stride, UIntPtr target,
        float error, uint options, out float actualError);

    public int callbackOrder => 0;
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null || report.summary.platform != BuildTarget.Android ||
            (scene.name != "Cultural Roaming" && scene.name != "DragonBoat" && scene.name != "Silat scene")) return;
        if (!File.Exists(Library))
        {
            Debug.LogWarning("Quest mesh reduction skipped. This editor needs Blender's macOS meshoptimizer library.");
            return;
        }
        InstallScenery(scene);
        var module = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CulturalRoamingModule>(true)).FirstOrDefault();
        if (module) Reduce(module);
    }

    public static QuestSceneryDetail InstallScenery(Scene scene)
    {
        if (!File.Exists(Library)) return null;
        var roots = scene.GetRootGameObjects();
        var cache = new Dictionary<Mesh,(Mesh middle,Mesh far)>();
        var entries = new List<QuestSceneryDetail.Entry>();
        foreach (var f in roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)))
        {
            var mesh = f.sharedMesh;
            if (!mesh || mesh.vertexCount < 4000 || !f.TryGetComponent<MeshRenderer>(out var renderer)
                || f.GetComponentInParent<LODGroup>() || renderer.isPartOfStaticBatch) continue;
            string path = AssetDatabase.GetAssetPath(mesh);
            bool carving = scene.name=="Silat scene" && (path.StartsWith("Assets/Colour and texture/Ceiling Wall Carving ",StringComparison.Ordinal)
                || path=="Assets/Colour and texture/tinker 3.obj");
            bool house = (scene.name=="Cultural Roaming" && path=="Assets/CulturalRoaming/Generated/RestaurantDoorwayClear.asset")
                || (scene.name=="DragonBoat" && path.EndsWith("/3D traditional Malay housing model.fbx",StringComparison.Ordinal));
            if ((!house && !carving) || mesh.blendShapeCount!=0 || mesh.bindposeCount!=0 ||
                Enumerable.Range(0,mesh.subMeshCount).Any(i=>mesh.GetTopology(i)!=MeshTopology.Triangles)) continue;
            var total=Triangles(mesh);
            if (total < (house ? 500000 : 25000)) continue;
            if (!cache.TryGetValue(mesh,out var levels))
            {
                // Lock open boundaries on architecture. In particular, keep the two
                // restaurant door cutouts. No temple, mosque or pagoda is eligible.
                uint flags=house ? 1u : 0u;
                var middle=Simplify(mesh,total,house?350000:18000,house ? .00065f : .003f,flags,.45);
                var far=Simplify(mesh,total,house?130000:5500,house ? .0016f : .009f,flags);
                if (Triangles(far)>Triangles(middle)) far=middle;
                levels=(middle,far);
                cache.Add(mesh,levels);
                Debug.Log($"[Scenery] {scene.name} {mesh.name} {total} -> {Triangles(middle)} -> {Triangles(far)}");
            }
            if (levels.far==mesh) continue;
            // Static batching would merge the filters and prevent runtime mesh changes.
            var editorFlags = GameObjectUtility.GetStaticEditorFlags(f.gameObject);
            if ((editorFlags & StaticEditorFlags.BatchingStatic) != 0)
                GameObjectUtility.SetStaticEditorFlags(f.gameObject, editorFlags & ~StaticEditorFlags.BatchingStatic);
            entries.Add(new QuestSceneryDetail.Entry{filter=f,renderer=renderer,close=mesh,
                middle=levels.middle,far=levels.far,nearLimit=house?7f:1.2f,farLimit=house?20f:3.2f});
        }
        if (entries.Count==0) return null;
        var host=new GameObject("Quest scenery detail");
        SceneManager.MoveGameObjectToScene(host,scene);
        var controller=host.AddComponent<QuestSceneryDetail>();
        var rig=roots.SelectMany(r=>r.GetComponentsInChildren<Unity.XR.CoreUtils.XROrigin>(true)).FirstOrDefault();
        controller.Configure(entries.ToArray(),rig ? rig.Camera : null);
        Debug.Log($"[Scenery] {scene.name} {entries.Count} renderers, {cache.Count} shared sources");
        return controller;
    }

    public static void Reduce(CulturalRoamingModule module)
    {
        var cache = new Dictionary<Mesh, Mesh>();
        var chineseRoot = module.chineseArea.transform.root;
        var prayerSpaces = chineseRoot.GetComponentsInChildren<BuddhistPrayerZone>(true);
        foreach (var root in new[] {module.malayArea.transform, chineseRoot})
        {
            long before = 0, after = 0;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = filter.sharedMesh;
                if (!source || !filter.GetComponent<MeshRenderer>()) continue;
                long count = Triangles(source);
                before += count;
                if (!IsKnownDecorativeProp(filter, source) ||
                    (root == chineseRoot && (TryChineseDecoration(source, out _) || PreservePrayerMesh(filter, prayerSpaces))))
                {
                    after += count;
                    continue;
                }
                if (count > 3000 && source.blendShapeCount == 0 && source.bindposeCount == 0
                    && Enumerable.Range(0,source.subMeshCount).All(i => source.GetTopology(i)==MeshTopology.Triangles))
                {
                    if (!cache.TryGetValue(source, out var reduced))
                    {
                        reduced = Simplify(source, count);
                        cache[source] = reduced;
                    }
                    if (reduced != source) filter.sharedMesh = reduced;
                }
                after += Triangles(filter.sharedMesh);
            }
            Debug.Log($"[TrackMeshes] {root.name} static mesh triangles including inactive objects: {before} -> {after}");
        }
        InstallChineseDecorationLods(chineseRoot);
    }

    // Only explicitly identified static scan assets get a second visual mesh.
    // The original renderer, submeshes, materials, collider and interaction stay in place.
    static void InstallChineseDecorationLods(Transform root)
    {
        var entries = new List<QuestTrackVisibility.DecorationLod>();
        var cache = new Dictionary<Mesh, Mesh>();
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var source = filter.sharedMesh;
            if (!source || !filter.TryGetComponent<MeshRenderer>(out _) ||
                !TryChineseDecoration(source, out var profile) ||
                source.blendShapeCount != 0 || source.bindposeCount != 0 ||
                source.subMeshCount == 0 ||
                Enumerable.Range(0, source.subMeshCount).Any(i => source.GetTopology(i) != MeshTopology.Triangles))
                continue;
            long count = Triangles(source);
            if (count < 50000) continue;
            if (!cache.TryGetValue(source, out var distant))
            {
                distant = Simplify(source, count, profile.budget, profile.error);
                cache.Add(source, distant);
            }
            if (distant == source) continue;
            entries.Add(new QuestTrackVisibility.DecorationLod
            {
                filter = filter, distantMesh = distant,
                detailDistance = profile.detail, drawDistance = profile.draw
            });
        }
        if (entries.Count == 0) return;
        if (!root.TryGetComponent<QuestTrackVisibility>(out var visibility))
            visibility = root.gameObject.AddComponent<QuestTrackVisibility>();
        visibility.SetDecorationLods(entries.ToArray());
        Debug.Log($"[TrackMeshes] Chinese decorative distance LODs: {entries.Count} renderers, {cache.Count} source meshes.");
    }

    static bool TryChineseDecoration(Mesh source, out (int budget, float error, float detail, float draw) profile)
    {
        string path = AssetDatabase.GetAssetPath(source);
        if (path.EndsWith("/BambooGarden/Bamboo.fbx", StringComparison.Ordinal))
            profile = (14500, .006f, 5f, 35f);
        else if (path.Contains("/StatuesOfGenerals/"))
            profile = (9500, .045f, 2.25f, 29f);
        else if (path.Contains("/chinese-porcelain-famille-rose-vase-2/"))
            profile = (30000, .035f, 1.35f, 18f);
        else if (path.EndsWith("/BuddhistProps/Carved_Granite_Panel.fbx", StringComparison.Ordinal))
            profile = (15000, .045f, 1.9f, 23f);
        else if (path.EndsWith("/BuddhistProps/Seated_Buddhist_Monk.fbx", StringComparison.Ordinal) ||
                 path.Contains("/stone-buddha-statue/") || path.Contains("/bronze-dragon-incense-urn-scaniverse/"))
            profile = (13000, .035f, 2f, 27f);
        else
        {
            profile = default;
            return false;
        }
        return true;
    }

    static bool IsKnownDecorativeProp(MeshFilter filter, Mesh source)
    {
        var path = AssetDatabase.GetAssetPath(source);
        if (path.Contains("/cakra-donya-bell/") ||
            path.Contains("/weathered-dark-wood-luohan-bed-arhat-bed/") ||
            path.Contains("/chinese-porcelain-famille-rose-vase-2/") ||
            path.Contains("/bol-bowl/") ||
            path.Contains("/gado-gado-indonesian-salad-scaniverse/") ||
            path.Contains("/sotong-kangkung-scaniverse/"))
            return true;
        for (var parent = filter.transform.parent; parent; parent = parent.parent)
            if (parent.name == "Mosque Ancient Arch Courtyard")
                return filter.name.StartsWith("Helix", StringComparison.Ordinal);
        return filter.name == "frange1" || filter.name == "frange2";
    }

    static bool PreservePrayerMesh(MeshFilter filter, BuddhistPrayerZone[] prayerSpaces)
    {
        for (var parent = filter.transform; parent; parent = parent.parent)
            if (parent.name == "Chinese Buddhist Pagoda" || parent.name == "Pagoda Fortune Stick Station")
                return true;

        var bounds = filter.GetComponent<MeshRenderer>().bounds;
        // The prayer hall is assembled from several scene objects. Preserve the
        // roof, walls and altar meshes surrounding the authored prayer point.
        foreach (var zone in prayerSpaces)
            if (bounds.SqrDistance(zone.transform.position) <= 100f)
                return true;
        return false;
    }

    static long Triangles(Mesh mesh) => Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i)/3);

    static Mesh Simplify(Mesh source, long total, int budget = 24000, float error = .012f,
        uint flags = 0, double maxFraction = .18)
    {
        var positions = source.vertices;
        if (positions.Length == 0) return source;
        var keep = new List<int>();
        var remap = new int[positions.Length];
        var parts = new int[source.subMeshCount][];
        double fraction = Math.Min(maxFraction, (double)budget / total);
        for (int i=0; i<parts.Length; i++)
        {
            var indices = source.GetTriangles(i);
            if (indices.Length > 1800)
            {
                int target = 3 * Math.Max(500, (int)(indices.Length / 3 * fraction));
                var output = new int[indices.Length];
                int n = (int)meshopt_simplify(output, indices, (UIntPtr)indices.Length, positions,
                    (UIntPtr)positions.Length, (UIntPtr)12, (UIntPtr)target, error, flags, out _).ToUInt64();
                if (n >= 3 && n < indices.Length && n%3 == 0)
                {
                    Array.Resize(ref output,n);
                    indices = output;
                }
            }
            for (int j=0; j<indices.Length; j++)
            {
                int original = indices[j];
                if (remap[original]==0) {keep.Add(original); remap[original]=keep.Count;}
                indices[j]=remap[original]-1;
            }
            parts[i]=indices;
        }
        if (keep.Count==0 || parts.Sum(p=>(long)p.Length) >= total*3) return source;
        var result = new Mesh {name=source.name+" (Quest)", indexFormat=keep.Count>65535 ?
            UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16};
        result.vertices = Copy(positions,keep);
        if (source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) result.normals=Copy(source.normals,keep);
        if (source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)) result.tangents=Copy(source.tangents,keep);
        if (source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) result.colors=Copy(source.colors,keep);
        for (int i=0;i<8;i++)
        {
            var attr=UnityEngine.Rendering.VertexAttribute.TexCoord0+i;
            if (!source.HasVertexAttribute(attr)) continue;
            if (source.GetVertexAttributeDimension(attr)==2) {
                var uv = new List<Vector2>(); source.GetUVs(i,uv); result.SetUVs(i,Copy(uv,keep));
            } else {
                var uv = new List<Vector4>(); source.GetUVs(i,uv); result.SetUVs(i,Copy(uv,keep));
            }
        }
        result.subMeshCount=parts.Length;
        for(int i=0;i<parts.Length;i++) result.SetTriangles(parts[i],i,false);
        result.bounds=source.bounds;
        return result;
    }

    static T[] Copy<T>(IList<T> data,List<int> keep)
    {
        var dst=new T[keep.Count];
        for(int i=0;i<dst.Length;i++) dst[i]=data[keep[i]];
        return dst;
    }
}
