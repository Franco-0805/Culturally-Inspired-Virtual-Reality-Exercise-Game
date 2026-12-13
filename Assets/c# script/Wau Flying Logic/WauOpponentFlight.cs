using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WauOpponentFlight : MonoBehaviour
{
    private static readonly Color[] OpponentColors =
    {
        new Color(.90f, .47f, .32f),
        new Color(.55f, .65f, 1f),
        new Color(.32f, .80f, .62f),
        new Color(.96f, .70f, .30f)
    };
    private const int LinePoints = 9;
    private const float CutSpeed = 4f;
    private const float CutRadius = .36f;
    private readonly Opponent[] opponents = new Opponent[OpponentColors.Length];
    private WauPhysicsControl playerKite;
    private WauGameStats round;
    private MarkSpawner field;
    private MeshRenderer source;
    private MeshFilter sourceMesh;
    private Material tetherMaterial;
    private static readonly Color TetherColor = new Color(.36f, .27f, .17f);
    private bool roundStarted;
    private GameObject[] pilotModels;
    private Camera playerView;
    private TMP_FontAsset speechFont;
    private readonly WauLaunchPilot[] pilots = new WauLaunchPilot[OpponentColors.Length];
    private readonly Vector3[] launchPositions = new Vector3[OpponentColors.Length];
    private const float LaunchDuration = 4.5f;
    private float time;
    private Vector3 previousPlayerPosition;

    private sealed class Opponent
    {
        public Rigidbody Body;
        public LineRenderer Line;
        public readonly Vector3[] LinePath = new Vector3[LinePoints];
        public float LaunchTime;
        public bool Cut;
        public float HitCooldown;
    }

    public void Configure(WauPhysicsControl kite, WauGameStats stats, MarkSpawner skyField,
        GameObject[] models, Camera view, TMP_FontAsset font)
    {
        playerKite = kite;
        round = stats;
        field = skyField;
        pilotModels = models;
        playerView = view;
        speechFont = font;
        source = playerKite.GetComponentInChildren<MeshRenderer>();
        if (source != null) sourceMesh = source.GetComponent<MeshFilter>();
        var lineShader = Shader.Find("Sprites/Default");
        if (lineShader != null) tetherMaterial = new Material(lineShader);
    }

    private void FixedUpdate()
    {
        if (round == null || sourceMesh == null) return;
        bool playing = round.IsGameActive();
        Vector3 player = playerKite.transform.position;
        bool starting = playing && !roundStarted;
        if (!playing || starting) previousPlayerPosition = player;
        roundStarted = playing;

        bool playerPaused = playerKite.IsFlightPaused;
        float step = Time.fixedDeltaTime;
        time += step;
        float playerSpeed = Vector3.Distance(previousPlayerPosition, player) / step;
        for (int i = 0; i < opponents.Length; i++)
        {
            var opponent = opponents[i];
            if (opponent == null)
            {
                if (time < .45f * i) continue;
                CreatePilot(i);
                opponents[i] = opponent = CreateOpponent(i);
            }
            else if (opponent.Cut && (starting || (!playing && opponent.Body == null)))
            {
                if (opponent.Body != null) Destroy(opponent.Body.gameObject);
                opponents[i] = opponent = CreateOpponent(i);
            }

            if (opponent.Cut) continue;

            bool airborne = MoveOpponent(opponent, i);
            opponent.HitCooldown -= step;
            if (!playing || playerPaused || !airborne) continue;

            Vector3 body = opponent.Body.position;
            if (DistanceSquaredToSegment(body, previousPlayerPosition, player) < .84f * .84f)
            {
                if (opponent.HitCooldown <= 0f)
                {
                    Vector3 away = player - body;
                    if (away.sqrMagnitude < .01f) away = Vector3.Cross(Vector3.up, playerKite.transform.forward);
                    playerKite.ApplyOpponentImpact((away.normalized + Vector3.up * .16f) * 8f);
                    opponent.HitCooldown = .85f;
                }
                continue;
            }

            if (playerSpeed < CutSpeed) continue;
            // Test the same hand-to-kite curve that LateUpdate draws.
            UpdateLinePath(opponent, i, body);
            for (int j = 1; j < LinePoints; j++)
            {
                if (SegmentDistanceSquared(previousPlayerPosition, player, opponent.LinePath[j - 1], opponent.LinePath[j]) >
                    CutRadius * CutRadius) continue;
                CutLine(opponent, i);
                break;
            }
        }
        previousPlayerPosition = player;
    }

    private Opponent CreateOpponent(int index)
    {
        var root = new GameObject("Opponent Wau " + (index + 1));
        root.transform.SetParent(field.transform, true);
        root.transform.position = launchPositions[index];
        var body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        var visual = new GameObject("Wau canopy");
        visual.transform.SetParent(root.transform, false);
        visual.transform.SetPositionAndRotation(root.transform.position + source.transform.position - source.bounds.center,
            source.transform.rotation);
        visual.transform.localScale = source.transform.lossyScale * .76f;
        visual.AddComponent<MeshFilter>().sharedMesh = sourceMesh.sharedMesh;
        var renderer = visual.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = source.sharedMaterials;
        var color = new MaterialPropertyBlock();
        color.SetColor("_Color", OpponentColors[index]);
        renderer.SetPropertyBlock(color);

        var line = root.AddComponent<LineRenderer>();
        line.sharedMaterial = LineMaterial;
        line.startColor = line.endColor = TetherColor;
        line.startWidth = .023f;
        line.endWidth = .011f;
        line.positionCount = LinePoints;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return new Opponent { Body = body, Line = line, LaunchTime = time };
    }

    private Material LineMaterial => tetherMaterial != null
        ? tetherMaterial : playerKite.GetComponent<LineRenderer>().sharedMaterial;

    private Vector3 GetPosition(int index, float t)
    {
        float speed = (.50f + index * .045f) * (index % 2 == 0 ? 1f : -1f);
        float phase = t * speed + index * Mathf.PI * .5f;
        Vector3 half = field.spawnRange * .5f;
        float radius = .52f + index * .065f;
        float altitude = (index - 1.5f) * .85f + Mathf.Sin(phase * 1.65f) * half.y * .28f;
        return field.transform.position + new Vector3(
            Mathf.Sin(phase) * half.x * radius,
            altitude,
            Mathf.Cos(phase) * half.z * (1.18f - radius));
    }

    private void CreatePilot(int index)
    {
        Vector3 centre = field.transform.position;
        var position = new Vector3(centre.x + (index - 1.5f) * 3.9f, 0f, centre.z + 10.1f + (index % 2) * 1.7f);
        var terrain = Terrain.activeTerrain;
        if (terrain != null) position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
        launchPositions[index] = position + new Vector3(.2f, 1.75f, -1.4f);
        if (pilotModels == null || pilotModels.Length == 0) return;
        var model = pilotModels[index % pilotModels.Length];
        if (model == null) return;

        var host = new GameObject("NPC Wau pilot " + (index + 1));
        host.transform.SetParent(field.transform, true);
        pilots[index] = host.AddComponent<WauLaunchPilot>();
        pilots[index].Configure(model, position, LineMaterial, index, playerView, speechFont);
    }

    private bool MoveOpponent(Opponent opponent, int index)
    {
        float progress = GetLaunchProgress(opponent);
        Vector3 orbit = GetPosition(index, time);
        opponent.Body.MovePosition(Vector3.Lerp(launchPositions[index], orbit, Mathf.SmoothStep(0f, 1f, progress)));
        return progress >= 1f;
    }

    private float GetLaunchProgress(Opponent opponent) =>
        Mathf.Clamp01((time - opponent.LaunchTime) / LaunchDuration);

    private void LateUpdate()
    {
        for (int i = 0; i < opponents.Length; i++)
        {
            var opponent = opponents[i];
            if (opponent == null) continue;

            Vector3 position = opponent.Body != null ? opponent.Body.transform.position : field.transform.position;
            if (pilots[i] != null) pilots[i].Animate(position, GetLaunchProgress(opponent), !opponent.Cut);
            if (opponent.Cut) continue;

            UpdateLinePath(opponent, i, position);
            opponent.Line.SetPositions(opponent.LinePath);
        }
    }

    private void UpdateLinePath(Opponent opponent, int index, Vector3 kite)
    {
        var pilot = pilots[index];
        Vector3 hand = pilot != null ? pilot.LineOrigin : launchPositions[index] - Vector3.up;
        for (int i = 0; i < LinePoints; i++)
        {
            float t = i / (float)(LinePoints - 1);
            opponent.LinePath[i] = Vector3.Lerp(kite, hand, t) - Vector3.up * (.36f * Mathf.Sin(t * Mathf.PI));
        }
    }

    private void CutLine(Opponent opponent, int index)
    {
        opponent.Cut = true;
        opponent.Line.enabled = false;
        if (pilots[index] != null) pilots[index].ReactToCut();
        opponent.Body.isKinematic = false;
        opponent.Body.useGravity = true;
        opponent.Body.AddTorque(new Vector3(1f, .4f, 1.2f), ForceMode.VelocityChange);
        round.AddScore(30, null);
        Destroy(opponent.Body.gameObject, 3.5f);
    }

    private void Clear()
    {
        foreach (var opponent in opponents)
            if (opponent != null && opponent.Body != null) Destroy(opponent.Body.gameObject);
        System.Array.Clear(opponents, 0, opponents.Length);
        roundStarted = false;
        time = 0f;
    }

    private void OnDestroy()
    {
        Clear();
        foreach (var pilot in pilots)
            if (pilot != null) Destroy(pilot.gameObject);
        if (tetherMaterial != null) Destroy(tetherMaterial);
    }

    private static float DistanceSquaredToSegment(Vector3 point, Vector3 start, Vector3 end)
    {
        Vector3 delta = end - start;
        float t = delta.sqrMagnitude > .0001f ? Mathf.Clamp01(Vector3.Dot(point - start, delta) / delta.sqrMagnitude) : 0f;
        return (point - (start + delta * t)).sqrMagnitude;
    }

    private static float SegmentDistanceSquared(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Vector3 u = b - a;
        Vector3 v = d - c;
        float uu = Vector3.Dot(u, u);
        float vv = Vector3.Dot(v, v);
        if (uu < .0001f) return DistanceSquaredToSegment(a, c, d);
        if (vv < .0001f) return DistanceSquaredToSegment(c, a, b);

        Vector3 w = a - c;
        float uv = Vector3.Dot(u, v);
        float uw = Vector3.Dot(u, w);
        float vw = Vector3.Dot(v, w);
        float denominator = uu * vv - uv * uv;
        float s = denominator > .0001f ? Mathf.Clamp01((uv * vw - vv * uw) / denominator) : 0f;
        float t = (uv * s + vw) / vv;
        if (t < 0f) { t = 0f; s = Mathf.Clamp01(-uw / uu); }
        else if (t > 1f) { t = 1f; s = Mathf.Clamp01((uv - uw) / uu); }
        return (w + u * s - v * t).sqrMagnitude;
    }
}
