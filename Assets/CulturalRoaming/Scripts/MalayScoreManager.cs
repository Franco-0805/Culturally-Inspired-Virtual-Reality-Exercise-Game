using UnityEngine;

namespace CulturalRoaming
{
    public struct MalayScoreSnapshot
    {
        public int cans, throws, hits, prayers, pages, availableTurns;
        public int flyingHits, popUpHits;
        public MalayPrayerProgress.Result[] prayerResults;
        public float cleanup, kapak, prayer, quran, inactivity;
        public float Total => Mathf.Max(0f, 10f + cleanup + kapak + prayer + quran - inactivity);
    }

    /// <summary>One score calculation for both the in-game HUD and the round results.</summary>
    public sealed class MalayScoreManager : MonoBehaviour
    {
        CulturalRoamingModule module;
        CulturalRoamingHud hud;
        MalayPrayerProgress prayerProgress;
        QuranReadingProgress reading;
        KapakChallenge challenge;
        float inactivityPenalty;

        public void Initialize(CulturalRoamingModule owner, CulturalRoamingHud display,
            MalayPrayerProgress prayers, QuranReadingProgress quran, KapakChallenge kapak)
        {
            module = owner;
            hud = display;
            prayerProgress = prayers;
            reading = quran;
            challenge = kapak;
        }

        void Update()
        {
            if (module && module.InMalay && hud) hud.SetScore(Calculate().Total);
        }

        public void ResetSession() => inactivityPenalty = 0;

        public float DeductInactivity(int points)
        {
            float score = Calculate().Total;
            float applied = Mathf.Min(score, points);
            inactivityPenalty += applied;
            if (hud) hud.SetScore(score - applied);
            return applied;
        }

        public MalayScoreSnapshot Calculate()
        {
            var score = new MalayScoreSnapshot();
            score.cans = hud ? Mathf.Clamp(hud.CollectedCans, 0, 15) : 0;
            score.cleanup = score.cans * 2f;
            score.throws = challenge ? Mathf.Clamp(challenge.ScoringThrows, 0, 5) : 0;
            score.hits = challenge ? Mathf.Clamp(challenge.ScoringHits, 0, score.throws) : 0;
            score.flyingHits = challenge ? challenge.FlyingHits : 0;
            score.popUpHits = challenge ? challenge.PopUpHits : 0;
            score.kapak = score.hits * 5f;
            score.prayerResults = new MalayPrayerProgress.Result[5];
            for (int i = 0; i < 5; i++)
            {
                score.prayerResults[i] = prayerProgress ? prayerProgress.GetResult((MalayPrayerProgress.Prayer)i) : MalayPrayerProgress.Result.Upcoming;
                if (score.prayerResults[i] == MalayPrayerProgress.Result.Completed) score.prayers++;
            }
            score.prayer = score.prayers * 5f + (score.prayers == 5 ? 1f : 0f);
            score.pages = reading ? reading.UniquePagesTurned : 0;
            score.availableTurns = reading ? reading.AvailableTurns : 0;
            score.quran = reading ? reading.BonusPoints : 0f;
            score.inactivity = inactivityPenalty;
            return score;
        }
    }
}
