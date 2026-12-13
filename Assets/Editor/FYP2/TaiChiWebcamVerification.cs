#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.LocalData;
using FYP2.Shared;
using FYP2.TaiChi;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.Editor
{
    public static class TaiChiWebcamVerification
    {
        const string Report = "Documentation/FYP2/TaiChi/Webcam/verification.json";
        const string Sample = "Library/FYP2/PoseResearch/pose.jpg";
        static JObject report;
        static JArray checks;
        static void Check(string name,bool ok)
        {
            checks.Add(new JObject { ["case"]=name,["pass"]=ok });
            if (!ok) throw new InvalidOperationException(name);
        }

        [MenuItem("Tools/FYP2/Verify Tai Chi Webcam Footwork")]
        public static void Run()
        {
            checks=new JArray();
            report=new JObject { ["testedAtUtc"]=DateTime.UtcNow.ToString("o"), ["unity"]=Application.unityVersion,
                ["checks"]=checks, ["humanHeadsetTrial"]="pending" };
            try
            {
                VerifyNative();
                VerifyGeometry();
                VerifyAsyncReadbackOrientation();
                VerifyOneEuroFilter();
                VerifyPitchLevelingAnd3DLift();
                VerifyKneeAndFootOrientation();
                for (int drill=0;drill<6;drill++)
                {
                    var session=Simulate(drill,"correct");
                    Check("Synthetic expected step, drill "+(drill+1), session.Observations[drill]==StepObservation.Matched);
                }
                Check("Other foot gives corrective feedback",Simulate(0,"wrongFoot").Observations[0]==StepObservation.WrongFoot);
                Check("Opposite direction gives corrective feedback",Simulate(0,"wrongDirection").Observations[0]==StepObservation.WrongDirection);
                Check("Wrong foot on a forward step",Simulate(1,"wrongFoot").Observations[1]==StepObservation.WrongFoot);
                Check("Backward instead of forward gives a direction cue",Simulate(2,"wrongDirection").Observations[2]==StepObservation.WrongDirection);
                Check("One low-confidence sample at rest allows a later visible step",Simulate(0,"briefGap").Observations[0]==StepObservation.Matched);
                Check("Whole-body translation earns no lateral step",Simulate(0,"translate").Observations[0]!=StepObservation.Matched);
                Check("Occluded swing cannot earn a step on reacquisition",Simulate(0,"occluded").Observations[0]!=StepObservation.Matched);
                var unavailable=Simulate(0,"outOfView");
                Check("Out-of-frame ankles yield no leg judgement or coverage",
                    unavailable.Observations[0]==StepObservation.Unobserved && unavailable.TrackedSeconds==0 &&
                    unavailable.Metrics()["meanKneeBendDegrees"].Type==JTokenType.Null && unavailable.EvaluatedDrills==0);
                var stale=Simulate(3,"correct");
                Check("Stale frames cease to drive the mirror",!stale.IsTracked(30));
                Check("Controller-only session omits capture metrics",new TaiChiFootwork().Metrics()==null);
                VerifyStorage(stale);
                report["result"]="passed";
            }
            catch(Exception e) {report["result"]="failed"; report["failure"]=e.ToString(); throw;}
            finally
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Report));
                File.WriteAllText(Report,report.ToString());
            }
        }
        static void VerifyNative()
        {
            string model=TaiChiWebcam.ResolveModelPath(out string modelId);
            Check("Full pose model resolved as preferred runtime model",
                modelId=="mediapipe_pose_full_v2" && File.Exists(model));
            var plugin=(PluginImporter)AssetImporter.GetAtPath("Assets/Plugins/x86_64/libmediapipe.dll");
            Check("Native plugin enabled in Windows editor and x64 player",
                plugin!=null && plugin.GetCompatibleWithEditor() && plugin.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64));
            using (var detector=new TaiChiPoseDetector(model))
            {
                var blank=detector.Detect(new byte[320*240*3],320,240,1);
                Check("Empty RGB image yields no skeleton",!blank.Detected);
                if (!File.Exists(Sample)) { report["referenceImage"]="not available"; return; }
                var texture=new Texture2D(2,2,TextureFormat.RGB24,false);
                try
                {
                    if (!texture.LoadImage(File.ReadAllBytes(Sample))) throw new InvalidDataException("Reference photo");
                    var pixels=texture.GetPixels32(); var bytes=new byte[pixels.Length*3];
                    TaiChiWebcam.ToUprightRgb(pixels,texture.width,texture.height,0,false,bytes);
                    var pose=detector.Detect(bytes,texture.width,texture.height,2);
                    Check("Real reference photo produces 33 landmarks and visible legs",pose.Detected && TaiChiFootwork.Usable(pose));
                    var points=new JArray();
                    for(int i=0;i<TaiChiCameraPose.Count;i++)
                        points.Add(new JArray(pose.Image[i].x,pose.Image[i].y,pose.Confidence[i]));
                    report["referenceImage"]=new JObject {["source"]="https://storage.googleapis.com/mediapipe-assets/pose.jpg",
                        ["modelId"]=modelId,
                        ["width"]=texture.width,["height"]=texture.height,["points"]=points,
                        ["leftKneeBendDegrees"]=TaiChiFootwork.KneeBend(pose.World[23],pose.World[25],pose.World[27]),
                        ["rightKneeBendDegrees"]=TaiChiFootwork.KneeBend(pose.World[24],pose.World[26],pose.World[28])};
                }
                finally {UnityEngine.Object.DestroyImmediate(texture);}
            }
        }
        static void VerifyAsyncReadbackOrientation()
        {
            if (!SystemInfo.supportsAsyncGPUReadback) return;
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            var rt = new RenderTexture(2, 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            try
            {
                // Row 0 in SetPixels32 is bottom (r=10,20); row 1 is top (r=30,40).
                src.SetPixels32(new[] {
                    new Color32(10,0,0,255), new Color32(20,0,0,255),
                    new Color32(30,0,0,255), new Color32(40,0,0,255)
                });
                src.Apply(false, false);
                rt.Create();
                Graphics.Blit(src, rt);
                var req = AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32);
                req.WaitForCompletion();
                Check("AsyncGPUReadback succeeds on RenderTexture", !req.hasError);
                var readPixels = req.GetData<Color32>().ToArray();
                var rgb = new byte[12];
                TaiChiWebcam.ToUprightRgb(readPixels, 2, 2, 0, TaiChiWebcam.AsyncReadbackNeedsVerticalFlip, rgb);
                // Upright top-left pixel must be top-left of source (r=30), bottom-left must be r=10.
                Check($"AsyncGPUReadback preserves upright orientation (topLeft={rgb[0]}, bottomLeft={rgb[6]})",
                    rgb[0]==30 && rgb[3]==40 && rgb[6]==10 && rgb[9]==20);
            }
            finally
            {
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(src);
            }
        }
        static void VerifyOneEuroFilter()
        {
            var filter = new OneEuroVector3(1.6f, 3.5f, 1.0f);
            float dt = 1f / 20f;
            float maxOsc = 0f;
            filter.Filter(Vector3.zero, 0f);
            for (int i = 1; i <= 20; i++)
            {
                Vector3 noisy = new Vector3((i % 2 == 0 ? 1f : -1f) * .04f, 0f, 0f);
                Vector3 smoothed = filter.Filter(noisy, dt);
                if (i >= 4) maxOsc = Mathf.Max(maxOsc, Mathf.Abs(smoothed.x));
            }
            Check("One-Euro filter attenuates static landmark jitter by over 50%", maxOsc < .02f);

            filter.Reset();
            filter.Filter(Vector3.zero, 0f);
            Vector3 stepped = Vector3.zero;
            for (int i = 1; i <= 6; i++) stepped = filter.Filter(new Vector3(.30f, 0f, 0f), dt);
            Check("One-Euro filter tracks deliberate step quickly", stepped.x > .22f);

            Vector3 afterNan = filter.Filter(new Vector3(float.NaN, 0f, 0f), dt);
            Check("One-Euro filter rejects NaN samples safely", !float.IsNaN(afterNan.x) && afterNan.x > .22f);
        }
        static void VerifyPitchLevelingAnd3DLift()
        {
            // Simulate a laptop webcam pitched UP by 20 degrees around camera X axis.
            Quaternion tilt = Quaternion.Euler(20f, 0f, 0f);
            TaiChiCameraPose TiltedFrame(double t, Vector3 leftShift, Vector3 rightShift, bool squat = false, bool push2DDown = false)
            {
                var p = Frame(t, leftShift, rightShift, false, false);
                // Add visible shoulders so torso vertical axis is calibrated.
                p.World[11] = new Vector3(.16f, -.48f, 0f);
                p.World[12] = new Vector3(-.16f, -.48f, 0f);
                p.Image[11] = new Vector2(.57f, .18f);
                p.Image[12] = new Vector2(.43f, .18f);
                p.Confidence[11] = p.Confidence[12] = .95f;
                if (squat)
                {
                    // Bilateral squat: hips drop +0.14m (down in MediaPipe +Y), ankles stay planted on floor.
                    p.World[23].y += .14f; p.World[24].y += .14f;
                    p.World[25].z -= .18f; p.World[26].z -= .18f;
                }
                for (int i = 0; i < TaiChiCameraPose.Count; i++)
                    if (p.Confidence[i] > 0) p.World[i] = tilt * p.World[i];
                if (push2DDown)
                    p.Image[27].y += .06f; // Simulate perspective making a forward-stepping foot appear lower in 2D image.
                return p;
            }

            double t = 1.0;
            var f = new TaiChiFootwork();
            f.BeginDrill(1); // Brush knee left forward step
            for (int i = 0; i < 12; i++, t += .1)
                f.Accept(TiltedFrame(t, Vector3.zero, Vector3.zero), t, false, 0f);
            Check($"Camera pitch calibration estimates 20 deg tilt ({f.CameraTiltDegrees:F1} deg)",
                f.Calibrated && Mathf.Abs(f.CameraTiltDegrees - 20f) < 2.5f);

            // Bilateral squat must NOT produce phantom foot lift.
            for (int i = 0; i < 6; i++, t += .1)
                f.Accept(TiltedFrame(t, Vector3.zero, Vector3.zero, squat: true), t, false, 0f);
            Check("Bilateral knee-bend squat produces zero phantom foot lift",
                f.LeftFootOffset.y < .02f && f.RightFootOffset.y < .02f);

            // Forward step under tilted camera + adverse 2D perspective still lifts in 3D and matches drill 2.
            for (int i = 0; i <= 50; i++, t += .1)
            {
                float u = i / 50f;
                float prog = Mathf.Clamp01((u - .13f) / .14f);
                Vector3 delta = new Vector3(0f, -.09f * Mathf.Sin(Mathf.PI * prog), -.24f * prog);
                f.Accept(TiltedFrame(t, delta, Vector3.zero, push2DDown: prog > .1f), t, true, u);
                f.Accumulate(.1f, t);
            }
            Check("Tilted camera + forward 2D perspective drop still matches forward step via leveled 3D",
                f.Observations[1] == StepObservation.Matched);
        }
        static void VerifyKneeAndFootOrientation()
        {
            double t = 1.0;
            var f = new TaiChiFootwork();
            for (int i = 0; i < 12; i++, t += .1)
                f.Accept(Frame(t, Vector3.zero, Vector3.zero, false, false), t, false, 0f);
            Check("Standing calibration finishes cleanly for orientation test", f.Calibrated);

            // Turn right foot outward ~35 degrees toward player's right (-X in MediaPipe World) and push right knee outward.
            for (int i = 0; i < 10; i++, t += .1)
            {
                var p = Frame(t, Vector3.zero, Vector3.zero, false, false);
                p.World[26] += new Vector3(-.08f, 0f, -.05f); // Right knee outward (+X in local mirror space)
                p.World[32] = p.World[30] + new Vector3(-.07f, 0f, -.10f); // Heel->toe angled right (~35 deg)
                f.Accept(p, t, false, 0f);
            }
            Check($"Measured right foot yaw reflects outward turn ({f.RightFootYaw:F1} deg)",
                f.RightFootYaw > 20f && f.RightFootYaw < 50f);
            Check($"Measured right knee hint reflects outward bend (x={f.RightKneeHint.x:F2}, z={f.RightKneeHint.z:F2})",
                f.RightKneeHint.x > .20f && f.RightKneeHint.z > .20f);
        }
        static void VerifyGeometry()
        {
            Check("Bent knee measures 90 degrees",Mathf.Abs(TaiChiFootwork.KneeBend(Vector3.up,Vector3.zero,Vector3.forward)-90)<.01f);
            var a=new Color32(1,0,0,255); var b=new Color32(2,0,0,255);
            var c=new Color32(3,0,0,255); var d=new Color32(4,0,0,255);
            var src=new[]{a,b,c,d}; var rgb=new byte[12];
            TaiChiWebcam.ToUprightRgb(src,2,2,90,false,rgb);
            Check("Camera image is upright after clockwise rotation",rgb[0]==1 && rgb[3]==3 && rgb[6]==2 && rgb[9]==4);
            TaiChiWebcam.ToUprightRgb(src,2,2,0,true,rgb);
            Check("Vertically flipped input maps to the correct rows",rgb[0]==1 && rgb[6]==3);
        }
        internal static TaiChiCameraPose Frame(double t,Vector3 left,Vector3 right,bool hidden,bool shiftAll)
        {
            var p=new TaiChiCameraPose {Detected=true,CapturedAt=t,Aspect=1};
            for(int side=0; side<2; side++)
            {
                int h=23+side;
                var shift=side==0?left:right;
                var hip=new Vector3(side==0 ? .13f : -.13f,0,0);
                var ankle=hip+new Vector3(0,.76f,0)+shift;
                if(shiftAll) hip+=shift;
                var knee=(hip+ankle)*.5f+new Vector3(0,0,-.025f);
                p.World[h]=hip; p.World[h+2]=knee; p.World[h+4]=ankle;
                p.World[h+6]=ankle+new Vector3(0,.025f,.035f);
                p.World[h+8]=ankle+new Vector3(0,.045f,-.075f);
                for(int i=h;i<=h+8;i+=2)
                {
                    p.Image[i]=new Vector2(.5f+.45f*p.World[i].x,.40f+.45f*p.World[i].y);
                    p.Confidence[i]=.95f;
                }
            }
            if(hidden) p.Image[27]=new Vector2(.5f,1.04f);
            return p;
        }
        static TaiChiFootwork Simulate(int drill,string trial)
        {
            double t=1;
            var f=new TaiChiFootwork(); f.BeginDrill(drill);
            for(int i=0;i<14;i++,t+=.1)
                f.Accept(Frame(t,Vector3.zero,Vector3.zero,false,false),t,false,0);
            for(int i=0;i<=100;i++,t+=.10)
            {
                float u=i/100f; float start=drill==5?.68f:drill==0?.10f:drill<=2?.13f:.16f;
                float progress=Mathf.Clamp01((u-start)/.14f); bool forward=drill==1||drill==2;
                var delta=forward ? new Vector3(0,-.08f*Mathf.Sin(Mathf.PI*progress),-.23f*progress) :
                    new Vector3((drill==5?-.20f:.20f)*progress,0,0);
                if(trial=="wrongDirection") { delta.x=-delta.x; delta.z=-delta.z; }
                bool left=drill!=2 && drill!=4;
                if(trial=="wrongFoot")left=!left;
                bool both=trial=="translate";
                bool hidden=trial=="outOfView" || (trial=="occluded"&&u>=start-.05f&&u<start+.22f);
                var frame=Frame(t,left||both?delta:Vector3.zero,!left||both?delta:Vector3.zero,hidden,both);
                if(trial=="briefGap" && i==7) frame.Confidence[27]=.25f;
                f.Accept(frame,t,true,u);f.Accumulate(.1f,t);
            }
            return f;
        }
        static void VerifyStorage(TaiChiFootwork f)
        {
            string previous=LocalGameDatabase.VerificationPath;
            var go=new GameObject("Camera storage verification");
            try
            {
                LocalGameDatabase.Close();
                LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/FYP2/PoseResearch/test-"+Guid.NewGuid().ToString("N")+".db");
                string id=Guid.NewGuid().ToString("N"); string owner=LocalGameDatabase.ActiveProfile.id;
                var record=new SessionResult { sessionId=id,profileId=owner,gameId="tai_chi",culture="Chinese",
                    completedAt=DateTime.UtcNow.ToString("o"),appVersion=Application.version,score=100,completedStages=6,totalStages=6,motionCapture=f.Metrics() };
                var store=go.AddComponent<SessionResultStore>();
                store.Save(record);store.Save(record);LocalGameDatabase.Close();
                var rows=LocalGameDatabase.History("tai_chi",10,owner);
                Check("SQLite round trip preserves measured drills, coverage and a single session",
                    rows.Count==1 && rows[0].sessionId==id && JToken.DeepEquals(rows[0].details["motionCapture"],record.motionCapture)
                    && rows[0].score==100 && (int)record.motionCapture["matchedDrills"]==1);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=previous;
            }
        }
    }
}
#endif
