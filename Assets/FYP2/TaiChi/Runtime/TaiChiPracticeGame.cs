using System.Linq;
using FYP2.AI;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

namespace FYP2.TaiChi
{
    public enum PracticeStage { Demonstration, Matching, Success, Positioning }

    [DefaultExecutionOrder(-40)]
    public sealed class TaiChiPracticeGame : MonoBehaviour
    {
        public SessionFlow flow;
        public SharedSessionPanel sessionPanel;
        public Transform playerRig, head, leftTarget, rightTarget, guideRoot;
        public ActionBasedController leftController, rightController;
        public TMP_FontAsset font;
        public TaiChiPose[] poses;
        public Vector3 spawnPosition = new Vector3(0, .04f, -1.5f);
        [Range(.7f, 1.1f)] public float reachScale = 1;
        [Min(.05f)] public float positionTolerance = .14f;
        [Min(.5f)] public float requiredHoldSeconds = 17;
        [Min(1)] public float successDisplaySeconds = 2;
        [SerializeField] bool teachingMirrorEnabled = true;
        [SerializeField] GameObject playerAvatar;
        static readonly Vector3 MirrorOffset = new Vector3(.81f, -.38f, 2.12f);
        enum HeightCue { InRange, Lower, Raise }
        public TaiChiFootwork CameraFootwork => cameraCoach?.Footwork;
#if UNITY_EDITOR
        public void SetCameraForVerification(System.Func<ITaiChiPoseSource> open) => cameraCoach.OpenDevice = open;
#endif
        public int PoseIndex { get; private set; }
        public int CompletedPoses { get; private set; }
        public float HeldSeconds { get; private set; }
        public bool BothTracked { get; private set; }
        public bool HandsAligned { get; private set; }
        public float DemonstrationRemaining => Mathf.Max(0,TaiChiRoutine.DemonstrationSeconds-demonstrationElapsed);
        public float PositioningRemaining=>Mathf.Max(0,TaiChiRoutine.PositioningSeconds-positioningElapsed);
        public float TeacherProgress=>Stage==PracticeStage.Demonstration?Mathf.Clamp01(demonstrationElapsed/TaiChiRoutine.DemonstrationSeconds):Stage==PracticeStage.Positioning?0:Mathf.Clamp01(HeldSeconds/requiredHoldSeconds);
        public int RoutineCount => TaiChiRoutine.Count;
        public float NextPoseInSeconds => Mathf.Max(0, successRemaining);
        public PracticeStage Stage { get; private set; }
        public Canvas PracticePanel { get; private set; }
        public Button PracticeButton { get; private set; }
        public Button RecenterButton { get; private set; }
        public TMP_Text StatusText { get; private set; }
        TMP_Text poseTitle, progressText, rangeText;
        RectTransform fill;
        Button less, more, menu;
        Vector3 anchor;
        Quaternion anchorRotation;
        bool calibrated;
        float successRemaining;
        float demonstrationElapsed;
        float positioningElapsed;
        bool positioningForPractice;
        TaiChiRoutine.Frame motion;
        Transform leftUpper, leftLower, rightUpper, rightLower, leftGuideHand, rightGuideHand;
        TaiChiGuideRig guideRig;
        TaiChiTeachingMirror mirror;
        TaiChiCameraCoach cameraCoach;
        TaiChiCameraSetup cameraSetup;
        TaiChiQiAndWaterfallVfx sanctuaryVfx;
        KinematicFitnessTracker fitnessTracker;
        public TaiChiBiomechanicsEvaluator Biomechanics { get; } = new TaiChiBiomechanicsEvaluator();
        public float EstimatedKcal => fitnessTracker != null ? fitnessTracker.TotalKcal : 0f;
        string lastCoachNoteEn = "", lastCoachNoteZh = "";
        public Canvas CameraSetupPanel => cameraSetup?.Canvas;
        HeightCue heightCue;
        Vector3 currentGuideLeft, currentGuideRight;
        MaterialPropertyBlock properties;
        readonly Color leftColor = new Color(.12f, .72f, 1f, .32f), rightColor = new Color(1f, .68f, .18f, .32f);

        void Start()
        {
            sessionPanel.ConfigureIntro(
                new LocalizedText("Follow the coach through six Tai Chi drills.\nUse the mirror to check your posture and hand positions.", "跟随教练练习六段太极动作。\n借助教学镜观察自己的姿势和手位。"),
                new LocalizedText("1. Watch the coach’s hands and feet.\n2. Follow blue with your left hand and gold with your right.\n3. Check your posture in the mirror and move comfortably.\nBefore the first drill, check your legs in the webcam preview or choose controllers only.", "1. 先看教练的手和脚。\n2. 左手跟蓝圈，右手跟金圈。\n3. 对照教学镜，保持动作舒适。\n第一式前，在摄像头预览里检查双腿，或选择仅用手柄练习。"),
                new LocalizedText("SET UP PRACTICE", "练习准备"));
            sessionPanel.showCompactStatus = false;
            flow.Changed += OnPhase; sessionPanel.ReviewRequested += Review; sessionPanel.SummaryProvider = Summary;
            SessionLanguage.Changed += Refresh;
            leftTarget.gameObject.AddComponent<TaiChiHandTargetVisual>().Initialize(head,positionTolerance);
            rightTarget.gameObject.AddComponent<TaiChiHandTargetVisual>().Initialize(head,positionTolerance);
            BuildPanel();
            if (TaiChiCameraCoach.Supported)
            {
                cameraSetup = new TaiChiCameraSetup(transform, head, font, cameraCoach, flow);
                flow.PreparationReady = cameraCoach.CanEnterPlay;
            }
            BuildGuideArms();
            if (teachingMirrorEnabled)
                mirror = TaiChiTeachingMirror.Create(transform, guideRig, head.GetComponent<Camera>(), font, positionTolerance, playerAvatar);
            sanctuaryVfx = FindObjectOfType<TaiChiQiAndWaterfallVfx>();
            if (sanctuaryVfx && leftController && rightController)
                sanctuaryVfx.BindPlayer(head, leftController.transform, rightController.transform);
            ResetPractice();
            StartCoroutine(SessionRig.PrepareSimulator(playerRig, sessionPanel));
        }
        void OnDestroy()
        {
            if (flow) { flow.Changed -= OnPhase; flow.PreparationReady = null; }
            if (sessionPanel) { sessionPanel.ReviewRequested -= Review; sessionPanel.SummaryProvider = null; }
            SessionLanguage.Changed -= Refresh;
            cameraCoach?.Dispose();
            mirror?.Dispose();
        }
        void OnPhase(SessionPhase phase)
        {
            if (phase == SessionPhase.Briefing) ResetPractice();
            cameraCoach?.SessionPhaseChanged(phase);
            cameraSetup?.SetVisible(phase == SessionPhase.Preparing);
            bool active = phase == SessionPhase.Playing;
            PracticePanel.gameObject.SetActive(active); leftTarget.gameObject.SetActive(active&&Stage==PracticeStage.Matching); rightTarget.gameObject.SetActive(active&&Stage==PracticeStage.Matching);
            mirror?.SetVisible(active);
            if (active && !calibrated) Calibrate();
            Refresh();
        }
        void Update()
        {
            if (flow.Phase == SessionPhase.Preparing)
            {
                cameraCoach.Update(false, 0);
                cameraSetup.Refresh();
                if (sanctuaryVfx) sanctuaryVfx.TickVisuals(false, false, false, 0.2f, 0.7f);
                return;
            }
            if (!flow.AcceptsGameplay)
            {
                if (sanctuaryVfx) sanctuaryVfx.TickVisuals(false, false, false, 0.18f, 0.7f);
                return;
            }
            if(Stage==PracticeStage.Positioning)
            {
                positioningElapsed+=Time.deltaTime;
                if(positioningElapsed>=TaiChiRoutine.PositioningSeconds)
                {
                    if(positioningForPractice)BeginHold();
                    else{Stage=PracticeStage.Demonstration;demonstrationElapsed=0;}
                }
            }
            if(Stage==PracticeStage.Demonstration)
            {
                demonstrationElapsed+=Time.deltaTime;
                if(demonstrationElapsed>=TaiChiRoutine.DemonstrationSeconds){Stage=PracticeStage.Positioning;positioningForPractice=true;positioningElapsed=0;}
            }
            cameraCoach.Update(Stage == PracticeStage.Matching, TeacherProgress);
            PlaceTargets(); UpdateGuide();
            leftTarget.gameObject.SetActive(Stage==PracticeStage.Matching);rightTarget.gameObject.SetActive(Stage==PracticeStage.Matching);
            bool leftTracked = Tracked(leftController), rightTracked = Tracked(rightController);
            BothTracked = leftTracked && rightTracked;
            bool leftInside = leftTracked && Vector3.Distance(leftController.transform.position, leftTarget.position) <= positionTolerance;
            bool rightInside = rightTracked && Vector3.Distance(rightController.transform.position, rightTarget.position) <= positionTolerance;
            HandsAligned=leftInside&&rightInside;
            if (Stage == PracticeStage.Matching)
            {
                Biomechanics.Sample(Time.deltaTime, leftController.transform.position, rightController.transform.position, BothTracked, HandsAligned);
                if (fitnessTracker != null && head && BothTracked)
                    fitnessTracker.Sample(Time.deltaTime, head.position, leftController.transform.position, rightController.transform.position, 0f, true);
            }
            if (sanctuaryVfx)
                sanctuaryVfx.TickVisuals(true, Stage == PracticeStage.Matching, HandsAligned, Biomechanics.QiFlow01, Biomechanics.InstantSmoothness01);
            var alignedColor = new Color(.22f, 1, .5f, .48f);
            var currentLeftColor = leftInside ? alignedColor : leftColor;
            var currentRightColor = rightInside ? alignedColor : rightColor;
            Tint(leftTarget, currentLeftColor);
            Tint(rightTarget, currentRightColor);
            if (mirror != null)
                mirror.Update(motion, head, HeadPositionTracked(), leftController.transform, leftTracked,
                    rightController.transform, rightTracked, leftTarget, currentLeftColor, rightTarget,
                    currentRightColor, Stage == PracticeStage.Matching, cameraCoach.Requested ? cameraCoach.Footwork : null);
            if (Stage == PracticeStage.Success)
            {
                successRemaining -= Time.deltaTime;
                if (successRemaining <= 0) NextPose();
                Refresh(); return;
            }
            if (Stage == PracticeStage.Matching)
            {
                // The path only advances when BOTH tracked hands follow it.
                // A missed target or tracking loss freezes the path; earned movement is retained.
                if (HandsAligned) HeldSeconds=Mathf.Min(requiredHoldSeconds,HeldSeconds+Time.deltaTime);
                if (HeldSeconds >= requiredHoldSeconds)
                {
                    HeldSeconds = requiredHoldSeconds; Stage = PracticeStage.Success; CompletedPoses++; successRemaining = successDisplaySeconds;
                    leftController.SendHapticImpulse(.2f, .1f); rightController.SendHapticImpulse(.2f, .1f);
                }
            }
            Refresh();
        }
        static bool Tracked(ActionBasedController controller) => controller && controller.isActiveAndEnabled && controller.currentControllerState != null && controller.currentControllerState.isTracked &&
            (controller.currentControllerState.inputTrackingState & InputTrackingState.Position) != 0;
        static bool HeadPositionTracked()
        {
            var device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!device.isValid) return Application.isEditor && !XRSettings.isDeviceActive;
            if (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked) return false;
            return !device.TryGetFeatureValue(CommonUsages.trackingState, out InputTrackingState state) ||
                (state & InputTrackingState.Position) != 0;
        }
        public void BeginHold()
        {
            if (!flow.AcceptsGameplay || Stage != PracticeStage.Positioning || !positioningForPractice || PositioningRemaining>.001f) return;
            Stage = PracticeStage.Matching; HeldSeconds = 0; Refresh();
        }
        public void NextPose()
        {
            if (!flow.AcceptsGameplay || Stage != PracticeStage.Success) return;
            if (PoseIndex + 1 == RoutineCount)
            {
                var extra = new JObject
                {
                    ["biomechanics"] = Biomechanics.ToJson(),
                    ["fitness"] = fitnessTracker != null ? fitnessTracker.ToJson() : new JObject { ["kcal"] = 0 }
                };
                try
                {
                    LocalGameDatabase.UpsertMastery("taichi", Biomechanics.OverallBiomechanicsScore, CompletedPoses, Biomechanics.MasteryGrade);
                    LocalGameDatabase.UnlockCodex("taichi_six_forms", "TaiChi", "Six-Form Wudang Qi Flow", "武当六式行气");
                    var coachResp = CulturalCoachAgent.Shared.AskSync(AgentIntent.PostSessionTaiChi, null, new JObject
                    {
                        ["smoothness"] = Biomechanics.MeanSmoothnessScore,
                        ["harmony"] = Biomechanics.MeanHarmonyScore,
                        ["kcal"] = EstimatedKcal,
                        ["completed"] = CompletedPoses
                    }, persistMemory: true, scene: "taichi");
                    lastCoachNoteEn = coachResp.textEn;
                    lastCoachNoteZh = coachResp.textZh;
                }
                catch { }
                flow.Complete(100, 1, null, CompletedPoses, RoutineCount, cameraCoach.Footwork.Metrics(), extra);
                return;
            }
            PoseIndex++; cameraCoach.Footwork.BeginDrill(PoseIndex); Stage = PracticeStage.Positioning;positioningElapsed=0;positioningForPractice=false;demonstrationElapsed=0; HeldSeconds = 0; PlacePose(); Refresh();
        }
        public void RecenterPose()
        {
            if (!flow.AcceptsGameplay || Stage == PracticeStage.Success) return;
            cameraCoach.Footwork.Recalibrate(); cameraCoach.Footwork.RetryDrill(PoseIndex);
            Stage = PracticeStage.Positioning;positioningElapsed=0;positioningForPractice=false;demonstrationElapsed=0; HeldSeconds = 0; Calibrate(); Refresh();
        }
        public void ChangeReach(float delta)
        {
            if (!flow.AcceptsGameplay || Stage == PracticeStage.Success) return;
            reachScale = Mathf.Clamp(reachScale + delta, .7f, 1.1f); RecenterPose();
        }
        void ResetPractice()
        {
            cameraCoach?.ResetSession();
            Biomechanics.Reset();
            float massKg = KinematicFitnessTracker.DefaultBodyMassKg;
            try { massKg = (float?)LocalGameDatabase.Config("global_settings")["body_mass_kg"] ?? massKg; } catch { }
            fitnessTracker = new KinematicFitnessTracker(FitnessActivity.TaiChi, massKg);
            lastCoachNoteEn = lastCoachNoteZh = "";
            PoseIndex = 0; CompletedPoses = 0; HeldSeconds = 0; successRemaining = 0; demonstrationElapsed=0; HandsAligned=false;
            Stage = PracticeStage.Positioning;positioningElapsed=0;positioningForPractice=false; calibrated = false; BothTracked = false;
            SessionRig.Recenter(playerRig, head, spawnPosition);
            if (PracticePanel) PracticePanel.gameObject.SetActive(false);
            leftTarget.gameObject.SetActive(false); rightTarget.gameObject.SetActive(false);
        }
        void Calibrate()
        {
            calibrated = true; anchor = head.position; anchorRotation = Quaternion.Euler(0, head.eulerAngles.y, 0);
            mirror?.Calibrate(anchor, anchorRotation, MirrorOffset);
            PlacePose();
        }
        void PlacePose()
        {
            PlaceTargets();
            Vector3 board = anchor + anchorRotation * (mirror != null
                ? new Vector3(MirrorOffset.x, .42f, MirrorOffset.z)
                : new Vector3(.65f, .24f, 1.65f));
            Vector3 direction = board - anchor; direction.y = 0;
            PracticePanel.transform.SetPositionAndRotation(board, Quaternion.LookRotation(direction, Vector3.up));
        }
        void PlaceTargets()
        {
            motion=TaiChiRoutine.Sample(PoseIndex,TeacherProgress);
            leftTarget.position=anchor+anchorRotation*(motion.left*reachScale);
            rightTarget.position=anchor+anchorRotation*(motion.right*reachScale);
        }
        void BuildPanel()
        {
            PracticePanel = GardenUI.Canvas("Tai Chi pose card", transform, new Vector2(820, 330), .00125f, head.GetComponent<Camera>(), font);
            GardenUI.Box("Background", PracticePanel.transform, Vector2.zero, new Vector2(820, 330), GardenUI.Ink, true);
            GardenUI.Box("Top rule", PracticePanel.transform, new Vector2(0, 163), new Vector2(820, 4), GardenUI.Gold);
            poseTitle = GardenUI.Text("Pose title", PracticePanel.transform, "", new Vector2(-123, 113), new Vector2(492, 58), 36, font, GardenUI.Paper);
            poseTitle.enableAutoSizing = true; poseTitle.fontSizeMin = 25; poseTitle.fontSizeMax = 36;
            cameraCoach = new TaiChiCameraCoach(PracticePanel.transform,font,flow);
            StatusText = GardenUI.Text("Current cue", PracticePanel.transform, "", new Vector2(0, 46), new Vector2(748, 66), 33, font, GardenUI.Gold);
            StatusText.enableAutoSizing = true;
            StatusText.fontSizeMin = 27;
            StatusText.fontSizeMax = 33;
            progressText = GardenUI.Text("Phase time", PracticePanel.transform, "", new Vector2(0, -13), new Vector2(730, 36), 26, font, GardenUI.Muted);
            GardenUI.Box("Progress track", PracticePanel.transform, new Vector2(0, -46), new Vector2(720, 10), new Color(.2f, .26f, .32f));
            fill = GardenUI.Box("Hold progress", PracticePanel.transform, new Vector2(-360, -46), new Vector2(0, 10), new Color(.25f, 1, .6f)).rectTransform;
            PracticeButton = GardenUI.Button("Practice", PracticePanel.transform, "", new Vector2(0, -104), new Vector2(720, 65), font, true);
            PracticeButton.onClick.AddListener(NextPose);
            menu = GardenUI.Button("Menu", PracticePanel.transform, "", new Vector2(-290, -105), new Vector2(145, 59), font);
            menu.onClick.AddListener(flow.Pause);
            RecenterButton = GardenUI.Button("Recenter", PracticePanel.transform, "", new Vector2(-95, -105), new Vector2(215, 59), font);
            RecenterButton.onClick.AddListener(RecenterPose);
            less = GardenUI.Button("Reach minus", PracticePanel.transform, "−", new Vector2(57, -105), new Vector2(72, 59), font);
            more = GardenUI.Button("Reach plus", PracticePanel.transform, "+", new Vector2(330, -105), new Vector2(72, 59), font);
            less.onClick.AddListener(() => ChangeReach(-.1f)); more.onClick.AddListener(() => ChangeReach(.1f));
            rangeText = GardenUI.Text("Reach", PracticePanel.transform, "", new Vector2(194, -105), new Vector2(190, 47), 25, font, GardenUI.Muted);
        }
        void Refresh()
        {
            if (!PracticePanel) return;
            cameraSetup?.Refresh();
            mirror?.UpdateLabel();
            cameraCoach?.Refresh(PoseIndex);
            poseTitle.text = (PoseIndex + 1) + "/" + RoutineCount + "  ·  " + TaiChiRoutine.Title(PoseIndex);
            bool complete = Stage == PracticeStage.Success;
            StatusText.text = CurrentCue();
            progressText.text = Stage == PracticeStage.Matching
                ? Mathf.FloorToInt(HeldSeconds) + " / " + Mathf.CeilToInt(requiredHoldSeconds) + SessionLanguage.Text(" sec", " 秒")
                : Mathf.CeilToInt(complete ? NextPoseInSeconds : Stage == PracticeStage.Positioning ? PositioningRemaining : DemonstrationRemaining)
                    + SessionLanguage.Text(" sec", " 秒");
            PracticeButton.gameObject.SetActive(complete);
            menu.gameObject.SetActive(!complete);
            RecenterButton.gameObject.SetActive(!complete);
            less.gameObject.SetActive(!complete);
            more.gameObject.SetActive(!complete);
            rangeText.gameObject.SetActive(!complete);
            GardenUI.Label(PracticeButton,
                PoseIndex + 1 < RoutineCount ? SessionLanguage.Text("NEXT MOVEMENT", "下一式") : SessionLanguage.Text("SEE RESULTS", "查看成绩"));
            GardenUI.Label(menu, SessionLanguage.Text("MENU", "菜单"));
            GardenUI.Label(RecenterButton, SessionLanguage.Text("RECENTER", "重新定位"));
            rangeText.text = SessionLanguage.Text("Reach ", "幅度 ") + Mathf.RoundToInt(reachScale * 100) + "%";
            float progress = complete ? 1 : TeacherProgress;
            fill.sizeDelta = new Vector2(720 * progress, 10);
            fill.anchoredPosition = new Vector2(-360 + 360 * progress, -46);
        }
        string CurrentCue()
        {
            if (Stage != PracticeStage.Matching || mirror == null || !mirror.HeadTrackingReady)
                heightCue = HeightCue.InRange;
            if (Stage == PracticeStage.Success) return SessionLanguage.Text("Movement complete", "本式完成");
            if (Stage == PracticeStage.Positioning)
                return positioningForPractice ? SessionLanguage.Text("Return to the starting stance", "回到起始站姿")
                    : SessionLanguage.Text("Watch the coach set the stance", "观察教练换步");
            if (Stage == PracticeStage.Demonstration) return TaiChiRoutine.Cue(PoseIndex, TeacherProgress);
            if (!BothTracked) return SessionLanguage.Text("Keep both controllers in view", "请让头显看到两个手柄");
            if (mirror != null && mirror.HeadTrackingReady)
            {
                float difference = mirror.HeadDrop - mirror.TargetHeadDrop;
                const float enter = .048f;
                const float exit = .027f;
                if (difference > (heightCue == HeightCue.Raise ? exit : enter)) heightCue = HeightCue.Raise;
                else if (difference < -(heightCue == HeightCue.Lower ? exit : enter)) heightCue = HeightCue.Lower;
                else heightCue = HeightCue.InRange;
                if (heightCue == HeightCue.Raise) return SessionLanguage.Text("Raise your weight slightly", "稍微抬高重心");
                if (heightCue == HeightCue.Lower) return SessionLanguage.Text("Soften the knees and lower slightly", "微屈膝，稍微放低重心");
            }
            return HandsAligned ? TaiChiRoutine.Cue(PoseIndex, TeacherProgress)
                : SessionLanguage.Text("Move your hands into both circles", "双手跟随蓝圈和金圈");
        }
        void Tint(Transform target, Color color)
        {
            if (properties == null) properties = new MaterialPropertyBlock();
            var visual=target.GetComponent<TaiChiHandTargetVisual>();if(visual)visual.SetColor(color);
            color.a=.045f;
            properties.SetColor("_Color", color); properties.SetColor("_EmissionColor", new Color(color.r, color.g, color.b) * .1f);
            target.GetComponent<Renderer>().SetPropertyBlock(properties);
            var label = target.GetComponentInChildren<TMP_Text>();
            if (label) label.transform.rotation = Quaternion.Euler(0, head.eulerAngles.y, 0);
        }
        SessionSummaryView Summary() => new SessionSummaryView {
            title = SessionLanguage.Text("Practice complete", "本次练习完成"),
            body = SessionLanguage.Text("Movements: ", "完成动作：") + CompletedPoses + "/" + RoutineCount +
                "  ·  " + SessionLanguage.Text("Qi Flow ", "行气 ") + Mathf.RoundToInt(Biomechanics.OverallBiomechanicsScore) + " (" + Biomechanics.MasteryGrade + ")" +
                "  ·  " + SharedSessionPanel.TimeSpanText(flow.DurationSeconds) + "  ·  ~" + EstimatedKcal.ToString("0.0") + " kcal\n" +
                (string.IsNullOrEmpty(cameraCoach.Summary()) ? "" : cameraCoach.Summary() + "\n") +
                (string.IsNullOrEmpty(lastCoachNoteEn) ? "" : SessionLanguage.Text(lastCoachNoteEn, lastCoachNoteZh) + "\n") +
                GetComponent<SessionResultStore>().StatusText,
            primaryLabel = SessionLanguage.Text("PRACTICE AGAIN", "再练一次"), reviewPages=2, footer = "Coach: Hipuff (CC BY 4.0) · Player rig: Kevin Iglesias"
        };
        void Review() { sessionPanel.ShowReview(string.Join("\n\n", Enumerable.Range(sessionPanel.ReviewPage*3,3).Select(i => (i+1)+". "+TaiChiRoutine.Title(i)+"\n"+TaiChiRoutine.Fact(i)))); }

        void BuildGuideArms()
        {
            guideRig = guideRoot.GetComponent<TaiChiGuideRig>();
            if (guideRig && guideRig.IsConfigured) return;
            var body = guideRoot.Find("Torso").GetComponent<Renderer>().sharedMaterial;
            leftUpper = Arm("Left upper arm", body); leftLower = Arm("Left forearm", body);
            rightUpper = Arm("Right upper arm", body); rightLower = Arm("Right forearm", body);
            leftGuideHand = Hand("Guide left hand", body); rightGuideHand = Hand("Guide right hand", body);
            currentGuideLeft = new Vector3(-.2f, 1.1f, -.4f); currentGuideRight = new Vector3(.2f, 1.1f, -.4f);
            UpdateGuide();
        }
        Transform Arm(string name, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = name; go.transform.SetParent(guideRoot, false);
            Destroy(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = material; return go.transform;
        }
        Transform Hand(string name, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = name; go.transform.SetParent(guideRoot, false);
            go.transform.localScale = Vector3.one * .13f; Destroy(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = material; return go.transform;
        }
        void UpdateGuide()
        {
            if (guideRig && guideRig.IsConfigured) { guideRig.ShowMotion(motion,PoseIndex,Stage==PracticeStage.Positioning,Mathf.Clamp01(positioningElapsed/TaiChiRoutine.PositioningSeconds)); return; }
            Vector3 left = new Vector3(motion.left.x, 1.55f + motion.left.y, -motion.left.z);
            Vector3 right = new Vector3(motion.right.x, 1.55f + motion.right.y, -motion.right.z);
            currentGuideLeft = Vector3.Lerp(currentGuideLeft, left, Time.unscaledDeltaTime * 3);
            currentGuideRight = Vector3.Lerp(currentGuideRight, right, Time.unscaledDeltaTime * 3);
            PoseArm(leftUpper, leftLower, leftGuideHand, new Vector3(-.22f, 1.32f, 0), currentGuideLeft);
            PoseArm(rightUpper, rightLower, rightGuideHand, new Vector3(.22f, 1.32f, 0), currentGuideRight);
        }
        static void PoseArm(Transform upper, Transform lower, Transform hand, Vector3 shoulder, Vector3 endpoint)
        {
            Vector3 elbow = Vector3.Lerp(shoulder, endpoint, .5f) + Vector3.down * .1f;
            Bone(upper, shoulder, elbow); Bone(lower, elbow, endpoint); hand.localPosition = endpoint;
        }
        static void Bone(Transform bone, Vector3 a, Vector3 b)
        {
            bone.localPosition = (a + b) / 2; bone.localScale = new Vector3(.075f, Vector3.Distance(a, b) / 2, .075f);
            bone.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }
    }
}
