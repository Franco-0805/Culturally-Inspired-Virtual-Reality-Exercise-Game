using System;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FYP2.TaiChi
{
    sealed class TaiChiCameraCoach : IDisposable
    {
        readonly Button toggle;
        readonly GameObject card;
        readonly TMP_Text status, angles;
        readonly TaiChiSkeletonView skeleton;
        ITaiChiPoseSource camera;
        Func<ITaiChiPoseSource> customOpenDevice;
        int selectedDeviceIndex;
        public Func<ITaiChiPoseSource> OpenDevice
        {
            private get => customOpenDevice;
            set => customOpenDevice = value;
        }
        readonly SessionFlow flow;
        bool requested, failed, controllersSelected;
        public bool Failed => failed;
        public static bool Supported => Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;
        public TaiChiFootwork Footwork { get; private set; } = new TaiChiFootwork();
        public bool Requested => requested;
        public int AvailableCameraCount => customOpenDevice != null ? 1 : TaiChiWebcam.AvailableDevices().Length;
        public string SelectedCameraName
        {
            get
            {
                if (customOpenDevice != null) return "";
                var devices = TaiChiWebcam.AvailableDevices();
                if (devices.Length == 0) return "";
                return devices[selectedDeviceIndex % devices.Length];
            }
        }
        static string T(string en,string zh) => SessionLanguage.Text(en,zh);

        public TaiChiCameraCoach(Transform panel,TMP_FontAsset font, SessionFlow session)
        {
            flow = session;
            toggle = GardenUI.Button("Webcam toggle",panel,"",new Vector2(253,114),new Vector2(236,54),font);
            toggle.onClick.AddListener(Toggle);
            var buttonText = toggle.GetComponentInChildren<TMP_Text>();
            buttonText.enableAutoSizing=true; buttonText.fontSizeMin=22; buttonText.fontSizeMax=28;
            var box=GardenUI.Box("Camera footwork",panel,new Vector2(542,0),new Vector2(244,330),GardenUI.Ink);
            card=box.gameObject;
            status=GardenUI.Text("Camera instruction",box.transform,"",new Vector2(0,117),new Vector2(223,78),25,font,GardenUI.Paper);
            status.enableAutoSizing=true; status.fontSizeMin=18; status.fontSizeMax=25;
            var go=new GameObject("Observed skeleton",typeof(RectTransform),typeof(CanvasRenderer),typeof(TaiChiSkeletonView));
            go.transform.SetParent(box.transform,false);
            skeleton=go.GetComponent<TaiChiSkeletonView>(); skeleton.raycastTarget=false;
            skeleton.rectTransform.anchoredPosition=new Vector2(0,-8);
            skeleton.rectTransform.sizeDelta=new Vector2(215,160);
            angles=GardenUI.Text("Knee bend",box.transform,"",new Vector2(0,-118),new Vector2(226,65),22,font,GardenUI.Gold);
            angles.enableAutoSizing=true; angles.fontSizeMin=18; angles.fontSizeMax=22;
            card.SetActive(false); Refresh(0);
        }

        void Toggle()
        {
            if (!flow.AcceptsGameplay) return;
            if (requested)
            {
                UseControllers();
                Refresh(0);
            }
            else
            {
                requested = true;
                controllersSelected = false;
                flow.PrepareDuringPlay();
            }
        }
        public bool TryGetPreview(out Texture texture, out int rotation, out bool flipped)
        {
            if (camera != null && camera.Failure == null)
                return camera.TryGetPreview(out texture, out rotation, out flipped);
            texture = null; rotation = 0; flipped = false;
            return false;
        }
        public bool CanEnterPlay()
        {
            if (controllersSelected) return true;
            return requested && !failed && Footwork.IsTracked(Time.realtimeSinceStartupAsDouble) &&
                TryGetPreview(out _, out _, out _);
        }
        public void CheckCamera()
        {
            if (flow.Phase != SessionPhase.Preparing) return;
            requested = true;
            controllersSelected = false;
            if (camera == null || failed) StartCamera();
            else Footwork.Recalibrate();
        }
        public void UseControllers()
        {
            requested = failed = false;
            controllersSelected = true;
            Stop();
        }
        public void CycleCamera()
        {
            if (flow.Phase != SessionPhase.Preparing || customOpenDevice != null) return;
            var devices = TaiChiWebcam.AvailableDevices();
            if (devices.Length < 2) return;
            selectedDeviceIndex = (selectedDeviceIndex + 1) % devices.Length;
            if (requested) StartCamera();
        }
        void StartCamera()
        {
            Stop(); failed=false;
            try
            {
                camera = customOpenDevice != null
                    ? customOpenDevice()
                    : new TaiChiWebcam(SelectedCameraName ?? TaiChiWebcam.DefaultDevice());
                if (!string.IsNullOrEmpty(camera?.ModelId))
                    Footwork.ModelId = camera.ModelId;
            }
            catch (Exception e) { Fail(e.Message); }
        }
        void Fail(string problem)
        {
            Stop(); failed=true;
            Debug.LogWarning("Tai Chi webcam: " + problem);
        }
        void Stop()
        {
            camera?.Dispose(); camera=null;
            Footwork.Recalibrate(); if (skeleton) skeleton.Show(null);
        }
        public void ResetSession()
        {
            requested=failed=controllersSelected=false; Stop(); Footwork=new TaiChiFootwork(); Footwork.BeginDrill(0);
        }
        public void SessionPhaseChanged(SessionPhase phase)
        {
            if (phase == SessionPhase.Preparing && requested && camera == null) StartCamera();
            if (phase == SessionPhase.Playing && requested) Footwork.MarkEnabled();
            if (phase != SessionPhase.Preparing && phase != SessionPhase.Playing && camera != null) Stop();
        }
        public void Update(bool matching, float progress)
        {
            if (!requested) return;
            double now=Time.realtimeSinceStartupAsDouble;
            if (camera!=null)
            {
                try
                {
                    var frame=camera.Poll(now);
                    if (camera.Failure!=null) Fail(camera.Failure);
                    else if (frame!=null) Footwork.Accept(frame,now,matching,progress,flow.Phase == SessionPhase.Preparing);
                }
                catch (Exception e) { Fail(e.Message); }
            }
            if (matching) Footwork.Accumulate(Time.unscaledDeltaTime,now);
        }
        public void Refresh(int drill)
        {
            toggle.gameObject.SetActive(Supported);
            GardenUI.Label(toggle,requested?T("CAMERA OFF","关闭摄像头"):T("USE CAMERA","开启摄像头"));
            card.SetActive(Supported && requested);
            if (!card.activeSelf) return;
            double now=Time.realtimeSinceStartupAsDouble;
            bool tracked = camera != null && Footwork.IsTracked(now);
            skeleton.Show(camera != null && Footwork.HasFreshSkeleton(now) ? Footwork.VisibleSkeleton : null);
            if (failed) status.text=T("Check camera access, then turn it off and on here.","检查摄像头权限，再关闭并重新开启");
            else if (!Footwork.Calibrated)
                status.text=Footwork.CalibrationPercent>0 ? T("Stand still ","请站稳 ")+Footwork.CalibrationPercent+"%" :
                    T("Face the webcam. Show both feet.","面向电脑摄像头，双脚入镜");
            else if (!tracked) status.text=T("Feet out of view. Step back into frame.","脚部追踪中断，请回到画面内");
            else if (Footwork.MissedStart) status.text=T("Next drill, or RECENTER to retry.","等待下一式，或点重新定位重试");
            else switch(Footwork.Observations[drill])
            {
                case StepObservation.Partial: status.text=T("Step interrupted. RECENTER to retry.","步法追踪中断，可点重新定位重试"); break;
                case StepObservation.Matched: status.text=T("Step matched","步法匹配"); break;
                case StepObservation.WrongFoot: status.text=T("Try the other foot","请换另一只脚"); break;
                case StepObservation.WrongDirection: status.text=T("Check the step direction","请检查迈步方向"); break;
                default: status.text=T("Tracking your feet","正在追踪双脚"); break;
            }
            angles.text=tracked ? T("Knee bend","屈膝角度")+"\n"+T("L ","左 ")+Mathf.RoundToInt(Footwork.LeftBend)+"°   "+T("R ","右 ")+Mathf.RoundToInt(Footwork.RightBend)+"°" : "";
        }
        public string Summary()
        {
            if (!Footwork.Used) return "";
            int count=Array.FindAll(Footwork.Observations,x=>x==StepObservation.Matched).Length;
            if (Footwork.TrackedSeconds<=0) return T("Webcam: no usable practice samples.\n","摄像头没有采集到有效练习数据。\n");
            string observations = Footwork.EvaluatedDrills > 0
                ? T("Steps matched: ","步法匹配：")+count+"/"+Footwork.EvaluatedDrills
                : T("No complete step observations","没有完整步法观测");
            return observations+"  ·  "+T("camera coverage ","摄像头覆盖 ")+
                Mathf.RoundToInt(100*Footwork.TrackedSeconds/Footwork.CameraSeconds)+"%\n";
        }
        public void Dispose(){ requested=false; Stop(); }
    }
}
