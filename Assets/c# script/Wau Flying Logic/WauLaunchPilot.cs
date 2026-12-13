using System;
using FYP2.Shared;
using TMPro;
using UnityEngine;

/// <summary>Animates a ground pilot and provides the grip point for the kite line.</summary>
public sealed class WauLaunchPilot : MonoBehaviour
{
    private static readonly string[] CongratulationLines =
    {
        "Whoa! You beat me!\nWell played.",
        "My line snapped!\nNice flying!",
        "What a cut!\nYou got my Wau.",
        "Oh! You got me!\nCongratulations!"
    };
    private const float SpeechDelay = .13f;
    private const float SpeechEnd = 3.4f;
    private Transform hips, chest, head, grip, reel;
    private Vector3 hipRestPosition, chestRestPosition;
    private Quaternion chestRest, headRest;
    private Limb rightArm, leftArm, rightLeg, leftLeg;
    private Vector3 rightFoot, leftFoot;
    private LineRenderer reelLine;
    private float phase;
    private float heading;
    private float lift = 1f;
    private float size;
    private float castSide;
    private float castHeight;
    private float castReach;
    private float cutAt = float.NegativeInfinity;
    private Camera playerView;
    private TMP_FontAsset speechFont;
    private CanvasGroup speech;
    private int pilotIndex;

    public Vector3 LineOrigin => grip != null ? grip.position : transform.position + Vector3.up * 1.25f;
    public bool HasArticulatedRig => grip != null && rightArm != null;

    public void Configure(GameObject model, Vector3 position, Material lineMaterial, int index,
        Camera view, TMP_FontAsset font)
    {
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.back));
        var character = Instantiate(model, transform, false);
        phase = index * 1.65f;
        pilotIndex = index;
        playerView = view;
        speechFont = font;
        castHeight = .16f + index * .043f;
        castReach = .42f - index * .037f;
        hips = FindJoint(character.transform, "PilotHips");
        chest = FindJoint(character.transform, "PilotChest");
        head = FindJoint(character.transform, "PilotHead");
        grip = FindJoint(character.transform, "KiteLineGrip");
        reel = FindJoint(character.transform, "ReelLineGuide");
        if (hips == null || chest == null || head == null || grip == null || reel == null) return;

        rightArm = new Limb(character.transform, transform, "RightShoulder", "RightElbow", "RightWrist");
        leftArm = new Limb(character.transform, transform, "LeftShoulder", "LeftElbow", "LeftWrist");
        rightLeg = new Limb(character.transform, transform, "RightHip", "RightKnee", "RightAnkle");
        leftLeg = new Limb(character.transform, transform, "LeftHip", "LeftKnee", "LeftAnkle");
        size = rightArm.UpperLength / .263f;
        castSide = Mathf.Sign(Vector3.Dot(rightArm.Start.position - chest.position, transform.right));
        hipRestPosition = hips.localPosition;
        chestRest = chest.localRotation;
        chestRestPosition = chest.localPosition;
        headRest = head.localRotation;
        float stance = index % 2 == 0 ? 1f : -1f;
        Vector3 outward = transform.right * castSide * .072f;
        rightFoot = GroundFoot(rightLeg.Tip, outward + transform.forward * .115f * stance);
        leftFoot = GroundFoot(leftLeg.Tip, -outward - transform.forward * .125f * stance);

        reelLine = gameObject.AddComponent<LineRenderer>();
        reelLine.sharedMaterial = lineMaterial;
        reelLine.startColor = reelLine.endColor = new Color(.87f, .76f, .56f);
        reelLine.startWidth = reelLine.endWidth = .009f;
        reelLine.positionCount = 3;
        reelLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void ReactToCut()
    {
        cutAt = Time.time;
        if (reelLine != null) reelLine.enabled = false;
    }

    public void Animate(Vector3 kite, float launchProgress, bool connected)
    {
        if (connected) cutAt = float.NegativeInfinity;
        float reaction = Time.time - cutAt;
        if (!HasArticulatedRig)
        {
            UpdateSpeech(reaction);
            return;
        }
        float flinch = Ease(reaction / .12f) * (1f - Ease((reaction - .22f) / .48f));
        float wave = Ease((reaction - .57f) / .25f) * (1f - Ease((reaction - 1.78f) / .53f));
        float facePlayer = connected ? 0f : Ease((reaction - .42f) / .42f);
        if (playerView != null) kite = Vector3.Lerp(kite, playerView.transform.position, facePlayer);

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        Vector3 aim = kite - head.position;
        Vector3 flatAim = Vector3.ProjectOnPlane(aim, Vector3.up);
        float turn = flatAim.sqrMagnitude > .01f ? Vector3.SignedAngle(forward, flatAim, Vector3.up) : 0f;
        heading = Mathf.MoveTowards(heading, Mathf.Clamp(turn, -64f, 64f), 120f * Time.deltaTime);
        lift = Mathf.MoveTowards(lift, connected ? 1f : 0f, Time.deltaTime * 2.4f);

        float rhythm = Time.time * 2.2f + phase;
        float pull = Mathf.Pow(.5f + .5f * Mathf.Sin(rhythm), 2f);
        float initialLift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(launchProgress * 3f));
        float bend = (.035f + .018f * pull * lift + .024f * flinch) * size;
        hips.localPosition = hipRestPosition;
        hips.position += right * (.024f * Mathf.Sin(rhythm - .8f) * size)
            - Vector3.up * bend - forward * ((.038f * pull * lift + .042f * flinch) * size);
        chest.localPosition = chestRestPosition;
        chest.localRotation = chestRest;
        chest.rotation = Quaternion.AngleAxis(heading * .58f, Vector3.up)
            * Quaternion.AngleAxis(-7f * pull * lift - 13f * flinch, right) * chest.rotation;
        chest.position -= forward * (.039f * flinch * size);

        rightLeg.Solve(rightFoot, forward);
        leftLeg.Solve(leftFoot, forward);
        rightLeg.PlantTip(transform.rotation);
        leftLeg.PlantTip(transform.rotation);

        Vector3 reach = Quaternion.AngleAxis(heading * .65f, Vector3.up) * forward;
        Vector3 across = Vector3.Cross(Vector3.up, reach);
        Vector3 outward = across * castSide;
        Vector3 casting = reach * (castReach - .16f * pull) + outward * (.10f + .025f * pull)
            + Vector3.up * Mathf.Lerp(-.06f, castHeight - .10f * pull, initialLift);
        Vector3 resting = forward * .13f + right * (.12f * castSide) - Vector3.up * .395f;
        Vector3 rightReach = Vector3.Lerp(resting, casting, lift);
        Vector3 leftRest = forward * .11f - outward * .095f - Vector3.up * .38f;
        Vector3 reeling = reach * (.20f + .065f * pull) - outward * (.045f + .025f * Mathf.Cos(rhythm))
            - Vector3.up * (.29f + .025f * Mathf.Sin(rhythm));
        Vector3 leftReach = Vector3.Lerp(leftRest, reeling, lift);
        // A sudden loss of tension throws both arms up. The reel hand then comes back down.
        rightReach = Vector3.Lerp(rightReach, reach * .12f + outward * .225f + Vector3.up * .33f, flinch);
        leftReach = Vector3.Lerp(leftReach, reach * .17f - outward * .26f + Vector3.up * .24f, flinch);
        if (wave > 0f)
        {
            float sideToSide = .055f * Mathf.Sin(reaction * 21f);
            Vector3 greeting = reach * .18f + outward * (.22f + sideToSide) + Vector3.up * .28f;
            rightReach = Vector3.Lerp(rightReach, greeting, wave);
        }
        rightArm.Solve(rightArm.Start.position + rightReach * size, outward - Vector3.up * .75f);
        leftArm.Solve(leftArm.Start.position + leftReach * size, -outward - Vector3.up * .65f);

        float pitch = Mathf.Clamp(Mathf.Atan2(aim.y, Mathf.Max(.2f, flatAim.magnitude)) * Mathf.Rad2Deg, -19f, 47f);
        head.localRotation = headRest;
        head.rotation = Quaternion.AngleAxis(heading * .30f, Vector3.up)
            * Quaternion.AngleAxis(-pitch * (.55f + .4f * lift) - 8f * flinch, across) * head.rotation;

        UpdateSpeech(reaction);
        reelLine.enabled = connected;
        if (!connected) return;
        reelLine.SetPosition(0, reel.position);
        reelLine.SetPosition(1, (reel.position + grip.position) * .5f - Vector3.up * (.08f + .05f * pull));
        reelLine.SetPosition(2, grip.position);
    }

    private void UpdateSpeech(float reaction)
    {
        if (reaction < SpeechDelay || reaction >= SpeechEnd || playerView == null)
        {
            if (speech != null && speech.gameObject.activeSelf) speech.gameObject.SetActive(false);
            return;
        }
        if (speech == null)
        {
            var root = GardenUI.Canvas("Pilot congratulations", transform, new Vector2(340f, 102f),
                .00185f, playerView, speechFont);
            root.sortingOrder = 331;
            speech = root.gameObject.AddComponent<CanvasGroup>();
            speech.blocksRaycasts = false;
            speech.interactable = false;
            var tail = GardenUI.Box("Speech tail", root.transform, new Vector2(0f,-45f),
                new Vector2(19f,19f), GardenUI.Ink);
            tail.rectTransform.localRotation = Quaternion.Euler(0f,0f,45f);
            GardenUI.Box("Speech panel", root.transform, Vector2.zero, new Vector2(340f, 95f), GardenUI.Ink);
            GardenUI.Box("Speech accent", root.transform, new Vector2(0f,45f), new Vector2(340f, 4f), GardenUI.Gold);
            GardenUI.Text("Pilot congratulations text", root.transform,
                CongratulationLines[pilotIndex % CongratulationLines.Length], Vector2.zero,
                new Vector2(316f, 86f), 29f, speechFont, GardenUI.Paper);
        }

        var panel = speech.transform;
        Vector3 crown = head != null ? head.position + Vector3.up * .52f : transform.position + Vector3.up * 1.88f;
        Vector3 awayFromViewer = crown - playerView.transform.position;
        float visible = Ease((reaction - SpeechDelay) / .14f);
        float distanceScale = Mathf.Clamp(awayFromViewer.magnitude / 4.6f, 1f, 2.65f);
        panel.SetPositionAndRotation(crown + Vector3.up * (.12f * visible), Quaternion.LookRotation(awayFromViewer));
        panel.localScale = Vector3.one * (.00185f * distanceScale * Mathf.Lerp(.8f, 1f, visible));
        speech.alpha = visible * (1f - Ease((reaction - 2.93f) / (SpeechEnd - 2.93f)));
        speech.gameObject.SetActive(true);
    }

    private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));

    private Vector3 GroundFoot(Transform ankle, Vector3 offset)
    {
        Vector3 position = ankle.position + offset;
        var terrain = Terrain.activeTerrain;
        if (terrain != null) position.y = terrain.SampleHeight(position) + terrain.transform.position.y + .054f * size;
        return position;
    }

    private static Transform FindJoint(Transform root, string joint)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == joint || child.name.StartsWith(joint + ".", StringComparison.Ordinal)) return child;
        return null;
    }

    private sealed class Limb
    {
        public readonly Transform Start;
        private readonly Transform middle;
        public readonly Transform Tip;
        public readonly float UpperLength;
        private readonly float lowerLength;
        private readonly Quaternion startRest, middleRest, tipRest;

        public Limb(Transform model, Transform reference, string start, string joint, string tip)
        {
            Start = FindJoint(model, start);
            middle = FindJoint(model, joint);
            Tip = FindJoint(model, tip);
            UpperLength = Vector3.Distance(Start.position, middle.position);
            lowerLength = Vector3.Distance(middle.position, Tip.position);
            startRest = Start.localRotation;
            middleRest = middle.localRotation;
            tipRest = Quaternion.Inverse(reference.rotation) * Tip.rotation;
        }

        public void Solve(Vector3 destination, Vector3 bend)
        {
            Start.localRotation = startRest;
            middle.localRotation = middleRest;

            Vector3 direction = (destination - Start.position).normalized;
            float distance = Mathf.Clamp(Vector3.Distance(destination, Start.position),
                Mathf.Abs(UpperLength - lowerLength) + .002f, UpperLength + lowerLength - .002f);
            float along = (UpperLength * UpperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
            float offset = Mathf.Sqrt(Mathf.Max(0f, UpperLength * UpperLength - along * along));
            Vector3 elbow = direction * along + Vector3.ProjectOnPlane(bend, direction).normalized * offset;

            Start.rotation = Quaternion.FromToRotation(middle.position - Start.position, elbow) * Start.rotation;
            Vector3 target = Start.position + direction * distance;
            middle.rotation = Quaternion.FromToRotation(Tip.position - middle.position, target - middle.position)
                * middle.rotation;
        }

        public void PlantTip(Quaternion facing) => Tip.rotation = facing * tipRest;
    }
}
