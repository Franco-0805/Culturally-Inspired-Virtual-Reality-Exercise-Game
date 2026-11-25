using UnityEngine;

namespace Silat
{
    /// <summary>Stores the original references while a Dummy coach trial is active.</summary>
    public sealed class SilatDummyComparisonState : MonoBehaviour
    {
        public SilatCoachPlayback originalCoach;
        public SilatTrainingRoutine originalRoutine;
        public SilatCoachPlayback trialCoach;
    }
}
