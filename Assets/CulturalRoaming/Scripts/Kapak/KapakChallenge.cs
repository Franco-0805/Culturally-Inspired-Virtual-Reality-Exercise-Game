using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CulturalRoaming
{
    // First throw uses still targets. Subsequent throws use moving targets.
    public sealed class KapakChallenge : MonoBehaviour
    {
        public KapakTargetMotion[] targets;
        public KapakAxe[] axes;
        public int ThrowsThisRound { get; private set; }
        public int ScoringThrows { get; private set; }
        public int ScoringHits { get; private set; }
        public int FlyingHits { get; private set; }
        public int PopUpHits { get; private set; }
        readonly Dictionary<KapakAxe, int> scoringAttempts = new Dictionary<KapakAxe, int>();
        readonly HashSet<int> hitAttempts = new HashSet<int>();
        public bool MovingPhase { get; private set; }
        public bool AnyAxeInFlight
        {
            get
            {
                if (axes == null) return false;
                foreach (var axe in axes) if (axe && axe.HasRecentFlight) return true;
                return false;
            }
        }
        Coroutine enableMotion;
        Coroutine resetRound;

        public void OnAxeThrown(KapakAxe axe)
        {
            ThrowsThisRound++;
            if (ScoringThrows < 5)
            {
                ScoringThrows++;
                scoringAttempts[axe] = ScoringThrows;
            }
            else scoringAttempts.Remove(axe);
            if (!MovingPhase && enableMotion == null)
                enableMotion = StartCoroutine(BeginMotionAfterFirstThrow());
            if (axes != null && ThrowsThisRound >= axes.Length && resetRound == null)
                resetRound = StartCoroutine(ResetAfterFinalThrow());
        }

        public void OnTargetHit(KapakAxe axe)
        {
            TryScoreHit(axe, 1);
        }

        internal bool CanHit(KapakAxe axe, int minimumAttempt) =>
            scoringAttempts.TryGetValue(axe, out int attempt) && attempt >= minimumAttempt && !hitAttempts.Contains(attempt);

        bool TryScoreHit(KapakAxe axe, int minimumAttempt)
        {
            if (!CanHit(axe, minimumAttempt)) return false;
            hitAttempts.Add(scoringAttempts[axe]);
            ScoringHits++;
            return true;
        }

        internal bool TryScoreSpecialHit(KapakAxe axe, bool flying)
        {
            if (!TryScoreHit(axe, flying ? 3 : 2)) return false;
            if (flying) FlyingHits++;
            else PopUpHits++;
            return true;
        }

        public void ResetSession()
        {
            if (enableMotion != null) StopCoroutine(enableMotion);
            if (resetRound != null) StopCoroutine(resetRound);
            enableMotion = resetRound = null;
            ThrowsThisRound = ScoringThrows = ScoringHits = 0;
            FlyingHits = PopUpHits = 0;
            MovingPhase = false;
            scoringAttempts.Clear();
            hitAttempts.Clear();
            if (axes != null) foreach (var axe in axes) if (axe) axe.ResetToTable();
            if (targets != null) foreach (var target in targets) if (target) target.ResetSession();
        }

        IEnumerator BeginMotionAfterFirstThrow()
        {
            // The first axe has time to reach the target while it remains still.
            yield return new WaitForSeconds(2.3f);
            MovingPhase = true;
            foreach (var target in targets) if (target) target.BeginMoving();
            enableMotion = null;
        }

        IEnumerator ResetAfterFinalThrow()
        {
            yield return new WaitForSeconds(5f);
            scoringAttempts.Clear();
            foreach (var axe in axes) if (axe && !axe.isSelected) axe.ResetToTable();
            ThrowsThisRound = 0;
            resetRound = null;
        }
    }
}
