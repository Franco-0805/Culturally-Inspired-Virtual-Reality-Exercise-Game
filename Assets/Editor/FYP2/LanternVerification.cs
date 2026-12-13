#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FYP2.Lantern;
using FYP2.Shared;
using FYP2.LocalData;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    public static class LanternVerification
    {
        static IEnumerator sequence;
        static readonly List<string> checks = new List<string>();
        static bool originalLanguage;
        static string historyPath, originalHistory;
        static string oldDatabasePath;
        static bool hadHistory;
        static bool originalBackground;
        static int lastFrame;
        const string Output = "Documentation/FYP2/LanternGarden";
        const string PendingKey = "FYP2.LanternVerification.Pending";

        [InitializeOnLoadMethod]
        static void InstallPlayCallback()
        {
            EditorApplication.playModeStateChanged -= StartWhenPlaying;
            EditorApplication.playModeStateChanged += StartWhenPlaying;
        }

        [MenuItem("Tools/FYP2/Verify Lantern Garden In Play Mode")]
        public static void Run()
        {
            if(sequence!=null&&!EditorApplication.isPlaying){EditorApplication.update-=Tick;sequence=null;EditorXRInputMode.Restore();}
            if (sequence != null) throw new InvalidOperationException("Lantern verification is already running.");
            if (!EditorApplication.isPlaying)
            {
                var active = EditorSceneManager.GetActiveScene();
                if (active.path == LanternSceneBuilder.ScenePath)
                {
                    if (active.isDirty) EditorSceneManager.SaveScene(active);
                }
                else
                {
                    if (active.isDirty) throw new InvalidOperationException("Save the current scene before verification.");
                    EditorSceneManager.OpenScene(LanternSceneBuilder.ScenePath);
                }
                SessionState.SetBool(PendingKey, true);
                SessionState.SetBool(EditorXRInputMode.ForceSimulation,true);
                EditorApplication.isPlaying = true;
                File.WriteAllText("Library/FYP2/verification-progress.txt", "Waiting for Play mode.");
                return;
            }
            Begin();
        }
        static void StartWhenPlaying(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredEditMode){EditorXRInputMode.Restore();SessionState.SetBool(PendingKey,false);if(sequence!=null)Finish(false,new OperationCanceledException("Play was stopped during verification."));return;}
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false)) return;
            SessionState.SetBool(PendingKey, false); Begin();
        }
        static void Begin()
        {
            checks.Clear(); originalLanguage = SessionLanguage.IsChinese; originalBackground = Application.runInBackground; Application.runInBackground = true; lastFrame = -1;
            sequence = Steps(); EditorApplication.update += Tick;
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.isPaused || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            try
            {
                if (sequence != null && sequence.MoveNext()) return;
                Finish(true, null);
            }
            catch (Exception e) { Finish(false, e); }
        }
        static void Assert(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            checks.Add("PASS " + name); File.WriteAllLines("Library/FYP2/verification-progress.txt", checks);
        }
        static IEnumerator Steps()
        {
            double readyDeadline = EditorApplication.timeSinceStartup + 25;
            while (EditorApplication.timeSinceStartup < readyDeadline)
            {
                var ready = Object.FindObjectOfType<LanternGardenGame>();
                if (ready && ready.sessionPanel.FullPanel && ready.stations.All(s => s.Panel) && ready.playerRig.GetComponentsInChildren<ActionBasedController>().All(c => c.model)) break;
                yield return null;
            }
            for (int i = 0; i < 5; i++) yield return null;
            var game = Object.FindObjectOfType<LanternGardenGame>();
            Assert(game != null, "Lantern scene boots with a game controller");
            var flow = game.flow; var ui = game.sessionPanel; var preview = game.GetComponent<LanternDesktopPreview>();
            var store = game.GetComponent<SessionResultStore>(); store.allowCloudSave = false;
            oldDatabasePath=LocalGameDatabase.VerificationPath;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/FYP2/GameplayVerification/"+Guid.NewGuid().ToString("N")+"/test.db");historyPath=store.LocalPath;
            SessionLanguage.SetChinese(false);
            Assert(game.stations.Length == 3 && game.stations.All(s => s.riddle && s.riddle.answers.Length == 3), "Three complete riddle definitions are assigned");
            Assert(game.RoundCount == 3 && game.rounds.All(r => r && r.riddles.Length == 3) && game.rounds.SelectMany(r => r.riddles).Distinct().Count() == 9, "Three rounds contain nine distinct bilingual riddle assets");
            Assert(!preview.enableKeyboardFallback && !preview.Active && Object.FindObjectOfType<XRDeviceSimulator>(), "The default preview uses the existing XR Device Simulator instead of simplified keyboard controls");
            var trackedControllers = game.playerRig.GetComponentsInChildren<ActionBasedController>().Where(c => c.name == "Left Controller" || c.name == "Right Controller").ToArray();
            Assert(trackedControllers.Length == 2 && trackedControllers.All(c => c.enableInputTracking && c.model && c.model.GetComponentsInChildren<Renderer>().Length > 0), "Both existing controller models are active with tracking enabled");
            Assert(game.head.position.y > 1.4f && game.head.position.y < 2f, "The simulator starts at standing eye height");
            Assert(Object.FindObjectOfType<LanternFestivalPresentation>() && GameObject.Find("Festival pavilion") && !GameObject.Find("Lantern Garden - authored environment"), "The realistic festival environment replaces the active prototype");
            Assert(game.stations.All(s => s.lanternSurfaces.Length > 0 && s.lanternSurfaces.All(r => r.sharedMaterial.mainTexture && r.GetComponent<MeshFilter>().sharedMesh.vertexCount > 1000)), "All three gameplay lanterns use the detailed textured model");
            var background = ui.FullPanel.transform.Find("Background").GetComponent<Image>();
            Assert(background.sprite && background.color.a >= .75f && background.color.a < 1 && background.raycastTarget, "The rounded festival panel is translucent and retains UI raycasts");
            LanternPresentationSetup.Report();
            Assert(flow.Phase == SessionPhase.Briefing && ui.FullPanel.gameObject.activeSelf, "Briefing is shown on entry");
            Assert(!game.stations[0].TryAnswer(game.stations[0].riddle.correctAnswer) && game.Attempts == 0, "Answers cannot be submitted from briefing or out of range");
            Directory.CreateDirectory(Output);
            ScreenCapture.CaptureScreenshot(Output + "/14-xr-font-and-controllers.png");
            for (int i = 0; i < 4; i++) yield return null;
            var xrClick = PressWithSimulatedController(ui.LanguageButton, game);
            while (xrClick.MoveNext()) yield return null;
            Assert(SessionLanguage.IsChinese, "A real simulated-controller trigger click switches the briefing language");
            SessionLanguage.SetChinese(false);
            CaptureMain("01-briefing-en.png"); CaptureOverview(game);
            for (int i = 0; i < 4; i++) yield return null;
            Click(ui.LanguageButton, game.head.GetComponent<Camera>());
            Assert(SessionLanguage.IsChinese && ui.BodyText.text.Contains("三轮"), "Language button switches the three-round briefing to Chinese");
            CaptureMain("02-briefing-zh.png");
            Click(ui.LanguageButton, game.head.GetComponent<Camera>());
            Click(ui.PrimaryButton, game.head.GetComponent<Camera>());
            Assert(flow.Phase == SessionPhase.Tutorial, "How to Play opens the tutorial");
            CaptureMain("07-tutorial-en.png");
            Click(ui.PrimaryButton, game.head.GetComponent<Camera>());
            for (int i = 0; i < 4; i++) yield return null;
            Assert(flow.AcceptsGameplay, "Tutorial starts exploration");
            Assert(game.FocusedStation == null && game.stations.All(s => !s.Panel.gameObject.activeSelf), "Riddles stay hidden before deliberate torch contact");
            var guide=game.GetComponent<LanternFestivalGuide>();
            Assert(guide && guide.npc && guide.torch && !guide.CanUseTorch,"The festival guide and recoverable torch initialize");
            Transform stand = guide.torch.transform.parent.Find("Torch stand");
            Transform table = guide.torch.transform.parent.Find("Carved Chinese tea table");
            Assert(stand && stand.GetComponent<Collider>().enabled && !stand.GetComponent<MeshRenderer>().enabled &&
                table && table.GetComponentsInChildren<MeshRenderer>().All(renderer => renderer.sharedMaterial.mainTexture &&
                    renderer.sharedMaterial.GetTexture("_BumpMap")),
                "The textured carved table replaces the display while the stand collider stays enabled");
            var tableRenderers = table.GetComponentsInChildren<MeshRenderer>();
            float tabletop = tableRenderers.Max(renderer => renderer.bounds.max.y);
            Assert(Mathf.Abs(guide.torch.transform.position.y - tabletop - .026f) < .01f,
                "The fitted table sits directly underneath the torch's unchanged return height");
            Vector3 entryView = new Vector3(.25f, 1.55f, -4.65f);
            Vector3 entryLookAt = new Vector3(-1.55f, 1.05f, -2.5f);
            FYP2ExpansionCapture.Shot(entryView, Quaternion.LookRotation(entryLookAt - entryView), 49,
                "Documentation/FYP2/LanternGarden/21-guide-and-torch-table.png");
            Approach(game,0);for(int i=0;i<4;i++)yield return null;
            Assert(!SweepWick(game, game.stations[0]) &&
                !game.stations[0].TryAnswer(game.stations[0].riddle.correctAnswer) && game.Attempts == 0,
                "An empty hand cannot open a riddle or submit an answer");
            SessionRig.Recenter(game.playerRig,game.head,game.spawnPosition);for(int i=0;i<4;i++)yield return null;
            Click(guide.takeButton,game.head.GetComponent<Camera>());yield return null;
            Assert(guide.CanUseTorch,"Taking a torch equips the left controller without keyboard input");
            guide.torch.ReturnToStand();yield return null;Assert(!guide.CanUseTorch,"Returning the torch restores the pickup state");
            var direct=game.playerRig.GetComponentsInChildren<XRDirectInteractor>(true).FirstOrDefault(i=>i.name.Contains("Left")||i.transform.parent.name.Contains("Left"));
            if(!direct)direct=game.playerRig.GetComponentsInChildren<XRDirectInteractor>(true).First();
            direct.StartManualInteraction((IXRSelectInteractable)guide.torch.grab);yield return null;
            Assert(guide.CanUseTorch,"A native XRI grab also collects the torch");direct.EndManualInteraction();guide.torch.ReturnToStand();guide.TakeTorch();yield return null;
            var markers = game.stations.Select(s => s.GetComponent<LanternStationMarker>()).ToArray();
            Assert(markers.All(m => m && m.board.gameObject.activeInHierarchy && m.actionText.text == "TOUCH THE WICK"), "All three destination signs invite approach from the entrance");
            Physics.SyncTransforms();
            Assert(markers.All(m => !Physics.Linecast(game.head.position, m.numberText.transform.position) && Vector3.Dot(m.board.forward, Vector3.ProjectOnPlane(m.board.position - game.head.position, Vector3.up).normalized) > .99f), "Every numbered sign faces the player on the near side of its post without collider occlusion");
            Assert(game.stations.All(s => s.glow.intensity >= 2.5f && s.glow.range >= 6 && s.unlitEmission.maxColorComponent > 2), "Awaiting-answer lanterns have prominent warm light before they are solved");
            CaptureMain("17-entrance-guidance-en.png");
            foreach (var offset in new[] { Vector3.right * 3.4f, Vector3.forward * 3.4f })
            {
                MoveNearStation(game, game.stations[0], offset);
                for (int i = 0; i < 4; i++) yield return null;
                var marker = markers[0]; Physics.SyncTransforms();
                Assert(marker.board.gameObject.activeInHierarchy && !Physics.Linecast(game.head.position, marker.numberText.transform.position), "The approach sign remains unblocked from a side or rear viewpoint");
            }
            CaptureMain("18-rear-guidance-en.png");
            Approach(game, 0);
            for (int i = 0; i < 4; i++) yield return null;
            var first = game.stations[0];
            Assert(game.FocusedStation == null && !first.Panel.gameObject.activeSelf, "Walking into range with the torch does not open a riddle");
            Vector3 missedWick = first.WickPosition + Vector3.up * .25f;
            Assert(!game.TryOpenFromTorchSweep(missedWick - Vector3.right * .3f, missedWick + Vector3.right * .3f),
                "A sideways sweep above the wick misses");
            Assert(SweepWick(game, first) && game.FocusedStation == first && first.Panel.gameObject.activeSelf &&
                game.TorchContacts == 1 && game.LastContactDistance < .001f,
                "A single fast movement crossing the wick opens its paper even with both endpoints outside");
            Assert(!first.PaperReady && !first.TryAnswer(first.riddle.correctAnswer) && game.Attempts == 0,
                "Answer input is locked during the paper reveal");
            Assert(!SweepWick(game, first) && game.TorchContacts == 1, "Contact pulses cannot reopen a visible paper");
            var reveal = WaitForPaper(first);
            while (reveal.MoveNext()) yield return null;
            Vector3 fixedPaper = first.Panel.transform.position;
            Quaternion fixedRotation = first.Panel.transform.rotation;
            MoveNearStation(game, first, Vector3.back * 1.75f + Vector3.right * .12f);
            for (int i = 0; i < 4; i++) yield return null;
            Assert(Vector3.Distance(first.Panel.transform.position, fixedPaper) < .001f &&
                Quaternion.Angle(first.Panel.transform.rotation, fixedRotation) < .01f,
                "The paper stays anchored during small player movements");
            Click(first.Panel.transform.Find("Language").GetComponent<Button>(), game.head.GetComponent<Camera>());
            Assert(SessionLanguage.IsChinese, "The revealed paper retains the bilingual controls");
            SessionLanguage.SetChinese(false);
            CaptureMain("11-close-approach-en.png");

            Click(ui.PauseButton, game.head.GetComponent<Camera>());
            Physics.SyncTransforms();
            Assert(flow.Phase == SessionPhase.Paused && !first.Panel.gameObject.activeSelf &&
                !Physics.Linecast(game.head.position, ui.FullPanel.transform.position),
                "Pausing closes the paper and the pause menu appears ahead of the lantern post");
            CaptureMain("12-close-pause-en.png");
            Click(ui.PrimaryButton, game.head.GetComponent<Camera>());
            Approach(game, 0);
            reveal = OpenPaper(game, first);
            while (reveal.MoveNext()) yield return null;
            CaptureMain("03-riddle-en.png");
            SessionLanguage.SetChinese(true);
            Assert(first.QuestionText.text == first.riddle.question.chinese, "Question and answer language changes during play");
            CaptureMain("04-riddle-zh.png"); SessionLanguage.SetChinese(false);
            flow.Pause(); float pausedAt = flow.DurationSeconds;
            for (int i = 0; i < 8; i++) yield return null;
            Assert(flow.Phase == SessionPhase.Paused && Mathf.Abs(flow.DurationSeconds - pausedAt) < .01f, "Pause freezes session duration");
            Assert(!first.TryAnswer(first.riddle.correctAnswer) && !SweepWick(game, first) && game.Attempts == 0,
                "Paused sessions reject answers and torch touches");
            CaptureMain("08-paused-en.png");
            Click(ui.PrimaryButton, game.head.GetComponent<Camera>());
            reveal = OpenPaper(game, first);
            while (reveal.MoveNext()) yield return null;
            int wrong = (first.riddle.correctAnswer + 1) % 3;
            xrClick = PressWithSimulatedController(first.AnswerButtons[wrong], game);
            while (xrClick.MoveNext()) yield return null;
            Assert(!first.Solved && game.Attempts == 1 && game.SolvedCount == 0, "Wrong answers give feedback without lighting a lantern");
            Click(first.AnswerButtons[first.riddle.correctAnswer], game.head.GetComponent<Camera>());
            Assert(first.Solved && game.SolvedCount == 1 && game.Attempts == 2, "Correct answer lights one lantern exactly once");
            var lightProperties = new MaterialPropertyBlock(); first.lanternSurfaces[0].GetPropertyBlock(lightProperties);
            Assert(first.glow.intensity > 2 && lightProperties.GetColor("_EmissionColor").maxColorComponent > 2 && first.lanternSurfaces[0].sharedMaterial.GetTexture("_EmissionMap"), "Solving a textured lantern increases its masked silk emission and warm light");
            Assert(!first.TryAnswer(first.riddle.correctAnswer) && game.Attempts == 2, "Solved lanterns reject duplicate answer delivery");
            Assert(first.QuestionText.text == first.riddle.fact.english, "A correct answer displays its cultural fact");
            CaptureMain("09-cultural-fact-en.png");
            Click(first.ContinueButton, game.head.GetComponent<Camera>());
            for (int i = 0; i < 3; i++) yield return null;
            Assert(first.GetComponent<LanternStationMarker>().actionText.text == "COMPLETED", "A solved destination changes its invitation to completed");
            for (int index = 1; index < 3; index++)
            {
                Approach(game, index);
                var station = game.stations[index];
                reveal = OpenPaper(game, station);
                while (reveal.MoveNext()) yield return null;
                Click(station.AnswerButtons[station.riddle.correctAnswer], game.head.GetComponent<Camera>());
                Assert(game.SolvedCount == index + 1, "Completing lantern " + (index + 1) + " advances progress");
                Click(station.ContinueButton, game.head.GetComponent<Camera>());
            }
            for (int i = 0; i < 4; i++) yield return null;
            Assert(flow.Phase == SessionPhase.RoundResults && flow.Result == null && game.CompletedRounds[0].score == 75, "Round one ends with a 75-point summary without ending the whole experience");
            Assert(LocalGameDatabase.History().Count==0, "Intermediate rounds do not save a duplicate completion record");
            CaptureMain("15-round-one-results-en.png");
            float betweenRounds = flow.DurationSeconds;
            for (int i = 0; i < 8; i++) yield return null;
            Assert(Mathf.Abs(flow.DurationSeconds - betweenRounds) < .01f, "Round summaries stop the gameplay timer");
            SessionLanguage.SetChinese(true); CaptureMain("16-round-one-results-zh.png");
            Click(ui.SecondaryButton, game.head.GetComponent<Camera>());
            Assert(ui.BodyText.text.Contains(game.rounds[0].riddles[2].fact.chinese), "Round summary reviews the facts from that round");
            for (int roundIndex = 1; roundIndex < 3; roundIndex++)
            {
                Click(ui.PrimaryButton, game.head.GetComponent<Camera>());
                game.NextRound(); // A second delivery while fading must be ignored.
                double deadline = EditorApplication.timeSinceStartup + 5;
                while ((!flow.AcceptsGameplay || game.Transitioning) && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert(guide.CanUseTorch,"The torch stays with the player between rounds");
                Assert(game.RoundIndex == roundIndex && flow.AcceptsGameplay && !game.Transitioning, "Next Round advances exactly once and skips repeated teaching");
                Vector3 displacement = game.head.position - game.spawnPosition; displacement.y = 0;
                Assert(displacement.magnitude < .05f && game.Attempts == 0 && game.SolvedCount == 0, "The player returns to spawn and all three lanterns reset");
                Assert(SessionLanguage.IsChinese && game.stations[0].riddle == game.rounds[roundIndex].riddles[0], "Round transition preserves language and installs the next three riddles");
                Assert(game.stations.All(s => s.GetComponent<LanternStationMarker>().actionText.text == "用火把碰灯芯" && Mathf.Abs(s.glow.intensity - s.unlitLightIntensity) < .01f), "The next round restores all destination signs and bright awaiting-answer lights");
                for (int index = 0; index < 3; index++)
                {
                    Approach(game, index);
                    var station = game.stations[index];
                    reveal = OpenPaper(game, station);
                    while (reveal.MoveNext()) yield return null;
                    if (index == 0) { CaptureMain("round-" + (roundIndex + 1) + "-question-zh.png"); SessionLanguage.SetChinese(false); CaptureMain("round-" + (roundIndex + 1) + "-question-en.png"); SessionLanguage.SetChinese(true); }
                    Click(station.AnswerButtons[station.riddle.correctAnswer], game.head.GetComponent<Camera>());
                    Click(station.ContinueButton, game.head.GetComponent<Camera>());
                }
                for (int i = 0; i < 4; i++) yield return null;
                Assert(game.CompletedRounds.Count == roundIndex + 1 && game.CompletedRounds[roundIndex].score == 100, "Each later round records its own score");
            }
            Assert(flow.Phase == SessionPhase.Results && flow.Result != null, "Only round three opens the final results");
            Assert(flow.Result.score == 90 && Mathf.Abs(flow.Result.accuracyOrCompletion - .9f) < .001f && flow.Result.rounds.Length == 3 && game.TotalAttempts == 10, "Overall accuracy uses all nine correct answers and ten attempts, with three saved round summaries");
            Assert(LocalGameDatabase.History().Count(r => r.sessionId == flow.Result.sessionId) == 1, "The completed session is saved locally once without a login or network");
            string saved = flow.Result.sessionId;
            flow.Complete(100, 1); Assert(flow.Result.sessionId == saved, "Completing an already finished session cannot create a duplicate result");
            CaptureMain("05-results-en.png");
            SessionLanguage.SetChinese(false); CaptureMain("05-results-en.png");
            SessionLanguage.SetChinese(true); CaptureMain("06-results-zh.png");
            Click(ui.SecondaryButton, game.head.GetComponent<Camera>());
            Assert(ui.BodyText.text.Contains(game.rounds[0].riddles[2].fact.chinese), "Final review begins with the first round");
            Click(ui.SecondaryButton, game.head.GetComponent<Camera>());
            Assert(ui.BodyText.text.Contains(game.rounds[1].riddles[2].fact.chinese), "Final review can page to round two");
            Click(ui.SecondaryButton, game.head.GetComponent<Camera>());
            Assert(ui.BodyText.text.Contains(game.rounds[2].riddles[2].fact.chinese), "Final review can page to round three");
            CaptureMain("10-review-zh.png");
            Click(ui.PrimaryButton, game.head.GetComponent<Camera>());
            Assert(flow.Phase == SessionPhase.Briefing && game.SolvedCount == 0 && game.Attempts == 0 && game.TotalAttempts == 0 && game.RoundIndex == 0 && game.CompletedRounds.Count == 0 && game.TorchContacts == 0 && flow.Result == null && flow.DurationSeconds == 0, "Replay clears every round, score, result and duration");
            Assert(SessionLanguage.IsChinese, "Replay preserves the chosen language");
            Click(ui.SecondaryButton, game.head.GetComponent<Camera>());
            Assert(flow.AcceptsGameplay, "Skip tutorial starts a new round");
            Assert(Application.CanStreamedLevelBeLoaded(flow.menuScene), "The return destination is a real included Build Settings scene");
            var allObjects = game.gameObject.scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true));
            Assert(allObjects.All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "Lantern scene contains no missing-script components");
            string requestedScene = null;
            flow.PreviewExitOverride = destination => requestedScene = destination;
            flow.Pause(); Click(ui.ReturnButton, game.head.GetComponent<Camera>());
            Assert(requestedScene == "Main Menu Scence" && flow.Phase == SessionPhase.Exited, "Return button requests the correct destination without loading the large main menu during verification");
        }
        static void Approach(LanternGardenGame game, int index) { MoveNearStation(game, game.stations[index], Vector3.back * 1.75f); }
        static bool SweepWick(LanternGardenGame game, LanternStation station)
        {
            Vector3 wick = station.WickPosition;
            return game.TryOpenFromTorchSweep(wick - Vector3.right * .30f, wick + Vector3.right * .30f);
        }

        static IEnumerator OpenPaper(LanternGardenGame game, LanternStation station)
        {
            for (int i = 0; i < 3; i++) yield return null;
            Physics.SyncTransforms();
            Assert(SweepWick(game, station), "A torch sweep opens station " + station.stationNumber);
            var reveal = WaitForPaper(station);
            while (reveal.MoveNext()) yield return null;
        }

        static IEnumerator WaitForPaper(LanternStation station)
        {
            double deadline = EditorApplication.timeSinceStartup + 3;
            while (!station.PaperReady && EditorApplication.timeSinceStartup < deadline) yield return null;
            Assert(station.PaperReady && station.Panel.gameObject.activeSelf, "Paper input activates after the reveal animation");
        }
        static IEnumerator PressWithSimulatedController(Button button, LanternGardenGame game)
        {
            var simulator = Object.FindObjectOfType<XRDeviceSimulator>();
            var controller = game.playerRig.GetComponentsInChildren<ActionBasedController>().First(c => c.name == "Right Controller");
            var ray = game.playerRig.GetComponentsInChildren<XRRayInteractor>().First(r => r.xrController == controller && r.enableUIInteraction);
            var module = EventSystem.current.GetComponent<XRUIInputModule>();
            bool previousMouse = module.enableMouseInput; module.enableMouseInput = false;
            var assets=Object.FindObjectsOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager>().SelectMany(m=>m.actionAssets).Distinct().ToArray();
            var originalDevices=assets.Select(a=>a.devices).ToArray();
            var simulatedDevices=UnityEngine.InputSystem.InputSystem.devices.Where(d=>d.layout.StartsWith("XRSimulated")||d is UnityEngine.InputSystem.Keyboard||d is UnityEngine.InputSystem.Mouse).ToArray();
            Debug.Log("Simulator input isolation: real XR active="+UnityEngine.XR.XRSettings.isDeviceActive+" devices="+simulatedDevices.Length);
            foreach(var a in assets)a.devices=simulatedDevices;
            var type = typeof(XRDeviceSimulator);
            var stateField = type.GetField("m_RightControllerState", BindingFlags.Instance | BindingFlags.NonPublic);
            var targetField = type.GetField("m_TargetedDeviceInput", BindingFlags.Instance | BindingFlags.NonPublic);
            targetField.SetValue(simulator, Enum.ToObject(targetField.FieldType, 0));
            Vector3 origin = game.head.position + game.head.right * .2f - Vector3.up * .2f + game.head.forward * .3f;
            var rectangle = (RectTransform)button.transform;
            Vector3 destination = rectangle.TransformPoint(rectangle.rect.center);
            var localRotation = Quaternion.Inverse(controller.transform.parent.rotation) * Quaternion.LookRotation(destination - origin, Vector3.up);
            var localPosition = controller.transform.parent.InverseTransformPoint(origin);
            Action<bool> input = pressed => {
                var state = (XRSimulatedControllerState)stateField.GetValue(simulator);
                state.devicePosition = localPosition; state.deviceRotation = localRotation;
                state.isTracked = true; state.trackingState = (int)(UnityEngine.XR.InputTrackingState.Position | UnityEngine.XR.InputTrackingState.Rotation);
                state.trigger = pressed ? 1f : 0;
                state.buttons = (ushort)(pressed ? 1 << (int)ControllerButton.TriggerButton : 0);
                stateField.SetValue(simulator, state);
            };
            try
            {
                double deadline = EditorApplication.timeSinceStartup + 5;
                bool hovering = false;
                while (EditorApplication.timeSinceStartup < deadline)
                {
                    input(false); Canvas.ForceUpdateCanvases(); game.head.GetComponent<Camera>().Render();
                    yield return null;
                    if (ray.TryGetCurrentUIRaycastResult(out var hit) && hit.gameObject &&
                        (hit.gameObject == button.gameObject || hit.gameObject.transform.IsChildOf(button.transform))) { hovering = true; break; }
                }
                if(!hovering){ CaptureMain("torch-ui-ray-failure.png"); ray.TryGetCurrentUIRaycastResult(out var uiHit); ray.TryGetCurrent3DRaycastHit(out var physicalHit); Debug.Log("Torch UI diagnostic: actionEnabled="+controller.positionAction.action.enabled+" actionValue="+controller.positionAction.action.ReadValue<Vector3>()+" mode="+simulator.deviceMode+" controls="+controller.positionAction.action.controls.Count+" devices="+string.Join(",",UnityEngine.InputSystem.InputSystem.devices.Select(d=>d.name+":"+d.layout))+" simulators="+Object.FindObjectsOfType<XRDeviceSimulator>().Length+" ray="+ray.transform.position+" forward="+ray.transform.forward+" target="+destination+" UI="+(uiHit.gameObject?uiHit.gameObject.name:"none")+" physics="+(physicalHit.collider?physicalHit.collider.name:"none")); }
                Assert(hovering, "The tracked right-hand ray reaches " + button.name);
                for (int frame = 0; frame < 8; frame++) { input(true); yield return null; }
                for (int frame = 0; frame < 8; frame++) { input(false); yield return null; }
            }
            finally { input(false); module.enableMouseInput = previousMouse; for(int i=0;i<assets.Length;i++)assets[i].devices=originalDevices[i]; }
        }
        static void MoveNearStation(LanternGardenGame game, LanternStation station, Vector3 offset)
        {
            var controller = game.playerRig.GetComponent<CharacterController>();
            bool wasEnabled = controller && controller.enabled; if (wasEnabled) controller.enabled = false;
            game.playerRig.SetPositionAndRotation(station.transform.position + offset + Vector3.up * .04f,
                Quaternion.LookRotation(-offset.normalized, Vector3.up));
            game.GetComponent<LanternDesktopPreview>().ResetView();
            if (wasEnabled) controller.enabled = true;
        }
        static void Click(Button button, Camera camera)
        {
            Canvas.ForceUpdateCanvases();
            // The editor can run verification while Game view is hidden. Graphic
            // depths must come from a rendered canvas before screen-space hit tests.
            camera.Render();
            Assert(button && button.gameObject.activeInHierarchy && button.interactable, "Clickable control: " + (button ? button.name : "missing"));
            var rect = (RectTransform)button.transform;
            var point = camera.WorldToScreenPoint(rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = new Vector2(point.x, point.y), button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
            if (!hits.Any(h => h.gameObject == button.gameObject || h.gameObject.transform.IsChildOf(button.transform)))
                throw new InvalidOperationException("UI raycast missed " + button.name + "; screen=" + point + "; camera=" + camera.pixelRect + "; graphic depth=" + button.targetGraphic.depth + "; hits=" + string.Join(", ", hits.Select(h => h.gameObject.name)));
            Assert(true, "World-space UI raycast reaches " + button.name);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }
        static void Finish(bool passed, Exception failure)
        {
            EditorApplication.update -= Tick; sequence = null;
            try
            {
                SessionLanguage.SetChinese(originalLanguage);
                Application.runInBackground = originalBackground;
                LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=oldDatabasePath;
                Directory.CreateDirectory(Output);
                File.WriteAllText(Output + "/verification.txt", (passed ? "PASS" : "FAIL") + "\n" + DateTime.Now.ToString("s") + "\n" + string.Join("\n", checks) + (failure == null ? "" : "\n" + failure));
                File.WriteAllText("Library/FYP2/verification-progress.txt", (passed ? "PASS" : "FAIL") + "\n" + (failure == null ? "" : failure.ToString()));
                if (passed) Debug.Log("Lantern Garden verification passed. Headset controls still require physical device testing. SQLite data was isolated from production saves.");
                else Debug.LogError("Lantern Garden verification failed: " + failure);
            }
            finally { EditorApplication.isPlaying = false; }
        }
        [MenuItem("Tools/FYP2/Capture Lantern Garden")]
        public static void Capture()
        {
            var game = Object.FindObjectOfType<LanternGardenGame>();
            if (!game) throw new InvalidOperationException("Open Lantern Garden before capture.");
            CaptureOverview(game); CaptureMain("current-view.png");
        }
        static void CaptureOverview(LanternGardenGame game)
        {
            var source = game.head.GetComponent<Camera>();
            var go = new GameObject("Temporary garden preview camera"); var camera = go.AddComponent<Camera>(); camera.CopyFrom(source);
            go.transform.position = new Vector3(14, 11, -15); go.transform.LookAt(new Vector3(0, 1.2f, 1.4f)); camera.fieldOfView = 59;
            var canvases = Object.FindObjectsOfType<Canvas>().Where(c => c.gameObject.activeSelf).ToArray();
            foreach (var canvas in canvases) canvas.gameObject.SetActive(false);
            try { Render(camera, "00-courtyard-overview.png"); }
            finally { foreach (var canvas in canvases) if (canvas) canvas.gameObject.SetActive(true); Object.DestroyImmediate(go); }
        }
        static void CaptureMain(string name)
        {
            var game = Object.FindObjectOfType<LanternGardenGame>();
            Canvas.ForceUpdateCanvases(); Render(game.head.GetComponent<Camera>(), name);
        }
        static void Render(Camera camera, string name)
        {
            Directory.CreateDirectory(Output);
            var previous = camera.targetTexture; var active = RenderTexture.active; float aspect = camera.aspect;
            var texture = RenderTexture.GetTemporary(1440, 900, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(1440, 900, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = texture; camera.aspect = 1.6f; camera.Render(); RenderTexture.active = texture;
                pixels.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0); pixels.Apply(); File.WriteAllBytes(Output + "/" + name, pixels.EncodeToPNG());
            }
            finally { camera.targetTexture = previous; camera.aspect = aspect; RenderTexture.active = active; RenderTexture.ReleaseTemporary(texture); Object.DestroyImmediate(pixels); }
        }
    }
}
#endif
