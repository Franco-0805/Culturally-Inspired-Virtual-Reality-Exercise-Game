using UnityEngine;
namespace CulturalRoaming
{
    // Eight real minutes cover 05:00 to 21:00; each devotion window lasts 60 real seconds.
    public static class ChineseTrackSchedule
    {
        public const float RoundSeconds=480f, StartMinute=300f, MinutesPerSecond=2f;
        public const float MorningStart=330f, MorningEnd=450f, EveningStart=990f, EveningEnd=1110f;
        public static float MinuteAt(float seconds)=>StartMinute+Mathf.Clamp(seconds,0,RoundSeconds)*MinutesPerSecond;
    }
}
