using UnityEngine;

namespace CulturalRoaming
{
    /// <summary>Five simplified game windows on the 24-hour Malay track clock.</summary>
    public sealed class MalayPrayerProgress : MonoBehaviour
    {
        public enum Prayer { Subuh, Zohor, Asar, Maghrib, Isyak }
        public enum Result { Upcoming, Available, Completed, Missed }

        // Approximate Kuala Lumpur times for game design; not a live religious timetable.
        static readonly float[] Starts = { 5f + 50f / 60f, 13f + 10f / 60f, 16f + 15f / 60f,
            19f + 10f / 60f, 20f + 20f / 60f };
        static readonly float[] Ends = { 7f, 16f + 15f / 60f, 19f + 10f / 60f,
            20f + 20f / 60f, 5f + 50f / 60f };
        static readonly string[] Labels = { "Subuh", "Zohor", "Asar", "Maghrib", "Isyak" };

        readonly bool[] completed = new bool[5];
        CulturalRoamingModule module;
        IslandDayNightCycle clock;
        PrayerMatArea mat;
        float standingSeconds;
        bool attemptedThisVisit;
        float[] startAbsolute;
        float[] endAbsolute;

        public void Initialize(CulturalRoamingModule owner, IslandDayNightCycle dayNight)
        {
            module = owner;
            clock = dayNight;
            mat = owner.malayArea.GetComponentInChildren<PrayerMatArea>(true);
            ResetSession();
        }

        void Update()
        {
            if (!module || !module.InMalay || module.IsTravelling || !mat || !mat.PlayerOnMat)
            {
                standingSeconds = 0f;
                attemptedThisVisit = false;
                return;
            }
            if (attemptedThisVisit) return;
            if (!HasAvailablePrayer())
            {
                standingSeconds = 0f;
                return;
            }
            standingSeconds += Time.deltaTime;
            if (standingSeconds < 4f) return;
            attemptedThisVisit = true;
            if (TryCompleteCurrentPrayer(out _)) mat.PulseCompletion();
        }

        public void ResetSession()
        {
            for (int i = 0; i < completed.Length; i++) completed[i] = false;
            standingSeconds = 0f;
            attemptedThisVisit = false;
            startAbsolute = new float[5];
            endAbsolute = new float[5];
            float startHour = clock ? clock.startHour : 8f;
            for (int i = 0; i < completed.Length; i++)
            {
                float start = Starts[i];
                while (start < startHour) start += 24f;
                float end = Ends[i];
                while (end <= start) end += 24f;
                startAbsolute[i] = start;
                endAbsolute[i] = end;
            }
        }

        public Result GetResult(Prayer prayer)
        {
            int i = (int)prayer;
            if (completed[i]) return Result.Completed;
            float hour = AbsoluteHour;
            if (hour < startAbsolute[i]) return Result.Upcoming;
            if (hour < endAbsolute[i] && module && module.InMalay &&
                module.RoundElapsedSeconds < CulturalRoamingModule.MalayRoundSeconds) return Result.Available;
            return Result.Missed;
        }

        public bool TryCompleteCurrentPrayer(out Prayer prayer)
        {
            prayer = default;
            if (!module || !module.InMalay || module.IsTravelling ||
                module.RoundElapsedSeconds >= CulturalRoamingModule.MalayRoundSeconds) return false;
            for (int i = 0; i < completed.Length; i++)
            {
                if (GetResult((Prayer)i) != Result.Available) continue;
                completed[i] = true;
                prayer = (Prayer)i;
                return true;
            }
            return false;
        }

        bool HasAvailablePrayer()
        {
            for (int i = 0; i < completed.Length; i++)
                if (GetResult((Prayer)i) == Result.Available) return true;
            return false;
        }

        public static string Name(Prayer prayer) => Labels[(int)prayer];
        public static float StartHour(Prayer prayer) => Starts[(int)prayer];
        public static float EndHour(Prayer prayer) => Ends[(int)prayer];

        float AbsoluteHour => (clock ? clock.startHour : 8f) +
                              (module ? module.RoundElapsedSeconds / CulturalRoamingModule.MalayRoundSeconds * 24f : 0f);
    }
}
