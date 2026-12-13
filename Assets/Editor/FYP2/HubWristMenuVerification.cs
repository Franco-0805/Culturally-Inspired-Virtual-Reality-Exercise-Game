#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FYP2.Hub;
using FYP2.LocalData;
using FYP2.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    // Exercises the Input System action, XRI raycaster, UI click and original async scene loader in Play Mode.
    public static class HubWristMenuVerification
    {
        const string Pending = "FYP2.WristMenuVerification";
        const string Output = "Documentation/FYP2/CulturalHub/WristMenu";
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo LeftState = typeof(XRDeviceSimulator).GetField("m_LeftControllerState", Fields);
        static readonly FieldInfo RightState = typeof(XRDeviceSimulator).GetField("m_RightControllerState", Fields);
        static readonly FieldInfo Target = typeof(XRDeviceSimulator).GetField("m_TargetedDeviceInput", Fields);
        static readonly Stack<IEnumerator> steps = new Stack<IEnumerator>();
        static readonly List<string> checks = new List<string>();

        static XRDeviceSimulator simulator;
        static CulturalHubController hub;
        static HubWristMenu wrist;
        static ActionBasedController left, right;
        static XRRayInteractor ray;
        static Transform panel, hint;
        static string oldDatabase;
        static bool oldLanguage, oldBackground;
        static int lastFrame;
        static double deadline;

        [InitializeOnLoadMethod]
        static void Install()
        {
            EditorApplication.playModeStateChanged -= PlayChanged;
            EditorApplication.playModeStateChanged += PlayChanged;
        }

        public static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty)
                throw new InvalidOperationException("Run from Edit Mode with the current scene saved.");
            SessionState.SetString(Pending + ".scene", scene.path);
            SessionState.SetBool(Pending + ".simulation", SessionState.GetBool(EditorXRInputMode.ForceSimulation, false));
            SessionState.SetBool(EditorXRInputMode.ForceSimulation, true);
            if (scene.path != CulturalHubBuilder.ScenePath) EditorSceneManager.OpenScene(CulturalHubBuilder.ScenePath);
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }

        static void PlayChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                oldDatabase = LocalGameDatabase.VerificationPath;
                oldBackground = Application.runInBackground;
                oldLanguage = SessionLanguage.IsChinese;
                LocalGameDatabase.Close();
                LocalGameDatabase.VerificationPath = Path.GetFullPath("Library/FYP2/WristMenu/" + Guid.NewGuid().ToString("N") + "/test.db");
                Application.runInBackground = true;
                Directory.CreateDirectory(Output);
                checks.Clear();
                steps.Clear();
                steps.Push(Verify());
                lastFrame = -1;
                deadline = EditorApplication.timeSinceStartup + 390;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Pending, false);
                var path = SessionState.GetString(Pending + ".scene", "");
                bool previous = SessionState.GetBool(Pending + ".simulation", false);
                EditorApplication.delayCall += () =>
                {
                    SessionState.SetBool(EditorXRInputMode.ForceSimulation, previous);
                    var active = SceneManager.GetActiveScene();
                    if (File.Exists(path) && active.path != path && !active.isDirty) EditorSceneManager.OpenScene(path);
                };
            }
        }

        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.isPaused || Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Wrist menu verification timed out.");
                while (steps.Count > 0)
                {
                    var step = steps.Peek();
                    if (!step.MoveNext()) { steps.Pop(); continue; }
                    if (step.Current is IEnumerator nested) { steps.Push(nested); continue; }
                    return;
                }
                Finish(null);
            }
            catch (Exception e) { Finish(e); }
        }

        static void Finish(Exception error)
        {
            EditorApplication.update -= Tick;
            checks.Add(error == null ? "PASS — all checks completed in the XR Device Simulator." : "FAIL " + error);
            File.WriteAllLines(Path.Combine(Output, "verification.txt"), checks);
            SessionLanguage.SetChinese(oldLanguage);
            LocalGameDatabase.Close();
            LocalGameDatabase.VerificationPath = oldDatabase;
            Application.runInBackground = oldBackground;
            EditorApplication.isPlaying = false;
        }

        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
            checks.Add("PASS " + message);
            File.WriteAllLines(Path.Combine(Output, "verification.txt"), checks);
        }

        static IEnumerator Until(Func<bool> condition, string message, double seconds = 40)
        {
            double limit = EditorApplication.timeSinceStartup + seconds;
            while (!condition())
            {
                if (EditorApplication.timeSinceStartup > limit) throw new TimeoutException(message);
                yield return null;
            }
        }

        static IEnumerator BindHub()
        {
            yield return Until(() => !SceneTravel.IsBusy && Object.FindObjectOfType<HubWristMenu>() &&
                Object.FindObjectOfType<XRDeviceSimulator>(), "Hub controls did not initialize.");
            hub = Object.FindObjectOfType<CulturalHubController>();
            wrist = hub.GetComponent<HubWristMenu>();
            panel = hub.transform.Find("Park wrist menu");
            hint = hub.transform.Find("Left menu button hint");
            left = hub.rig.GetComponentsInChildren<ActionBasedController>(true).Single(c => c.name == "Left Controller");
            right = hub.rig.GetComponentsInChildren<ActionBasedController>(true).Single(c => c.name == "Right Controller");
            ray = right.GetComponentsInChildren<XRRayInteractor>(true).First(r => r.enableUIInteraction);
            simulator = Object.FindObjectOfType<XRDeviceSimulator>();
            Target.SetValue(simulator, Enum.ToObject(Target.FieldType, 0));
            simulator.leftControllerIsTracked = simulator.rightControllerIsTracked = true;
            simulator.leftControllerTrackingState = simulator.rightControllerTrackingState = InputTrackingState.Position | InputTrackingState.Rotation;
            EventSystem.current.GetComponent<XRUIInputModule>().enableMouseInput = false;
        }

        static Vector3 Forward => Vector3.ProjectOnPlane(hub.head.forward, Vector3.up).normalized;
        static Vector3 Across => Vector3.Cross(Vector3.up, Forward);
        static Vector3 Hand(float height) => hub.head.position - Across * .18f + Vector3.up * height + Forward * .45f;

        static void Drive(ActionBasedController controller, FieldInfo field, Vector3 position, Quaternion rotation, bool menu, bool trigger)
        {
            var state = (XRSimulatedControllerState)field.GetValue(simulator);
            state.devicePosition = controller.transform.parent.InverseTransformPoint(position);
            state.deviceRotation = Quaternion.Inverse(controller.transform.parent.rotation) * rotation;
            state.isTracked = true;
            state.trackingState = 3;
            state.trigger = trigger ? 1 : 0;
            state.buttons = 0;
            state.WithButton(ControllerButton.MenuButton, menu);
            state.WithButton(ControllerButton.TriggerButton, trigger);
            field.SetValue(simulator, state);
        }

        static IEnumerator Pose(float height, bool menu, int frames = 5)
        {
            for (int i = 0; i < frames; i++)
            {
                Drive(left, LeftState, Hand(height), Quaternion.LookRotation(Forward), menu, false);
                yield return null;
            }
        }

        static IEnumerator RaiseAndOpen()
        {
            yield return Pose(-.23f, false);
            yield return Pose(-.23f, true);
            yield return Pose(-.23f, false);
            if (!wrist.IsOpen) throw new InvalidOperationException("Menu did not open. Tracked=" + left.currentControllerState.isTracked + ", simulator enabled=" + simulator.enabled + ", park dialog=" + hub.HasModal + ", hand=" + left.transform.position + ", head=" + hub.head.position);
            Check(wrist.IsOpen, "A raised left-controller Menu click opens the wrist palette.");
        }

        static IEnumerator PointAndClick(string buttonName)
        {
            var button = panel.Find(buttonName).GetComponent<Button>();
            double until = EditorApplication.timeSinceStartup + 8;
            bool hit = false;
            Vector3 origin = hub.head.position + Across * .11f + Forward * .09f - Vector3.up * .10f;
            while (!hit)
            {
                Drive(right, RightState, origin, Quaternion.LookRotation(button.transform.position - origin), false, false);
                Canvas.ForceUpdateCanvases();
                yield return null;
                hit = ray.TryGetCurrentUIRaycastResult(out var result) && result.gameObject &&
                    (result.gameObject == button.gameObject || result.gameObject.transform.IsChildOf(button.transform));
                if (EditorApplication.timeSinceStartup > until)
                    throw new InvalidOperationException("Right ray missed " + buttonName + ", last hit=" +
                        (result.gameObject ? result.gameObject.name : "none") + ", ray=" + ray.rayOriginTransform.position +
                        ", ray forward=" + ray.rayOriginTransform.forward + ", button=" + button.transform.position);
            }
            var aim = Quaternion.LookRotation(button.transform.position - origin);
            for (int i = 0; i < 5; i++) { Drive(right, RightState, origin, aim, false, true); yield return null; }
            for (int i = 0; i < 4 && simulator && right; i++) { Drive(right, RightState, origin, aim, false, false); yield return null; }
        }

        static string Label(string name) => panel.Find(name).GetComponentInChildren<TMP_Text>(true).text;

        static void Capture(string name, Vector3 target)
        {
            Canvas.ForceUpdateCanvases();
            var eye = hub.head.position;
            FYP2ExpansionCapture.Shot(eye, Quaternion.LookRotation(target - eye), 47, Path.Combine(Output, name + ".png"));
        }

        static IEnumerator Verify()
        {
            yield return BindHub();
            SessionLanguage.SetChinese(false);
            var profile = LocalGameDatabase.CreateProfile("Wrist menu test");
            yield return Pose(-.23f, false);
            yield return Pose(-.23f, true);
            Check(hub.HasModal && !wrist.IsOpen && !hint.gameObject.activeSelf, "The player-selection panel has priority over the wrist menu and first-use tip.");
            hub.CloseMenu();
            yield return Pose(-.23f, false, 12);
            Check(hint.gameObject.activeSelf, "A new player sees the moving callout after choosing a profile.");
            var buttonMesh = left.GetComponentsInChildren<Renderer>(true).First(r => r.name == "Button_Home");
            Check(Vector3.Distance(hint.position, buttonMesh.bounds.center) < .012f, "The ring is within 12 mm of the modelled left Menu button.");
            Capture("01-menu-button", hint.position + hint.right * .065f);
            yield return Pose(-.67f, true);
            yield return Pose(-.23f, true);
            Check(!wrist.IsOpen, "Pressing below chest height and then raising a held button does not open the menu.");
            yield return Pose(-.23f, false);
            Check(!wrist.IsOpen, "Raising the left controller alone does not open the menu.");
            yield return RaiseAndOpen();
            Check(!hint.gameObject.activeSelf && (bool?)LocalGameDatabase.Config("hub_wrist_hint_" + profile.id)["opened"] == true,
                "The first open dismisses and saves the hint for this player.");
            Check(Label("Culture") == "Chinese culture" && Label("Destination 1") == "Dragon Boat" &&
                Label("Destination 2") == "Lantern Riddles" && Label("Destination 3") == "Tai Chi Practice", "Chinese culture lists the three Chinese experiences.");
            var before = panel.position;
            yield return Pose(-.13f, false);
            Check((panel.position - before).y > .08f, "The menu follows a 10 cm change in controller height.");
            Capture("02-chinese-culture", panel.position - Vector3.up * .03f);
            yield return PointAndClick("Next page");
            Check(Label("Culture") == "Malay culture" && Label("Destination 1") == "Cultural Free Roaming" &&
                Label("Destination 2") == "Wau Flying" && Label("Destination 3") == "Silat Training", "Right trigger on Next shows the three Malay experiences.");
            Capture("03-malay-culture", panel.position - Vector3.up * .03f);
            SessionLanguage.SetChinese(true);
            Check(Label("Culture") == "马来文化" && Label("Destination 2") == hub.portals.Single(p => p.gameId == "wau_flying").titleZh,
                "The active page and destination titles follow the selected language.");
            yield return PointAndClick("Previous page");
            Check(Label("Culture") == "中华文化", "The right trigger can page backwards.");
            SessionLanguage.SetChinese(false);
            yield return Pose(-.23f, true, 10);
            Check(!wrist.IsOpen, "A second Menu click closes the palette and holding it does not reopen it.");
            yield return Pose(-.23f, false);
            LocalGameDatabase.CreateProfile("Second player");
            yield return Pose(-.23f, false);
            Check(hint.gameObject.activeSelf, "A second profile has its own first-use hint.");
            LocalGameDatabase.SelectProfile(profile.id);
            yield return Pose(-.23f, false);
            Check(!hint.gameObject.activeSelf, "Returning to the first player preserves the dismissed tip.");

            string[] ids = { "dragonboat", "lantern_riddle", "tai_chi", SceneTravel.CulturalRoamingPortalId, "wau_flying", "silat" };
            for (int i = 0; i < ids.Length; i++)
            {
                var portal = hub.portals.Single(p => p.gameId == ids[i]);
                string scene = portal.sceneName;
                yield return RaiseAndOpen();
                if (i >= 3) yield return PointAndClick("Next page");
                Check(Vector3.Distance(hub.head.position, portal.approach.position) > portal.activationDistance && !portal.IsOpen,
                    "Selecting " + scene + " remotely needs no entrance-proximity prompt.");
                yield return PointAndClick("Destination " + (i % 3 + 1));
                yield return Until(() => SceneManager.GetActiveScene().name == scene && !SceneTravel.IsBusy, "Failed to load " + scene, 65);
                Check(SceneTravel.LastPortalId == ids[i] && !Object.FindObjectOfType<HubWristMenu>() &&
                    LocalGameDatabase.ActiveProfile.id == profile.id, "Live scene opened: " + scene + ", with correct return portal and active player.");
                SceneTravel.ReturnToHub();
                yield return BindHub();
                var spawn = hub.portals.Single(p => p.gameId == ids[i]).returnSpawn.position;
                var delta = Vector3.ProjectOnPlane(hub.head.position - spawn, Vector3.up);
                Check(delta.magnitude < .4f && !hint.gameObject.activeSelf, "Returned to the correct park entrance after " + scene + ".");
            }
        }
    }
}
#endif
