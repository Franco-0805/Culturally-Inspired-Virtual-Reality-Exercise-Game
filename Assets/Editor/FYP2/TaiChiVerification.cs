#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FYP2.Shared;
using FYP2.LocalData;
using FYP2.TaiChi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    public static class TaiChiVerification
    {
        const string Output = "Documentation/FYP2/TaiChi";
        const string Pending = "FYP2.TaiChiVerification.Pending";
        static IEnumerator sequence;
        static readonly List<string> checks = new List<string>();
        static bool oldLanguage, hadHistory;
        static string historyPath, originalHistory;
        static string oldDatabasePath;
        static XRDeviceSimulator simulator;
        static int lastFrame;
        static bool oldRunInBackground;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [InitializeOnLoadMethod]
        static void Install() { EditorApplication.playModeStateChanged -= OnPlay; EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("Tools/FYP2/Verify Tai Chi Practice In Play Mode")]
        public static void Run()
        {
            TaiChiRoutineVerification.Run();
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
            SessionState.SetBool(Pending, false); Begin();
        }
        static void Begin()
        {
            checks.Clear(); oldLanguage = SessionLanguage.IsChinese;
            oldRunInBackground = Application.runInBackground; Application.runInBackground = true; lastFrame = -1;
            sequence = Steps(); EditorApplication.update += Tick;
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.isPaused || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            try { if (sequence.MoveNext()) return; Finish(null); }
            catch (Exception exception) { Finish(exception); }
        }
        static void Assert(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            checks.Add("PASS " + name); File.WriteAllLines("Library/FYP2/tai-chi-progress.txt", checks);
        }
        static IEnumerator Steps()
        {
            double readyDeadline = EditorApplication.timeSinceStartup + 25;
            while (EditorApplication.timeSinceStartup < readyDeadline)
            {
                var ready = Object.FindObjectOfType<TaiChiPracticeGame>();
                if (ready && ready.PracticePanel && ready.leftController.model && ready.rightController.model && Object.FindObjectOfType<XRDeviceSimulator>()) break;
                yield return null;
            }
            for (int frame = 0; frame < 5; frame++) yield return null;
            var game = Object.FindObjectOfType<TaiChiPracticeGame>();
            Assert(game && game.poses.Length == 3, "The Tai Chi scene starts with three configured hand positions");
            var flow = game.flow; var panel = game.sessionPanel;
            var store = game.GetComponent<SessionResultStore>(); store.allowCloudSave = false;
            oldDatabasePath=LocalGameDatabase.VerificationPath;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/FYP2/GameplayVerification/"+Guid.NewGuid().ToString("N")+"/test.db");historyPath=store.LocalPath;
            simulator = Object.FindObjectOfType<XRDeviceSimulator>();
            Assert(simulator && game.leftController.model && game.rightController.model, "The existing simulator and both visible XR controller models stay active (simulator=" + !!simulator + ", left=" + !!game.leftController.model + ", right=" + !!game.rightController.model + ")");
            Assert(game.head.position.y > 1.4f && game.head.position.y < 2f, "The simulated player starts at standing eye height");
            var guideRig = game.guideRoot.GetComponent<TaiChiGuideRig>();
            var teacherMesh = game.guideRoot.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert(guideRig && guideRig.IsConfigured && teacherMesh && teacherMesh.sharedMesh.vertexCount > 1000 && teacherMesh.sharedMaterial.mainTexture,
                "The approved Village head is a textured skinned character with both arm chains configured");
            Assert(game.guideRoot.Find("Torso") == null && !GameObject.Find("Tai Chi - lightweight practice courtyard") && GameObject.Find("Chinese pavilion - Freepoly"),
                "Imported Chinese garden and teacher replace the active primitive prototypes");
            Assert(!game.playerRig.GetComponentsInChildren<TunnelingVignetteController>(true).Any(v => v.isActiveAndEnabled), "Movement vignette remains disabled");
            // Feed the actual simulator keyboard actions, rather than moving the scene transforms.
            Vector3 rightBefore = game.rightController.transform.position, leftBefore = game.leftController.transform.position, headBefore = game.head.position;
            double keyUntil = EditorApplication.timeSinceStartup + .3;
            while (EditorApplication.timeSinceStartup < keyUntil) { KeyboardInput(Key.Space, Key.D, Key.E, Key.W); yield return null; }
            KeyboardInput(); for (int frame = 0; frame < 4; frame++) yield return null;
            Vector3 rightDelta = game.rightController.transform.position - rightBefore;
            Assert(rightDelta.x > .01f && rightDelta.y > .01f && rightDelta.z > .01f && Vector3.Distance(game.leftController.transform.position, leftBefore) < .01f && Vector3.Distance(game.head.position, headBefore) < .01f, "Holding Space + D/E/W moves only the right controller in three position axes");
            leftBefore = game.leftController.transform.position; rightBefore = game.rightController.transform.position;
            keyUntil = EditorApplication.timeSinceStartup + .3;
            while (EditorApplication.timeSinceStartup < keyUntil) { KeyboardInput(Key.LeftShift, Key.A, Key.Q, Key.S); yield return null; }
            KeyboardInput(); for (int frame = 0; frame < 4; frame++) yield return null;
            Vector3 leftDelta = game.leftController.transform.position - leftBefore;
            Assert(leftDelta.x < -.01f && leftDelta.y < -.01f && leftDelta.z < -.01f && Vector3.Distance(game.rightController.transform.position, rightBefore) < .01f, "Holding Left Shift + A/Q/S moves only the left controller in three position axes");
            SessionLanguage.SetChinese(false); Capture(game, "01-briefing-en.png");
            var xrClick = PressWithSimulatedController(panel.LanguageButton, game);
            while (xrClick.MoveNext()) yield return xrClick.Current;
            Assert(SessionLanguage.IsChinese && panel.BodyText.text.Contains("三个"), "A native simulated trigger switches the Tai Chi introduction to Chinese"); Capture(game, "02-briefing-zh.png");
            SessionLanguage.SetChinese(false); Click(panel.PrimaryButton, game); Assert(flow.Phase == SessionPhase.Tutorial, "The shared tutorial opens");
            Click(panel.PrimaryButton, game);
            for (int frame = 0; frame < 5; frame++) yield return null;
            Assert(flow.AcceptsGameplay && game.Stage == PracticeStage.Demonstration && game.PracticePanel.gameObject.activeSelf && !panel.showCompactStatus, "Practice opens a clear demonstration card without the lantern status bar");
            Capture(game, "03-demonstration-en.png");
            Vector3 initialLeft = game.leftTarget.position;
            game.ChangeReach(-.1f);
            Assert(game.reachScale < 1 && Vector3.Distance(game.head.position, game.leftTarget.position) < Vector3.Distance(game.head.position, initialLeft), "Reach adjustment brings both goals closer");
            game.ChangeReach(.1f);
            SetHead(new Vector3(0, -.45f, 0));
            for (int frame = 0; frame < 5; frame++) yield return null;
            game.RecenterPose();
            Assert(Mathf.Abs(game.leftTarget.position.y - (game.head.position.y + game.poses[0].leftHand.y)) < .02f, "Recenter adapts target height to a seated player");
            SetHead(Vector3.zero);
            for (int frame = 0; frame < 5; frame++) yield return null;
            game.RecenterPose();
            SetHands(game, false, false);
            xrClick = PressWithSimulatedController(game.RecenterButton, game);
            while (xrClick.MoveNext()) yield return xrClick.Current;
            Assert(!game.PracticeButton.gameObject.activeSelf && game.HeldSeconds == 0, "The practice card has no START gate and native recenter input remains available");
            double until = EditorApplication.timeSinceStartup + .3;
            while (EditorApplication.timeSinceStartup < until) { SetHands(game, true, false); yield return null; }
            Assert(game.HeldSeconds == 0 && game.CompletedPoses == 0, "A single matching hand cannot complete a position");
            until = EditorApplication.timeSinceStartup + .4;
            while (EditorApplication.timeSinceStartup < until) { SetHands(game, true, true); yield return null; }
            Assert(game.HeldSeconds > .05f && game.HeldSeconds < game.requiredHoldSeconds, "Both tracked hands accumulate a continuous hold (hold=" + game.HeldSeconds + ", tracked=" + game.BothTracked + ", left=" + game.leftController.currentControllerState.isTracked + "/" + game.leftController.currentControllerState.inputTrackingState + ", right=" + game.rightController.currentControllerState.isTracked + "/" + game.rightController.currentControllerState.inputTrackingState + ", distances=" + Vector3.Distance(game.leftController.transform.position, game.leftTarget.position) + "/" + Vector3.Distance(game.rightController.transform.position, game.rightTarget.position) + ")");
            float held = game.HeldSeconds, elapsed = flow.DurationSeconds;
            flow.Pause(); until = EditorApplication.timeSinceStartup + .25;
            while (EditorApplication.timeSinceStartup < until) { SetHands(game, true, true); yield return null; }
            Assert(Mathf.Abs(held - game.HeldSeconds) < .01f && Mathf.Abs(elapsed - flow.DurationSeconds) < .01f, "Pause freezes both the hold and session clocks");
            Click(panel.PrimaryButton, game);
            until = EditorApplication.timeSinceStartup + .3;
            while (EditorApplication.timeSinceStartup < until) { SetHands(game, true, true, false); yield return null; }
            Assert(!game.BothTracked && game.HeldSeconds == 0, "Tracking loss resets the hold instead of granting completion");
            for (int index = 0; index < 3; index++)
            {
                Assert(game.PoseIndex == index, "Position " + (index + 1) + " starts without pressing START");
                double deadline = EditorApplication.timeSinceStartup + game.requiredHoldSeconds + 5;
                while (game.Stage != PracticeStage.Success && EditorApplication.timeSinceStartup < deadline)
                {
                    SetHands(game, true, true);
                    if (game.HeldSeconds > .7f && game.HeldSeconds < 1.1f && index == 0) { Capture(game, "04-holding-en.png"); Capture(game, "10-looking-at-targets.png", true); }
                    yield return null;
                }
                Assert(game.Stage == PracticeStage.Success && game.CompletedPoses == index + 1, "Stable two-hand matching completes position " + (index + 1));
                var pose = game.poses[index];
                Vector3 leftDemo = guideRig.transform.position + new Vector3(pose.leftHand.x, guideRig.referenceHeight + pose.leftHand.y, -pose.leftHand.z) * guideRig.demonstrationScale;
                Vector3 rightDemo = guideRig.transform.position + new Vector3(pose.rightHand.x, guideRig.referenceHeight + pose.rightHand.y, -pose.rightHand.z) * guideRig.demonstrationScale;
                Assert(Vector3.Distance(guideRig.viewLeftHand.position, leftDemo) < .045f && Vector3.Distance(guideRig.viewRightHand.position, rightDemo) < .045f,
                    "The skinned teacher demonstrates mirrored position " + (index + 1) + " with both hands at the intended locations");
                CaptureTeacher(game, "11-teacher-position-" + (index + 1) + ".png");
                until = EditorApplication.timeSinceStartup + .2;
                while (EditorApplication.timeSinceStartup < until) { SetHands(game, true, true); yield return null; }
                Assert(game.CompletedPoses == index + 1, "Keeping a successful pose cannot count it twice");
                if (index == 0) Capture(game, "05-position-one-success.png");
                if (index == 1) { SessionLanguage.SetChinese(true); Capture(game, "06-position-two-zh.png"); Assert(game.StatusText.text.Contains("完成"), "Pose success feedback switches to Chinese"); SessionLanguage.SetChinese(false); }
                if (index == 2) Capture(game, "07-position-three-success.png");
                if (index == 0)
                {
                    float countdown = game.NextPoseInSeconds; flow.Pause(); until = EditorApplication.timeSinceStartup + .25;
                    while (EditorApplication.timeSinceStartup < until) yield return null;
                    Assert(Mathf.Abs(game.NextPoseInSeconds - countdown) < .01f, "Pause also freezes the automatic next-position countdown");
                    Click(panel.PrimaryButton, game);
                }
                Vector3 originalAnchorLeft = game.leftTarget.position;
                deadline = EditorApplication.timeSinceStartup + game.successDisplaySeconds + 4;
                while (flow.AcceptsGameplay && game.PoseIndex == index && EditorApplication.timeSinceStartup < deadline) { SetHands(game, false, false); yield return null; }
                if (index < 2)
                {
                    Assert(flow.AcceptsGameplay && game.PoseIndex == index + 1 && game.HeldSeconds == 0 && game.Stage == PracticeStage.Demonstration, "Success feedback automatically advances to the next position once");
                    Vector3 expectedOffset = game.poses[index + 1].leftHand - game.poses[index].leftHand;
                    Assert(Vector3.Distance(game.leftTarget.position, originalAnchorLeft + expectedOffset * game.reachScale) < .01f, "Automatic progression keeps the calibrated practice anchor fixed");
                }
            }
            Assert(flow.Phase == SessionPhase.Results && flow.Result.gameId == "tai_chi" && flow.Result.completedStages == 3 && flow.Result.totalStages == 3 && flow.Result.score == 100, "Completing all three positions saves a Tai Chi completion result");
            Assert(LocalGameDatabase.History().Any(r=>r.sessionId==flow.Result.sessionId), "The result is saved locally without a login");
            string session = flow.Result.sessionId; game.NextPose(); Assert(flow.Result.sessionId == session, "A repeated final action cannot create another result");
            Capture(game, "08-results-en.png"); SessionLanguage.SetChinese(true); Capture(game, "09-results-zh.png");
            Click(panel.SecondaryButton, game); Assert(panel.BodyText.text.Contains(game.poses[0].fact.chinese), "The result provides cultural fact review");
            Click(panel.PrimaryButton, game);
            Assert(flow.Phase == SessionPhase.Briefing && game.CompletedPoses == 0 && game.PoseIndex == 0 && game.HeldSeconds == 0 && flow.Result == null && SessionLanguage.IsChinese, "Replay resets all positions and keeps the chosen language");
            Click(panel.SecondaryButton, game); Assert(flow.AcceptsGameplay, "Skipping the tutorial starts a fresh practice");
            string destination = null; flow.PreviewExitOverride = scene => destination = scene;
            flow.Pause(); Click(panel.ReturnButton, game);
            Assert(flow.Phase == SessionPhase.Exited && destination == "Main Menu Scence", "Return requests the correct scene without loading Main Menu during verification");
            Assert(game.gameObject.scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "The scene has no missing script components");
        }
        static void KeyboardInput(params Key[] keys) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)); }
        static void SetHands(TaiChiPracticeGame game, bool leftInside, bool rightInside, bool tracked = true)
        {
            simulator.leftControllerIsTracked = simulator.rightControllerIsTracked = tracked;
            simulator.leftControllerTrackingState = simulator.rightControllerTrackingState = tracked ? InputTrackingState.Position | InputTrackingState.Rotation : InputTrackingState.None;
            var targetField = typeof(XRDeviceSimulator).GetField("m_TargetedDeviceInput", Private);
            targetField.SetValue(simulator, Enum.ToObject(targetField.FieldType, 0));
            SetHand(game.leftController, "m_LeftControllerState", game.leftTarget.position + (leftInside ? Vector3.zero : Vector3.right), tracked);
            SetHand(game.rightController, "m_RightControllerState", game.rightTarget.position + (rightInside ? Vector3.zero : Vector3.right), tracked);
        }
        static void SetHand(ActionBasedController controller, string field, Vector3 worldPosition, bool tracked)
        {
            var info = typeof(XRDeviceSimulator).GetField(field, Private);
            var state = (XRSimulatedControllerState)info.GetValue(simulator);
            state.devicePosition = controller.transform.parent.InverseTransformPoint(worldPosition); state.deviceRotation = Quaternion.identity;
            state.trigger = 0; state.buttons = 0; state.isTracked = tracked; state.trackingState = tracked ? 3 : 0;
            info.SetValue(simulator, state);
        }
        static void SetHead(Vector3 position)
        {
            var info = typeof(XRDeviceSimulator).GetField("m_HMDState", Private);
            var state = (XRSimulatedHMDState)info.GetValue(simulator);
            state.centerEyePosition = state.devicePosition = position;
            info.SetValue(simulator, state);
        }
        static IEnumerator PressWithSimulatedController(Button button, TaiChiPracticeGame game)
        {
            var controller = game.rightController;
            var ray = game.playerRig.GetComponentsInChildren<XRRayInteractor>().First(r => r.xrController == controller && r.enableUIInteraction);
            var module = EventSystem.current.GetComponent<XRUIInputModule>();
            bool previousMouse = module.enableMouseInput; module.enableMouseInput = false;
            simulator.rightControllerIsTracked = true;
            simulator.rightControllerTrackingState = InputTrackingState.Position | InputTrackingState.Rotation;
            var stateField = typeof(XRDeviceSimulator).GetField("m_RightControllerState", Private);
            var targetField = typeof(XRDeviceSimulator).GetField("m_TargetedDeviceInput", Private);
            targetField.SetValue(simulator, Enum.ToObject(targetField.FieldType, 0));
            Vector3 origin = game.head.position + game.head.right * .2f - Vector3.up * .2f + game.head.forward * .3f;
            var rectangle = (RectTransform)button.transform;
            Vector3 destination = rectangle.TransformPoint(rectangle.rect.center);
            var rotation = Quaternion.Inverse(controller.transform.parent.rotation) * Quaternion.LookRotation(destination - origin, Vector3.up);
            var position = controller.transform.parent.InverseTransformPoint(origin);
            Action<bool> input = pressed => {
                var state = (XRSimulatedControllerState)stateField.GetValue(simulator);
                state.devicePosition = position; state.deviceRotation = rotation; state.isTracked = true; state.trackingState = 3;
                state.trigger = pressed ? 1 : 0; state.buttons = (ushort)(pressed ? 1 << (int)ControllerButton.TriggerButton : 0);
                stateField.SetValue(simulator, state);
            };
            try
            {
                double deadline = EditorApplication.timeSinceStartup + 5; bool hovering = false;
                while (EditorApplication.timeSinceStartup < deadline)
                {
                    input(false); Canvas.ForceUpdateCanvases(); game.head.GetComponent<Camera>().Render(); yield return null;
                    if (ray.TryGetCurrentUIRaycastResult(out var hit) && hit.gameObject &&
                        (hit.gameObject == button.gameObject || hit.gameObject.transform.IsChildOf(button.transform))) { hovering = true; break; }
                }
                Assert(hovering, "The tracked right-hand ray reaches " + button.name);
                for (int frame = 0; frame < 8; frame++) { input(true); yield return null; }
                for (int frame = 0; frame < 8; frame++) { input(false); yield return null; }
            }
            finally { input(false); module.enableMouseInput = previousMouse; }
        }
        static void Click(Button button, TaiChiPracticeGame game)
        {
            Canvas.ForceUpdateCanvases(); var camera = game.head.GetComponent<Camera>(); camera.Render();
            Assert(button && button.gameObject.activeInHierarchy && button.interactable, "Clickable control: " + (button ? button.name : "missing"));
            var rectangle = (RectTransform)button.transform;
            Vector3 point = camera.WorldToScreenPoint(rectangle.TransformPoint(rectangle.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
            Assert(hits.Any(hit => hit.gameObject == button.gameObject || hit.gameObject.transform.IsChildOf(button.transform)), "UI raycast reaches " + button.name);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }
        static void Capture(TaiChiPracticeGame game, string name, bool lookAtHands = false)
        {
            Directory.CreateDirectory(Output); Canvas.ForceUpdateCanvases(); var camera = game.head.GetComponent<Camera>();
            var previous = camera.targetTexture; var active = RenderTexture.active; float aspect = camera.aspect;
            Quaternion rotation = camera.transform.rotation;
            if (lookAtHands) camera.transform.rotation = Quaternion.LookRotation((game.leftTarget.position + game.rightTarget.position) / 2 + Vector3.up * .16f - camera.transform.position, Vector3.up);
            var target = RenderTexture.GetTemporary(1440, 900, 24); var pixels = new Texture2D(1440, 900, TextureFormat.RGB24, false);
            try { camera.targetTexture = target; camera.aspect = 1.6f; camera.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0); pixels.Apply(); File.WriteAllBytes(Output + "/" + name, pixels.EncodeToPNG()); }
            finally { camera.targetTexture = previous; camera.aspect = aspect; camera.transform.rotation = rotation; RenderTexture.active = active; RenderTexture.ReleaseTemporary(target); Object.DestroyImmediate(pixels); }
        }
        static void CaptureTeacher(TaiChiPracticeGame game, string name)
        {
            var go = new GameObject("Temporary teacher verification camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>(); camera.fieldOfView = 48; camera.nearClipPlane = .05f; camera.farClipPlane = 100;
            camera.transform.position = game.guideRoot.position + new Vector3(.15f, 1.05f, -2.6f);
            camera.transform.rotation = Quaternion.LookRotation(game.guideRoot.position + Vector3.up * .96f - camera.transform.position, Vector3.up);
            var target = RenderTexture.GetTemporary(1050, 1000, 24); var pixels = new Texture2D(1050, 1000, TextureFormat.RGB24, false); var active = RenderTexture.active;
            try { camera.targetTexture = target; camera.aspect = 1.05f; camera.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 1050, 1000), 0, 0); pixels.Apply(); File.WriteAllBytes(Output + "/" + name, pixels.EncodeToPNG()); }
            finally { RenderTexture.active = active; camera.targetTexture = null; RenderTexture.ReleaseTemporary(target); Object.DestroyImmediate(pixels); Object.DestroyImmediate(go); }
        }
        static void Finish(Exception exception)
        {
            EditorApplication.update -= Tick; sequence = null;
            try
            {
                SessionLanguage.SetChinese(oldLanguage);
                Application.runInBackground = oldRunInBackground;
                if (Keyboard.current != null) KeyboardInput();
                LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=oldDatabasePath;
                Directory.CreateDirectory(Output);
                File.WriteAllText(Output + "/verification.txt", (exception == null ? "PASS" : "FAIL") + "\n" + DateTime.Now.ToString("s") + "\n" + string.Join("\n", checks) + (exception == null ? "" : "\n" + exception));
                File.WriteAllText("Library/FYP2/tai-chi-progress.txt", (exception == null ? "PASS" : "FAIL") + "\n" + exception);
                if (exception == null) Debug.Log("Tai Chi controller-position matching verification passed."); else Debug.LogError("Tai Chi verification failed: " + exception);
            }
            finally { EditorApplication.isPlaying = false; }
        }
    }
}
#endif
