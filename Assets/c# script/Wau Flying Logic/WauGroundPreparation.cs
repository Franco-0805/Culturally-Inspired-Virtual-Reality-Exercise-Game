using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Fits the kite at the bench, then hands the completed build to the courtyard guide.</summary>
public sealed class WauGroundPreparation : MonoBehaviour
{
    private static readonly string[] FitInstructions =
    {
        "Lay the bamboo spine down the centre.",
        "Tie the cross spar across the spine.",
        "Fit the left wing frame to the cross spar.",
        "Fit the right wing frame to the cross spar.",
        "Tie the waist and tail frame below the wings.",
        "Fit the patterned paper over the left wing.",
        "Fit the patterned paper over the right wing.",
        "Fit the patterned paper over the tail.",
        "Tie the humming bow across the head.",
        "Tie the bridle from the head to the waist."
    };

    private Transform bench, launchStand, jig, supply;
    private Mesh outline;
    private Material outlineMaterial;
    private bool aligned, rayGrab;
    private float guideDepth;
    private string placementHint;
    private Vector3 grabOffset, rayPlaneOffset;
    private Quaternion gripOffset;
    private static readonly Color OutlineColor = new Color(1f,.78f,.38f);
    private static readonly Color AlignedColor = new Color(.30f,1f,.53f);
    private const float TraySurface = 1.046f;
    private WauPhysicsControl kite;
    private Collider kiteCollider;
    private WauGuideCompanion guide;
    private WauAssemblyModel model;
    private Transform heldPiece;
    private BoxCollider supplyTarget;
    private TMP_Text supplyLabel;
    private GameObject play;
    private Material matMaterial;
    private bool fitting;
    private int nextPart;

    public bool IsAssembled => nextPart == WauAssemblyModel.Names.Length;
    public bool IsAtLaunchStand { get; private set; }
    public bool IsBeingDelivered => IsAssembled && !IsAtLaunchStand;
    public bool ReadyToFit => aligned && heldPiece != null && !fitting;
    public string Instruction { get; private set; }

    public void Configure(Transform workbench, Transform stand, WauPhysicsControl playerKite, GameObject playButton,
        TMP_FontAsset font, Material wood, Material paper, Material cord, WauGuideCompanion companion)
    {
        bench = workbench;
        launchStand = stand;
        kite = playerKite;
        guide = companion;
        kiteCollider = kite.GetComponent<Collider>();
        play = playButton;
        foreach (var renderer in kite.GetComponentsInChildren<MeshRenderer>(true))
            renderer.enabled = false;
        kiteCollider.enabled = false;
        play.SetActive(false);
        Piece(launchStand, "Felt tail seat", new Vector3(0,.418f,.006f),
            new Vector3(.39f,.039f,.085f), cord);
        for (int side = -1; side <= 1; side += 2)
        {
            var rest = Piece(launchStand, "Tilting bamboo support", new Vector3(side * .15f,.513f,-.061f),
                new Vector3(.037f,.235f,.053f), wood);
            rest.localRotation = Quaternion.Euler(-12f,0f,0f);
        }

        jig = new GameObject("Wau assembly jig").transform;
        jig.SetParent(bench, false);
        jig.localPosition = new Vector3(.34f, 1.062f, -.27f);
        jig.localRotation = Quaternion.Euler(90f, 0f, 0f);
        model = new WauAssemblyModel(jig, wood, paper, cord);
        supply = new GameObject("Wau parts tray").transform;
        supply.SetParent(bench, false);
        supply.localPosition = new Vector3(-.91f, 1.063f, -.27f);
        supply.localRotation = jig.localRotation;
        Piece(bench, "Parts tray", new Vector3(-.91f, 1.018f, -.27f),
            new Vector3(1.19f, .044f, .98f), wood);
        supplyTarget = supply.gameObject.AddComponent<BoxCollider>();
        supplyTarget.isTrigger = true;
        supplyTarget.size = new Vector3(.59f, .94f, .18f);
        matMaterial = new Material(cord) { color = new Color(.145f,.228f,.210f), mainTexture = null };
        matMaterial.SetFloat("_Glossiness", .07f);
        Piece(bench, "Assembly mat", new Vector3(.34f, 1.003f, -.27f),
            new Vector3(1.25f,.019f,.96f), matMaterial);
        Piece(bench, "Parts tray felt", new Vector3(-.91f, TraySurface - .004f, -.27f),
            new Vector3(1.16f,.008f,.95f), matMaterial);

        // Fix the legend to the tray lip. Its whole face sits above the felt even at a shallow viewing angle.
        var plaque = Piece(bench, "Parts tray label plate", new Vector3(-.91f, TraySurface + .014f, -.764f),
            new Vector3(.82f, .084f, .018f), matMaterial);
        plaque.localRotation = Quaternion.Euler(54f, 0f, 0f);
        supplyLabel = Label("Part label", bench, font);
        supplyLabel.transform.SetLocalPositionAndRotation(
            plaque.localPosition + plaque.localRotation * (Vector3.back * .011f), plaque.localRotation);

        outlineMaterial = new Material(Shader.Find("Sprites/Default"));
        var guideOutline = new GameObject("Dashed assembly outline");
        guideOutline.transform.SetParent(jig, false);
        outline = new Mesh { name = "Wau part guide" };
        guideOutline.AddComponent<MeshFilter>().sharedMesh = outline;
        var outlineRenderer = guideOutline.AddComponent<MeshRenderer>();
        outlineRenderer.sharedMaterial = outlineMaterial;
        outlineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ProtectTable(bench, new Vector3(-.27f,.50f,-.27f), new Vector3(2.51f,1.06f,1.02f));
        ProtectTable(launchStand, new Vector3(0,.24f,0), new Vector3(1.04f,.52f,.65f));
        ShowPart();
    }

    private static void ProtectTable(Transform table, Vector3 centre, Vector3 size)
    {
        // The scene's baked NavMesh predates these work surfaces.
        var obstacle = table.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = centre;
        obstacle.size = size + new Vector3(.24f,0f,.24f);
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;
    }

    public bool CanSelect(Transform hit, Vector3 pinch) =>
        !IsAssembled && !fitting && heldPiece == null &&
        (hit == supply || Vector3.Distance(supplyTarget.ClosestPoint(pinch), pinch) < .045f);

    public void Grab(Ray ray, Quaternion handRotation, bool useRay)
    {
        if (heldPiece != null || fitting || IsAssembled) return;
        heldPiece = model.Pieces[nextPart];
        rayGrab = useRay;
        grabOffset = Quaternion.Inverse(handRotation) * (heldPiece.position - ray.origin);
        gripOffset = Quaternion.Inverse(handRotation) * heldPiece.rotation;
        // Preserve the selected point in the plane. Tray height and the depth of the
        // bowed parts must not count against the player's placement tolerance.
        rayPlaneOffset = Vector3.ProjectOnPlane(
            heldPiece.position - (TryProject(ray, out var point) ? point : ray.origin), jig.forward);
        supplyTarget.enabled = false;
        supplyLabel.text = "MATCH THE DASHED OUTLINE";
        Instruction = placementHint;
    }

    public void MoveHeld(Ray ray, Quaternion handRotation)
    {
        if (heldPiece == null || fitting) return;
        Vector3 position;
        Quaternion rotation;
        if (rayGrab)
        {
            if (!TryProject(ray, out var point))
            {
                SetAligned(false);
                return;
            }
            position = point + rayPlaneOffset;
            rotation = jig.rotation;
        }
        else
        {
            position = ray.origin + handRotation * grabOffset;
            rotation = handRotation * gripOffset;
        }

        Vector3 centre = model.PieceBounds[nextPart].center;
        bool fittingBridle = nextPart == model.Pieces.Length - 1;
        float distanceTolerance = fittingBridle ? .22f : .085f;
        float angleTolerance = fittingBridle ? 65f : 16f;
        float distance = Vector3.Distance(position + rotation * centre, jig.TransformPoint(centre));
        float angle = Quaternion.Angle(rotation, jig.rotation);
        // Keep the original entry tolerances. A small exit margin prevents the
        // release cue from flickering with hand tremor or controller noise.
        bool fits = distance < distanceTolerance + (aligned ? .012f : 0f) &&
                    angle < angleTolerance + (aligned ? 3f : 0f);
        SetAligned(fits);
        if (rayGrab)
        {
            // Lift the part clear of the raised tray during a ray drag. Fade the
            // lift near the jig, keeping it independent of the alignment test.
            float lift = TraySurface + .035f + model.PieceBounds[nextPart].max.z - jig.localPosition.y;
            position += bench.up * Mathf.SmoothStep(0f, lift, distance / .14f);
        }
        float error = Mathf.Max(distance / distanceTolerance, angle / angleTolerance);
        float attraction = fits ? Mathf.SmoothStep(fittingBridle ? .75f : .48f, 0f, Mathf.InverseLerp(.55f, 1.2f, error)) : 0f;
        heldPiece.SetPositionAndRotation(Vector3.Lerp(position, jig.position, attraction),
            Quaternion.Slerp(rotation, jig.rotation, attraction));
    }

    public void Release(bool tracked)
    {
        if (heldPiece == null || fitting) return;
        if (tracked && aligned)
        {
            StartCoroutine(FitPart());
            return;
        }
        heldPiece = null;
        ShowPart();
    }

    private bool TryProject(Ray ray, out Vector3 point)
    {
        var plane = new Plane(-jig.forward, jig.position);
        bool hit = plane.Raycast(ray, out float distance) && distance < 6f;
        point = ray.GetPoint(distance);
        return hit;
    }

    private void SetAligned(bool value)
    {
        if (aligned == value) return;
        aligned = value;
        outlineMaterial.color = value ? AlignedColor : OutlineColor;
        supplyLabel.color = value ? AlignedColor : OutlineColor;
        supplyLabel.text = value ? "RELEASE TO FIT" : "MATCH THE DASHED OUTLINE";
        Instruction = value ? "Aligned. Release to fit." : placementHint;
    }

    private void ShowPart()
    {
        var part = model.Pieces[nextPart];
        var bounds = model.PieceBounds[nextPart];
        // Seat even the tall bridle on the felt rather than burying its ends.
        Vector3 tray = supply.localPosition;
        tray.y = TraySurface + bounds.extents.z;
        supply.localPosition = tray;
        part.SetPositionAndRotation(supply.TransformPoint(-bounds.center), supply.rotation);
        part.gameObject.SetActive(true);
        supplyTarget.size = bounds.size + new Vector3(.09f,.09f,.10f);
        supplyTarget.enabled = true;
        // Negative jig Z points up. Project the outline just above the fitted
        // material, without following the bridle up into the air.
        guideDepth = Mathf.Min(guideDepth, Mathf.Max(-.062f, bounds.min.z - .007f));
        DrawOutline(model.GuidePaths[part]);
        aligned = false;
        outlineMaterial.color = OutlineColor;
        supplyLabel.color = new Color(1f,.94f,.74f);
        supplyLabel.text = $"{nextPart + 1}/{WauAssemblyModel.Names.Length}   {WauAssemblyModel.Names[nextPart].ToUpperInvariant()}";
        placementHint = FitInstructions[nextPart] + " Match the dashed outline.";
        Instruction = $"Pick up the {WauAssemblyModel.Names[nextPart].ToLowerInvariant()} ({nextPart + 1}/{WauAssemblyModel.Names.Length}).";
    }

    private void DrawOutline(List<Vector3[]> paths)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        foreach (var path in paths)
        {
            float phase = 0f;
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 start = path[i - 1], end = path[i];
                start.z = end.z = guideDepth;
                float length = Vector3.Distance(start,end);
                Vector3 normal = Vector3.Cross(end - start, Vector3.forward).normalized * .004f;
                for (float offset = 0; offset < length;)
                {
                    bool visible = phase < .021f;
                    float step = Mathf.Min(length - offset, (visible ? .021f : .035f) - phase);
                    if (visible && step > .0001f)
                    {
                        Vector3 a = Vector3.Lerp(start,end,offset / length);
                        Vector3 b = Vector3.Lerp(start,end,(offset + step) / length);
                        int first = vertices.Count;
                        vertices.Add(a + normal);
                        vertices.Add(a - normal);
                        vertices.Add(b + normal);
                        vertices.Add(b - normal);
                        triangles.Add(first);
                        triangles.Add(first + 1);
                        triangles.Add(first + 2);
                        triangles.Add(first + 2);
                        triangles.Add(first + 1);
                        triangles.Add(first + 3);
                    }
                    offset += step;
                    phase = Mathf.Repeat(phase + step + .000001f, .035f);
                }
            }
        }
        outline.Clear();
        outline.SetVertices(vertices);
        outline.SetTriangles(triangles, 0);
    }

    private IEnumerator FitPart()
    {
        fitting = true;
        supplyLabel.text = "FITTED";
        Instruction = "Part fitted.";
        Vector3 from = heldPiece.localPosition;
        Quaternion fromRotation = heldPiece.localRotation;
        for (float t = 0; t < 1f; t += Time.deltaTime / .17f)
        {
            float move = Mathf.SmoothStep(0, 1, t);
            heldPiece.localPosition = Vector3.Lerp(from, Vector3.zero, move);
            heldPiece.localRotation = Quaternion.Slerp(fromRotation, Quaternion.identity, move);
            yield return null;
        }
        heldPiece.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        outline.Clear();
        heldPiece.localScale = Vector3.one;
        heldPiece = null;
        nextPart++;
        fitting = false;
        if (!IsAssembled)
        {
            ShowPart();
            yield break;
        }

        supplyLabel.text = "WAU COMPLETE";
        Instruction = "Follow Kyle as he carries the Wau to the outdoor cradle.";
        yield return Deliver();
    }

    private IEnumerator Deliver()
    {
        Vector3 rest = launchStand.TransformPoint(new Vector3(0,.892f,-.09f));
        Quaternion restRotation = launchStand.rotation * Quaternion.Euler(12f,180f,0f);
        if (guide != null)
        {
            // The entrance opening is centred between the two courtyard walls.
            Vector3 insideGate = new Vector3(287.08f, 0f, 158.65f);
            Vector3 outsideGate = new Vector3(287.08f, 0f, 155.32f);
            Vector3 pickup = bench.TransformPoint(new Vector3(.26f, 0f, -1.01f));
            Vector3 drop = launchStand.TransformPoint(new Vector3(-.13f,0f,.64f));
            yield return ApproachWorkbench(pickup, insideGate);
            while (!guide.WalkForDelivery(pickup, jig.position)) yield return null;
            while (!guide.FaceForDelivery(jig.position)) yield return null;
            guide.SetCarryPose(model.Root);
            yield return MoveKite(() => guide.CarryPosition, () => guide.CarryRotation, jig.position, .84f);
            model.Root.SetParent(guide.CarryMount, true);
            model.Root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            while (!guide.WalkForDelivery(insideGate, outsideGate)) yield return null;
            while (!guide.WalkForDelivery(outsideGate, drop)) yield return null;
            while (!guide.WalkForDelivery(drop, rest)) yield return null;
            while (!guide.FaceForDelivery(rest)) yield return null;

            model.Root.SetParent(jig, true);
            yield return MoveKite(() => rest, () => restRotation, rest, .71f);
            guide.SetCarryPose(null);
            // Wait beside the cradle so his body stays out of the aiming lane.
            Vector3 aside = launchStand.TransformPoint(new Vector3(-1.14f,0f,.58f));
            float until = Time.time + 1.25f;
            while (Time.time < until && !guide.WalkForDelivery(aside, rest)) yield return null;
        }

        kite.SetLaunchStand(rest, restRotation);
        model.Root.SetParent(kite.transform, true);
        model.Root.SetPositionAndRotation(rest, restRotation);
        var tie = new GameObject("Wau bridle attachment").transform;
        tie.SetParent(model.Root, false);
        tie.localPosition = model.LineTie;
        kite.SetLineTie(tie);
        kiteCollider.enabled = true;
        IsAtLaunchStand = true;
        play.SetActive(true);
    }

    private IEnumerator ApproachWorkbench(Vector3 pickup, Vector3 insideGate)
    {
        if (guide.transform.position != Vector3.zero && guide.transform.position.z < 157.3f)
            while (!guide.WalkForDelivery(insideGate, pickup)) yield return null;

        Vector3 at = guide.transform.position;
        if (at.z < pickup.z + .08f) yield break;
        // Walk around the edge instead of taking the diagonal through the worktop.
        float side = at.x < bench.position.x ? -1f : 1f;
        Vector3 sideAisle = new Vector3(bench.position.x + 1.40f * side, 0f, at.z);
        Vector3 frontAisle = new Vector3(sideAisle.x, 0f, pickup.z - .14f);
        while (!guide.WalkForDelivery(sideAisle, frontAisle)) yield return null;
        while (!guide.WalkForDelivery(frontAisle, pickup)) yield return null;
    }

    private IEnumerator MoveKite(System.Func<Vector3> destination, System.Func<Quaternion> rotation,
        Vector3 lookAt, float duration)
    {
        Vector3 from = model.Root.position;
        Quaternion fromRotation = model.Root.rotation;
        for (float t = 0; t < 1f; t += Time.deltaTime / duration)
        {
            guide.FaceForDelivery(lookAt);
            float eased = Mathf.SmoothStep(0, 1, t);
            model.Root.SetPositionAndRotation(Vector3.Lerp(from, destination(), eased) +
                Vector3.up * (.14f * Mathf.Sin(t * Mathf.PI)), Quaternion.Slerp(fromRotation, rotation(), eased));
            yield return null;
        }
        model.Root.SetPositionAndRotation(destination(), rotation());
    }

    private static TextMeshPro Label(string label, Transform parent, TMP_FontAsset font)
    {
        var text = new GameObject(label).AddComponent<TextMeshPro>();
        text.transform.SetParent(parent, false);
        text.rectTransform.sizeDelta = new Vector2(.78f,.073f);
        text.font = font;
        text.fontSize = .44f;
        text.enableWordWrapping = false;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f,.94f,.74f);
        return text;
    }

    private static Transform Piece(Transform parent, string name, Vector3 position, Vector3 scale,
        Material material, PrimitiveType shape = PrimitiveType.Cube)
    {
        var obj = GameObject.CreatePrimitive(shape);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        var collider = obj.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        return obj.transform;
    }

    private void OnDestroy()
    {
        model?.Dispose();
        if (outline != null) Destroy(outline);
        if (outlineMaterial != null) Destroy(outlineMaterial);
        if (matMaterial != null) Destroy(matMaterial);
    }
}
