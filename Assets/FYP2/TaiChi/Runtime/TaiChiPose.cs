using FYP2.Shared;
using UnityEngine;

namespace FYP2.TaiChi
{
    [CreateAssetMenu(menuName = "FYP2/Tai Chi Hand Position")]
    public sealed class TaiChiPose : ScriptableObject
    {
        public LocalizedText title, instruction, fact;
        public Vector3 leftHand, rightHand;
        public string sourceUrl;
    }
}
