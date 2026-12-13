using System;
using System.IO;
using System.Linq;
using System.Reflection;
using FYP2.Dragon;
using FYP2.LocalData;
using FYP2.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    public static class DragonPracticeSceneVerification
    {
        const string Pending = "FYP2.DragonPracticeSceneVerification.Pending";
        static readonly string Output = Path.GetFullPath("Library/FYP2/FinalDemoVerification");
        static string oldPath;
        static double deadline;
        static bool previousRunInBackground;

        [InitializeOnLoadMethod]
        static void Install() => EditorApplication.playModeStateChanged += OnPlayMode;

        [MenuItem("Tools/FYP2/Verify Dragon Practice Scene")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the active scene and run this check in Edit Mode.");

            Directory.CreateDirectory(Output);
            EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");
            SessionState.SetBool(Pending, true);
            SessionState.SetBool(EditorXRInputMode.ForceSimulation, true);
            EditorApplication.isPlaying = true;
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
            SessionState.SetBool(Pending, false);
            previousRunInBackground = Application.runInBackground;
            Application.runInBackground = true;
            oldPath = LocalGameDatabase.VerificationPath;
            LocalGameDatabase.Close();
            LocalGameDatabase.VerificationPath = Path.Combine(Output, Guid.NewGuid().ToString("N"), "practice.db");
            deadline = EditorApplication.timeSinceStartup + 45;
            EditorApplication.update += CheckScene;
        }

        static void CheckScene()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            try
            {
                var game = Object.FindObjectOfType<DragonBoatFestival>();
                if (EditorApplication.timeSinceStartup >= deadline)
                    throw new TimeoutException($"Dragon Boat controls did not initialise. Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}; game present: {game != null}; frames: {Time.frameCount}; paused: {EditorApplication.isPaused}.");
                if (game == null || !Object.FindObjectsOfType<Button>().Any(button => button.name == "Drumming mode")) return;
                EditorApplication.update -= CheckScene;
                game.SelectMode(DragonRaceMode.Drumming);
                game.ShowTutorial();
                Click("Practice");
                Click("Check practice timing");
                var initial = Label();
                Require(game.Phase == DragonRacePhase.Paused && (initial.Contains("0.") || initial.Contains("0 个")), "Empty review should ask for more samples.");
                Click("Resume practice");
                Require(game.Phase == DragonRacePhase.Practice, "Practice should resume from the review.");

                var clock = typeof(DragonBoatFestival).GetField("practiceStartedAt", BindingFlags.Instance | BindingFlags.NonPublic);
                float practiceStart = (float)clock.GetValue(game);
                float period = 60f / game.Stage.bpm;
                for (int beat = 1; beat <= 8; beat++)
                {
                    clock.SetValue(game, Time.unscaledTime - (beat * period + .11f));
                    game.RegisterAction(1 - beat % 2);
                    game.RegisterAction(beat % 2);
                    game.RegisterAction(beat % 2);
                }
                clock.SetValue(game, practiceStart);
                Click("Check practice timing");
                var text = Label();
                Require(text.Contains("+110") && (text.Contains("8 beats") || text.Contains("8 个节拍")), "Review should show eight distinct late beats.");
                Capture(game.head.GetComponent<Camera>());
                Click("Reset practice");
                Click("Check practice timing");
                Require(!Label().Contains("+110"), "Reset must clear the diagnostic.");
                Click("Start after timing review");
                Require(game.Phase == DragonRacePhase.Countdown, "Race should transition from timing review.");
                Require(!Object.FindObjectsOfType<Button>().Any(button => button.name == "Check practice timing"),
                    "Timing review must be hidden in the race.");
                Require(LocalGameDatabase.History("dragonboat").Count == 0, "Practice must not save a race row.");
                Finish("PASS\nPractice review, expected-hand filtering, duplicate input, reset, race countdown and no practice race row.\n" + text, true);
            }
            catch (Exception error)
            {
                Finish("FAIL\n" + error, false);
            }
        }

        static void Capture(Camera camera)
        {
            const int width = 1280;
            const int height = 720;
            var target = new RenderTexture(width, height, 24);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(Output, "practice-timing.png"), ImageConversion.EncodeToPNG(image));
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = previousActive;
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(target);
            }
        }

        static void Click(string name) => Object.FindObjectsOfType<Button>().Single(button => button.name == name).onClick.Invoke();

        static string Label() => Object.FindObjectsOfType<TMP_Text>().Single(label => label.name == "Practice timing summary").text;

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static void Finish(string result, bool passed)
        {
            EditorApplication.update -= CheckScene;
            File.WriteAllText(Path.Combine(Output, "dragon-practice-scene.txt"), result);
            LocalGameDatabase.Close();
            LocalGameDatabase.VerificationPath = oldPath;
            Application.runInBackground = previousRunInBackground;
            EditorApplication.isPlaying = false;
            if (Application.isBatchMode || Environment.GetEnvironmentVariable("FYP2_PRACTICE_CAPTURE_EXIT") == "1")
                EditorApplication.delayCall += () => EditorApplication.Exit(passed ? 0 : 1);
            else Debug.Log(result);
        }
    }
}
