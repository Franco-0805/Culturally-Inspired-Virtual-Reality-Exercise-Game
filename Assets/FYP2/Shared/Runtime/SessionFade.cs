using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FYP2.Shared
{
    public sealed class SessionFade : MonoBehaviour
    {
        Image overlay;
        Canvas fadeCanvas;
        public void Initialize(Camera camera)
        {
            var go = new GameObject("Round transition fade", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(camera.transform, false);
            go.transform.localPosition = new Vector3(0, 0, camera.nearClipPlane + .015f);
            fadeCanvas = go.GetComponent<Canvas>(); fadeCanvas.renderMode = RenderMode.WorldSpace;
            fadeCanvas.worldCamera = camera; fadeCanvas.sortingOrder = 30000;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(8, 8);
            overlay = GardenUI.Box("Fade", go.transform, Vector2.zero, new Vector2(8, 8), new Color(0, 0, 0, 0));
            go.SetActive(false);
        }
        public IEnumerator To(float alpha, float duration)
        {
            if (!overlay) yield break;
            fadeCanvas.gameObject.SetActive(true);
            float initial = overlay.color.a;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                overlay.color = new Color(0, 0, 0, Mathf.Lerp(initial, alpha, time / duration));
                yield return null;
            }
            overlay.color = new Color(0, 0, 0, alpha);
            if (alpha == 0) fadeCanvas.gameObject.SetActive(false);
        }
    }
}
