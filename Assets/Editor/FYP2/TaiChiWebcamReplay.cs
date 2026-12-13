#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using FYP2.Shared;
using FYP2.TaiChi;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FYP2.Editor
{
    // Injects only at the pose-source boundary. The button, practice update, HUD and avatar
    // all run normally. No physical camera is opened during this regression.
    static class TaiChiWebcamReplay
    {
        const string Output = "Documentation/FYP2/TaiChi/Webcam";
        sealed class Input : ITaiChiPoseSource
        {
            public Vector3 left;
            public bool occluded, disposed, empty = true, cropLeftFoot, stalled, hideVideo;
            public int rotation;
            public bool flipped;
            public TaiChiCameraPose photograph;
            double next;
            public string Failure => null;
            public string ModelId => "mediapipe_pose_replay_v2";
            public bool TryGetPreview(out Texture texture, out int angle, out bool verticallyMirrored)
            {
                texture = referenceTexture ? referenceTexture : Texture2D.whiteTexture;
                angle = rotation; verticallyMirrored = flipped;
                return !hideVideo && !disposed;
            }
            public TaiChiCameraPose Poll(double now)
            {
                if (stalled || now < next) return null;
                next = now + 1.0 / 15;
                if (empty) return new TaiChiCameraPose { CapturedAt=now, Aspect=1 };
                if (photograph != null) { photograph.CapturedAt = now; return photograph; }
                var frame = TaiChiWebcamVerification.Frame(now,left,Vector3.zero,occluded,false);
                if (cropLeftFoot) { frame.Image[29].y = .995f; frame.Confidence[31] = .15f; }
                return frame;
            }
            public void Dispose() => disposed = true;
        }
        static JArray checks;
        static JObject metrics;
        static Texture2D referenceTexture;
        static TaiChiCameraPose referencePose;
        static void LoadReference()
        {
            const string path = "Library/FYP2/PoseResearch/pose.jpg";
            if (!File.Exists(path)) return;
            referenceTexture = new Texture2D(2,2,TextureFormat.RGB24,false);
            if (!referenceTexture.LoadImage(File.ReadAllBytes(path))) throw new InvalidDataException(path);
            var pixels = referenceTexture.GetPixels32();
            var rgb = new byte[pixels.Length*3];
            TaiChiWebcam.ToUprightRgb(pixels,referenceTexture.width,referenceTexture.height,0,false,rgb);
            using (var detector = new TaiChiPoseDetector(TaiChiWebcam.ResolveModelPath(out _)))
                referencePose = detector.Detect(rgb,referenceTexture.width,referenceTexture.height,1);
        }
        static void Check(bool ok,string description)
        {
            checks.Add(new JObject { ["case"]=description, ["pass"]=ok });
            if (!ok) throw new InvalidOperationException(description);
        }
        public static void Prepare() {checks=new JArray();metrics=new JObject();}
        public static void Finish(string error)
        {
            if (referenceTexture) UnityEngine.Object.Destroy(referenceTexture);
            referenceTexture = null; referencePose = null;
            var report=new JObject {
                ["testedAtUtc"]=DateTime.UtcNow.ToString("o"), ["input"]="Editor play-mode pose replay; no physical headset or webcam",
                ["checks"]=checks, ["measurements"]=metrics, ["result"]=string.IsNullOrEmpty(error)?"passed":"failed", ["error"]=error };
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output,"playmode-replay.json"),report.ToString());
        }
        static IEnumerator WaitUntil(Func<bool> condition,double seconds,string reason)
        {
            double end=Time.realtimeSinceStartupAsDouble+seconds;
            while(!condition()) { if(Time.realtimeSinceStartupAsDouble>=end)throw new TimeoutException(reason); yield return null; }
        }
        static IEnumerator Settle(float seconds)
        {
            double end=Time.realtimeSinceStartupAsDouble+seconds;
            while(Time.realtimeSinceStartupAsDouble<end)yield return null;
        }
        public static IEnumerator Run(TaiChiPracticeGame g)
        {
            LoadReference();
            Input source=null; int opens=0;
            bool deviceBusy=true;
            g.SetCameraForVerification(()=>{
                if (deviceBusy) throw new InvalidOperationException("Simulated busy webcam");
                opens++;
                return source=new Input();
            });
            SessionLanguage.SetChinese(false);
            g.sessionPanel.SecondaryButton.onClick.Invoke();
            var setup = g.CameraSetupPanel.transform;
            var enable = setup.Find("Enable camera").GetComponent<Button>();
            var confirm = setup.Find("Continue").GetComponent<Button>();
            var controllers = setup.Find("Controllers only").GetComponent<Button>();
            var preview = setup.Find("Camera frame/Live preview").GetComponent<RawImage>();
            var message = setup.Find("Framing instruction").GetComponent<TMP_Text>();
            Check(g.flow.Phase==SessionPhase.Preparing && opens==0 && !confirm.interactable && !preview.enabled &&
                !g.sessionPanel.FullPanel.gameObject.activeInHierarchy && !g.PracticePanel.gameObject.activeInHierarchy,
                "Skip tutorial enters camera setup with the device off and the lesson hidden");
            confirm.onClick.Invoke(); g.flow.BeginPlaying();
            Check(g.flow.Phase==SessionPhase.Preparing && g.flow.DurationSeconds==0,"Blind clicks cannot start the lesson");
            enable.onClick.Invoke(); yield return null;
            Check(message.text.Contains("access") && !confirm.interactable && controllers.interactable,
                "Busy webcam offers retry and an explicit controller-only choice");
            deviceBusy=false; enable.onClick.Invoke();
            var settle=Settle(.95f); while(settle.MoveNext())yield return null;
            Check(preview.enabled && !confirm.interactable && !g.CameraFootwork.Calibrated && g.flow.DurationSeconds==0,
                "A live picture with no person cannot unlock Continue");
            source.empty=false; source.cropLeftFoot=true;
            settle=Settle(.9f); while(settle.MoveNext())yield return null;
            Check(!confirm.interactable && setup.Find("Left leg").GetComponent<TMP_Text>().text.Contains("Waiting") &&
                setup.Find("Right leg").GetComponent<TMP_Text>().text.Contains("In view"),
                "A cropped or uncertain foot blocks Continue and identifies the affected side");
            source.cropLeftFoot=false;
            settle=Settle(.20f);while(settle.MoveNext())yield return null;
            Check(!confirm.interactable,"One brief glimpse of both feet cannot unlock Continue");
            var wait=WaitUntil(()=>confirm.interactable,8,"Stable bilateral setup");
            while(wait.MoveNext())yield return null;
            Check(g.flow.Phase==SessionPhase.Preparing && g.flow.DurationSeconds==0 && g.HeldSeconds==0 &&
                g.CameraFootwork.CameraSeconds==0 && !g.CameraFootwork.Used,"Ready waits for the player without adding time or results");
            source.stalled=true;
            settle=Settle(.70f);while(settle.MoveNext())yield return null;
            confirm.onClick.Invoke();
            Check(!confirm.interactable && g.flow.Phase==SessionPhase.Preparing,"Stale observations relock Continue before it is pressed");
            source.stalled=false; source.hideVideo=true;
            settle=Settle(1.2f);while(settle.MoveNext())yield return null;
            Check(g.CameraFootwork.IsTracked(Time.realtimeSinceStartupAsDouble) && !preview.enabled && !confirm.interactable,
                "A pose without a live preview cannot pass the camera check");
            source.hideVideo=false; source.rotation=90; source.flipped=true;
            settle=Settle(.14f);while(settle.MoveNext())yield return null;
            float scaleRatio = preview.rectTransform.sizeDelta.x / preview.rectTransform.sizeDelta.y;
            Check(Mathf.Abs(Mathf.DeltaAngle(preview.rectTransform.localEulerAngles.z,270))<.1f &&
                preview.uvRect==new Rect(0,0,1,1) && Mathf.Abs(scaleRatio-(float)preview.texture.width/preview.texture.height)<.01f,
                "Rotated and vertically flipped previews preserve the sensor aspect ratio");
            source.rotation=0;source.flipped=false;
            source.occluded=true;
            settle=Settle(.25f);while(settle.MoveNext())yield return null;
            confirm.onClick.Invoke();
            Check(!confirm.interactable && !g.CameraFootwork.Calibrated && g.flow.Phase==SessionPhase.Preparing,
                "Removing an ankle after readiness cancels the calibration and prevents entry");
            source.occluded=false;
            if (referencePose!=null)
            {
                source.photograph=referencePose;
                SessionLanguage.SetChinese(true);
                settle=Settle(1.4f);while(settle.MoveNext())yield return null;
                Check(preview.texture==referenceTexture && preview.uvRect==new Rect(1,0,-1,1) &&
                    setup.Find("Left leg").GetComponent<TMP_Text>().text.Contains("已入镜") &&
                    setup.Find("Right leg").GetComponent<TMP_Text>().text.Contains("已入镜"),
                    "The Chinese fitting screen displays the mirrored reference picture and detects each leg");
                metrics["referenceSetupReady"]=confirm.interactable;
                Canvas.ForceUpdateCanvases();
                FYP2ExpansionCapture.Shot(g.head.position,Quaternion.LookRotation(setup.position-g.head.position,Vector3.up),51,
                    Path.Combine(Output,"camera-check-reference-zh.png"));
                source.photograph=null; SessionLanguage.SetChinese(false);
            }
            enable.onClick.Invoke();
            Check(!confirm.interactable && !g.CameraFootwork.Calibrated,"Check again disables Continue immediately and starts a new standing check");
            wait=WaitUntil(()=>confirm.interactable,8,"Ready after recheck");
            while(wait.MoveNext())yield return null;
            confirm.onClick.Invoke();
            var toggle=g.PracticePanel.transform.Find("Webcam toggle").GetComponent<Button>();
            var card=g.PracticePanel.transform.Find("Camera footwork");
            var angles=card.Find("Knee bend").GetComponent<TMP_Text>();
            var cue=card.Find("Camera instruction").GetComponent<TMP_Text>();
            Check(g.flow.AcceptsGameplay && !setup.gameObject.activeInHierarchy && preview.texture==null && opens==1 &&
                g.CameraFootwork.Calibrated && g.PoseIndex==0 && card.gameObject.activeInHierarchy && angles.text.Contains("°"),
                "Continue starts the first drill with the calibrated device and hides the video");
            var avatar=GameObject.Find("Tai Chi player preview").GetComponentInChildren<Animator>();
            var left=avatar.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right=avatar.GetBoneTransform(HumanBodyBones.RightFoot);
            settle=Settle(.6f);while(settle.MoveNext())yield return null;
            Vector3 leftStart=left.position, rightStart=right.position;
            source.left=new Vector3(.24f,-.13f,0);
            settle=Settle(1.25f);while(settle.MoveNext())yield return null;
            Vector3 leftDelta=left.position-leftStart, rightDelta=right.position-rightStart;
            float separationChange=(leftDelta-rightDelta).magnitude;
            metrics["leftFootTravelMetres"]=leftDelta.magnitude; metrics["rightFootTravelMetres"]=rightDelta.magnitude;
            metrics["leftFootRiseMetres"]=leftDelta.y;
            Check(leftDelta.magnitude>.10f && leftDelta.y>.035f && separationChange>.10f &&
                rightDelta.magnitude<leftDelta.magnitude*.65f,"Measured left ankle moves the left avatar foot independently of the support foot");

            source.occluded=true;
            settle=Settle(.65f);while(settle.MoveNext())yield return null;
            Check(!g.CameraFootwork.IsTracked(Time.realtimeSinceStartupAsDouble) && angles.text=="" && cue.text.Contains("out of view"),
                "Occluded ankle removes the angle reading and displays tracking loss");
            SessionLanguage.SetChinese(true);
            Check(cue.text.Contains("追踪中断"),"Live tracking guidance also switches to Chinese");
            SessionLanguage.SetChinese(false);

            if(referencePose != null)
            {
                source.photograph=referencePose;
                settle=Settle(.65f);while(settle.MoveNext())yield return null;
                var photoPose=source.photograph;
                int leftBend=Mathf.RoundToInt(TaiChiFootwork.KneeBend(photoPose.World[23],photoPose.World[25],photoPose.World[27]));
                int rightBend=Mathf.RoundToInt(TaiChiFootwork.KneeBend(photoPose.World[24],photoPose.World[26],photoPose.World[28]));
                Check(angles.text.Contains("L "+leftBend+"°") && angles.text.Contains("R "+rightBend+"°"),"Unity HUD displays the two angles calculated from the real reference photo");
                Canvas.ForceUpdateCanvases();
                var look=card.position-g.head.position;
                FYP2ExpansionCapture.Shot(g.head.position,Quaternion.LookRotation(Vector3.Lerp(g.head.forward,look.normalized,.40f),Vector3.up),62,
                    Path.Combine(Output,"reference-replay-unity.png"));
            }
            var first=source;
            g.flow.Pause();Check(first.disposed,"Pause releases the active pose source");
            float elapsed=g.flow.DurationSeconds;
            g.flow.Resume();
            Check(opens==2 && g.flow.Phase==SessionPhase.Preparing && !confirm.interactable &&
                !g.CameraFootwork.Calibrated,"Resuming webcam practice requires a fresh camera check");
            source.empty=false;
            wait=WaitUntil(()=>confirm.interactable,8,"Resume framing");
            while(wait.MoveNext())yield return null;
            Check(g.flow.DurationSeconds==elapsed,"Refitting the camera does not add to session duration");
            confirm.onClick.Invoke(); toggle.onClick.Invoke();
            Check(source.disposed && !card.gameObject.activeInHierarchy && g.flow.AcceptsGameplay,
                "Turning the webcam off returns to controller-only practice");
            toggle.onClick.Invoke();
            Check(g.flow.Phase==SessionPhase.Preparing && !confirm.interactable,"Enabling the webcam mid-lesson returns to setup");
            controllers.onClick.Invoke();
            Check(g.flow.AcceptsGameplay && source.disposed && !preview.texture,"Controller-only choice releases the preview device");
            g.flow.Restart(); g.sessionPanel.PrimaryButton.onClick.Invoke(); g.sessionPanel.PrimaryButton.onClick.Invoke();
            Check(g.flow.Phase==SessionPhase.Preparing && !confirm.interactable && !preview.enabled &&
                !g.CameraFootwork.Used,"Replay via the tutorial clears the previous choice and camera results");
        }
    }
}
#endif
