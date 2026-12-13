using FYP2.Shared;
using TMPro;
using UnityEngine;

namespace FYP2.Lantern
{
    public sealed class LanternStationMarker : MonoBehaviour
    {
        public LanternStation station;
        public Transform head, board;
        public TMP_Text numberText, titleText, actionText;
        public float height = 1.64f, frontOffset = .70f;
        bool wasSolved;
        void Start() { SessionLanguage.Changed += Refresh; Refresh(); Place(); }
        void OnDestroy() { SessionLanguage.Changed -= Refresh; }
        void LateUpdate()
        {
            if (!station || !head || !board) return;
            if (wasSolved != station.Solved) Refresh();
            if (board.gameObject.activeSelf) Place();
        }
        public void Place()
        {
            if (!station || !head || !board) return;
            Vector3 toward = head.position - station.transform.position; toward.y = 0;
            toward = toward.sqrMagnitude < .001f ? Vector3.back : toward.normalized;
            board.SetPositionAndRotation(station.transform.position + toward * frontOffset + Vector3.up * height, Quaternion.LookRotation(-toward, Vector3.up));
        }
        public void Refresh()
        {
            if (!station || !numberText || !actionText) return;
            wasSolved = station.Solved;
            numberText.text = station.stationNumber.ToString("00");
            if (titleText) titleText.text = SessionLanguage.Text("RIDDLE", "灯谜");
            actionText.text = wasSolved ? SessionLanguage.Text("COMPLETED", "已完成") : SessionLanguage.Text("TOUCH THE WICK", "用火把碰灯芯");
            numberText.color = wasSolved ? new Color(.55f, .95f, .73f) : new Color(1, .85f, .48f);
            if (titleText) titleText.color = numberText.color;
            actionText.color = wasSolved ? new Color(.65f, .87f, .75f) : new Color(1, .95f, .82f);
        }
    }
}
