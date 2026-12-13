using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using FYP2.LocalData;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using Object = UnityEngine.Object;

[InitializeOnLoad]
static class MonitoringRequirementsVerification
{
    const string Prefix = "FYP2.MonitoringRequirements.";
    const string Request = "Library/FYP2/verify-monitoring-requirements.request";
    const string Evidence = "Documentation/FYP2/MonitoringRequirements";
    const string RoamingScene = "Assets/Scenes_dst/Cultural Roaming.unity";
    const string WauScene = "Assets/Scenes_dst/Wau Flying Scence.unity";
    const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    static IEnumerator test;
    static double deadline;

    static MonitoringRequirementsVerification()
    {
        EditorApplication.update += Update;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    [MenuItem("Tools/FYP2/Verify Monitoring Requirements FR-06 and FR-12")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        Directory.CreateDirectory(Evidence);
        File.WriteAllText(Evidence + "/verification.txt", "Unity Editor Play Mode verification with scripted XR input.\n");
        SessionState.SetString(Prefix + "StartScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetBool(Prefix + "Background", Application.runInBackground);
        Application.runInBackground = true;
        StartMode(1, RoamingScene);
    }

    static void StartMode(int mode, string scene)
    {
        SessionState.SetInt(Prefix + "Mode", mode);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(scene);
        EditorApplication.isPlaying = true;
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        int mode = SessionState.GetInt(Prefix + "Mode", 0);
        if (mode == 0) return;

        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            deadline = EditorApplication.timeSinceStartup + 110;
            test = mode == 1 ? VerifyRoaming() : VerifyWau(mode == 2);
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            test = null;
            if (mode == 4 || mode == 5)
            {
                EditorApplication.delayCall += () => StartMode(mode == 4 ? 2 : 3, WauScene);
                return;
            }
            if (mode > 0 && mode < 4) Record("FAIL: Verification was interrupted.");
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
                SessionState.GetString(Prefix + "StartScene", ""));
            Application.runInBackground = SessionState.GetBool(Prefix + "Background", false);
            SessionState.EraseInt(Prefix + "Mode");
            SessionState.EraseString(Prefix + "StartScene");
            SessionState.EraseBool(Prefix + "Background");
        }
    }

    static void Update()
    {
        if (test == null && !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && File.Exists(Request))
        {
            File.Delete(Request);
            Run();
            return;
        }
        if (test == null || !EditorApplication.isPlaying) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Verification timed out.");
            if (test.MoveNext()) return;
            int mode = SessionState.GetInt(Prefix + "Mode", 0);
            if (mode == 3) Record("PASS: All FR-06 and FR-12 checks.");
            Finish(mode == 1 ? 4 : mode == 2 ? 5 : 6);
        }
        catch (Exception error)
        {
            Record("FAIL: " + error);
            Debug.LogException(error);
            Finish(6);
        }
    }

    static void Finish(int mode)
    {
        test = null;
        Time.timeScale = 1;
        if (!string.IsNullOrEmpty(LocalGameDatabase.VerificationPath))
        {
            LocalGameDatabase.Close();
            LocalGameDatabase.VerificationPath = null;
        }
        SessionState.SetInt(Prefix + "Mode", mode);
        EditorApplication.isPlaying = false;
    }

    static IEnumerator VerifyRoaming()
    {
        var timer = new RoamingInactivity();
        Vector3 head = Vector3.zero;
        Vector3 hand = Vector3.one;
        Require(!timer.Tick(0, true, head, hand, null), "Idle timer starts with a baseline");
        Require(!timer.Tick(19.9f, true, head, hand, null), "No deduction before 20 seconds");
        Require(timer.Tick(.2f, true, head, hand, null), "Stationary player reaches the deduction threshold");
        Require(!timer.Tick(1, true, head, hand, null), "Deduction cannot repeat on the next frame");
        Require(timer.Tick(19, true, head, hand, null), "Continuous inactivity triggers a second deduction after another interval");
        Require(!timer.Tick(19, true, head, hand, null), "The following penalty still requires a full interval");
        Require(!timer.Tick(.5f, true, head, hand + Vector3.right * .3f, null) && timer.IdleSeconds == 0,
            "Meaningful tracked hand movement restarts the countdown");
        hand += Vector3.right * .3f;
        timer.Tick(19, true, head, hand, null);
        Require(!timer.Tick(1, true, Vector3.right * .3f, hand, null) && timer.IdleSeconds == 0,
            "Meaningful head movement restarts the countdown");
        Require(!timer.Tick(25, false, head, hand, null) && timer.IdleSeconds == 0, "An excluded state does not accumulate inactivity");

        yield return null;
        var module = Object.FindObjectOfType<CulturalRoamingModule>();
        Require(module && module.origin && module.origin.Camera, "Actual Cultural Roaming scene loaded");
        var view = module.origin.Camera;
        var driver = view.GetComponent<TrackedPoseDriver>();
        if (driver) driver.enabled = false;
        var hud = module.GetComponent<CulturalRoamingHud>();
        var welcome = module.GetComponent<MalayWelcomePanel>();
        EnterTrack(module, false);
        while (!module.InMalay || module.IsTravelling) yield return null;
        Require(welcome.IsOpen, "Malay welcome panel opens through the entry gate");
        Time.timeScale = 5;
        float start = Time.time;
        while (Time.time - start < 21f) yield return null;
        Require(hud.Score == 10, "Malay welcome protects score while the panel is open");
        ButtonNamed(view, "Start Exploring").onClick.Invoke();
        while (hud.Score == 10) yield return null;
        Time.timeScale = 1;
        yield return null;
        Require(hud.Score == 8 && VisibleText(view).Contains("INACTIVITY  -2 PTS"), "Malay HUD reports a two-point deduction with an updated score");
        Capture(view, "fr06-malay-idle.png");
        module.ReturnToHub();
        var results = module.GetComponent<MalayResultsPanel>();
        while (!results.IsVisible) yield return null;
        yield return null;
        Require(VisibleText(view).Contains("INACTIVITY  -2 pts") && VisibleText(view).Contains("SCORE  8/100"),
            "Malay results itemize the same deduction and final score");
        Capture(view, "fr06-malay-results.png");
        results.Hide();

        EnterTrack(module, false);
        while (!module.InMalay || module.IsTravelling) yield return null;
        Require(hud.Score == 10, "Starting a new Malay session clears the previous idle penalty");
        module.ReturnToHub();
        while (!results.IsVisible) yield return null;
        results.Hide();

        EnterTrack(module, true);
        while (!module.InChinese || module.IsTravelling || !module.ChineseGuide.IntroOpen) yield return null;
        Time.timeScale = 5;
        start = Time.time;
        while (Time.time - start < 21f) yield return null;
        Require(module.ChineseScore.Karma == 10, "Chinese introduction protects Karma while the panel is open");
        module.ChineseGuide.Close();
        while (module.ChineseScore.Karma == 10) yield return null;
        Time.timeScale = 1;
        yield return null;
        Require(module.ChineseScore.Karma == 8 && VisibleText(view).Contains("INACTIVITY  -2 KARMA"),
            "Chinese HUD applies a two-Karma deduction in active play");
        Capture(view, "fr06-chinese-idle.png");
        module.ReturnToHub();
        var chineseResults = module.GetComponent<ChineseResultsPanel>();
        while (!chineseResults.IsVisible) yield return null;
        ButtonNamed(view, "NEXT").onClick.Invoke();
        yield return null;
        Require(VisibleText(view).Contains("Inactivity: -2 Karma"), "Chinese results record the inactivity deduction and its reason");
        Capture(view, "fr06-chinese-results.png");
        Record("PASS: FR-06. Both gameplay score paths, modal exclusion and replay reset verified.");
    }

    static void EnterTrack(CulturalRoamingModule module, bool chinese)
    {
        if (chinese) module.SelectChinese();
        else module.SelectMalay();
        module.origin.MoveCameraToWorldLocation(module.gateThreshold.position + Vector3.up * 1.65f);
    }

    static IEnumerator VerifyWau(bool skip)
    {
        LocalGameDatabase.Close();
        LocalGameDatabase.VerificationPath = Path.GetFullPath("Library/FYP2/MonitorChecks/" + Guid.NewGuid() + "/test.db");
        LocalGameDatabase.CreateProfile("Monitoring test player");
        yield return null;
        var flight = Object.FindObjectOfType<WauHandFlight>();
        var rig = flight.GetComponent<XROrigin>();
        var view = rig.Camera;
        var poseDriver = view.GetComponent<TrackedPoseDriver>();
        if (poseDriver) poseDriver.enabled = false;
        var character = rig.GetComponent<CharacterController>();
        if (character) character.enabled = false;
        var hand = GameObject.Find("Right Controller").GetComponent<XRBaseController>();
        var leftHand = GameObject.Find("Left Controller").GetComponent<XRBaseController>();
        hand.enableInputTracking = hand.enableInputActions = false;
        leftHand.enableInputTracking = leftHand.enableInputActions = false;
        var historian = Object.FindObjectOfType<WauGameFlowManager>();
        var round = Object.FindObjectOfType<WauGameStats>();
        var kite = Object.FindObjectOfType<WauPhysicsControl>();
        var station = new Vector3(286.55f, 1.87f, 161.60f);
        PositionHead(rig, new Vector3(287.1f, 1.87f, 153.4f), new Vector3(287, 1.55f, 163));
        yield return null;
        Require(!historian.HistoryOpen, "History is closed before arrival at Padang Wau");
        var guide = Object.FindObjectOfType<WauGuideCompanion>();
        Require(guide != null && guide.GetComponentInChildren<SkinnedMeshRenderer>() != null, "Robot Kyle appears at the Wau entrance");
        var kyleMaterial = guide.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
        Require(kyleMaterial.shader.name == "Standard" && kyleMaterial.shader.isSupported && kyleMaterial.mainTexture != null &&
            guide.GetComponentInChildren<Animator>().isHuman, "Kyle has his textured material and humanoid rig");
        AskWauGuide(flight, hand, view, guide, "Head into Padang Wau");
        PositionHead(rig, station, new Vector3(286.9f, 1.5f, 165.5f));
        yield return null;
        Require(historian.HistoryOpen && VisibleText(view).Contains("Kelantan"), "Arrival opens the Wau cultural history board");
        Require(!guide.gameObject.activeSelf, "Kyle gives the history board space while it is open");
        var play = round.floatingStartObject.GetComponentInChildren<BoxCollider>();
        var playPosition = play.bounds.center;
        var handAtPlay = new Vector3(286.84f, 1.35f, 162.15f);

        if (skip)
        {
            // Test that a pinch aimed past the history options cannot activate Play.
            PositionHead(rig, station, playPosition);
            Aim(flight, hand, handAtPlay, playPosition, true);
            Require(round.floatingStartObject.activeSelf && historian.HistoryOpen, "Play cannot be selected through the history board");
            Aim(flight, hand, handAtPlay, playPosition, false);
        }
        var button = ButtonNamed(view, skip ? "Skip History" : "Continue from History");
        Vector3 choice = button.transform.position;
        Vector3 nearHand = view.transform.TransformPoint(new Vector3(.25f, -.26f, .45f));
        var rest = view.transform.TransformPoint(new Vector3(-.32f, -.34f, .41f));
        Aim(flight, leftHand, rest, rest + view.transform.forward, false);
        Aim(flight, hand, nearHand, choice, false);
        if (skip) Capture(view, "fr12-wau-history.png");
        Aim(flight, hand, nearHand, choice, true);
        Require(!historian.HistoryOpen && !round.IsGameActive(), (skip ? "Skip" : "Continue") + " works via the scripted XR hand ray");
        Aim(flight, hand, nearHand, choice, false);
        yield return null;
        Require(!historian.HistoryOpen && round.floatingStartObject.activeSelf, "Dismissal keeps Play available and the board stays closed");
        if (!skip)
        {
            Record("PASS: FR-12 Continue path in a fresh visit.");
            yield break;
        }

        var previousGuidePosition = guide.transform.position;
        var secondStation = station + new Vector3(.35f, 0, -.35f);
        PositionHead(rig, secondStation, playPosition + Vector3.up * .11f);
        var movement = (AnimationMixerPlayable)typeof(WauGuideCompanion).GetField("locomotion", PrivateInstance).GetValue(guide);
        float peakWalkWeight = 0f;
        for (float until = Time.unscaledTime + 1.15f; Time.unscaledTime < until;)
        {
            peakWalkWeight = Mathf.Max(peakWalkWeight, movement.GetInputWeight(1));
            yield return null;
        }
        Require(peakWalkWeight > .4f && movement.GetInputWeight(0) > .85f, "Kyle blends into a walk and settles back to idle");
        Vector3 guideInView = view.transform.InverseTransformPoint(guide.transform.position);
        Require(guideInView.x < -.25f && guideInView.z > .75f &&
            Vector3.Distance(previousGuidePosition, guide.transform.position) > .18f,
            "Kyle follows a player who moves and remains on the left");
        PositionHead(rig, station, playPosition + Vector3.up * .11f);
        for (float until = Time.unscaledTime + .8f; Time.unscaledTime < until;) yield return null;
        AskWauGuide(flight, hand, view, guide, "floating Play button");
        Aim(flight, hand, handAtPlay, playPosition, false);
        Capture(view, "fr12-wau-after-skip.png");
        Aim(flight, hand, handAtPlay, playPosition, true);
        Require(!round.floatingStartObject.activeSelf, "Play selection works after Skip");
        yield return null;
        Require(guide.GetComponentsInChildren<TMP_Text>().All(label => label.name != "Wau Guide Answer"),
            "The previous guide answer clears when Play is selected");
        var launchTarget = kite.transform.position;
        PositionHead(rig, station, launchTarget + Vector3.up * .22f);
        for (float until = Time.unscaledTime + .5f; Time.unscaledTime < until;) yield return null;
        AskWauGuide(flight, hand, view, guide, "Wau on its stand");
        Aim(flight, hand, handAtPlay, launchTarget, false);
        Aim(flight, hand, handAtPlay, launchTarget, true);
        Require(round.IsGameActive(), "The kite launches and starts the timed round after Skip");
        var field = Object.FindObjectOfType<MarkSpawner>();
        var flightView = new Vector3(287.10f, 1.90f, 158.90f);
        PositionHead(rig, flightView, field.transform.position - Vector3.up * 7);
        for (int i = 0; i < 8; i++) yield return null;
        Require(guide.gameObject.activeSelf && !guide.TryHit(new Ray(view.transform.position,
            (guide.transform.position - view.transform.position).normalized), 6, out _) &&
            guide.GetComponentsInChildren<TMP_Text>().Length == 0, "Kyle stays visible during flight and cannot take the steering input");
        Capture(view, "fr12-wau-flight.png");
        round.StopGameStats();
        yield return null;
        Require(round.floatingStartObject.activeSelf && !historian.HistoryOpen, "Play is available for replay without reopening the history board");
        AskWauGuide(flight, hand, view, guide, "woman by the pavilion");
        Record("PASS: FR-12 Skip, launch and replay paths.");
    }

    static void AskWauGuide(WauHandFlight flight, XRBaseController hand, Camera view, WauGuideCompanion guide, string expected)
    {
        Require(guide.gameObject.activeSelf, "Kyle is visible when asked about: " + expected);
        var position = view.transform.TransformPoint(new Vector3(-.24f, -.20f, .48f));
        Vector3 chest = guide.transform.position + Vector3.up * .12f;
        Aim(flight, hand, position, chest, false);
        Aim(flight, hand, position, chest, true);
        var answer = guide.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(label => label.name == "Wau Guide Answer");
        Require(answer != null && answer.text.Contains(expected), "Kyle gives the next step for the current stage: " + expected);
        Aim(flight, hand, position, chest, false);
    }

    static void PositionHead(XROrigin rig, Vector3 position, Vector3 lookAt)
    {
        var view = rig.Camera.transform;
        rig.transform.position += Vector3.ProjectOnPlane(position - view.position, Vector3.up);
        view.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
        Physics.SyncTransforms();
    }

    static void Aim(WauHandFlight flight, XRBaseController hand, Vector3 position, Vector3 target, bool press)
    {
        var rotation = Quaternion.LookRotation(target - position);
        var parent = hand.transform.parent;
        var state = hand.currentControllerState;
        state.isTracked = true;
        state.position = parent.InverseTransformPoint(position);
        state.rotation = Quaternion.Inverse(parent.rotation) * rotation;
        state.activateInteractionState = new InteractionState { active = press, value = press ? 1f : 0f };
        typeof(XRBaseController).GetField("m_ActivateInteractionState", PrivateInstance).SetValue(hand, state.activateInteractionState);
        hand.transform.SetPositionAndRotation(position, rotation);
        Physics.SyncTransforms();
        typeof(WauHandFlight).GetMethod("Update", PrivateInstance).Invoke(flight, null);
    }

    static Button ButtonNamed(Camera view, string name) =>
        view.GetComponentsInChildren<Button>(false).Single(button => button.name == name);

    static string VisibleText(Camera view) =>
        string.Join("\n", view.GetComponentsInChildren<TMP_Text>(false).Select(label => label.text));

    static void Capture(Camera view, string name)
    {
        Canvas.ForceUpdateCanvases();
        var previous = RenderTexture.active;
        var previousTarget = view.targetTexture;
        var previousEye = view.stereoTargetEye;
        var hudObject = GameObject.Find("Wau Game HUD");
        var hud = hudObject ? hudObject.GetComponent<Canvas>() : null;
        var hudMode = hud ? hud.renderMode : RenderMode.WorldSpace;
        var hudCamera = hud ? hud.worldCamera : null;
        float hudDistance = hud ? hud.planeDistance : 0;
        var target = new RenderTexture(1440, 810, 24);
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            view.stereoTargetEye = StereoTargetEyeMask.None;
            view.targetTexture = target;
            if (hud && hudMode == RenderMode.ScreenSpaceOverlay)
            {
                hud.renderMode = RenderMode.ScreenSpaceCamera;
                hud.worldCamera = view;
                hud.planeDistance = .2f;
            }
            Canvas.ForceUpdateCanvases();
            view.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Evidence, name), image.EncodeToPNG());
        }
        finally
        {
            view.targetTexture = previousTarget;
            view.stereoTargetEye = previousEye;
            if (hud)
            {
                hud.renderMode = hudMode;
                hud.worldCamera = hudCamera;
                hud.planeDistance = hudDistance;
            }
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
        }
    }

    static void Require(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        Record("PASS: " + label);
    }

    static void Record(string text) => File.AppendAllText(Evidence + "/verification.txt", text + "\n");
}
