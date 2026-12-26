using System.Collections.Generic;
using UnityEngine;

namespace CulturalRoaming
{
    /// <summary>Credits each new spread once per Malay round.</summary>
    public sealed class QuranReadingProgress : MonoBehaviour
    {
        public const float MaximumBonus = 9f;
        readonly HashSet<int> seenPages = new HashSet<int>();
        CulturalRoamingModule module;
        CulturalRoamingHud hud;
        QuranPageTurner book;

        public int UniquePagesTurned => seenPages.Count;
        public int AvailableTurns => book ? book.TurnCount : 0;
        public float BonusPoints => AvailableTurns == 0 ? 0f : MaximumBonus * UniquePagesTurned / AvailableTurns;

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
            if (book) book.ResetPages();
        }

        void OnPageTurned(int pageIndex, bool forward)
        {
            if (!forward || !module || !module.InMalay || module.IsTravelling ||
                module.RoundElapsedSeconds >= CulturalRoamingModule.MalayRoundSeconds ||
                pageIndex < 0 || pageIndex >= AvailableTurns) return;
            seenPages.Add(pageIndex);
        }

        void OnDestroy() { if (book) book.PageTurned -= OnPageTurned; }
    }
}
