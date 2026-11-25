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
    private const int TailPoints = 9;
    private const float CutSpeed = 4f;
    private const float CutRadius = .36f;
    private readonly Opponent[] opponents = new Opponent[OpponentColors.Length];
    private WauPhysicsControl playerKite;
    private WauGameStats round;
    private MarkSpawner field;
    private MeshRenderer source;
    private MeshFilter sourceMesh;
    private Material tailMaterial;
    private bool ownsTailMaterial;
    private bool roundStarted;
    private bool spawned;
    private float time;
    private Vector3 previousPlayerPosition;

    private sealed class Opponent
    {
        public Rigidbody Body;
        public LineRenderer Tail;
        public readonly Vector3[] TailPath = new Vector3[TailPoints];
        public bool Cut;
        public float HitCooldown;
    }

    public void Configure(WauPhysicsControl kite, WauGameStats stats, MarkSpawner skyField)
    {
        playerKite = kite;
        round = stats;
        field = skyField;
        source = playerKite.GetComponentInChildren<MeshRenderer>();
        if (source != null) sourceMesh = source.GetComponent<MeshFilter>();
        tailMaterial = playerKite.GetComponent<LineRenderer>().sharedMaterial;
        if (tailMaterial == null && Shader.Find("Sprites/Default") is Shader shader)
        {
            tailMaterial = new Material(shader);
            ownsTailMaterial = true;
        }
    }

    private void FixedUpdate()
    {
        if (round == null || sourceMesh == null) return;
        if (!round.IsGameActive())
        {
            if (roundStarted) Clear();
            return;
        }

        Vector3 player = playerKite.transform.position;
        if (!roundStarted)
        {
            roundStarted = true;
            previousPlayerPosition = player;
        }
        if (playerKite.IsFlightPaused)
        {
            previousPlayerPosition = player;
            return;
        }

        time += Time.fixedDeltaTime;
        if (!spawned && time >= 3f)
        {
            for (int i = 0; i < opponents.Length; i++) opponents[i] = CreateOpponent(i);
            spawned = true;
        }

        float playerSpeed = Vector3.Distance(previousPlayerPosition, player) / Time.fixedDeltaTime;
        for (int i = 0; i < opponents.Length; i++)
        {
            var opponent = opponents[i];
            if (opponent == null || opponent.Cut) continue;

            MoveOpponent(opponent, i);
            opponent.HitCooldown -= Time.fixedDeltaTime;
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
            for (int j = 1; j < TailPoints; j++)
            {
                if (SegmentDistanceSquared(previousPlayerPosition, player, opponent.TailPath[j - 1], opponent.TailPath[j]) >
                    CutRadius * CutRadius) continue;
                CutTail(opponent);
                break;
            }
        }
        previousPlayerPosition = player;
    }

    private Opponent CreateOpponent(int index)
    {
        var root = new GameObject("Opponent Wau " + (index + 1));
        root.transform.SetParent(transform, false);
        root.transform.position = GetPosition(index, time);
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

        var tail = root.AddComponent<LineRenderer>();
        tail.sharedMaterial = tailMaterial;
        tail.startColor = Color.Lerp(OpponentColors[index], Color.white, .4f);
        tail.endColor = tail.startColor;
        tail.startWidth = .055f;
        tail.endWidth = .018f;
        tail.positionCount = TailPoints;
        tail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var opponent = new Opponent { Body = body, Tail = tail };
        MoveOpponent(opponent, index);
        return opponent;
    }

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

    private void MoveOpponent(Opponent opponent, int index)
    {
        Vector3 position = GetPosition(index, time);
        Vector3 direction = (GetPosition(index, time + .15f) - position).normalized;
        opponent.Body.MovePosition(position);
        for (int i = 0; i < TailPoints; i++)
        {
            float t = i / (float)(TailPoints - 1);
            opponent.TailPath[i] = position - direction * (6f * t)
                + Vector3.down * (.10f + 1.75f * t * t)
                + Vector3.right * (Mathf.Sin(time * 3f - t * 5f) * .22f * t);
        }
        opponent.Tail.SetPositions(opponent.TailPath);
    }

    private void CutTail(Opponent opponent)
    {
        opponent.Cut = true;
        opponent.Tail.enabled = false;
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
        spawned = false;
        time = 0f;
    }

    private void OnDestroy()
    {
        Clear();
        if (ownsTailMaterial && tailMaterial != null) Destroy(tailMaterial);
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
