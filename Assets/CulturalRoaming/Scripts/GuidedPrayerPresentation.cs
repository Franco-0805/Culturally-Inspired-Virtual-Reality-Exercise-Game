using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CulturalRoaming {
[DefaultExecutionOrder(11000)]
public sealed class GuidedPrayerPresentation:MonoBehaviour {
 CulturalRoamingModule module;
 PrayerMatArea mat;
 TMP_Text label, exitHint;
 SalahRecitation recitation;
 Image panelBackground;
 Transform panel;
 readonly PrayerPracticeInput input = new PrayerPracticeInput();
 Transform demonstration, leftWrist, rightWrist;
 Material demonstrationMaterial;
 ControllerHandVisuals visuals;
 Renderer[] leftMeshes, rightMeshes;
 MaterialPropertyBlock feedback;
 static readonly int Aligned = Shader.PropertyToID("_Aligned");
 const float EntryRadius = .24f, ExitRadius = .28f, HoldSeconds = .30f;
 const int RukukStep = 2;
 const float RukukHoldSeconds = .22f;
 bool leftAligned, rightAligned;
 Vector3 standingEye, facing;
 float poseSeconds, missedSeconds, bodyScale;
 float previousDrop, previousPitch;
 PrayerHoldBar holdBar;
 string lastHint;
 bool active, dismissed;
 int step=-1;
 readonly string[] titles={"1. Takbir","2. Qiyam","3. Rukuk","4. Iktidal","5. Sujud pertama","6. Duduk antara dua sujud","7. Sujud kedua","8. Kembali berdiri"};
 const string SujudInstructions = "Bengkokkan lutut dan pandang ke bawah.\nIkut posisi tangan panduan.";
 readonly string[] descriptions={"Angkat kedua-dua tangan dan ucapkan Allahu Akbar.","Berdiri dengan tenang dan baca Al-Fatihah.","Tangan pada lutut. Tunduk atau rendahkan badan.","Bangun semula dan berdiri tegak.",SujudInstructions,"Angkat pandangan dan kekal rendah seperti duduk.",SujudInstructions,"Bangun untuk meneruskan rakaat berikutnya."};
 public bool IsActive => active;
 public void Initialize(CulturalRoamingModule owner){module=owner;}
 void Start(){mat=module.malayArea.GetComponentInChildren<PrayerMatArea>(true);
  BuildPanel();
 }

 void BuildPanel()
 {
    var go = new GameObject("Prayer step guidance", typeof(RectTransform), typeof(Canvas));
    var rect = (RectTransform)go.transform;
    panel = rect;
    panel.SetParent(transform, false);
    panel.localScale = Vector3.one * .00116f;
    rect.sizeDelta = new Vector2(660, 426);
    var canvas = go.GetComponent<Canvas>();
    canvas.renderMode = RenderMode.WorldSpace;
    canvas.worldCamera = module.origin.Camera;

    panelBackground = SalahRecitation.AddRect(rect, "Prayer card", Vector2.zero, rect.sizeDelta)
        .gameObject.AddComponent<Image>();
    panelBackground.color = new Color(.012f, .025f, .036f, .98f);
    panelBackground.raycastTarget = false;
    var trim = SalahRecitation.AddRect(panelBackground.transform, "Gold trim", Vector2.zero, new Vector2(104, 3));
    trim.anchorMin = trim.anchorMax = new Vector2(.5f, 1f);
    trim.anchoredPosition = new Vector2(0, -8);
    var gold = trim.gameObject.AddComponent<Image>();
    gold.color = new Color(.83f, .66f, .37f, .95f);
    gold.raycastTarget = false;
    label = MakeLabel(rect, "Movement", new Vector2(0, 118), new Vector2(604, 86), 26);
    recitation = new SalahRecitation(rect, new Vector2(0, -57));
    exitHint = MakeLabel(rect, "Exit", new Vector2(0, -194), new Vector2(604, 30), 24);
    exitHint.fontWeight = FontWeight.SemiBold;
    holdBar = new PrayerHoldBar(rect, -209f, 604f);
    go.SetActive(false);
 }

 static TMP_Text MakeLabel(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
 {
    var label = SalahRecitation.AddRect(parent, name, position, size).gameObject.AddComponent<TextMeshProUGUI>();
    label.fontSize = fontSize;
    label.alignment = TextAlignmentOptions.Center;
    label.color = new Color(1f, .98f, .92f);
    label.raycastTarget = false;
    return label;
 }

 void ShowPrompt()
 {
    recitation.Hide();
    exitHint.gameObject.SetActive(false);
    panelBackground.rectTransform.sizeDelta = new Vector2(660, 194);
    label.rectTransform.anchoredPosition = Vector2.zero;
    label.rectTransform.sizeDelta = new Vector2(604, 174);
    label.text = "Panduan pergerakan solat\n<size=23>Berdiri dalam saf dan hadap arah kiblat.\nA / P: Mula     B / Esc: Keluar\nIkut panduan dan lakukan sendiri satu rakaat.</size>";
    panel.gameObject.SetActive(true);
 }

 static readonly SalahRecitation.Phrase[] Recitations =
 {
    SalahRecitation.Phrase.Takbir, SalahRecitation.Phrase.Qiyam, SalahRecitation.Phrase.Rukuk,
    SalahRecitation.Phrase.Iktidal, SalahRecitation.Phrase.Sujud, SalahRecitation.Phrase.Duduk,
    SalahRecitation.Phrase.Sujud, SalahRecitation.Phrase.Takbir
 };

 void ShowStep(int next)
 {
    ResetAlignment();
    step = next;
    label.rectTransform.anchoredPosition = new Vector2(0, 118);
    label.rectTransform.sizeDelta = new Vector2(604, 86);
    panelBackground.rectTransform.sizeDelta = new Vector2(660, 426);
    label.text = $"<color=#F3D692><b>{titles[step]}</b></color>\n<size=24>{descriptions[step]}</size>";
    recitation.Show(Recitations[step]);
    lastHint = null;
    SetHint("Ikut tangan panduan");
    exitHint.gameObject.SetActive(true);
    panel.gameObject.SetActive(true);
 }
 void Update()
 {
    if (!module || !mat || !label) return;
    input.Read(out bool confirm, out bool cancel, includeSimulatedControllers: true);
    Tick(confirm, cancel, Time.unscaledDeltaTime);
 }

 void Tick(bool confirm, bool cancel, float deltaTime)
 {
    if (!module.InMalay || module.IsTravelling ||
        (active ? Vector3.ProjectOnPlane(module.origin.Camera.transform.position - standingEye, Vector3.up).sqrMagnitude > .68f * .68f
                : !mat.PlayerOnMat))
    {
        Finish();
        dismissed = false;
        return;
    }

    if (!active)
    {
        if (cancel) { dismissed = true; panel.gameObject.SetActive(false); return; }
        if (confirm) Begin();
        else if (!dismissed && !panel.gameObject.activeSelf) ShowPrompt();
        return;
    }

    if (cancel) { Finish(); return; }
    bool leftTracked = PrayerPracticeInput.TryWorldHand(module, true, out var left);
    bool rightTracked = PrayerPracticeInput.TryWorldHand(module, false, out var right);
    UpdateHand(leftMeshes, ref leftAligned, leftTracked, left, -1);
    UpdateHand(rightMeshes, ref rightAligned, rightTracked, right, 1);
    var view = module.origin.Camera.transform;
    string correction = null;
    bool tracked = leftTracked && rightTracked;
    bool matched = tracked && MatchesStep(view.position, view.forward, left, right, out correction)
        && leftAligned && rightAligned;

    // A brief pose wobble pauses the hold. Missing tracking invalidates it immediately.
    float duration = step == RukukStep ? RukukHoldSeconds : HoldSeconds;
    if (matched)
    {
        missedSeconds = 0f;
        poseSeconds += Mathf.Clamp(deltaTime, 0f, .05f);
    }
    else
    {
        missedSeconds += deltaTime;
        if (!tracked || missedSeconds > .10f) poseSeconds = 0f;
    }
    holdBar.Set(poseSeconds / duration);
    if (!leftTracked && !rightTracked) SetHint("Pastikan kedua-dua tangan dikesan");
    else if (!leftTracked) SetHint("Tangan kiri tidak dikesan");
    else if (!rightTracked) SetHint("Tangan kanan tidak dikesan");
    else if (matched) SetHint("Tahan seketika");
    else if (correction != null) SetHint(correction);
    else if (leftAligned != rightAligned) SetHint(leftAligned ? "Laraskan tangan kanan" : "Laraskan tangan kiri");
    else if (!leftAligned) SetHint("Ikut tangan panduan");
    else SetHint(step == RukukStep ? "Tunduk sedikit" : "Ikut posisi badan");
    if (!matched || poseSeconds < duration) return;
    visuals.PulsePrayerHand(true, .28f, .075f);
    visuals.PulsePrayerHand(false, .28f, .075f);
    if (step + 1 == titles.Length) CompletePrayer();
    else
    {
        previousDrop = (standingEye.y - view.position.y) / bodyScale;
        previousPitch = Vector3.Angle(view.forward, Vector3.up) - 90f;
        ShowStep(step + 1);
    }
 }

 void SetHint(string hint)
 {
    if (hint == lastHint) return;
    lastHint = hint;
    exitHint.text = hint + "  |  B / Esc: Keluar";
 }

 public void Begin()
 {
    if (active || !module || !module.InMalay || module.IsTravelling || !mat || !mat.PlayerOnMat) return;
    var view = module.origin.Camera.transform;
    var viewHeading = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
    facing = mat.QiblaForward;
    if (facing == Vector3.zero) facing = viewHeading;
    if (Vector3.Dot(viewHeading, facing) < .72f)
    {
        dismissed = false;
        ShowPrompt();
        return;
    }
    if (!PrepareDemonstration()) return;
    standingEye = view.position;
    bodyScale = Mathf.Clamp(module.origin.CameraInOriginSpaceHeight / 1.65f, .75f, 1.15f);
    active = true;
    dismissed = false;
    mat.GuidedPrayerActive = true;
    ShowStep(0);
    UpdateDemonstration(1f);
    demonstration.gameObject.SetActive(true);
 }

 bool PrepareDemonstration()
 {
    if (demonstration) return leftWrist && rightWrist;
    visuals = module.origin.GetComponent<ControllerHandVisuals>();
    var shader = Resources.Load<Shader>("ArenaCombat/PrayerGhost");
    if (!visuals || !shader) return false;
    demonstration = new GameObject("Salah demonstration hands").transform;
    demonstration.SetParent(transform, false);
    demonstration.gameObject.SetActive(false);
    demonstrationMaterial = new Material(shader);
    (leftWrist, rightWrist) = visuals.CreatePrayerHands(demonstration, demonstrationMaterial);
    if (!leftWrist || !rightWrist) return false;
    leftMeshes = leftWrist.GetComponentsInChildren<Renderer>(true);
    rightMeshes = rightWrist.GetComponentsInChildren<Renderer>(true);
    feedback = new MaterialPropertyBlock();
    return true;
 }

 void UpdateHand(Renderer[] meshes, ref bool aligned, bool tracked, Vector3 position, int side)
 {
    // A slightly larger release radius keeps small tracking jitters from flashing the guide.
    float radius = aligned ? ExitRadius : EntryRadius;
    Vector3 offset = position - HandTarget(side).position;
    bool inPlace = tracked && (step == RukukStep
        ? IsNearKnee(offset / bodyScale, aligned)
        : offset.sqrMagnitude <= radius * radius);
    if (inPlace && !aligned) visuals.PulsePrayerHand(side < 0, .16f, .04f);
    SetAligned(meshes, ref aligned, inPlace);
 }

 bool IsNearKnee(Vector3 offset, bool aligned)
 {
    // Leg length and how far the knees bend vary independently of standing eye height.
    Vector3 lateral = Vector3.Cross(Vector3.up, facing);
    float margin = aligned ? .05f : 0f;
    return Mathf.Abs(Vector3.Dot(offset, lateral)) <= .28f + margin &&
        Mathf.Abs(Vector3.Dot(offset, facing)) <= .37f + margin &&
        offset.y >= -.38f - margin && offset.y <= .16f + margin;
 }

 void SetAligned(Renderer[] meshes, ref bool aligned, bool inPlace)
 {
    if (inPlace == aligned) return;
    aligned = inPlace;
    feedback.SetFloat(Aligned, aligned ? 1f : 0f);
    foreach (var mesh in meshes) mesh.SetPropertyBlock(feedback);
 }

 void ResetAlignment()
 {
    poseSeconds = missedSeconds = 0f;
    holdBar?.Set(0);
    SetAligned(leftMeshes, ref leftAligned, false);
    SetAligned(rightMeshes, ref rightAligned, false);
 }

 bool MatchesStep(Vector3 head, Vector3 look, Vector3 left, Vector3 right, out string correction)
 {
    correction = null;
    float drop = (standingEye.y - head.y) / bodyScale;
    float pitch = Vector3.Angle(look, Vector3.up) - 90f;
    var horizontal = Vector3.ProjectOnPlane(look, Vector3.up).normalized;
    if (Vector3.Dot(horizontal, facing) < .72f)
    {
        correction = "Hadap arah kiblat";
        return false;
    }
    // Adjacent pose tolerances overlap. Require a small movement in either
    // height or pitch so one stationary pose cannot finish two body actions.
    if ((step == 3 || step == 5) && previousDrop - drop < .025f && previousPitch - pitch < 4f)
    {
        correction = step == 3 ? "Tegakkan badan" : "Angkat pandangan sedikit";
        return false;
    }
    if (step == 6 && drop - previousDrop < .025f && pitch - previousPitch < 4f)
    {
        correction = "Tunduk sedikit";
        return false;
    }
    if (step is 4 or 6)
    {
        bool lowEnough = drop > .22f;
        bool lookingDown = pitch > 27f;
        if (!lowEnough)
            correction = lookingDown ? "Rendahkan badan sedikit" : "Rendahkan badan dan pandang ke bawah";
        else if (!lookingDown)
            correction = "Pandang lebih ke bawah";
        return lowEnough && lookingDown;
    }
    bool handsTogether = Vector3.Distance(left, right) < .32f * bodyScale;
    return step switch
    {
        0 => Mathf.Abs(drop) < .20f && Mathf.Abs(pitch) < 40f &&
            left.y > head.y - .36f && right.y > head.y - .36f && !handsTogether,
        1 => Mathf.Abs(drop) < .20f && Mathf.Abs(pitch) < 40f &&
            left.y < head.y - .20f && right.y < head.y - .20f && handsTogether,
        RukukStep => (pitch >= 12f || drop >= .08f) &&
            Vector3.Dot(right - left, Vector3.Cross(Vector3.up, facing)) >= .20f * bodyScale,
        5 => drop > .15f && drop < .75f && Mathf.Abs(pitch) < 32f,
        _ => Mathf.Abs(drop) < .18f && Mathf.Abs(pitch) < 32f,
    };
 }

 Pose HandTarget(int side)
 {
    var local = step switch
    {
        0 => new Vector3(side * .21f, -.17f, .37f),
        1 => new Vector3(side * .055f, -.35f, .42f),
        RukukStep => new Vector3(side * .21f, -.60f, .47f),
        4 or 6 => new Vector3(side * .21f, -.78f, .52f),
        5 => new Vector3(side * .18f, -.63f, .35f),
        _ => new Vector3(side * .23f, -.42f, .44f),
    };
    var rotation = step switch
    {
        0 => Quaternion.LookRotation(Vector3.up, Vector3.back),
        1 => Quaternion.Euler(12f, -side * 75f, 0),
        RukukStep => Quaternion.Euler(54f, 0, 0),
        4 or 6 => Quaternion.Euler(22f, -side * 10f, 0),
        5 => Quaternion.Euler(30f, -side * 10f, 0),
        _ => Quaternion.Euler(58f, 0, 0),
    };
    var heading = Quaternion.LookRotation(facing, Vector3.up);
    return new Pose(standingEye + heading * (local * bodyScale), heading * rotation);
 }

 void UpdateDemonstration(float blend)
 {
    MoveWrist(leftWrist, HandTarget(-1), blend);
    MoveWrist(rightWrist, HandTarget(1), blend);
 }

 static void MoveWrist(Transform wrist, Pose pose, float blend)
 {
    wrist.SetPositionAndRotation(Vector3.Lerp(wrist.position, pose.position, blend),
        Quaternion.Slerp(wrist.rotation, pose.rotation, blend));
 }

 void LateUpdate()
 {
    if (!panel || !panel.gameObject.activeSelf) return;
    if (active) UpdateDemonstration(1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
    var camera = module.origin.Camera.transform;
    panel.SetPositionAndRotation(camera.position + camera.forward * 1.25f + camera.up * .35f, camera.rotation);
 }

 void CompletePrayer()
 {
    if (module.PrayerProgress && module.PrayerProgress.TryCompleteCurrentPrayer(out _))
        mat.PulseCompletion();
    Finish();
    var guide = module.malayArea.GetComponentInChildren<PrayerGuideNpc>(true);
    if (guide) guide.InviteQuranReading();
 }

 public void Finish()
 {
    if (active)
    {
        ResetAlignment();
        if (mat) mat.GuidedPrayerActive = false;
        active = false;
        dismissed = true;
    }
    if (panel) panel.gameObject.SetActive(false);
    if (demonstration) demonstration.gameObject.SetActive(false);
 }

 void OnDisable() => Finish();
 void OnDestroy()
 {
    if (panel) Destroy(panel.gameObject);
    if (demonstration) Destroy(demonstration.gameObject);
    if (demonstrationMaterial) Destroy(demonstrationMaterial);
 }
}
}
