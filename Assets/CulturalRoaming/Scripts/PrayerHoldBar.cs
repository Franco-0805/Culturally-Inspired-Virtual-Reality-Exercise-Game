using UnityEngine;
using UnityEngine.UI;

namespace CulturalRoaming
{
    // A fixed size cue avoids reflowing and rebuilding the text on every tracked frame.
    internal sealed class PrayerHoldBar
    {
        readonly RectTransform fill;

        internal PrayerHoldBar(Transform parent, float y, float width)
        {
            fill = new GameObject("Pose hold progress", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            fill.SetParent(parent, false);
            fill.anchoredPosition = new Vector2(0, y);
            fill.sizeDelta = new Vector2(width, 5);
            var image = fill.GetComponent<Image>();
            image.color = new Color(.32f, .96f, .69f, .98f);
            image.raycastTarget = false;
            Set(0);
        }

        internal void Set(float progress)
        {
            if (!fill) return;
            float width = Mathf.Clamp01(progress);
            if (fill.localScale.x != width) fill.localScale = new Vector3(width, 1f, 1f);
        }
    }
}
