using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using Tracking = UnityEngine.XR.InputTrackingState;
namespace CulturalRoaming
{
    /// <summary>Guides three player-performed bows without writing to the XR rig.</summary>
    [DefaultExecutionOrder(12500)]
    public sealed class BuddhistDevotionPresentation : MonoBehaviour
    {
        enum Step { JoinPalms, Bow, Rise }

        readonly PrayerPracticeInput input = new PrayerPracticeInput();
        CulturalRoamingModule module;
        Transform prayerPoint;
        bool awardScheduledPrayer;
        string completionHint;
        GameObject panel;
        TMP_Text thought, englishNote, caption;
        Material textMaterial, backMaterial;
        float thoughtUntil, ritualMinute, uprightHeight, uprightPitch, palmHeight, poseHeld;
        PrayerHoldBar holdBar;
        GameObject palmGuide;
        ControllerHandVisuals handVisuals;
        Material guideMaterial;
        Transform leftGuide, rightGuide;
        Renderer[] leftGuideRenderers, rightGuideRenderers;
        MaterialPropertyBlock guideFeedback;
        static readonly int Aligned = Shader.PropertyToID("_Aligned");
        bool leftAligned, rightAligned;
        // Slightly wider than the outline so a relaxed controller grip still matches the guide.
        const float GuideEntryRadius = .17f, GuideExitRadius = .20f;
        bool guiding;
        Vector3 guideForward, guideAnchor;
        bool guideAnchored;
        float poseMissed;
        string instruction, lastStatus;
        const float HoldSeconds = .25f;
        Step step;

        public bool IsActive { get; private set; }
        public int CompletedBows { get; private set; }
        public int CompletedRituals { get; private set; }
        public int CurrentBow => IsActive ? CompletedBows + 1 : CompletedBows;
        public string CurrentStage { get; private set; } = "";
        public string CurrentThought => thought ? thought.text : "";

        static readonly (string Chinese, string English)[] Chants =
        {
            ("南无阿弥陀佛。", "Silently reciting Amitabha Buddha's name as a sign of reverence."),
            ("南无观世音菩萨。", "Calling to Guanyin, the Bodhisattva of Compassion."),
            ("观自在菩萨，行深般若波罗蜜多时。", "Reciting the Heart Sutra as Guanyin contemplates the nature of experience."),
            ("照见五蕴皆空，度一切苦厄。", "Reflecting on how insight into emptiness can ease suffering."),
            ("色不异空，空不异色。", "Reflecting on the Heart Sutra's teaching on form and emptiness."),
            ("色即是空，空即是色。", "Continuing the reflection on how form and emptiness relate."),
            ("心无罣碍，无罣碍故，无有恐怖。", "Reflecting on letting go of mental obstacles and fear."),
            ("揭谛揭谛，波罗揭谛，波罗僧揭谛，菩提萨婆诃。", "Reciting the Heart Sutra's closing mantra.")
        };
        const string Invocation = "心中默念 · 佛号";
        const string HeartSutra = "心中默念 · 《般若波罗蜜多心经》节选";
        public void Initialize(CulturalRoamingModule owner, Transform point, TMP_FontAsset font,
            bool awardScore = true, string readyHint = "Take the mallet to continue with the wooden fish.")
        {
            module = owner;
            handVisuals = owner.origin.GetComponent<ControllerHandVisuals>();
            prayerPoint = point;
            awardScheduledPrayer = awardScore;
            completionHint = readyHint;
            BuildThoughtPanel(font);
        }

        public void OfferStart(bool available)
        {
            if (IsActive || !panel) return;
            if (!available)
            {
                if (CurrentStage == "Ready") panel.SetActive(false);
                return;
            }
            if (Time.time < thoughtUntil || (CurrentStage == "Ready" && panel.activeSelf)) return;
            PrepareGuide();
            CurrentStage = "Ready";
            Show(("合掌礼拜", "Join your palms and make three gentle bows at your own pace."), "礼佛");
            caption.text = "Both triggers for guidance  |  A / P to begin";
            panel.SetActive(true);
        }

        public bool Begin()
        {
            if (IsActive || !module || !module.ChineseTasksActive || !panel) return false;
            ritualMinute = ChineseTrackSchedule.MinuteAt(module.ChineseScore.Elapsed);
            IsActive = true;
            CompletedBows = 0;
            input.Read(out _, out _, includeSimulatedControllers: true);
            SetStep(Step.JoinPalms);
            panel.SetActive(true);
            return true;
        }

        void Update()
        {
            input.Read(out _, out bool cancel, includeSimulatedControllers: true);
            if (!module || !module.ChineseTasksActive)
            {
                Cancel();
                if (panel) panel.SetActive(false);
                return;
            }
            if (!IsActive)
            {
                if (panel.activeSelf && CurrentStage != "Ready" && Time.time >= thoughtUntil)
                    panel.SetActive(false);
                return;
            }

            ReadPractice(cancel, Time.deltaTime);
        }

        void ReadPractice(bool cancel, float dt)
        {
            if (!IsActive) return;
            var headset = InputSystem.GetDevice<XRHMD>();
            var left = XRController.leftHand;
            var right = XRController.rightHand;
            if (cancel)
            {
                End(false, true);
                return;
            }
            var trackingSpace = module.origin.CameraFloorOffsetObject.transform;
            var camera = module.origin.Camera.transform;
            var head = new Pose(trackingSpace.InverseTransformPoint(camera.position),
                Quaternion.Inverse(trackingSpace.rotation)*camera.rotation);
            if (!guiding && PrayerPracticeInput.BothTriggersHeld && PrepareGuide())
            {
                guiding = true;
                guideForward = Vector3.forward;
            }

            const Tracking pose = Tracking.Position | Tracking.Rotation;
            bool headTracked = HasTracking(headset, pose);
            if (guiding && (headTracked || !guideAnchored)) ShowGuide(head.position, head.forward, dt);
            if (!headTracked || !HasTracking(left, pose) || !HasTracking(right, pose))
            {
                poseHeld = poseMissed = 0;
                holdBar.Set(0);
                ShowAlignment(false, false);
                Status("Keep both controllers in view.");
                return;
            }

            Pose VisibleWrist(bool isLeft, XRController device)
            {
                var controller = handVisuals ? handVisuals.PrayerController(isLeft) : null;
                return controller
                    ? new Pose(trackingSpace.InverseTransformPoint(controller.position), Quaternion.Inverse(trackingSpace.rotation)*controller.rotation)
                    : new Pose(device.devicePosition.ReadValue(),device.deviceRotation.ReadValue());
            }
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < .01f) forward = guideForward.sqrMagnitude > .1f ? guideForward : Vector3.forward;
            forward.Normalize();
            var l = VisibleWrist(true,left);
            var r = VisibleWrist(false,right);
            // Controllers report a grip orientation, not an anatomical palm normal.
            // Keep the palm shape as a demonstration, never as a hidden angle gate.
            bool assisted = guiding && leftGuide && rightGuide && step == Step.JoinPalms;
            if (assisted)
            {
                float radiusLeft = leftAligned ? GuideExitRadius : GuideEntryRadius;
                float radiusRight = rightAligned ? GuideExitRadius : GuideEntryRadius;
                ShowAlignment(WithinGuide(l,leftGuide,radiusLeft),WithinGuide(r,rightGuide,radiusRight));
            }
            TickPractice(head, forward, l.position, r.position, assisted, dt);

            bool WithinGuide(Pose wrist, Transform target, float radius)
            {
                Vector3 world = trackingSpace.TransformPoint(wrist.position);
                return (world-target.position).sqrMagnitude <= radius*radius;
            }
        }

        void ShowAlignment(bool left, bool right)
        {
            SetHand(true,left,ref leftAligned,leftGuideRenderers);
            SetHand(false,right,ref rightAligned,rightGuideRenderers);

            void SetHand(bool isLeft, bool matches, ref bool previous, Renderer[] renderers)
            {
                if (previous == matches) return;
                previous = matches;
                if (renderers != null)
                {
                    guideFeedback.SetFloat(Aligned,matches ? 1 : 0);
                    foreach (var renderer in renderers) if(renderer) renderer.SetPropertyBlock(guideFeedback);
                }
                if (step == Step.JoinPalms && matches && handVisuals) handVisuals.PulsePrayerHand(isLeft,.24f,.055f);
            }
        }

        static bool HasTracking(TrackedDevice device, Tracking required) =>
            device != null && device.isTracked.isPressed &&
            ((Tracking)device.trackingState.ReadValue() & required) == required;

        void TickPractice(Pose head, Vector3 forward, Vector3 left, Vector3 right, bool assisted, float dt)
        {
            var centre = (left + right) * .5f;
            var offset = centre - head.position;
            float reach = Vector3.Dot(offset, forward);
            float pitch = Vector3.Angle(head.forward, Vector3.up) - 90f;
            float drop = uprightHeight - head.position.y;
            float tilt = pitch - uprightPitch;
            float distance = Vector3.Distance(left, right);
            bool together = distance <= .32f && Mathf.Abs(left.y-right.y) <= .22f;
            // A clear body bow can count even when the joined hands remain at chest height.
            bool bowing = drop >= .045f && (tilt >= 8f || palmHeight-centre.y >= .035f);
            bool matches = step switch
            {
                Step.JoinPalms when assisted => together && leftAligned && rightAligned,
                Step.JoinPalms => together &&
                    reach >= .05f && reach <= .75f && -offset.y >= .03f && -offset.y <= .65f &&
                    Mathf.Abs(Vector3.Dot(offset,head.right)) <= .40f,
                Step.Bow => together && bowing,
                _ => together && drop <= .035f && Mathf.Abs(tilt) <= 20f
            };
            if (guiding && step != Step.JoinPalms) ShowAlignment(matches, matches);
            // A moment of controller jitter pauses confirmation instead of erasing it.
            // Separating the hands or losing tracking still resets it immediately.
            float sampleTime = Mathf.Clamp(dt,0,.05f);
            if(matches) {poseHeld+=sampleTime;poseMissed=0;}
            else {poseMissed+=sampleTime;if(!together || poseMissed>.10f)poseHeld=0;}
            holdBar.Set(poseHeld / HoldSeconds);
            if (matches) Status(step == Step.JoinPalms ? "Palms aligned. Hold still." : "Hold this pose.");
            else if (assisted && leftAligned != rightAligned)
                Status(leftAligned ? "Left aligned. Match the right." : "Right aligned. Match the left.");
            else if (assisted) Status(leftAligned && rightAligned ? "Bring the hands a little closer together." : "Move your hands into the glowing guides.");
            else if (!guiding && step == Step.JoinPalms) Status("Squeeze both triggers for guidance.");
            else Status(together ? (step == Step.Bow ? "Lower your head and hands." : "Return to your starting height.") : "Bring your hands together.");
            if (!matches || poseHeld < HoldSeconds) return;

            if (step == Step.JoinPalms)
            {
                // Use this bow's neutral pose, including when seated or using device-relative tracking.
                uprightHeight = head.position.y;
                uprightPitch = pitch;
                palmHeight = centre.y;
                if (handVisuals)
                {
                    handVisuals.PulsePrayerHand(true,.38f,.095f);
                    handVisuals.PulsePrayerHand(false,.38f,.095f);
                }
                SetStep(Step.Bow);
            }
            else if (step == Step.Bow) SetStep(Step.Rise);
            else
            {
                CompletedBows++;
                if (CompletedBows == 3) End(true, true);
                else SetStep(Step.JoinPalms);
            }
        }

        void Status(string status)
        {
            if (lastStatus == status) return;
            lastStatus = status;
            caption.text = $"{CurrentStage} · {instruction}  {CurrentBow} / 3\n{status}   |   B / Esc: leave";
        }

        void HideGuide()
        {
            if (!guiding) return;
            guiding = false;
            guideAnchored = false;
            ShowAlignment(false,false);
            if (palmGuide) palmGuide.SetActive(false);
            if (handVisuals) handVisuals.GuidePrayerPalms(false);
        }

        // Create the hidden meshes while the prompt is visible, before the first squeeze.
        internal bool PrepareGuide()
        {
            if (palmGuide) return leftGuide && rightGuide;
            if (!handVisuals || !handVisuals.PrayerController(true) || !handVisuals.PrayerController(false)) return false;
            var shader = Resources.Load<Shader>("ArenaCombat/PrayerGhost");
            if (!shader) return false;
            palmGuide = new GameObject("Prayer demonstration hands");
            palmGuide.SetActive(false);
            palmGuide.transform.SetParent(module.origin.CameraFloorOffsetObject.transform, false);
            guideMaterial = new Material(shader);
            guideFeedback = new MaterialPropertyBlock();
            (leftGuide,rightGuide) = handVisuals.CreatePrayerHands(palmGuide.transform,guideMaterial);
            if (!leftGuide || !rightGuide) return false;
            leftGuideRenderers = leftGuide.GetComponentsInChildren<Renderer>(true);
            rightGuideRenderers = rightGuide.GetComponentsInChildren<Renderer>(true);
            return true;
        }

        void ShowGuide(Vector3 head, Vector3 direction, float dt)
        {
            if(!guideAnchored)
            {
                var horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                if (horizontal.sqrMagnitude > .05f) guideForward = horizontal.normalized;
                guideAnchor = head + guideForward*.36f - Vector3.up*.23f;
                guideAnchored = true;
            }
            var rotation = Quaternion.LookRotation(guideForward, Vector3.up);
            float lean = step == Step.Bow ? 18f : 0f;
            // The first frame is immediately visible. Only the demonstration moves between poses.
            float blend = palmGuide.activeSelf ? 1f - Mathf.Exp(-14f * dt) : 1f;
            var root = palmGuide.transform;
            root.SetLocalPositionAndRotation(
                Vector3.Lerp(root.localPosition, guideAnchor - Vector3.up*(step == Step.Bow ? .09f : 0), blend),
                Quaternion.Slerp(root.localRotation, rotation * Quaternion.Euler(lean, 0, 0), blend));
            if (!palmGuide.activeSelf)
            {
                palmGuide.SetActive(true);
                handVisuals.GuidePrayerPalms(true);
            }
        }

        void SetStep(Step next)
        {
            step = next;
            poseHeld = poseMissed = 0;
            holdBar.Set(0);
            if (next == Step.JoinPalms) guideAnchored = false;
            if (next != Step.Bow) ShowAlignment(false,false);
            lastStatus = null;
            int bow = CompletedBows * 2;
            switch (step)
            {
                case Step.JoinPalms:
                    CurrentStage = "合十";
                    instruction = "Join your palms at chest height.";
                    break;
                case Step.Bow:
                    CurrentStage = "鞠躬";
                    instruction = "Bow gently from the waist.";
                    break;
                default:
                    CurrentStage = "起身";
                    instruction = "Rise with your palms together.";
                    break;
            }
            Show(Chants[bow + (step == Step.JoinPalms ? 0 : 1)], bow < 2 ? Invocation : HeartSutra);
            Status(step == Step.JoinPalms && !guiding ? "Squeeze both triggers for guidance." : "Move at your own pace.");
        }

        void LateUpdate()
        {
            if (panel && panel.activeSelf) PlaceThought();
        }

        public void Cancel()
        {
            if (IsActive) End(false, false);
            else if (panel && CurrentStage == "Ready") panel.SetActive(false);
        }

        void End(bool completed, bool showFeedback)
        {
            HideGuide();
            IsActive = false;
            holdBar?.Set(0);
            if(!panel) return; // The camera UI may be destroyed before the zone is disabled.
            if (completed)
            {
                if (awardScheduledPrayer) module.ChineseScore.Prayer(ritualMinute);
                CompletedRituals++;
                Show(Chants[0], "心中默念");
            }
            else Show(("静心片刻，再继续修习。", "You can begin again when you are ready."), "心中默念");

            CurrentStage = completed ? "礼拜完成" : "礼拜停止";
            caption.text = completed ? completionHint : "Practice ended";
            thoughtUntil = showFeedback ? Time.time + 4f : 0f;
            panel.SetActive(showFeedback);
        }

        public void ShowStrikeThought(int strike)
        {
            if(IsActive||!module||!module.ChineseTasksActive)return;int index=((strike-1)/3)%Chants.Length;
            CurrentStage="诵念";Show(Chants[index],index<2?Invocation:HeartSutra);caption.text="诵念 · 木鱼   |   Chanting with the wooden fish";thoughtUntil=Time.time+2.5f;panel.SetActive(true);
        }
        void Show((string Chinese, string English) chant, string source)
        {
            thought.text=$"<size=14>{source}</size>\n{chant.Chinese}";
            englishNote.text=chant.English;
        }
        void PlaceThought()
        {
            if(!panel||!module||!module.origin.Camera)return;
            float height=module.origin.Camera.transform.position.y-(prayerPoint.position.y-.02f);
            float depth=Mathf.Clamp(height*.55f,.18f,.85f);float scale=depth/.85f;
            panel.transform.localPosition=new Vector3(0,.17f*scale,depth);panel.transform.localScale=Vector3.one*(.00105f*scale);
        }
        void BuildThoughtPanel(TMP_FontAsset font)
        {
            panel=new GameObject("Buddhist inner voice",typeof(RectTransform),typeof(Canvas));var r=(RectTransform)panel.transform;r.SetParent(module.origin.Camera.transform,false);r.localPosition=new Vector3(0,.17f,.85f);r.localScale=Vector3.one*.00105f;r.sizeDelta=new Vector2(600,206);
            var canvas=panel.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=module.origin.Camera;canvas.sortingOrder=450;
            var background=new GameObject("Inner voice background",typeof(RectTransform),typeof(Image));background.transform.SetParent(r,false);var br=(RectTransform)background.transform;br.sizeDelta=r.sizeDelta;var image=background.GetComponent<Image>();image.color=new Color(.02f,.035f,.025f,.85f);image.raycastTarget=false;
            backMaterial=new Material(Shader.Find("UI/Default"));backMaterial.SetInt("unity_GUIZTestMode",(int)UnityEngine.Rendering.CompareFunction.Always);image.material=backMaterial;
            if(font){textMaterial=new Material(font.material);textMaterial.SetFloat("_ZTestMode",(float)UnityEngine.Rendering.CompareFunction.Always);}
            holdBar = new PrayerHoldBar(r, -99, 540);
            thought=Text(r,"Inner Buddhist thought",new Vector2(0,54),new Vector2(570,78),25,font);
            englishNote=Text(r,"English chant explanation",new Vector2(0,-16),new Vector2(550,56),18,font);
            englishNote.color=new Color(.96f,.94f,.85f);
            caption=Text(r,"Ritual stage",new Vector2(0,-73),new Vector2(578,52),19,font);caption.color=new Color(.96f,.94f,.83f);panel.SetActive(false);
        }
        TMP_Text Text(Transform parent,string name,Vector2 pos,Vector2 size,float sizePoints,TMP_FontAsset font){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchoredPosition=pos;r.sizeDelta=size;var t=go.GetComponent<TextMeshProUGUI>();if(font)t.font=font;if(textMaterial)t.fontSharedMaterial=textMaterial;t.text="";t.fontSize=sizePoints;t.color=new Color(1,.86f,.55f);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
        void OnDisable(){Cancel();if(panel)panel.SetActive(false);}
        void OnDestroy(){Cancel();if(palmGuide)Destroy(palmGuide);if(guideMaterial)Destroy(guideMaterial);if(panel)Destroy(panel);if(textMaterial)Destroy(textMaterial);if(backMaterial)Destroy(backMaterial);}

    }
}
