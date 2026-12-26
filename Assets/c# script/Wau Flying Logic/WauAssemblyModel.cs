using System.Collections.Generic;
using UnityEngine;

/// <summary>The same fitted pieces are used at the bench, in Kyle's hands and in flight.</summary>
internal sealed class WauAssemblyModel
{
    internal static readonly string[] Names =
    {
        "Bamboo spine", "Cross spar", "Left wing frame", "Right wing frame", "Waist and tail frame",
        "Left wing paper", "Right wing paper", "Tail paper", "Humming bow", "Two-point bridle"
    };

    private static readonly Vector2[] Wing =
    {
        new Vector2(0f, .295f), new Vector2(.18f, .322f), new Vector2(.37f, .275f),
        new Vector2(.515f, .181f), new Vector2(.576f, .084f), new Vector2(.545f, .060f),
        new Vector2(.37f, .047f), new Vector2(.17f, -.058f), new Vector2(0f, -.12f)
    };

    private static readonly Vector2[] Tail =
    {
        new Vector2(-.305f, -.285f), new Vector2(-.19f, -.31f), new Vector2(0f, -.258f),
        new Vector2(.19f, -.31f), new Vector2(.305f, -.285f), new Vector2(.27f, -.382f),
        new Vector2(.165f, -.443f), new Vector2(0f, -.46f), new Vector2(-.165f, -.443f),
        new Vector2(-.27f, -.382f)
    };

    internal readonly Transform Root;
    internal readonly Transform[] Pieces = new Transform[Names.Length];
    internal readonly Dictionary<Transform, List<Vector3[]>> GuidePaths = new Dictionary<Transform, List<Vector3[]>>();
    internal readonly Bounds[] PieceBounds = new Bounds[Names.Length];
    internal readonly Vector3 LineTie = new Vector3(0f, .03f, -.175f);
    private readonly List<Mesh> meshes = new List<Mesh>();
    private readonly Material bamboo, paper, cord, gold, red;

    internal WauAssemblyModel(Transform jig, Material wood, Material sail, Material binding)
    {
        bamboo = Finish(wood, new Color(.89f, .64f, .32f));
        gold = Finish(binding, new Color(.96f, .70f, .29f));
        cord = Finish(binding, new Color(.94f, .83f, .61f));
        paper = new Material(sail);
        paper.color = new Color(.74f,.82f,.90f);
        paper.SetFloat("_Glossiness", .12f);
        red = Finish(binding, new Color(.48f, .105f, .10f));

        Root = new GameObject("Assembled Wau Kucing").transform;
        Root.SetParent(jig, false);
        for (int i = 0; i < Names.Length; i++)
        {
            Pieces[i] = new GameObject(Names[i]).transform;
            Pieces[i].SetParent(Root, false);
            GuidePaths.Add(Pieces[i], new List<Vector3[]>());
        }

        Tube(Pieces[0], "Tapered bamboo backbone", FramePath(new Vector2(0, -.459f), new Vector2(0, .459f)), .013f, bamboo);
        // The jig has 49.5 mm of clearance to the mat, including tube radii.
        Tube(Pieces[1], "Bowed bamboo cross spar",
            new[] { new Vector3(-.57f, .085f, .015f), new Vector3(-.34f, .115f, .031f), new Vector3(0, .133f, .040f),
                new Vector3(.34f, .115f, .031f), new Vector3(.57f, .085f, .015f) }, .009f, bamboo);
        Lash(Pieces[1], new Vector3(0, .133f, .030f));
        WingFrame(Pieces[2], -1);
        WingFrame(Pieces[3], 1);
        Tube(Pieces[4], "Bamboo tail outline", SmoothOutline(Tail, 1, .021f), .008f, bamboo);
        Tube(Pieces[4], "Waist braces", FramePath(new Vector2(-.302f,-.284f), new Vector2(0f, -.085f),
            new Vector2(.302f,-.284f)), .008f, bamboo);
        Tube(Pieces[4], "Tail cross tie", FramePath(new Vector2(-.27f,-.382f), new Vector2(.27f,-.382f)), .005f, bamboo);
        Lash(Pieces[4], new Vector3(0,-.085f,.021f));
        PaperPanel(Pieces[5], Wing, -1, new Vector2(-.22f, .13f), true);
        PaperPanel(Pieces[6], Wing, 1, new Vector2(.22f, .13f), true);
        PaperPanel(Pieces[7], Tail, 1, new Vector2(0, -.363f), false);
        var bow = new[]
        {
            new Vector3(-.215f,.413f,.035f),new Vector3(-.11f,.392f,.038f), new Vector3(0,.380f,.041f),
            new Vector3(.11f,.392f,.038f),new Vector3(.215f,.413f,.035f)
        };
        Tube(Pieces[8], "Bamboo busul bow", bow, .008f, bamboo);
        Panel(Pieces[8], "Humming ribbon", new[]
        {
            new Vector3(-.213f,.415f,.034f), new Vector3(.213f,.415f,.034f),
            new Vector3(.213f,.443f,.033f), new Vector3(-.213f,.443f,.033f)
        }, new Vector3(0,.429f,.034f), red);
        Lash(Pieces[8], new Vector3(0,.39f,.030f));
        for (int i = -2; i <= 2; i++)
        {
            float x = i * .011f;
            Tube(Pieces[8], "Paper fringe", new[]
            {
                new Vector3(x,.455f,.005f), new Vector3(x * 1.4f,.492f,-.009f),
                new Vector3(x * 1.55f,.513f - Mathf.Abs(i) * .004f,-.025f)
            }, .0045f, i % 2 == 0 ? gold : red);
        }
        Tube(Pieces[9], "Bridle from head to waist", new[]
        {
            new Vector3(0,.274f,.015f), LineTie, new Vector3(0,-.212f,.016f)
        }, .004f, cord);
        Lash(Pieces[9], new Vector3(0,.274f,.005f));
        Lash(Pieces[9], new Vector3(0,-.212f,.005f));

        for (int i = 0; i < Pieces.Length; i++)
        {
            var filters = Pieces[i].GetComponentsInChildren<MeshFilter>();
            Bounds bounds = filters[0].sharedMesh.bounds;
            foreach (var filter in filters) bounds.Encapsulate(filter.sharedMesh.bounds);
            PieceBounds[i] = bounds;
            Pieces[i].gameObject.SetActive(false);
        }
    }

    private static Material Finish(Material template, Color tone)
    {
        var material = new Material(template) { color = tone, mainTexture = null };
        material.SetFloat("_Glossiness", .17f);
        return material;
    }

    private void WingFrame(Transform part, int sign)
    {
        Tube(part, "Bent bamboo wing perimeter", SmoothOutline(Wing, sign, .019f), .007f, bamboo);
        Tube(part, "Wing rib", FramePath(new Vector2(0, .06f), new Vector2(sign * .205f, .105f),
            new Vector2(sign * .405f, .218f)), .006f, bamboo);
        Lash(part, new Vector3(sign * .033f, .301f, .019f));
    }

    private void PaperPanel(Transform part, Vector2[] outline, int sign, Vector2 centre, bool wing)
    {
        var edge = SmoothOutline(outline, sign, -.009f);
        Panel(part, "Patterned paper", edge, new Vector3(centre.x, centre.y, -.047f), paper);
        Tube(part, "Dyed border binding", edge, .0065f, red);
        var inset = new Vector3[edge.Length];
        for (int i = 0; i < edge.Length; i++)
        {
            inset[i] = Vector3.Lerp(edge[i], centre, .085f);
            inset[i].z = -.023f;
        }
        Tube(part, "Fine gold paper edge", inset, .0029f, gold);
        int repeats = wing ? 3 : 1;
        for (int i = 0; i < repeats; i++)
        {
            float x = centre.x + sign * .094f * i;
            float y = centre.y + (wing ? .023f * i : 0f);
            float width = wing ? .039f - .006f * i : .064f;
            float height = wing ? .052f - .007f * i : .045f;
            Panel(part, "Cut-paper petal", new[]
            {
                new Vector3(x-width,y,-.053f), new Vector3(x,y-height,-.053f),
                new Vector3(x+width,y,-.053f), new Vector3(x,y+height,-.053f)
            }, new Vector3(x,y,-.054f), gold);
        }
    }

    private void Lash(Transform part, Vector3 at)
    {
        const int turns = 4;
        var points = new Vector3[turns * 8 + 1];
        for (int i = 0; i < points.Length; i++)
        {
            float phase = i * Mathf.PI / 4f;
            points[i] = at + new Vector3(Mathf.Cos(phase) * .016f, (i / 32f - .5f) * .023f,
                Mathf.Sin(phase) * .016f);
        }
        Tube(part, "Wrapped binding", points, .0027f, cord);
    }

    private static Vector3[] FramePath(params Vector2[] points)
    {
        var path = new Vector3[points.Length];
        for (int i = 0; i < path.Length; i++) path[i] = new Vector3(points[i].x, points[i].y, .023f);
        return path;
    }

    private static Vector3[] SmoothOutline(Vector2[] points, int mirror, float depth)
    {
        const int segments = 4;
        var result = new Vector3[points.Length * segments + 1];
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 a = points[(i + points.Length - 1) % points.Length];
            Vector2 b = points[i];
            Vector2 c = points[(i + 1) % points.Length];
            Vector2 d = points[(i + 2) % points.Length];
            for (int j = 0; j < segments; j++)
            {
                float t = j / (float)segments;
                Vector2 p = b + .5f * t * ((c - a) + t * ((2*a - 5*b + 4*c - d) + t * (3*b - 3*c + d - a)));
                result[i * segments + j] = new Vector3(mirror * p.x, p.y, depth);
            }
        }
        result[result.Length - 1] = result[0];
        return result;
    }

    private void Panel(Transform part, string name, Vector3[] edge, Vector3 centre, Material material)
    {
        int count = edge[0] == edge[edge.Length - 1] ? edge.Length - 1 : edge.Length;
        Vector3[] guide = new Vector3[count + 1];
        System.Array.Copy(edge, guide, count);
        guide[count] = guide[0];
        if (name != "Cut-paper petal") GuidePaths[part].Add(guide);
        int verticesPerSide = count + 1;
        var vertices = new Vector3[verticesPerSide * 2];
        var triangles = new int[count * 6];
        var uv = new Vector2[vertices.Length];
        for (int side = 0; side < 2; side++)
        {
            int root = side * verticesPerSide;
            vertices[root] = centre;
            for (int i = 0; i < count; i++)
            {
                vertices[root + i + 1] = edge[i];
                int offset = (side * count + i) * 3;
                int next = (i + 1) % count + 1;
                triangles[offset] = root;
                triangles[offset + 1] = root + (side == 0 ? i + 1 : next);
                triangles[offset + 2] = root + (side == 0 ? next : i + 1);
            }
        }
        for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(vertices[i].x + .5f, vertices[i].y + .5f);
        MeshObject(part, name, vertices, triangles, material, uv);
    }

    private void Tube(Transform part, string name, Vector3[] path, float radius, Material material)
    {
        if (name != "Wrapped binding" && name != "Dyed border binding" && name != "Fine gold paper edge")
            GuidePaths[part].Add(path);
        const int sides = 6;
        var vertices = new Vector3[path.Length * sides];
        var triangles = new int[(path.Length - 1) * sides * 6];
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 direction = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(0, i - 1)]).normalized;
            Vector3 normal = Vector3.Cross(direction, Vector3.forward).normalized;
            if (normal.sqrMagnitude < .01f) normal = Vector3.right;
            Vector3 binormal = Vector3.Cross(direction, normal);
            for (int j = 0; j < sides; j++)
            {
                float angle = j * 2f * Mathf.PI / sides;
                vertices[i * sides + j] = path[i] + radius * (normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle));
                if (i == path.Length - 1) continue;
                int a = i * sides + j;
                int b = i * sides + (j + 1) % sides;
                int index = a * 6;
                triangles[index] = a;
                triangles[index + 1] = b;
                triangles[index + 2] = a + sides;
                triangles[index + 3] = b;
                triangles[index + 4] = b + sides;
                triangles[index + 5] = a + sides;
            }
        }
        MeshObject(part, name, vertices, triangles, material);
    }

    private void MeshObject(Transform parent, string name, Vector3[] vertices, int[] triangles,
        Material material, Vector2[] uv = null)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles, uv = uv };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial = material;
        meshes.Add(mesh);
    }

    internal void Dispose()
    {
        foreach (var mesh in meshes) Object.Destroy(mesh);
        Object.Destroy(bamboo);
        Object.Destroy(paper);
        Object.Destroy(cord);
        Object.Destroy(gold);
        Object.Destroy(red);
    }
}
