using System.Collections.Generic;
using UnityEngine;

namespace CulturalRoaming
{
    /// <summary>Awards half a point for each newly turned Quran sheet, once per Malay round.</summary>
    public sealed class QuranReadingProgress : MonoBehaviour
    {
        const float PointsPerNewPage = .5f;
        const float MaximumBonus = 9f;
        readonly HashSet<int> seenPages = new HashSet<int>();
        CulturalRoamingModule module;
        CulturalRoamingHud hud;
        QuranPageTurner book;

        public int UniquePagesTurned => seenPages.Count;
        public float BonusPoints { get; private set; }

        public void Initialize(CulturalRoamingModule owner, CulturalRoamingHud display, QuranPageTurner pageTurner)
        {
            if (book) book.PageTurned -= OnPageTurned;
            module = owner;
            hud = display;
            book = pageTurner;
            if (book) book.PageTurned += OnPageTurned;
            else Debug.LogWarning("Quran page turner is missing; page points are disabled.");
            ResetSession();
        }

        public void ResetSession()
        {
            seenPages.Clear();
            BonusPoints = 0f;
            if (book) book.ResetPages();
        }

        void OnPageTurned(int pageIndex, bool forward)
        {
            if (!forward || !module || !module.InMalay || module.IsTravelling ||
                module.RoundElapsedSeconds >= CulturalRoamingModule.MalayRoundSeconds ||
                !seenPages.Add(pageIndex)) return;
            float awarded = Mathf.Min(PointsPerNewPage, MaximumBonus - BonusPoints);
            if (awarded <= 0f) return;
            BonusPoints += awarded;
        }

        void OnDestroy() { if (book) book.PageTurned -= OnPageTurned; }
    }
}
