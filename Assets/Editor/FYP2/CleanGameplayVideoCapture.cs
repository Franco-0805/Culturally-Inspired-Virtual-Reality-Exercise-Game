#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FYP2.Dragon;
using FYP2.Hub;
using FYP2.Lantern;
using FYP2.LocalData;
using FYP2.Shared;
using FYP2.TaiChi;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    /// <summary>
    /// Captures clean, fullscreen, human-paced 1600x900 @ 25 FPS Play Mode gameplay across all four
    /// FYP2 scenes (Main Scene, Dragon Boat, Lantern Riddles, Tai Chi Practice) with zero editor overlays.
    /// </summary>
    public static class CleanGameplayVideoCapture
    {
        const string PendingKey = "FYP2.CleanDemoCapture.Pending";
        const string ModeKey    = "FYP2.CleanDemoCapture.Mode";
        const int Width = 1600, Height = 900, Fps = 25;
        const BindingFlags PrivInst = BindingFlags.Instance | BindingFlags.NonPublic;

        static readonly string OutputRoot = Path.GetFullPath("../Monitoring_FYP2/build/clean-demo-capture");
        static readonly FieldInfo LeftStateField  = typeof(XRDeviceSimulator).GetField("m_LeftControllerState", PrivInst);
        static readonly FieldInfo RightStateField = typeof(XRDeviceSimulator).GetField("m_RightControllerState", PrivInst);
        static readonly FieldInfo LeftDevField    = typeof(XRDeviceSimulator).GetField("m_LeftControllerDevice", PrivInst);
        static readonly FieldInfo RightDevField   = typeof(XRDeviceSimulator).GetField("m_RightControllerDevice", PrivInst);
        static readonly FieldInfo HmdStateField   = typeof(XRDeviceSimulator).GetField("m_HMDState", PrivInst);
        static readonly FieldInfo HmdDevField     = typeof(XRDeviceSimulator).GetField("m_HMDDevice", PrivInst);
        static readonly FieldInfo TargetDevField  = typeof(XRDeviceSimulator).GetField("m_TargetedDeviceInput", PrivInst);

        static Stack<IEnumerator> stack;
        static RenderTexture rt;
        static Texture2D tex;
        static int lastFrame;
        static int moduleFrameIndex;
        static string oldDbPath;
        static bool oldRunInBg, oldLang;
        static XRDeviceSimulator sim;

        [InitializeOnLoadMethod]
        static void Install()
        {
            EditorApplication.playModeStateChanged -= OnPlayChanged;
            EditorApplication.playModeStateChanged += OnPlayChanged;
        }

        [MenuItem("Tools/FYP2/Record Clean 4-Scene Demo Video Frames")]
        public static void Run() => StartCapture("all", "Assets/Scenes_dst/Main Menu Scence.unity", true);

        public static void RunTail() => StartCapture("tail", "Assets/Scenes_dst/DragonBoat.unity", false);

        public static void RunTaiChiOnly() => StartCapture("taichi", "Assets/Scenes_dst/TaiChiPractice.unity", false);

        public static void RunFixed234() => StartCapture("m234", "Assets/Scenes_dst/DragonBoat.unity", false);

        static void StartCapture(string mode, string firstScene, bool wipeRoot)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before starting video capture.");
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty) EditorSceneManager.SaveScene(active);

            if (wipeRoot && Directory.Exists(OutputRoot)) Directory.Delete(OutputRoot, true);
            Directory.CreateDirectory(OutputRoot);
            File.WriteAllText(Path.Combine(OutputRoot, "status.txt"), DateTime.Now.ToString("HH:mm:ss") + " STARTING CLEAN RECORDING (" + mode + ")\n");

            EditorSceneManager.OpenScene(firstScene);
            SessionState.SetString(ModeKey, mode);
            SessionState.SetBool(PendingKey, true);
            SessionState.SetBool(EditorXRInputMode.ForceSimulation, true);
            EditorApplication.isPlaying = true;
        }

        static void OnPlayChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false)) return;
            SessionState.SetBool(PendingKey, false);

            oldRunInBg = Application.runInBackground;
            oldLang = SessionLanguage.IsChinese;
            oldDbPath = LocalGameDatabase.VerificationPath;
            Application.runInBackground = true;
            LocalGameDatabase.Close();
            LocalGameDatabase.VerificationPath = Path.GetFullPath("Library/FYP2/CleanDemoDb/" + Guid.NewGuid().ToString("N") + "/demo.db");

            rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            rt.Create();
            tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);

            lastFrame = -1;
            stack = new Stack<IEnumerator>();
            stack.Push(RecordAllFourModules());
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.isPaused) EditorApplication.isPaused = false;
            if (lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;

            try
            {
                while (stack != null && stack.Count > 0)
                {
                    var top = stack.Peek();
                    if (!top.MoveNext()) { stack.Pop(); continue; }
                    if (top.Current is IEnumerator nested) { stack.Push(nested); continue; }
                    return;
                }
                Finish("PASS ALL 4 MODULES RECORDED");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Finish("FAIL\n" + ex);
            }
        }

        static void Finish(string summary)
        {
            EditorApplication.update -= Tick;
            stack = null;
            if (rt) { rt.Release(); Object.DestroyImmediate(rt); rt = null; }
            if (tex) { Object.DestroyImmediate(tex); tex = null; }
            SessionLanguage.SetChinese(oldLang);
            LocalGameDatabase.Close();
            LocalGameDatabase.VerificationPath = oldDbPath;
            Application.runInBackground = oldRunInBg;
            LogStatus(summary);
            EditorApplication.isPlaying = false;
        }

        static void LogStatus(string line)
        {
            Directory.CreateDirectory(OutputRoot);
            File.AppendAllText(Path.Combine(OutputRoot, "status.txt"), DateTime.Now.ToString("HH:mm:ss") + " " + line + "\n");
        }

        static IEnumerator RecordAllFourModules()
        {
            string mode = SessionState.GetString(ModeKey, "all");
            if (mode == "taichi")
            {
                yield return RecordModule4TaiChi();
            }
            else if (mode == "m234")
            {
                yield return RecordModule2DragonBoat();
                yield return RecordModule3LanternRiddles();
                yield return RecordModule4TaiChi();
            }
            else if (mode == "tail")
            {
                yield return RecordModule2DragonBoat();
                yield return RecordModule4TaiChi();
            }
            else
            {
                yield return RecordModule1MainScene();
                yield return RecordModule2DragonBoat();
                yield return RecordModule3LanternRiddles();
                yield return RecordModule4TaiChi();
            }
        }

        // =========================================================================
        // MODULE 1: MAIN SCENE (CULTURAL PARK + META QUEST 3S CONTROLLERS + WRIST MENU)
        // ~16 seconds continuous authentic POV
        // =========================================================================
        static IEnumerator RecordModule1MainScene()
        {
            yield return WaitFor(() => Object.FindObjectOfType<CulturalHubController>()?.HasModal == true, "Hub init");
            sim = DragonHudVerification.IsolateSimulator();
            SessionLanguage.SetChinese(false);

            var hub = Object.FindObjectOfType<CulturalHubController>();
            var profile = LocalGameDatabase.CreateProfile("Player 1");
            hub.Refresh();
            hub.ShowProfiles();
            yield return null; yield return null;

            var leftCtrl  = hub.rig.GetComponentsInChildren<ActionBasedController>(true).First(c => c.name == "Left Controller");
            var rightCtrl = hub.rig.GetComponentsInChildren<ActionBasedController>(true).First(c => c.name == "Right Controller");
            var chooseBtn = Object.FindObjectsOfType<Button>().FirstOrDefault(b => b.name == "Choose " + profile.id && b.interactable);
            var portal    = hub.portals.Single(p => p.gameId == "lantern_riddle");
            var walkEnd   = portal.approach.position - Vector3.right * 2.25f + Vector3.up * 0.12f;
            var walkStart = walkEnd - Vector3.right * 2.10f;

            string dir = Path.Combine(OutputRoot, "mod1_main_scene");
            Directory.CreateDirectory(dir);
            moduleFrameIndex = 0;

            bool choseProfile = false;
            bool openedWrist  = false;
            bool closedWrist  = false;
            bool enteredPortal = false;

            // 16.0 seconds @ 25 FPS = 400 frames
            yield return CaptureTimedClip(dir, 16.0f, (t) =>
            {
                if (!hub || !hub.head) return default;
                var head = hub.head;
                Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Vector3 right = Vector3.Cross(Vector3.up, fwd);

                // Phase A (0 - 3.2s): Profile selection with Meta Quest 3S controllers clearly visible
                if (t < 3.2f)
                {
                    Vector3 lPos = head.position - right * 0.21f - Vector3.up * 0.24f + fwd * 0.42f + Vector3.up * Mathf.Sin(t * 2.1f) * 0.008f;
                    Vector3 rPos = head.position + right * 0.20f - Vector3.up * 0.22f + fwd * 0.44f + Vector3.up * Mathf.Cos(t * 1.9f) * 0.008f;
                    Quaternion lRot = Quaternion.LookRotation(fwd + right * 0.08f + Vector3.down * 0.06f);
                    Quaternion rRot = chooseBtn
                        ? Quaternion.LookRotation((chooseBtn.transform.position - rPos).normalized)
                        : Quaternion.LookRotation(fwd);
                    bool click = t >= 2.2f && t < 2.6f;
                    DriveCtrl(leftCtrl, true, lPos, lRot, 0f, 0f, false);
                    DriveCtrl(rightCtrl, false, rPos, rRot, 0f, click ? 1f : 0f, false);
                    if (t >= 2.45f && !choseProfile)
                    {
                        choseProfile = true;
                        if (chooseBtn) chooseBtn.onClick.Invoke();
                        else hub.CloseMenu();
                    }
                    return new CamOverride { active = false };
                }

                // Phase B (3.2 - 9.0s): Raise Left Quest 3S controller -> golden ring on Menu button -> open Wrist Menu!
                if (t < 9.0f)
                {
                    float raise = Smooth01(3.2f, 4.6f, t);
                    float lower = Smooth01(8.2f, 9.0f, t);
                    float lift = raise * (1f - lower);

                    Vector3 lPos = head.position - right * Mathf.Lerp(0.22f, 0.16f, lift)
                                 - Vector3.up * Mathf.Lerp(0.32f, 0.21f, lift)
                                 + fwd * Mathf.Lerp(0.38f, 0.44f, lift)
                                 + Vector3.up * Mathf.Sin(t * 2.0f) * 0.005f;
                    Vector3 rPos = head.position + right * 0.21f - Vector3.up * 0.25f + fwd * 0.42f
                                 + Vector3.up * Mathf.Cos(t * 1.8f) * 0.006f;

                    // Angle left controller slightly inward & toward eyes so jet-black faceplate & Menu button look crisp
                    Quaternion lRot = Quaternion.LookRotation((fwd + right * 0.14f + Vector3.up * 0.08f).normalized);
                    Quaternion rRot = Quaternion.LookRotation((fwd - right * 0.10f + Vector3.down * 0.05f).normalized);

                    bool pressMenuOpen  = t >= 5.3f && t < 5.55f;
                    bool pressMenuClose = t >= 7.85f && t < 8.10f;
                    if (t >= 5.55f) openedWrist = true;
                    if (t >= 8.10f) closedWrist = true;

                    DriveCtrl(leftCtrl, true, lPos, lRot, 0f, 0f, pressMenuOpen || pressMenuClose);
                    DriveCtrl(rightCtrl, false, rPos, rRot, 0f, 0f, false);

                    // Subtle human head tilt down slightly to look at left controller, then up at wrist palette
                    float pitch = Mathf.Lerp(14f, openedWrist && !closedWrist ? 4f : 12f, Smooth01(5.2f, 6.2f, t));
                    float yawOff = Mathf.Lerp(-8f, -4f, Smooth01(5.2f, 6.5f, t)) + Mathf.Sin(t * 1.1f) * 1.2f;
                    return new CamOverride { active = true, pitchDeg = pitch, yawDeg = yawOff, fov = 72f };
                }

                // Phase C (9.0 - 16.0s): Natural walk along sunlit wooden walkway toward Lantern Riddles portal -> confirm Enter!
                {
                    if (!hub || !hub.rig || !hub.head || enteredPortal)
                        return new CamOverride { active = false };

                    float walkT = Smooth01(9.2f, 13.0f, t);
                    Vector3 rigPos = Vector3.Lerp(walkStart, walkEnd, walkT);
                    float walkBob = (t >= 9.2f && t <= 13.0f) ? Mathf.Sin((t - 9.2f) * 9.5f) * 0.012f : 0f;
                    SessionRig.Recenter(hub.rig, hub.head, rigPos + Vector3.up * walkBob, 90f);

                    Vector3 hFwd = Vector3.right;
                    Vector3 hRight = Vector3.back;
                    Vector3 lPos = hub.head.position - hRight * 0.22f - Vector3.up * 0.27f + hFwd * 0.42f;
                    Vector3 rPos = hub.head.position + hRight * 0.20f - Vector3.up * 0.24f + hFwd * 0.44f;
                    Quaternion lRot = Quaternion.LookRotation((hFwd + hRight * 0.05f + Vector3.down * 0.08f).normalized);
                    Quaternion rRot = (portal.IsOpen && portal.enterButton)
                        ? Quaternion.LookRotation((portal.enterButton.transform.position - rPos).normalized)
                        : Quaternion.LookRotation(hFwd);

                    bool clickEnter = t >= 14.3f && t < 14.7f;
                    if (!enteredPortal)
                    {
                        DriveCtrl(leftCtrl, true, lPos, lRot, 0f, 0f, false);
                        DriveCtrl(rightCtrl, false, rPos, rRot, 0f, clickEnter ? 1f : 0f, false);
                    }

                    if (t >= 14.55f && !enteredPortal && portal.IsOpen && portal.enterButton)
                    {
                        enteredPortal = true;
                        portal.enterButton.onClick.Invoke();
                    }
                    return new CamOverride { active = true, pitchDeg = 3f + Mathf.Sin(t * 1.5f) * 1.0f, yawDeg = Mathf.Sin(t * 0.9f) * 2.0f, fov = 74f };
                }
            });

            LogStatus($"mod1_main_scene captured {moduleFrameIndex} frames");
        }

        // =========================================================================
        // MODULE 2: DRAGON BOAT (DOCK + DRUMMING ACTION + ROWING ACTION)
        // ~22 seconds continuous authentic POV with cuffed realistic VR hands
        // =========================================================================
        static IEnumerator RecordModule2DragonBoat()
        {
            yield return WaitFor(() => !SceneTravel.IsBusy, "Wait prior scene travel", 60);
            if (SceneManager.GetActiveScene().name != "DragonBoat")
                SceneTravel.Load("DragonBoat", "dragonboat");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "DragonBoat" && !SceneTravel.IsBusy, "DragonBoat load", 60);
            yield return WaitFor(() => Object.FindObjectOfType<DragonBoatFestival>() &&
                Object.FindObjectsOfType<Button>().Any(b => b.name == "Drumming mode"), "DragonBoat init", 30);

            sim = DragonHudVerification.IsolateSimulator();
            SessionLanguage.SetChinese(false);
            var dragon = Object.FindObjectOfType<DragonBoatFestival>();
            foreach (var c in Object.FindObjectsOfType<ActionBasedController>()) { c.enableInputTracking = false; c.enabled = false; }
            yield return null; yield return null;

            string dir = Path.Combine(OutputRoot, "mod2_dragon_boat");
            Directory.CreateDirectory(dir);
            moduleFrameIndex = 0;

            // Clip 2A (3.6s): Standing on sunlit dock with cuffed VR hands resting naturally -> select Drumming mode
            var drumBtn = Object.FindObjectsOfType<Button>().FirstOrDefault(b => b.name == "Drumming mode");
            bool selectedDrum = false;
            yield return CaptureTimedClip(dir, 3.6f, (t) =>
            {
                Vector3 headP = dragon.head.position;
                Vector3 fwd = dragon.head.forward;
                Vector3 rgt = dragon.head.right;
                dragon.leftHand.SetPositionAndRotation(
                    headP - rgt * 0.21f - Vector3.up * 0.25f + fwd * 0.42f + Vector3.up * Mathf.Sin(t * 2f) * 0.008f,
                    Quaternion.LookRotation((fwd + rgt * 0.08f).normalized));
                Vector3 rHandP = headP + rgt * 0.19f - Vector3.up * 0.22f + fwd * 0.43f + Vector3.up * Mathf.Cos(t * 2f) * 0.008f;
                Quaternion rHandR = (drumBtn && t > 1.4f)
                    ? Quaternion.LookRotation((drumBtn.transform.position - rHandP).normalized)
                    : Quaternion.LookRotation((fwd - rgt * 0.08f).normalized);
                dragon.rightHand.SetPositionAndRotation(rHandP, rHandR);

                if (t >= 2.6f && !selectedDrum)
                {
                    selectedDrum = true;
                    dragon.SelectMode(DragonRaceMode.Drumming);
                }
                return new CamOverride { active = true, pitchDeg = 4f + Mathf.Sin(t * 1.2f) * 1.2f, yawDeg = Mathf.Sin(t * 0.8f) * 2.5f, fov = 76f };
            });

            // Start Drumming Race and wait cleanly past 3-2-1 countdown into live racing!
            dragon.StartRace();
            yield return WaitFor(() => dragon.Phase == DragonRacePhase.Racing, "Drumming countdown", 12);

            // Hide idle UI ray visuals while actively drumming / rowing so zero stray laser beams cross the river
            var rayLines = Object.FindObjectsOfType<XRInteractorLineVisual>(true);
            foreach (var rl in rayLines) rl.enabled = false;

            // Clip 2B (10.4s): Live Sarawak River Drumming action — CORRECT Left (+Z) / Right (-Z) hands, smooth C1 beat curve (ZERO twitching!), zero stick clipping!
            yield return CaptureTimedClip(dir, 10.4f, (t) =>
            {
                float clock = dragon.Elapsed;
                float beat = 60f / dragon.Stage.bpm;
                for (int i = 0; i < 2; i++)
                {
                    bool isLeft = (i == 0);
                    var hand = isLeft ? dragon.leftHand : dragon.rightHand;
                    var stick = isLeft ? dragon.leftStick : dragon.rightStick;

                    // Continuous C1 smooth raise-and-strike Gaussian wave alternating cleanly on even (left) & odd (right) beats!
                    float u = Mathf.Repeat(clock / (2f * beat) + (isLeft ? 0f : 0.5f), 1f);
                    float distFromBeat = Mathf.Min(u, 1f - u);
                    float strikeDip = Mathf.Exp(-Mathf.Pow(distFromBeat / 0.115f, 2f));
                    float y = Mathf.Lerp(0.21f, -0.014f, strikeDip);

                    // Facing +X (Vector3.right): LEFT is +Z (+0.11f), RIGHT is -Z (-0.11f) -> anatomically true left/right hands!
                    float lateralZ = isLeft ? 0.11f : -0.11f;
                    hand.position = dragon.drumTop.position - Vector3.right * 0.285f + Vector3.up * y + Vector3.forward * lateralZ;
                    hand.rotation = Quaternion.LookRotation((Vector3.right + Vector3.down * Mathf.Lerp(0.06f, 0.30f, strikeDip)).normalized);

                    // Keep drumstick seated inside the clenched palm cavity on the exact render frame (zero lag/clipping!)
                    if (stick)
                    {
                        Vector3 gripOffset = new Vector3(isLeft ? 0.011f : -0.011f, -0.024f, 0.142f);
                        stick.SetPositionAndRotation(hand.TransformPoint(gripOffset), hand.rotation * Quaternion.Euler(90f, 0f, 0f));
                    }
                }
                float swayYaw = Mathf.Sin(t * 0.7f) * 3.8f;
                float pitch = Mathf.Lerp(16f, 12f, Smooth01(0f, 3f, t)) + Mathf.Sin(t * 1.8f) * 0.8f;
                return new CamOverride { active = true, pitchDeg = pitch, yawDeg = swayYaw, fov = 80f, worldForwardOverride = Vector3.right };
            });

            // Switch seamlessly to Rowing Practice on the river!
            dragon.ShowSelection();
            yield return null;
            dragon.SelectMode(DragonRaceMode.Rowing);
            dragon.SelectStage(0);
            dragon.BeginPractice();
            yield return WaitFor(() => dragon.Phase == DragonRacePhase.Practice && dragon.playerPaddle.gameObject.activeSelf, "Rowing practice", 10);

            // Hold simulated grips = 1.0 so BOTH hands curl firmly around cedar paddle & drive genuine propulsion!
            SetSimGrip(true, 1f);
            SetSimGrip(false, 1f);

            // Clip 2C (8.0s): Live two-handed Rowing strokes with water splashes and forward boat glide!
            yield return CaptureTimedClip(dir, 8.0f, (t) =>
            {
                SetSimGrip(true, 1f);
                SetSimGrip(false, 1f);
                float phase = Mathf.Repeat(t / (60f / dragon.Stage.bpm) + 0.10f, 1f);
                float pull = phase < 0.48f
                    ? Mathf.Lerp(0.42f, -0.34f, Smooth01(0f, 0.48f, phase))
                    : Mathf.Lerp(-0.34f, 0.42f, Smooth01(0.48f, 1f, phase));
                var blade = dragon.paddles[0];
                float surfaceY = blade.waterTransform ? blade.waterTransform.position.y : blade.waterSurfaceY;
                float dip = phase < 0.48f ? 0.64f : Mathf.Lerp(0.64f, 1.12f, Mathf.Sin(Mathf.InverseLerp(0.48f, 1f, phase) * Mathf.PI));
                // Frame right gunwale cleanly so both cuffed VR hands gripping the cedar paddle & water splashes stay prominent!
                Vector3 lower = new Vector3(dragon.head.position.x + 0.22f + pull * 0.85f, surfaceY + dip, dragon.head.position.z - 0.66f);
                Vector3 upper = lower + new Vector3(0.02f, 0.36f, 0.20f);
                Quaternion handRot = Quaternion.LookRotation((Vector3.right + Vector3.back * 0.28f + Vector3.down * 0.18f).normalized);
                dragon.rightHand.SetPositionAndRotation(lower, handRot);
                dragon.leftHand.SetPositionAndRotation(upper, handRot);

                return new CamOverride { active = true, pitchDeg = 27f, yawDeg = 46f + Mathf.Sin(t * 1.1f) * 3f, fov = 82f, worldForwardOverride = Vector3.right };
            });
            foreach (var rl in rayLines) if (rl) rl.enabled = true;
            SetSimGrip(true, 0f);
            SetSimGrip(false, 0f);

            LogStatus($"mod2_dragon_boat captured {moduleFrameIndex} frames");
        }

        // =========================================================================
        // MODULE 3: LANTERN RIDDLES (PEDESTAL TORCH + PROMENADE + WICK + RIDDLE + KONGMING SKY LANTERN)
        // ~21 seconds continuous authentic POV
        // =========================================================================
        static IEnumerator RecordModule3LanternRiddles()
        {
            SceneTravel.Load("LanternRiddles", "lantern_riddle");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "LanternRiddles" && !SceneTravel.IsBusy, "Lantern load", 60);
            yield return WaitFor(() => Object.FindObjectOfType<LanternGardenGame>() &&
                Object.FindObjectOfType<LanternGardenGame>().stations.All(s => s.Panel), "Lantern init", 30);

            sim = DragonHudVerification.IsolateSimulator();
            SessionLanguage.SetChinese(false);
            var garden = Object.FindObjectOfType<LanternGardenGame>();
            var guide = garden.GetComponent<LanternFestivalGuide>();
            var leftCtrl  = garden.playerRig.GetComponentsInChildren<ActionBasedController>(true).First(c => c.name == "Left Controller");
            var rightCtrl = garden.playerRig.GetComponentsInChildren<ActionBasedController>(true).First(c => c.name == "Right Controller");

            garden.flow.BeginPlaying();
            // Enforce exact normal human standing eye height (~1.62m above floor, ZERO giant offset from prior scenes!)
            ResetHmdEyeHeight(garden.playerRig, 1.62f);
            SessionRig.Recenter(garden.playerRig, garden.head, garden.spawnPosition, 0f);
            yield return null; yield return null;
            ResetHmdEyeHeight(garden.playerRig, 1.62f);
            SessionRig.Recenter(garden.playerRig, garden.head, garden.spawnPosition, 0f);
            LogStatus($"mod3_lantern_riddles standing eye Y = {garden.head.position.y:F2}m");

            var st0 = garden.stations[0];
            Vector3 pedestalLookPos = guide.torch ? guide.torch.transform.position : (guide.npc.position + Vector3.up * 1.0f);
            Vector3 walkStart = garden.spawnPosition;
            Vector3 walkTarget = st0.transform.position + Vector3.back * 1.80f + Vector3.right * 0.15f;
            walkTarget.y = garden.spawnPosition.y;

            string dir = Path.Combine(OutputRoot, "mod3_lantern_riddles");
            Directory.CreateDirectory(dir);
            moduleFrameIndex = 0;

            bool tookTorch = false;
            bool openedRiddle = false;
            bool answeredCorrect = false;

            // 21.0 seconds continuous first-person moonlit promenade loop!
            yield return CaptureTimedClip(dir, 21.0f, (t) =>
            {
                // Phase A (0 - 5.5s): Normal eye-height entrance view matching in-game perspective -> turn smoothly toward Master Lin & sculpted torch pedestal -> take torch!
                if (t < 5.5f)
                {
                    Vector3 toPed = pedestalLookPos - garden.head.position;
                    float pedYaw = Mathf.Atan2(toPed.x, toPed.z) * Mathf.Rad2Deg;
                    float yaw = Mathf.Lerp(0f, pedYaw * 0.85f, Smooth01(1.2f, 3.0f, t));
                    float pitch = Mathf.Lerp(1f, 5f, Smooth01(1.2f, 3.0f, t));
                    SessionRig.Recenter(garden.playerRig, garden.head, walkStart, yaw);

                    Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    Vector3 rgt = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                    Vector3 lPos = garden.head.position - rgt * 0.24f - Vector3.up * 0.23f + fwd * 0.44f;
                    Vector3 rPos = garden.head.position + rgt * 0.22f - Vector3.up * 0.25f + fwd * 0.43f;
                    Quaternion lRot = Quaternion.LookRotation((fwd + Vector3.up * 0.08f).normalized);
                    Quaternion rRot = (guide.takeButton && !tookTorch && t > 2.8f)
                        ? Quaternion.LookRotation((guide.takeButton.transform.position - rPos).normalized)
                        : Quaternion.LookRotation(fwd);

                    if (t >= 3.9f && !tookTorch)
                    {
                        tookTorch = true;
                        guide.TakeTorch();
                    }
                    DriveCtrl(leftCtrl, true, lPos, lRot, tookTorch ? 1f : 0f, 0f, false);
                    DriveCtrl(rightCtrl, false, rPos, rRot, 0f, (t >= 3.7f && t < 4.1f) ? 1f : 0f, false);
                    return new CamOverride { active = true, pitchDeg = pitch, yawDeg = Mathf.Sin(t * 1.1f) * 1.2f, fov = 74f };
                }

                // Phase B (5.5 - 10.5s): Smooth walk along curved stone promenade carrying glowing torch to Station 01!
                if (t < 10.5f)
                {
                    float w = Smooth01(5.6f, 10.1f, t);
                    Vector3 pos = Vector3.Lerp(walkStart, walkTarget, w);
                    float bob = Mathf.Sin((t - 5.6f) * 8.5f) * 0.011f * (1f - Smooth01(9.6f, 10.2f, t));
                    Vector3 toSt = st0.transform.position - pos;
                    float stYaw = Mathf.Atan2(toSt.x, toSt.z) * Mathf.Rad2Deg;
                    Vector3 toPed = pedestalLookPos - walkStart;
                    float pedYaw = Mathf.Atan2(toPed.x, toPed.z) * Mathf.Rad2Deg;
                    float yaw = Mathf.LerpAngle(pedYaw, stYaw, Smooth01(5.5f, 7.2f, t));
                    SessionRig.Recenter(garden.playerRig, garden.head, pos + Vector3.up * bob, yaw);

                    Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    Vector3 rgt = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                    Vector3 lPos = garden.head.position - rgt * 0.25f - Vector3.up * 0.20f + fwd * 0.48f + Vector3.up * Mathf.Sin(t * 3f) * 0.012f;
                    Vector3 rPos = garden.head.position + rgt * 0.24f - Vector3.up * 0.28f + fwd * 0.40f;
                    DriveCtrl(leftCtrl, true, lPos, Quaternion.LookRotation((fwd + Vector3.up * 0.14f).normalized), 1f, 0f, false);
                    DriveCtrl(rightCtrl, false, rPos, Quaternion.LookRotation(fwd), 0f, 0f, false);
                    return new CamOverride { active = true, pitchDeg = Mathf.Lerp(8f, 2f, w), yawDeg = Mathf.Sin(t * 1.0f) * 1.5f, fov = 74f };
                }

                // Phase C (10.5 - 13.0s): Sweep torch flame smoothly across lantern wick -> riddle unfolds!
                if (t < 13.0f)
                {
                    Vector3 toSt = st0.transform.position - walkTarget;
                    float yaw = Mathf.Atan2(toSt.x, toSt.z) * Mathf.Rad2Deg;
                    SessionRig.Recenter(garden.playerRig, garden.head, walkTarget, yaw);

                    Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    Vector3 rgt = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                    float sw = Smooth01(10.6f, 12.1f, t);
                    Vector3 restL = garden.head.position - rgt * 0.26f - Vector3.up * 0.20f + fwd * 0.46f;
                    Vector3 wickAim = st0.WickPosition - Vector3.up * 0.45f - fwd * 0.22f + rgt * Mathf.Lerp(-0.22f, 0.18f, sw);
                    float reach = Mathf.Sin(sw * Mathf.PI);
                    Vector3 lPos = Vector3.Lerp(restL, wickAim, reach * 0.72f);
                    Vector3 rPos = garden.head.position + rgt * 0.23f - Vector3.up * 0.24f + fwd * 0.42f;
                    DriveCtrl(leftCtrl, true, lPos, Quaternion.LookRotation((st0.WickPosition - lPos).normalized), 1f, 0f, false);
                    DriveCtrl(rightCtrl, false, rPos, Quaternion.LookRotation(fwd), 0f, 0f, false);

                    if (t >= 11.45f && !openedRiddle)
                    {
                        openedRiddle = true;
                        Vector3 wick = st0.WickPosition;
                        garden.TryOpenFromTorchSweep(wick - Vector3.right * 0.30f, wick + Vector3.right * 0.30f);
                    }
                    return new CamOverride { active = true, pitchDeg = 1f, yawDeg = 0f, fov = 74f };
                }

                // Phase D (13.0 - 21.0s): Right hand points at correct answer (auto index-finger pointing!), clicks -> lantern lights & Kongming lantern rises!
                {
                    Vector3 toSt = st0.transform.position - walkTarget;
                    float yaw = Mathf.Atan2(toSt.x, toSt.z) * Mathf.Rad2Deg;
                    SessionRig.Recenter(garden.playerRig, garden.head, walkTarget, yaw);

                    Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    Vector3 rgt = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                    Vector3 lPos = garden.head.position - rgt * 0.28f - Vector3.up * 0.22f + fwd * 0.45f;
                    Vector3 rPos = garden.head.position + rgt * 0.21f - Vector3.up * 0.20f + fwd * 0.44f;

                    var correctBtn = (st0.AnswerButtons != null && st0.riddle != null)
                        ? st0.AnswerButtons[st0.riddle.correctAnswer]
                        : null;
                    Quaternion rRot = (correctBtn && !answeredCorrect)
                        ? Quaternion.LookRotation((correctBtn.transform.position - rPos).normalized)
                        : Quaternion.LookRotation((fwd + Vector3.up * 0.12f).normalized);

                    bool clickAns = t >= 15.6f && t < 16.0f;
                    DriveCtrl(leftCtrl, true, lPos, Quaternion.LookRotation((fwd + Vector3.up * 0.10f).normalized), 1f, 0f, false);
                    DriveCtrl(rightCtrl, false, rPos, rRot, 0f, clickAns ? 1f : 0f, false);

                    if (t >= 15.85f && !answeredCorrect && correctBtn)
                    {
                        answeredCorrect = true;
                        correctBtn.onClick.Invoke();
                    }

                    // Gently tilt gaze upward after solving so the rising golden Kongming sky lantern & lit red lantern shine!
                    float lookUp = Mathf.Lerp(2f, -15f, Smooth01(16.4f, 20.4f, t));
                    return new CamOverride { active = true, pitchDeg = lookUp, yawDeg = Mathf.Sin(t * 0.9f) * 1.5f, fov = 74f };
                }
            });

            LogStatus($"mod3_lantern_riddles captured {moduleFrameIndex} frames");
        }

        // =========================================================================
        // MODULE 4: TAI CHI PRACTICE (QINGCHENG SANCTUARY + CLEAN BRIEFING + MASTER + MIRROR + FLUID AIR RIPPLES)
        // ~22 seconds continuous authentic POV
        // =========================================================================
        static IEnumerator RecordModule4TaiChi()
        {
            SceneTravel.Load("TaiChiPractice", "tai_chi");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "TaiChiPractice" && !SceneTravel.IsBusy, "TaiChi load", 60);
            yield return WaitFor(() =>
            {
                var g = Object.FindObjectOfType<TaiChiPracticeGame>();
                return g && g.PracticePanel && g.leftController && g.leftController.model && g.rightController && g.rightController.model;
            }, "TaiChi init", 30);

            sim = DragonHudVerification.IsolateSimulator();
            SessionLanguage.SetChinese(false);
            var tai = Object.FindObjectOfType<TaiChiPracticeGame>();
            ResetHmdEyeHeight(tai.playerRig, 1.62f);
            yield return null; yield return null;
            ResetHmdEyeHeight(tai.playerRig, 1.62f);
            LogStatus($"mod4_tai_chi standing eye Y = {tai.head.position.y:F2}m");

            string dir = Path.Combine(OutputRoot, "mod4_tai_chi");
            Directory.CreateDirectory(dir);
            moduleFrameIndex = 0;

            // Clip 4A (3.4s): Wet Qingcheng mountain sanctuary Briefing UI (ZERO waterfall bleed-through!) + cuffed VR hands
            var startBtn = tai.sessionPanel.PrimaryButton;
            yield return CaptureTimedClip(dir, 3.4f, (t) =>
            {
                Vector3 fwd = Vector3.ProjectOnPlane(tai.head.forward, Vector3.up).normalized;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Vector3 rgt = Vector3.Cross(Vector3.up, fwd);
                Vector3 lPos = tai.head.position - rgt * 0.22f - Vector3.up * 0.26f + fwd * 0.42f + Vector3.up * Mathf.Sin(t * 1.9f) * 0.007f;
                Vector3 rPos = tai.head.position + rgt * 0.20f - Vector3.up * 0.24f + fwd * 0.43f + Vector3.up * Mathf.Cos(t * 1.7f) * 0.007f;
                Quaternion rRot = (startBtn && t > 1.5f)
                    ? Quaternion.LookRotation((startBtn.transform.position - rPos).normalized)
                    : Quaternion.LookRotation(fwd);
                DriveCtrl(tai.leftController, true, lPos, Quaternion.LookRotation(fwd), 0f, 0f, false);
                DriveCtrl(tai.rightController, false, rPos, rRot, 0f, (t >= 2.7f && t < 3.1f) ? 1f : 0f, false);
                return new CamOverride { active = true, pitchDeg = 1f + Mathf.Sin(t * 1.0f) * 1.0f, yawDeg = Mathf.Sin(t * 0.8f) * 1.8f, fov = 74f };
            });

            // Enter live practice seamlessly via Tutorial -> Camera Setup -> "Controllers only"!
            tai.flow.ShowTutorial();
            yield return null;
            tai.sessionPanel.PrimaryButton.onClick.Invoke();
            yield return null;
            if (tai.CameraSetupPanel)
            {
                var ctrlOnlyBtn = tai.CameraSetupPanel.transform.Find("Controllers only")?.GetComponent<Button>();
                if (ctrlOnlyBtn) ctrlOnlyBtn.onClick.Invoke();
            }
            if (tai.flow.Phase != SessionPhase.Playing)
                tai.flow.BeginPlaying();
            yield return null;

            // Clip 4B (4.6s): Watch Master position & start flowing in Qingcheng Sanctuary with Teaching Mirror + Waterfall behind!
            yield return CaptureTimedClip(dir, 4.6f, (t) =>
            {
                Vector3 fwd = Vector3.ProjectOnPlane(tai.head.forward, Vector3.up).normalized;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Vector3 rgt = Vector3.Cross(Vector3.up, fwd);
                // Graceful Tai Chi opening breath hand lift -> triggers delicate fluid air ripples immediately!
                float breath = Mathf.Sin(t * 1.35f);
                Vector3 lPos = tai.head.position - rgt * (0.24f + breath * 0.05f) - Vector3.up * (0.22f - breath * 0.07f) + fwd * 0.48f;
                Vector3 rPos = tai.head.position + rgt * (0.24f + breath * 0.05f) - Vector3.up * (0.22f - breath * 0.07f) + fwd * 0.48f;
                DriveCtrl(tai.leftController, true, lPos, Quaternion.LookRotation((fwd + rgt * 0.14f + Vector3.up * 0.10f).normalized), 0f, 0f, false);
                DriveCtrl(tai.rightController, false, rPos, Quaternion.LookRotation((fwd - rgt * 0.14f + Vector3.up * 0.10f).normalized), 0f, 0f, false);
                return new CamOverride { active = true, pitchDeg = 4f, yawDeg = Mathf.Sin(t * 0.7f) * 3.0f, fov = 76f };
            });

            // Wait smoothly until Matching stage (keep controllers actively tracked every frame so TaiChi positioning advances!)
            yield return WaitFor(() => tai.Stage == PracticeStage.Matching, "TaiChi Matching stage", 24f, () =>
            {
                Vector3 fwd = Vector3.ProjectOnPlane(tai.head.forward, Vector3.up).normalized;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Vector3 rgt = Vector3.Cross(Vector3.up, fwd);
                Vector3 lPos = tai.head.position - rgt * 0.24f - Vector3.up * 0.20f + fwd * 0.48f;
                Vector3 rPos = tai.head.position + rgt * 0.24f - Vector3.up * 0.20f + fwd * 0.48f;
                DriveCtrl(tai.leftController, true, lPos, Quaternion.LookRotation(fwd), 0f, 0f, false);
                DriveCtrl(tai.rightController, false, rPos, Quaternion.LookRotation(fwd), 0f, 0f, false);
            });

            // Hide idle ray lines during active open-palm Tai Chi practice so hands & silky fluid ripples shine cleanly!
            var taiLines = Object.FindObjectsOfType<XRInteractorLineVisual>(true);
            foreach (var rl in taiLines) rl.enabled = false;

            // Clip 4C (14.0s): Live Tai Chi open-palm following through both glowing rings -> silky GPU fluid air ripples!
            Vector3 smoothL = tai.leftTarget.position;
            Vector3 smoothR = tai.rightTarget.position;
            yield return CaptureTimedClip(dir, 14.0f, (t) =>
            {
                Vector3 fwd = Vector3.ProjectOnPlane(tai.head.forward, Vector3.up).normalized;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Vector3 rgt = Vector3.Cross(Vector3.up, fwd);

                // Smooth sweeping Tai Chi open-palm arcs passing cleanly through both glowing targets AND generating silky GPU fluid air ripples!
                Vector3 arcL = rgt * Mathf.Sin(t * 2.1f) * 0.085f + Vector3.up * Mathf.Cos(t * 2.1f) * 0.065f;
                Vector3 arcR = rgt * Mathf.Sin(t * 2.1f + 0.9f) * 0.085f + Vector3.up * Mathf.Cos(t * 2.1f + 0.9f) * 0.065f;
                Vector3 goalL = tai.leftTarget.position + arcL;
                Vector3 goalR = tai.rightTarget.position + arcR;
                float k = 1f - Mathf.Exp(-7.5f * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
                smoothL = Vector3.Lerp(smoothL, goalL, k);
                smoothR = Vector3.Lerp(smoothR, goalR, k);

                Quaternion rotL = Quaternion.LookRotation((fwd + rgt * 0.18f + Vector3.up * 0.12f).normalized);
                Quaternion rotR = Quaternion.LookRotation((fwd - rgt * 0.18f + Vector3.up * 0.12f).normalized);
                DriveCtrl(tai.leftController, true, smoothL, rotL, 0f, 0f, false);
                DriveCtrl(tai.rightController, false, smoothR, rotR, 0f, 0f, false);

                // Frame Master + Teaching Mirror + Temple Bridge/Waterfall + both flowing open palms & silky fluid air ripples!
                return new CamOverride { active = true, pitchDeg = 12f + Mathf.Sin(t * 0.8f) * 1.5f, yawDeg = Mathf.Sin(t * 0.55f) * 3.5f, fov = 80f };
            });
            foreach (var rl in taiLines) if (rl) rl.enabled = true;

            LogStatus($"mod4_tai_chi captured {moduleFrameIndex} frames");
        }

        struct CamOverride
        {
            public bool active;
            public float pitchDeg;
            public float yawDeg;
            public float fov;
            public Vector3 worldForwardOverride;
        }

        static IEnumerator CaptureTimedClip(string dir, float durationSeconds, Func<float, CamOverride> update)
        {
            double start = Time.realtimeSinceStartupAsDouble;
            int clipFrames = Mathf.RoundToInt(durationSeconds * Fps);
            int localFrame = 0;
            byte[] lastJpg = null;

            while (localFrame < clipFrames)
            {
                float t = (float)(Time.realtimeSinceStartupAsDouble - start);
                CamOverride ov = update != null ? update(t) : default;
                yield return null;

                double elapsed = Time.realtimeSinceStartupAsDouble - start;
                int targetFrame = Math.Min(clipFrames - 1, (int)(elapsed * Fps));
                if (targetFrame >= localFrame)
                {
                    var cam = Camera.main;
                    if (cam) lastJpg = RenderFrameJpg(cam, ov);
                    if (lastJpg != null)
                    {
                        while (localFrame <= targetFrame)
                        {
                            File.WriteAllBytes(Path.Combine(dir, moduleFrameIndex.ToString("D5") + ".jpg"), lastJpg);
                            moduleFrameIndex++;
                            localFrame++;
                        }
                    }
                }
            }
        }

        static byte[] RenderFrameJpg(Camera cam, CamOverride ov)
        {
            Canvas.ForceUpdateCanvases();
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            var prevRot    = cam.transform.rotation;
            float prevFov  = cam.fieldOfView;
            try
            {
                if (ov.active)
                {
                    Quaternion baseRot = ov.worldForwardOverride.sqrMagnitude > 0.01f
                        ? Quaternion.LookRotation(ov.worldForwardOverride, Vector3.up)
                        : Quaternion.Euler(0f, prevRot.eulerAngles.y, 0f);
                    cam.transform.rotation = baseRot * Quaternion.Euler(ov.pitchDeg, ov.yawDeg, 0f);
                    if (ov.fov > 10f) cam.fieldOfView = ov.fov;
                }
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                tex.Apply(false);
                return ImageConversion.EncodeToJPG(tex, 91);
            }
            finally
            {
                cam.transform.rotation = prevRot;
                cam.fieldOfView = prevFov;
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
            }
        }

        static void DriveCtrl(ActionBasedController ctrl, bool isLeft, Vector3 worldPos, Quaternion worldRot, float grip, float trigger, bool menu)
        {
            if (!sim || !sim.isActiveAndEnabled || !ctrl || !ctrl.transform.parent) return;
            TargetDevField?.SetValue(sim, Enum.ToObject(TargetDevField.FieldType, 0));
            sim.leftControllerIsTracked = sim.rightControllerIsTracked = true;
            sim.leftControllerTrackingState = sim.rightControllerTrackingState = InputTrackingState.Position | InputTrackingState.Rotation;

            var field = isLeft ? LeftStateField : RightStateField;
            var devField = isLeft ? LeftDevField : RightDevField;
            if (field == null) return;

            var state = (XRSimulatedControllerState)field.GetValue(sim);
            state.devicePosition = ctrl.transform.parent.InverseTransformPoint(worldPos);
            state.deviceRotation = Quaternion.Inverse(ctrl.transform.parent.rotation) * worldRot;
            state.isTracked = true;
            state.trackingState = 3;
            state.grip = grip;
            state.trigger = trigger;
            state.buttons = 0;
            state.WithButton(ControllerButton.GripButton, grip > 0.5f);
            state.WithButton(ControllerButton.TriggerButton, trigger > 0.5f);
            state.WithButton(ControllerButton.MenuButton, menu);
            field.SetValue(sim, state);

            var dev = devField?.GetValue(sim) as UnityEngine.InputSystem.InputDevice;
            if (dev != null && dev.added) InputSystem.QueueStateEvent(dev, state);
        }

        static void SetSimGrip(bool isLeft, float grip)
        {
            if (!sim || !sim.isActiveAndEnabled) return;
            var field = isLeft ? LeftStateField : RightStateField;
            var devField = isLeft ? LeftDevField : RightDevField;
            if (field == null) return;
            var state = (XRSimulatedControllerState)field.GetValue(sim);
            state.isTracked = true;
            state.trackingState = 3;
            state.grip = grip;
            state.WithButton(ControllerButton.GripButton, grip > 0.5f);
            field.SetValue(sim, state);
            var dev = devField?.GetValue(sim) as UnityEngine.InputSystem.InputDevice;
            if (dev != null && dev.added) InputSystem.QueueStateEvent(dev, state);
        }

        static void ResetHmdEyeHeight(Transform rig, float eyeHeight)
        {
            if (sim && HmdStateField != null)
            {
                var hmd = (XRSimulatedHMDState)HmdStateField.GetValue(sim);
                hmd.devicePosition = Vector3.zero;
                hmd.centerEyePosition = Vector3.zero;
                hmd.leftEyePosition = Vector3.zero;
                hmd.rightEyePosition = Vector3.zero;
                hmd.deviceRotation = Quaternion.identity;
                hmd.centerEyeRotation = Quaternion.identity;
                hmd.isTracked = true;
                hmd.trackingState = 3;
                HmdStateField.SetValue(sim, hmd);
                var hDev = HmdDevField?.GetValue(sim) as UnityEngine.InputSystem.InputDevice;
                if (hDev != null && hDev.added) InputSystem.QueueStateEvent(hDev, hmd);
            }
            if (!rig) return;
            var origin = rig.GetComponent<XROrigin>();
            if (origin)
            {
                origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
                float camLocalY = origin.Camera ? origin.Camera.transform.localPosition.y : 0f;
                float neededOffset = Mathf.Clamp(eyeHeight - camLocalY, 0.05f, eyeHeight);
                origin.CameraYOffset = neededOffset;
                if (origin.CameraFloorOffsetObject)
                {
                    var off = origin.CameraFloorOffsetObject.transform.localPosition;
                    off.y = neededOffset;
                    origin.CameraFloorOffsetObject.transform.localPosition = off;
                }
            }
        }

        static float Smooth01(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        static IEnumerator WaitFor(Func<bool> cond, string label, float timeout = 35f, Action onTick = null)
        {
            double limit = Time.realtimeSinceStartupAsDouble + timeout;
            while (!cond())
            {
                if (Time.realtimeSinceStartupAsDouble > limit) throw new TimeoutException("Timed out waiting for: " + label);
                onTick?.Invoke();
                yield return null;
            }
        }
    }
}
#endif
