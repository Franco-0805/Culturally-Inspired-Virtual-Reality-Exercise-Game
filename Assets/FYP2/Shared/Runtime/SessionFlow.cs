using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FYP2.Shared
{
    public enum SessionPhase { Briefing, Tutorial, Playing, Paused, Results, Exited, RoundResults, Preparing }

    [Serializable]
    public class SessionRoundResult
    {
        public int round, correctAnswers, attempts, score;
        public float durationSeconds;
    }

    [Serializable]
    public class SessionResult
    {
        public string sessionId, profileId, gameId, culture, completedAt, appVersion;
        public int score;
        public float durationSeconds, accuracyOrCompletion;
        public int completedStages, totalStages;
        public SessionRoundResult[] rounds;
        public Newtonsoft.Json.Linq.JObject motionCapture;
        public Newtonsoft.Json.Linq.JObject extraDetails;
    }

    public sealed class SessionFlow : MonoBehaviour
    {
        public string gameId = "lantern_riddle";
        public string culture = "Chinese";
        public string menuScene = "Main Menu Scence";
        public SessionPhase Phase { get; private set; } = SessionPhase.Briefing;
        public SessionResult Result { get; private set; }
        public float DurationSeconds { get; private set; }
        public event Action<SessionPhase> Changed;
        public event Action<SessionResult> Completed;
        public Func<bool> PreparationReady { private get; set; }
        string sessionOwnerId;
#if UNITY_EDITOR
        [NonSerialized] public Action<string> PreviewExitOverride;
#endif
        public bool AcceptsGameplay => Phase == SessionPhase.Playing;

        void Update() { if (AcceptsGameplay) DurationSeconds += Time.unscaledDeltaTime; }
        void OnApplicationPause(bool paused) { if (paused) Pause(); }
        void OnApplicationFocus(bool focused) { if (!focused && !Application.isEditor) Pause(); }
        public void ShowTutorial() { if (Phase == SessionPhase.Briefing) Change(SessionPhase.Tutorial); }
        public void BeginPlaying()
        {
            if (Phase != SessionPhase.Briefing && Phase != SessionPhase.Tutorial) return;
            if (PreparationReady != null) Change(SessionPhase.Preparing);
            else EnterPlay();
        }
        void EnterPlay()
        {
            if (sessionOwnerId == null) sessionOwnerId = SessionAccount.UserId;
            Change(SessionPhase.Playing);
        }
        public void PrepareDuringPlay()
        {
            if (AcceptsGameplay && PreparationReady != null) Change(SessionPhase.Preparing);
        }
        public void ConfirmPreparation()
        {
            if (Phase == SessionPhase.Preparing && PreparationReady != null && PreparationReady()) EnterPlay();
        }
        public void Pause()
        {
            if (AcceptsGameplay || Phase == SessionPhase.Preparing) Change(SessionPhase.Paused);
        }
        public void Resume()
        {
            if (Phase != SessionPhase.Paused) return;
            if (PreparationReady != null && !PreparationReady()) Change(SessionPhase.Preparing);
            else EnterPlay();
        }
        public void ShowRoundResults() { if (AcceptsGameplay) Change(SessionPhase.RoundResults); }
        public void BeginNextRound() { if (Phase == SessionPhase.RoundResults) Change(SessionPhase.Playing); }
        public void Restart()
        {
            Result = null; DurationSeconds = 0;
            sessionOwnerId = null;
            Change(SessionPhase.Briefing);
        }
        public void Complete(int score, float accuracy, SessionRoundResult[] rounds = null, int completedStages = 0, int totalStages = 0, Newtonsoft.Json.Linq.JObject motionCapture = null, Newtonsoft.Json.Linq.JObject extraDetails = null)
        {
            if (!AcceptsGameplay || Result != null) return;
            Result = new SessionResult {
                sessionId = Guid.NewGuid().ToString("N"), profileId = sessionOwnerId, gameId = gameId, culture = culture,
                score = Mathf.Clamp(score, 0, 100), durationSeconds = DurationSeconds,
                accuracyOrCompletion = Mathf.Clamp01(accuracy),
                completedAt = DateTime.UtcNow.ToString("o"), appVersion = Application.version,
                rounds = rounds, completedStages = completedStages, totalStages = totalStages,
                motionCapture = motionCapture, extraDetails = extraDetails
            };
            Change(SessionPhase.Results);
            Completed?.Invoke(Result);
        }
        public void ReturnToMenu()
        {
            if (Phase == SessionPhase.Exited) return;
            if (!Application.CanStreamedLevelBeLoaded(menuScene))
            { Debug.LogError("The main menu is missing from Build Settings: " + menuScene); return; }
            Change(SessionPhase.Exited);
            ReturnToMainMenuButton.ReturnDirectlyToMainMenu = SessionAccount.IsSignedIn;
#if UNITY_EDITOR
            if (PreviewExitOverride != null) { PreviewExitOverride(menuScene); return; }
#endif
            FYP2.Hub.SceneTravel.ReturnToHub();
        }
        void Change(SessionPhase phase) { Phase = phase; Changed?.Invoke(phase); }
    }
}
