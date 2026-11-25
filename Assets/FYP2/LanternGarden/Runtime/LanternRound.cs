using FYP2.Shared;
using UnityEngine;

namespace FYP2.Lantern
{
    [CreateAssetMenu(menuName = "FYP2/Lantern Round")]
    public sealed class LanternRound : ScriptableObject
    {
        public LocalizedText title;
        public LanternRiddle[] riddles = new LanternRiddle[3];
    }
}
