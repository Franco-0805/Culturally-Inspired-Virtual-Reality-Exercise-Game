using FYP2.Shared;
using UnityEngine;

namespace FYP2.Lantern
{
    [CreateAssetMenu(menuName = "FYP2/Lantern Riddle")]
    public sealed class LanternRiddle : ScriptableObject
    {
        public string riddleId;
        public LocalizedText question;
        public LocalizedText[] answers = new LocalizedText[3];
        [Range(0, 2)] public int correctAnswer;
        public LocalizedText fact;
        public string sourceUrl;
    }
}
