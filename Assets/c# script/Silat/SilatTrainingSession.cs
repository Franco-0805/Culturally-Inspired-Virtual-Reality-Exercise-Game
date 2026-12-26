using UnityEngine;
using System;
using FYP2.LocalData;
using Newtonsoft.Json.Linq;
using Unity.XR.CoreUtils;

namespace Silat
{
    // The authored routine is independent from the original warm-up clip.
    [DefaultExecutionOrder(1300)]
    public sealed class SilatTrainingSession : MonoBehaviour
    {
        public enum Stage { Unavailable, Ready, Demonstration, Countdown, Calibrating, Following, Complete }
        public SilatActivation station;
        public SilatTrainingRoutine routine;
        public SilatTrainingRoutine[] practiceRoutines;
        [Min(.03f)] public float contactRadius=.11f;
        int practiceIndex;
        SilatTrainingRoutine ActiveRoutine => CurrentStage==Stage.Following && practiceRoutines!=null && practiceRoutines.Length>0 ? practiceRoutines[Mathf.Clamp(practiceIndex,0,practiceRoutines.Length-1)] : routine;
        public float PracticeDuration
        {
            get {float total=0;if(practiceRoutines!=null)foreach(var part in practiceRoutines)if(part&&part.animation)total+=part.animation.length/Mathf.Max(.1f,part.playbackSpeed);return total>0?total:routine.animation.length/Mathf.Max(.1f,routine.playbackSpeed);}
        }
        public Stage CurrentStage { get; private set; }
        public bool IsRunning => CurrentStage == Stage.Demonstration || CurrentStage == Stage.Countdown || CurrentStage == Stage.Calibrating || CurrentStage == Stage.Following;
        public bool Available => routine && routine.animation && station && station.coach;
        float countdown;
        string progressText, demonstrationTitle, demonstrationInstruction;
        int progressPercent;
        float playerHeight=1.65f, armScale=1f, heightScale=1f, coachArmLength=.65f;
        float heightSum,spanSum; int heightSamples,spanSamples;
        bool measuredSpan;
        float accuracySeconds,syncSeconds,scoredSeconds;
        Vector3 filteredCoachLeft,filteredCoachRight,filteredPlayerLeft,filteredPlayerRight;
        public float LastAccuracy { get; private set; }
        public float LastSynchronization { get; private set; }
        public float LastCoverage { get; private set; }
        public bool MeasuredArmSpan => measuredSpan;
        bool focused = true;
        bool sampledBareHands, scoredBareHands, scoredControllers;
        Vector3 anchor;
        Quaternion facing;
        Transform coachHead, coachLeft, coachRight;
        SilatCoachHand coachLeftHand, coachRightHand;
        SilatGuidanceHand leftGuide, rightGuide;
        SilatOffscreenHandCue leftEdgeCue, rightEdgeCue;
        Vector3 previousTargetLeft, previousTargetRight, previousPlayerLeft, previousPlayerRight;
        float previousSampleTime;
        float accuracyTotal, syncTotal;
        int accuracySamples;
        SilatResultsPanel resultsPanel;
        string historySessionId, historyProfileId;
        public bool SuppressScoreHistory { get; set; }

        public void SetFocus(bool value)
        {
            focused = value;
            if (!value)
            {
                previousSampleTime = 0;
                HideTargets();
            }
        }
        public void ResetTraining()
        {
            CurrentStage = Stage.Unavailable;
            HideTargets();
        }
        public void Prepare()
        {
            if (!Available) return;
            CurrentStage = Stage.Ready;
            station.buttonLabel.text = "START TRAINING";
            station.instruction.text = station.UsesBareHands
                ? "Warm-up complete. Look at a training button and pinch to select it."
                : $"Warm-up complete. Watch {routine.displayName}, then mirror your coach.";
        }
        public bool TryBegin()
        {
            if (!Available || (CurrentStage != Stage.Ready && CurrentStage != Stage.Complete)) return false;
            if(station.practiceArea&&!station.practiceArea.Contains(station.head.position)){station.practiceArea.ShowPrompt();return false;}
            historySessionId = Guid.NewGuid().ToString("N");
            historyProfileId = null;
            if (!SuppressScoreHistory)
            {
                try { historyProfileId = LocalGameDatabase.ActiveProfile.id; }
                catch (Exception ex) { Debug.LogWarning("Silat player profile could not be loaded: " + ex.GetType().Name); }
            }
            playerHeight=1.65f;armScale=heightScale=1;
            SetPracticeFrame();
            station.coach.StopForTransition();
            var animator = station.coach.GetComponent<Animator>();
            coachHead = animator.GetBoneTransform(HumanBodyBones.Head);
            coachLeft = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            coachRight = animator.GetBoneTransform(HumanBodyBones.RightHand);
            coachLeftHand = new SilatCoachHand(animator, true);
            coachRightHand = new SilatCoachHand(animator, false);
            SetUpGuidanceHands();
            practiceIndex=0;
            previousSampleTime = 0;
            accuracySeconds=syncSeconds=scoredSeconds=0;
            heightSum=spanSum=0;heightSamples=spanSamples=0;measuredSpan=false;
            LastAccuracy=LastSynchronization=LastCoverage=0;
            coachArmLength=(Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position,animator.GetBoneTransform(HumanBodyBones.LeftLowerArm).position)+Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.LeftLowerArm).position,coachLeft.position)+Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position,animator.GetBoneTransform(HumanBodyBones.RightLowerArm).position)+Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.RightLowerArm).position,coachRight.position))*.5f;
            accuracyTotal = syncTotal = 0;
            accuracySamples = 0;
            scoredBareHands = scoredControllers = false;
            sampledBareHands = station.UsesBareHands;
            resultsPanel = station.GetComponentInChildren<SilatResultsPanel>(true);
            station.startButton.gameObject.SetActive(false);
            HideTargets();
            CurrentStage = Stage.Demonstration;
            if (resultsPanel) resultsPanel.Hide();
            PlayRoutine();
            return true;
        }
        void PlayRoutine()
        {
            // A new segment can reuse the same clip with a different sequence number.
            progressText = null;
            progressPercent = -1;
            station.coach.PlayRoutine(ActiveRoutine);
            station.coach.Paused = !focused;
        }

        void ShowProgressLabel(float progress, string trackingWarning)
        {
            // Write only the final visible string, even during a tracking dropout.
            if (trackingWarning == null)
            {
                if (CurrentStage == Stage.Following && practiceRoutines != null && practiceRoutines.Length > 0)
                {
                    if (progressText == null)
                        progressText = $"FOLLOW ALONG  /  {practiceIndex+1} OF {practiceRoutines.Length}  /  {ActiveRoutine.displayName}";
                }
                else
                {
                    int percent = Mathf.FloorToInt(progress * 100f + .5f);
                    if (percent != progressPercent || progressText == null)
                    {
                        progressPercent = percent;
                        progressText = $"{(CurrentStage == Stage.Demonstration ? "DEMONSTRATION" : "FOLLOW ALONG")}  /  {percent}%";
                    }
                }
            }
            string text = trackingWarning ?? progressText;
            if (station.progressLabel.text != text) station.progressLabel.text = text;
        }
        void Update()
        {
            if (!focused || !Available || !IsRunning) return;
            if(station.practiceArea&&station.practiceArea.IsPaused){previousSampleTime=0;HideTargets();station.practiceArea.ShowPrompt();return;}
            if(CurrentStage==Stage.Calibrating)
            {
                countdown-=Time.deltaTime;
                CollectCalibration();
                station.title.text="CALIBRATE  /  "+Mathf.Max(1,Mathf.CeilToInt(countdown));
                station.instruction.text="Stand upright. Extend both arms sideways at shoulder height.";
                station.progressLabel.text="HEIGHT AND ARM SPAN";
                station.progressFill.rectTransform.anchorMax=new Vector2(1f-Mathf.Clamp01(countdown/4f),1);
                if(countdown>0)return;
                FinishCalibration();
                CurrentStage=Stage.Countdown;countdown=3;
                station.instruction.text=measuredSpan?"Calibration complete. Lower your arms and prepare.":"Arm span not measured; using estimated proportions. Lower your arms and prepare.";
                return;
            }
            if (CurrentStage == Stage.Countdown)
            {
                countdown -= Time.deltaTime;
                station.title.text = Mathf.Max(1, Mathf.CeilToInt(countdown)).ToString();
                if (countdown > 0) return;
                CurrentStage = Stage.Following;
                station.leftTarget.ResetBurst();
                station.rightTarget.ResetBurst();
                SetPracticeFrame();
                previousSampleTime=0;
                PlayRoutine();
            }
            var cue = ActiveRoutine.At(station.coach.ClipTime);
            float progress = station.coach.Progress;
            station.progressFill.rectTransform.anchorMax = new Vector2(progress, 1);
            if (CurrentStage == Stage.Demonstration)
            {
                if (demonstrationInstruction == null || demonstrationTitle != cue.title)
                {
                    demonstrationTitle = cue.title;
                    demonstrationInstruction = cue.title + "  /  Watch first. Your turn follows.";
                }
                station.title.text = "WATCH YOUR COACH";
                station.instruction.text = demonstrationInstruction;
                ShowProgressLabel(progress, null);
            }
            else
            {
                station.title.text = cue.title;
                station.instruction.text = cue.instruction;
            }
            if (!station.coach.HasFinished) return;
            if (CurrentStage == Stage.Demonstration)
            {
                CurrentStage = Stage.Calibrating;
                station.coach.PlayCalibrationIdle(coachHead);
                countdown = 4;
                station.title.text = "CALIBRATE";
                station.instruction.text = "Your turn. Mirror your coach at a comfortable pace.";
                station.progressLabel.text = "TRAINING STARTS IN";
                station.progressFill.rectTransform.anchorMax = new Vector2(0, 1);
                return;
            }
            if(CurrentStage==Stage.Following && practiceRoutines!=null && practiceIndex+1<practiceRoutines.Length)
            {
                practiceIndex++;previousSampleTime=0;HideTargets();PlayRoutine();return;
            }
            CurrentStage = Stage.Complete;
            HideTargets();
            float coverage=scoredSeconds>0?Mathf.Clamp01(accuracySeconds/scoredSeconds):0;
            float accuracy=accuracySeconds>0?accuracyTotal/accuracySeconds:0;
            float synchronization=syncSeconds>0?syncTotal/syncSeconds:0;
            float total=syncSeconds>0?accuracy*.65f+synchronization*.35f:accuracy;
            LastAccuracy=accuracy;LastSynchronization=synchronization;LastCoverage=coverage;
            bool usable=coverage>=.6f&&accuracySeconds>=1f;
            bool saveFailed = usable && !SuppressScoreHistory && !SaveScore(total, accuracy, syncSeconds > 0 ? (float?)synchronization : null, coverage);
            string scoreScope = scoredBareHands ? (scoredControllers
                ? "Mixed input. Shape scored in bare-hand mode."
                : "Hand shape and position.") : "Controller-position estimate.";
            if (resultsPanel)
                resultsPanel.Show(total, accuracy, synchronization, usable?accuracySamples:0, coverage,
                    syncSeconds>0, measuredSpan, saveFailed, scoreScope);
            else
            {
                station.title.text = "SESSION COMPLETE";
                station.instruction.text = usable ? $"Score {total:0} / 100   Accuracy {accuracy:0}%   Sync {(syncSeconds>0?synchronization.ToString("0")+"%":"N/A")}\n{scoreScope} Tracking coverage {coverage:P0}." : "Insufficient tracking data for a reliable score. Please try again.";
                station.progressLabel.text = "ROUTINE FINISHED  /  100%";
                station.buttonLabel.text = "PRACTISE AGAIN";
                station.startButton.gameObject.SetActive(true);
            }
        }
        bool SaveScore(float total, float accuracy, float? synchronization, float coverage)
        {
            if (string.IsNullOrEmpty(historyProfileId)) return false;
            string routineName = routine.displayName;
            if (practiceRoutines != null)
                foreach (var part in practiceRoutines)
                    if (part && part != routine)
                    {
                        routineName = "Formal Training";
                        break;
                    }

            int parts = practiceRoutines != null && practiceRoutines.Length > 0 ? practiceRoutines.Length : 1;
            try
            {
                var details = new JObject
                {
                    ["routine"] = routineName,
                    ["accuracy"] = accuracy,
                    ["coverage"] = coverage
                };
                if (synchronization.HasValue) details["synchronization"] = synchronization.Value;
                LocalGameDatabase.Save(new GameRecord
                {
                    sessionId = historySessionId,
                    profileId = historyProfileId,
                    gameId = SilatScoreHistory.GameId,
                    culture = "Malay",
                    score = Mathf.RoundToInt(total),
                    durationSeconds = PracticeDuration,
                    completionRate = 1,
                    completedStages = parts,
                    totalStages = parts,
                    details = details
                });
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Silat score could not be saved: " + ex.GetType().Name);
                return false;
            }
        }
        void LateUpdate()
        {
            if (CurrentStage != Stage.Following || !focused || !coachHead || !coachLeft || !coachRight) return;
            if(station.practiceArea&&station.practiceArea.IsPaused){previousSampleTime=0;HideTargets();return;}
            // Face-to-face mirror: coach's right hand guides the player's left.
            bool bareHands = station.UsesBareHands;
            if (sampledBareHands != bareHands)
            {
                sampledBareHands = bareHands;
                previousSampleTime = 0;
                HideTargets();
            }
            bool headTracked = HeadTracked();
            SilatHandSample left = station.BareHand(true), right = station.BareHand(false);
            // Give each hand its own correction, while only scoring complete pairs.
            bool leftTracked = headTracked && station.HandTracked(true) && (!bareHands || left.HasFingers);
            bool rightTracked = headTracked && station.HandTracked(false) && (!bareHands || right.HasFingers);
            bool canScore = leftTracked && rightTracked;
            bool leftMatch = Place(station.leftTarget, coachRightHand,
                station.LeftHandPosition, left, bareHands, leftTracked, leftGuide != null);
            bool rightMatch = Place(station.rightTarget, coachLeftHand,
                station.RightHandPosition, right, bareHands, rightTracked, rightGuide != null);
            ShowGuidanceHands(leftTracked, rightTracked);
            string warning = canScore ? null : !headTracked ? "TRACKING LOST  /  Headset" :
                leftTracked ? "NO SCORE  /  Show your right hand" :
                rightTracked ? "NO SCORE  /  Show your left hand" :
                bareHands ? "NO SCORE  /  Show both hands and fingers" : "NO SCORE  /  Bring both hands into view";
            ShowProgressLabel(station.coach.Progress, warning);
            SamplePerformance(canScore, bareHands, leftMatch, rightMatch);
        }

        void SetUpGuidanceHands()
        {
            if (leftGuide != null || rightGuide != null) return;
            var shader = Resources.Load<Shader>("SilatGuidanceHand");
            foreach (var skin in station.coach.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skin.name != "Coach_Skin") continue;
                leftGuide = SilatGuidanceHand.Create(skin, shader, true);
                rightGuide = SilatGuidanceHand.Create(skin, shader, false);
                var camera = station.head.GetComponent<Camera>();
                if (camera && leftGuide != null)
                    leftEdgeCue = new SilatOffscreenHandCue(camera, station.leftTarget.color, "Left hand edge cue", playerLeft: true);
                if (camera && rightGuide != null)
                    rightEdgeCue = new SilatOffscreenHandCue(camera, station.rightTarget.color, "Right hand edge cue");
                break;
            }
        }

        void ShowGuidanceHands(bool leftTracked, bool rightTracked)
        {
            if (leftGuide == null && rightGuide == null) return;
            station.HideControllerCursors(true);
            var coach = station.coach.transform;
            var coachFrame = Matrix4x4.TRS(coach.position, coach.rotation, Vector3.one);
            var practiceFrame = Matrix4x4.TRS(anchor, facing, new Vector3(-armScale, heightScale, armScale));
            Matrix4x4 mirror = practiceFrame * coachFrame.inverse;
            Matrix4x4 normal = mirror.inverse.transpose;
            leftGuide?.Show(mirror, normal, station.leftTarget.transform.position, station.leftTarget.GuidanceTint(leftTracked));
            rightGuide?.Show(mirror, normal, station.rightTarget.transform.position, station.rightTarget.GuidanceTint(rightTracked));
            leftEdgeCue?.Update(station.leftTarget.transform.position);
            rightEdgeCue?.Update(station.rightTarget.transform.position);
        }
        bool HeadTracked()
        {
            if(station.DesktopPreview)return true;
            var headDevice=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head);
            bool headTracked=headDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool value)&&value;
            var inputHead=UnityEngine.InputSystem.InputSystem.GetDevice<UnityEngine.InputSystem.XR.XRHMD>();
            headTracked=headTracked||(inputHead!=null&&inputHead.isTracked.isPressed);
            return headTracked;
        }
        void CollectCalibration()
        {
            if(!HeadTracked() || !station.HandTracked(true) || !station.HandTracked(false))return;
            var origin=station.head.GetComponentInParent<XROrigin>();
            if(origin){float h=station.head.position.y-origin.transform.position.y;if(h>=1.05f&&h<=2.2f){heightSum+=h;heightSamples++;}}
            bool bareHands = station.UsesBareHands;
            Vector3 l=Quaternion.Inverse(facing)*((bareHands ? station.LeftHandPosition : station.leftController.transform.position)-station.head.position);
            Vector3 r=Quaternion.Inverse(facing)*((bareHands ? station.RightHandPosition : station.rightController.transform.position)-station.head.position);
            float span=Vector3.Distance(l,r);
            // Accept extended arms, not the normal forward controller resting pose.
            if(l.x<-.4f&&r.x>.4f&&Mathf.Abs(l.z-r.z)<.25f&&Mathf.Abs(l.z)<.35f&&Mathf.Abs(r.z)<.35f&&Mathf.Abs(l.y-r.y)<.15f
                &&l.y>-.65f&&l.y<-.1f&&r.y>-.65f&&r.y<-.1f&&span>=.9f&&span<=2.2f)
            {spanSum+=span;spanSamples++;}
        }
        void FinishCalibration()
        {
            if(heightSamples>=10)playerHeight=heightSum/heightSamples;
            measuredSpan=spanSamples>=10;
            float shoulderWidth=playerHeight*.23f;
            float arm=measuredSpan?(spanSum/spanSamples-shoulderWidth)*.5f:playerHeight*.36f;
            armScale=Mathf.Clamp(arm/Mathf.Max(.3f,coachArmLength),.65f,1.35f);
            // Eye-height ratio aligns hand heights without requiring full-body trackers.
            var origin=station.coach.transform;
            float coachEyeHeight=Mathf.Abs(coachHead.position.y-origin.position.y);
            heightScale=Mathf.Clamp(playerHeight/Mathf.Max(1f,coachEyeHeight),.7f,1.3f);
        }
        void SetPracticeFrame()
        {
            if (station.practiceArea)
            {
                anchor = station.practiceArea.transform.position;
                facing = station.practiceArea.Facing;
                return;
            }
            anchor = station.head.position - Vector3.up * playerHeight;
            facing = Quaternion.Euler(0, station.head.eulerAngles.y, 0);
        }

        void SamplePerformance(bool tracked, bool bareHands, bool leftMatch, bool rightMatch)
        {
            Vector2 window=ActiveRoutine.ScoringWindow;
            float clipTime=station.coach.ClipTime;
            if(clipTime<window.x||clipTime>=window.y){previousSampleTime=0;return;}
            float frameDt=Time.deltaTime;
            if(frameDt<=0)return;
            scoredSeconds+=frameDt;
            if(!tracked){previousSampleTime=0;return;}
            Vector3 targetL=station.leftTarget.transform.position,targetR=station.rightTarget.transform.position;
            Vector3 playerL=station.LeftHandPosition,playerR=station.RightHandPosition;
            // Fixed practice frame: head turns and leaning cannot move the guides
            // or manufacture target velocity.
            Quaternion inverseView=Quaternion.Inverse(facing);
            Vector3 viewOrigin=anchor;
            targetL=inverseView*(targetL-viewOrigin);targetR=inverseView*(targetR-viewOrigin);
            playerL=inverseView*(playerL-viewOrigin);playerR=inverseView*(playerR-viewOrigin);
            float now=Time.time,dt=now-previousSampleTime;
            if(previousSampleTime<=0||dt>.15f)
            {
                filteredCoachLeft=previousTargetLeft=targetL;filteredCoachRight=previousTargetRight=targetR;
                filteredPlayerLeft=previousPlayerLeft=playerL;filteredPlayerRight=previousPlayerRight=playerR;
                previousSampleTime=now;return;
            }
            if(dt<1f/30f)return;
            previousSampleTime=now;
            float smooth=1f-Mathf.Exp(-dt/.05f);
            filteredCoachLeft=Vector3.Lerp(filteredCoachLeft,targetL,smooth);filteredCoachRight=Vector3.Lerp(filteredCoachRight,targetR,smooth);
            filteredPlayerLeft=Vector3.Lerp(filteredPlayerLeft,playerL,smooth);filteredPlayerRight=Vector3.Lerp(filteredPlayerRight,playerR,smooth);
            if (bareHands) scoredBareHands = true;
            else scoredControllers = true;

            float leftAccuracy = ScoreHandPosition(Vector3.Distance(filteredPlayerLeft,filteredCoachLeft), leftMatch);
            float rightAccuracy = ScoreHandPosition(Vector3.Distance(filteredPlayerRight,filteredCoachRight), rightMatch);
            float accuracy = (leftAccuracy + rightAccuracy) * 50f;
            accuracyTotal+=accuracy*dt;accuracySeconds+=dt;accuracySamples++;
            float sum=0;int moving=0;
            if(SilatPerformanceMath.VelocityScore((filteredCoachLeft-previousTargetLeft)/dt,(filteredPlayerLeft-previousPlayerLeft)/dt,out float left)){sum+=MatchedCredit(left,leftMatch);moving++;}
            if(SilatPerformanceMath.VelocityScore((filteredCoachRight-previousTargetRight)/dt,(filteredPlayerRight-previousPlayerRight)/dt,out float right)){sum+=MatchedCredit(right,rightMatch);moving++;}
            if(moving>0){syncTotal+=sum/moving*100f*dt;syncSeconds+=dt;}
            previousTargetLeft=filteredCoachLeft;previousTargetRight=filteredCoachRight;
            previousPlayerLeft=filteredPlayerLeft;previousPlayerRight=filteredPlayerRight;
        }
        static float ScoreHandPosition(float distance, bool match) => MatchedCredit(SilatPerformanceMath.PositionScore(distance), match);
        static float MatchedCredit(float score, bool match) => match ? score : 0f;

        public Vector3 GetGuidePosition(bool left) => GuidePosition(left ? coachRightHand : coachLeftHand);
        Vector3 GuidePosition(SilatCoachHand hand)
        {
            // Keep the palm's full trajectory, including the coach's weight shifts and turns.
            // The two floor frames stay fixed while their occupants move.
            var coachFrame = station.coach.transform;
            Vector3 offset = coachFrame.InverseTransformDirection(hand.PalmPosition - coachFrame.position);
            return anchor + facing * SilatPerformanceMath.MirrorHandOffset(offset, armScale, heightScale);
        }
        bool Place(SilatReticleGraphic target, SilatCoachHand hand, Vector3 playerPosition,
            SilatHandSample sample, bool bareHands, bool tracked, bool showGuide)
        {
            Vector3 position = GuidePosition(hand);
            SilatHandShape expected = hand.ReadShape();
            Vector3 fromEye = position - station.head.position;
            Quaternion faceCamera = fromEye.sqrMagnitude > .0001f
                ? Quaternion.LookRotation(fromEye, facing * Vector3.up) : facing;
            target.transform.SetPositionAndRotation(position, faceCamera);
            target.gameObject.SetActive(true);
            target.SetGuidanceMeshVisible(showGuide);
            target.SetHandCue(expected);
            if (!bareHands)
            {
                target.CheckContact(playerPosition, tracked, contactRadius);
                return true; // Controller scores retain the existing continuous position and timing.
            }
            bool inRange = (playerPosition - position).sqrMagnitude <= contactRadius * contactRadius;
            bool matches = tracked && SilatHandPose.Matches(sample, expected, position, contactRadius);
            target.SetBareHandFeedback(tracked, inRange, matches);
            return matches;
        }
        void HideTargets()
        {
            leftGuide?.Hide();
            rightGuide?.Hide();
            leftEdgeCue?.Hide();
            rightEdgeCue?.Hide();
            if (!station) return;
            station.HideControllerCursors(false);
            if (station.leftTarget) station.leftTarget.gameObject.SetActive(false);
            if (station.rightTarget) station.rightTarget.gameObject.SetActive(false);
        }
        void OnDisable() { ResetTraining(); }
        void OnDestroy()
        {
            leftGuide?.Dispose();
            rightGuide?.Dispose();
            leftEdgeCue?.Dispose();
            rightEdgeCue?.Dispose();
        }
    }
}
