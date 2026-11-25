using UnityEngine;
namespace FYP2.Lantern
{
    public sealed class FestivalLanternMotion : MonoBehaviour
    {
        public float angle = 1.2f;
        public float phase;
        Quaternion rest;
        void Awake() { rest = transform.localRotation; }
        void Update() { transform.localRotation = rest * Quaternion.Euler(Mathf.Sin(Time.time * .67f + phase) * angle, 0, Mathf.Sin(Time.time * .51f + phase * 1.7f) * angle * .65f); }
    }
}
