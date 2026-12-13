using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FYP2.TaiChi
{
    // A world-space fitting screen. The player can step back from the laptop while keeping
    // the preview in reach. Only this screen displays camera pixels.
    sealed class TaiChiCameraSetup
    {
        static readonly Vector2 FrameSize = new Vector2(498, 310);
        static readonly Color ReadyColor = new Color(.55f, .95f, .72f);
        readonly Canvas canvas;
        readonly Transform head;
        readonly TaiChiCameraCoach coach;
        readonly RawImage preview;
        readonly TMP_Text title, placeholder, left, right, instruction, deviceLabel;
        readonly Button language, cameraButton, switchCameraButton, controllers, confirm;
        Quaternion facing;
        public Canvas Canvas => canvas;

        public TaiChiCameraSetup(Transform parent, Transform viewer, TMP_FontAsset font, TaiChiCameraCoach cameraCoach, SessionFlow flow)
        {
            head = viewer;
            coach = cameraCoach;
            canvas = GardenUI.Canvas("Tai Chi camera setup", parent, new Vector2(950, 610), .00125f, head.GetComponent<Camera>(), font);
            var root = canvas.transform;
            GardenUI.Box("Background", root, Vector2.zero, new Vector2(950, 610), GardenUI.Ink, true);
            GardenUI.Box("Top rule", root, new Vector2(0, 302), new Vector2(950, 4), GardenUI.Gold);
            title = GardenUI.Text("Title", root, "", new Vector2(-81, 249), new Vector2(700, 67), 47, font, GardenUI.Paper, TextAlignmentOptions.Left);
            language = GardenUI.Button("Language", root, "", new Vector2(353, 251), new Vector2(155, 53), font);
            language.onClick.AddListener(SessionLanguage.Toggle);

            var frame = GardenUI.Box("Camera frame", root, new Vector2(-182, 45), FrameSize, new Color(.03f, .047f, .06f));
            var imageObject = new GameObject("Live preview", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            imageObject.transform.SetParent(frame.transform, false);
            preview = imageObject.GetComponent<RawImage>();
            preview.raycastTarget = false;
            placeholder = GardenUI.Text("Preview hint", frame.transform, "", Vector2.zero, FrameSize - new Vector2(50, 50), 31, font, GardenUI.Muted);
            left = GardenUI.Text("Left leg", root, "", new Vector2(267, 143), new Vector2(327, 52), 30, font, GardenUI.Paper, TextAlignmentOptions.Left);
            right = GardenUI.Text("Right leg", root, "", new Vector2(267, 86), new Vector2(327, 52), 30, font, GardenUI.Paper, TextAlignmentOptions.Left);
            instruction = GardenUI.Text("Framing instruction", root, "", new Vector2(267, -24), new Vector2(327, 144), 29, font, GardenUI.Paper, TextAlignmentOptions.Left);
            instruction.enableAutoSizing = true;
            instruction.fontSizeMin = 23;
            instruction.fontSizeMax = 29;
            cameraButton = GardenUI.Button("Enable camera", root, "", new Vector2(-182, -153), new Vector2(FrameSize.x, 58), font);
            cameraButton.onClick.AddListener(() => { coach.CheckCamera(); Refresh(); });
            switchCameraButton = GardenUI.Button("Switch camera", root, "", new Vector2(267, -153), new Vector2(327, 58), font);
            switchCameraButton.onClick.AddListener(() => { coach.CycleCamera(); Refresh(); });
            deviceLabel = GardenUI.Text("Camera device", root, "", new Vector2(267, -153), new Vector2(327, 52), 20, font, GardenUI.Muted, TextAlignmentOptions.Left);
            deviceLabel.enableAutoSizing = true;
            deviceLabel.fontSizeMin = 15;
            deviceLabel.fontSizeMax = 20;
            controllers = GardenUI.Button("Controllers only", root, "", new Vector2(-218, -243), new Vector2(426, 76), font);
            controllers.onClick.AddListener(() => { coach.UseControllers(); flow.ConfirmPreparation(); });
            confirm = GardenUI.Button("Continue", root, "", new Vector2(218, -243), new Vector2(426, 76), font, true);
            confirm.onClick.AddListener(flow.ConfirmPreparation);
            SetVisible(false);
        }

        public void SetVisible(bool show)
        {
            canvas.gameObject.SetActive(show);
            if (show)
            {
                facing = Quaternion.Euler(0, head.eulerAngles.y, 0);
                Refresh();
            }
            else
            {
                preview.texture = null;
                preview.enabled = false;
            }
        }

        public void Refresh()
        {
            if (!canvas.gameObject.activeSelf) return;
            if (Mathf.Abs(Mathf.DeltaAngle(facing.eulerAngles.y, head.eulerAngles.y)) > 40f)
                facing = Quaternion.Euler(0, head.eulerAngles.y, 0);
            canvas.transform.SetPositionAndRotation(head.position + facing * new Vector3(0, -.015f, 1.22f), facing);

            bool hasVideo = coach.TryGetPreview(out var texture, out int rotation, out bool flipped);
            preview.texture = hasVideo ? texture : null;
            preview.enabled = hasVideo;
            placeholder.gameObject.SetActive(!hasVideo);
            if (hasVideo) FitPreview(texture, rotation, flipped);

            double now = Time.realtimeSinceStartupAsDouble;
            var feet = coach.Footwork;
            var pose = feet.HasFreshSkeleton(now) ? feet.VisibleSkeleton : null;
            SetLeg(left, true, TaiChiFootwork.LegFramedForSetup(pose, true));
            SetLeg(right, false, TaiChiFootwork.LegFramedForSetup(pose, false));
            bool ready = coach.Requested && hasVideo && feet.IsTracked(now);
            confirm.interactable = ready;
            title.text = T("Camera check", "摄像头检查");
            GardenUI.Label(language, T("中文", "EN"));
            GardenUI.Label(controllers, T("CONTROLLERS ONLY", "仅用手柄练习"));
            GardenUI.Label(confirm, T("CONTINUE", "继续练习"));
            GardenUI.Label(cameraButton, !coach.Requested ? T("USE CAMERA", "开启摄像头") :
                coach.Failed ? T("RETRY CAMERA", "重试摄像头") : T("CHECK AGAIN", "重新检查"));
            bool canSwitch = coach.AvailableCameraCount > 1;
            switchCameraButton.gameObject.SetActive(canSwitch);
            if (canSwitch)
                GardenUI.Label(switchCameraButton, T("SWITCH CAMERA", "切换摄像头"));
            string deviceName = coach.SelectedCameraName;
            deviceLabel.gameObject.SetActive(!canSwitch && !string.IsNullOrEmpty(deviceName));
            if (deviceLabel.gameObject.activeSelf)
                deviceLabel.text = deviceName;
            placeholder.text = coach.Failed ? T("Camera unavailable", "摄像头不可用") :
                coach.Requested ? T("Waiting for the camera…", "正在等待摄像头画面…") : T("Your webcam preview", "摄像头预览");
            if (coach.Failed) instruction.text = T("Check camera access in Windows, then retry.", "请检查 Windows 摄像头权限，再点重试。");
            else if (!coach.Requested) instruction.text = T("Turn on the laptop camera to check your stance.", "开启笔记本摄像头，检查站位。");
            else if (ready) instruction.text = T("Both legs are in view. Select Continue when ready.", "双腿已入镜。准备好后点「继续练习」。");
            else if (feet.CalibrationPercent > 0 && pose != null)
                instruction.text = T("Stand still. Checking… ", "请站稳，正在检查… ") + feet.CalibrationPercent + "%";
            else instruction.text = T("Face the laptop. Step back until both legs and feet fit in the frame.", "面向笔记本，向后退，让双腿和双脚完整入镜。");
            instruction.color = ready ? ReadyColor : GardenUI.Paper;
        }

        void FitPreview(Texture texture, int rotation, bool verticallyMirrored)
        {
            bool quarterTurn = rotation == 90 || rotation == 270;
            float scale = Mathf.Min(FrameSize.x / (quarterTurn ? texture.height : texture.width),
                                    FrameSize.y / (quarterTurn ? texture.width : texture.height));
            preview.rectTransform.sizeDelta = new Vector2(texture.width, texture.height) * scale;
            preview.rectTransform.localRotation = Quaternion.Euler(0, 0, -rotation);
            // Mirror horizontally in upright screen space, after the camera's sensor correction.
            bool flipX = !quarterTurn;
            bool flipY = verticallyMirrored ^ quarterTurn;
            preview.uvRect = new Rect(flipX ? 1 : 0, flipY ? 1 : 0, flipX ? -1 : 1, flipY ? -1 : 1);
        }
        static void SetLeg(TMP_Text text, bool isLeft, bool seen)
        {
            string side = isLeft ? T("Left leg", "左腿") : T("Right leg", "右腿");
            text.text = side + "   " + (seen ? T("In view", "已入镜") : T("Waiting", "待检测"));
            text.color = seen ? ReadyColor : GardenUI.Muted;
        }
        static string T(string english, string chinese) => SessionLanguage.Text(english, chinese);
    }
}
