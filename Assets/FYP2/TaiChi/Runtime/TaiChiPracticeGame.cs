using System.Linq;
using FYP2.Shared;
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
        TMP_Text poseTitle, instructions, rangeText,footCue;
        RectTransform fill;
        Button less, more;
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
        Vector3 currentGuideLeft, currentGuideRight;
        MaterialPropertyBlock properties;
        readonly Color leftColor = new Color(.12f, .72f, 1f, .32f), rightColor = new Color(1f, .68f, .18f, .32f);

        void Start()
        {
            flow.Changed += OnPhase; sessionPanel.ReviewRequested += Review; sessionPanel.SummaryProvider = Summary;
            SessionLanguage.Changed += Refresh;
            leftTarget.gameObject.AddComponent<TaiChiHandTargetVisual>().Initialize(head,positionTolerance);
            rightTarget.gameObject.AddComponent<TaiChiHandTargetVisual>().Initialize(head,positionTolerance);
            BuildPanel(); BuildGuideArms(); ResetPractice();
            StartCoroutine(SessionRig.PrepareSimulator(playerRig, sessionPanel));
        }
        void OnDestroy()
        {
            if (flow) flow.Changed -= OnPhase;
            if (sessionPanel) { sessionPanel.ReviewRequested -= Review; sessionPanel.SummaryProvider = null; }
            SessionLanguage.Changed -= Refresh;
        }
        void OnPhase(SessionPhase phase)
        {
            if (phase == SessionPhase.Briefing) ResetPractice();
            bool active = phase == SessionPhase.Playing;
            PracticePanel.gameObject.SetActive(active); leftTarget.gameObject.SetActive(active&&Stage==PracticeStage.Matching); rightTarget.gameObject.SetActive(active&&Stage==PracticeStage.Matching);
            if (active && !calibrated) Calibrate();
            Refresh();
        }
        void Update()
        {
            if (!flow.AcceptsGameplay) return;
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
            PlaceTargets(); UpdateGuide();
            leftTarget.gameObject.SetActive(Stage==PracticeStage.Matching);rightTarget.gameObject.SetActive(Stage==PracticeStage.Matching);
            bool leftTracked = Tracked(leftController), rightTracked = Tracked(rightController);
            BothTracked = leftTracked && rightTracked;
            bool leftInside = leftTracked && Vector3.Distance(leftController.transform.position, leftTarget.position) <= positionTolerance;
            bool rightInside = rightTracked && Vector3.Distance(rightController.transform.position, rightTarget.position) <= positionTolerance;
            HandsAligned=leftInside&&rightInside;
            Tint(leftTarget, leftInside ? new Color(.22f, 1, .5f, .48f) : leftColor);
            Tint(rightTarget, rightInside ? new Color(.22f, 1, .5f, .48f) : rightColor);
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
        public void BeginHold()
        {
            if (!flow.AcceptsGameplay || Stage != PracticeStage.Positioning || !positioningForPractice || PositioningRemaining>.001f) return;
            Stage = PracticeStage.Matching; HeldSeconds = 0; Refresh();
        }
        public void NextPose()
        {
            if (!flow.AcceptsGameplay || Stage != PracticeStage.Success) return;
            if (PoseIndex + 1 == RoutineCount) { flow.Complete(100, 1, null, CompletedPoses, RoutineCount); return; }
            PoseIndex++; Stage = PracticeStage.Positioning;positioningElapsed=0;positioningForPractice=false;demonstrationElapsed=0; HeldSeconds = 0; PlacePose(); Refresh();
        }
        public void RecenterPose()
        {
            if (!flow.AcceptsGameplay || Stage == PracticeStage.Success) return;
            Stage = PracticeStage.Positioning;positioningElapsed=0;positioningForPractice=false;demonstrationElapsed=0; HeldSeconds = 0; Calibrate(); Refresh();
        }
        public void ChangeReach(float delta)
        {
            if (!flow.AcceptsGameplay || Stage == PracticeStage.Success) return;
            reachScale = Mathf.Clamp(reachScale + delta, .7f, 1.1f); RecenterPose();
        }
        void ResetPractice()
        {
            PoseIndex = 0; CompletedPoses = 0; HeldSeconds = 0; successRemaining = 0; demonstrationElapsed=0; HandsAligned=false;
            Stage = PracticeStage.Positioning;positioningElapsed=0;positioningForPractice=false; calibrated = false; BothTracked = false;
            SessionRig.Recenter(playerRig, head, spawnPosition);
            if (PracticePanel) PracticePanel.gameObject.SetActive(false);
            leftTarget.gameObject.SetActive(false); rightTarget.gameObject.SetActive(false);
        }
        void Calibrate()
        {
            calibrated = true; anchor = head.position; anchorRotation = Quaternion.Euler(0, head.eulerAngles.y, 0);
            PlacePose();
        }
        void PlacePose()
        {
            PlaceTargets();
            Vector3 board = anchor + anchorRotation * new Vector3(.65f, .15f, 1.65f);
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
            PracticePanel = GardenUI.Canvas("Tai Chi pose card", transform, new Vector2(980, 650), .00145f, head.GetComponent<Camera>(), font);
            GardenUI.Box("Background", PracticePanel.transform, Vector2.zero, new Vector2(980, 650), GardenUI.Ink, true);
            GardenUI.Box("Top rule", PracticePanel.transform, new Vector2(0, 323), new Vector2(980, 3), GardenUI.Gold);
            GardenUI.Text("Eyebrow", PracticePanel.transform, "TAI CHI", new Vector2(0, 276), new Vector2(870, 40), 28, font, GardenUI.Gold);
            poseTitle = GardenUI.Text("Pose title", PracticePanel.transform, "", new Vector2(0, 208), new Vector2(890, 85), 44, font, GardenUI.Paper);
            instructions = GardenUI.Text("Instructions", PracticePanel.transform, "", new Vector2(0, 107), new Vector2(860, 115), 34, font, GardenUI.Paper);
            StatusText = GardenUI.Text("Hold status", PracticePanel.transform, "", new Vector2(0, -5), new Vector2(860, 70), 34, font, GardenUI.Gold);
            GardenUI.Box("Progress track", PracticePanel.transform, new Vector2(0, -65), new Vector2(800, 16), new Color(.2f, .26f, .32f));
            fill = GardenUI.Box("Hold progress", PracticePanel.transform, new Vector2(-400, -65), new Vector2(0, 16), new Color(.25f, 1, .6f)).rectTransform;
            PracticeButton = GardenUI.Button("Practice", PracticePanel.transform, "", new Vector2(0, -147), new Vector2(800, 72), font, true);
            PracticeButton.onClick.AddListener(NextPose);
            footCue=GardenUI.Text("Footwork cue",PracticePanel.transform,"",new Vector2(0,-145),new Vector2(870,92),30,font,GardenUI.Gold);
            var menu = GardenUI.Button("Menu", PracticePanel.transform, "MENU", new Vector2(-330, -237), new Vector2(180, 60), font);
            menu.onClick.AddListener(flow.Pause);
            RecenterButton = GardenUI.Button("Recenter", PracticePanel.transform, "", new Vector2(-70, -237), new Vector2(300, 60), font);
            RecenterButton.onClick.AddListener(RecenterPose);
            less = GardenUI.Button("Reach minus", PracticePanel.transform, "-", new Vector2(200, -237), new Vector2(150, 60), font);
            more = GardenUI.Button("Reach plus", PracticePanel.transform, "+", new Vector2(370, -237), new Vector2(150, 60), font);
            less.onClick.AddListener(() => ChangeReach(-.1f)); more.onClick.AddListener(() => ChangeReach(.1f));
            rangeText = GardenUI.Text("Reach", PracticePanel.transform, "", new Vector2(0, -295), new Vector2(900, 42), 26, font, GardenUI.Muted);
        }
        void Refresh()
        {
            if (!PracticePanel) return;
            poseTitle.text = (PoseIndex + 1) + "/" + RoutineCount + "  " + TaiChiRoutine.Title(PoseIndex);
            instructions.text = Stage == PracticeStage.Success ? TaiChiRoutine.Fact(PoseIndex) : TaiChiRoutine.Instruction(PoseIndex);
            StatusText.text = Stage == PracticeStage.Success ? SessionLanguage.Text("Complete! Continuing in ", "本式完成！继续倒计时 ") + Mathf.CeilToInt(NextPoseInSeconds) + SessionLanguage.Text(" sec", " 秒") :
                Stage==PracticeStage.Positioning ? SessionLanguage.Text("RESET STANCE  ·  ","调整本段站位  ·  ")+Mathf.CeilToInt(PositioningRemaining)+SessionLanguage.Text(" sec"," 秒") :
                Stage==PracticeStage.Demonstration ? SessionLanguage.Text("WATCH HANDS AND FEET  ·  ","先看手脚完整示范  ·  ")+Mathf.CeilToInt(DemonstrationRemaining)+SessionLanguage.Text(" sec"," 秒") :
                !BothTracked ? SessionLanguage.Text("Bring both controllers into tracking.", "请保持左右手柄处于跟踪状态。") :
                (!HandsAligned ? SessionLanguage.Text("Match both circles to continue  ·  ","双手进入圆圈即可继续  ·  ") : SessionLanguage.Text("Follow the flowing circles  ·  ","跟随圆圈缓慢流动  ·  ")) + HeldSeconds.ToString("0") + " / " + requiredHoldSeconds.ToString("0") + SessionLanguage.Text(" sec", " 秒");
            PracticeButton.gameObject.SetActive(Stage == PracticeStage.Success);
            footCue.gameObject.SetActive(Stage!=PracticeStage.Success);
            footCue.text=Stage==PracticeStage.Positioning?SessionLanguage.Text(positioningForPractice?"Return to the drill start · then follow":"Watch the feet move into the next stance",positioningForPractice?"回到本段起点，接着跟随练习":"先看人物如何换到下一段站位"):TaiChiRoutine.Cue(PoseIndex,TeacherProgress);
            GardenUI.Label(PracticeButton,
                PoseIndex + 1 < RoutineCount ? SessionLanguage.Text("NEXT MOVEMENT", "下一式") : SessionLanguage.Text("SEE RESULTS", "查看成绩"));
            GardenUI.Label(RecenterButton, SessionLanguage.Text("RECENTER", "重新定位"));
            RecenterButton.interactable = less.interactable = more.interactable = Stage != PracticeStage.Success;
            rangeText.text = SessionLanguage.Text("Reach: ", "伸手范围：") + Mathf.RoundToInt(reachScale * 100) + "%  |  " + SessionLanguage.Text("Mirrored · Feet not scored", "镜像示范 · 脚步仅模仿");
            float progress = Mathf.Clamp01(HeldSeconds / requiredHoldSeconds);
            fill.sizeDelta = new Vector2(800 * progress, 16); fill.anchoredPosition = new Vector2(-400 + 400 * progress, -65);
            sessionPanel.SetProgressText("MOVEMENT " + (PoseIndex + 1) + "/" + RoutineCount, "第 " + (PoseIndex + 1) + "/" + RoutineCount + " 式");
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
            body = SessionLanguage.Text("Flowing movements completed: ", "完成连续动作：") + CompletedPoses + " / " + RoutineCount + "\n" +
                SessionLanguage.Text("Completion: ", "完成率：") + Mathf.RoundToInt(CompletedPoses * 100f / RoutineCount) + "%\n" +
                SessionLanguage.Text("Practice time: ", "练习用时：") + SharedSessionPanel.TimeSpanText(flow.DurationSeconds) + "\n\n" + GetComponent<SessionResultStore>().StatusText,
            primaryLabel = SessionLanguage.Text("PRACTICE AGAIN", "再练一次"), reviewPages=2, footer = "Village head by Hipuff | CC BY 4.0 | rig adapted"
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
