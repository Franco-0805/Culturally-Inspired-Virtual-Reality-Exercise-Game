using System.Collections.Generic;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FYP2.Lantern
{
    // Scoped to the lantern scene; the shared Tai Chi interface keeps its own style.
    [DefaultExecutionOrder(100)]
    public sealed class LanternFestivalPresentation : MonoBehaviour
    {
        public LanternGardenGame game;
        Sprite rounded, stroke;
        Texture2D roundedTexture, strokeTexture;
        readonly Color gold = new Color(.83f, .64f, .34f, .65f);
        void Start()
        {
            rounded = RoundedSprite(false); stroke = RoundedSprite(true);
            foreach (var canvas in game.GetComponentsInChildren<Canvas>(true))
                if (canvas.name == "Shared session panel" || canvas.name == "Session status") Style(canvas);
            foreach (var station in game.stations) if (station.Panel) Style(station.Panel);
        }
        public void Style(Canvas canvas)
        {
            var background = canvas.transform.Find("Background")?.GetComponent<Image>();
            if (!background) return;
            bool compact = canvas.name == "Session status";
            background.sprite = rounded; background.type = Image.Type.Sliced;
            background.color = new Color(.025f, .047f, .058f, compact ? .84f : .87f);
            Border(canvas.transform, background.rectTransform.sizeDelta, "Festival panel border", 1);
            foreach (var button in canvas.GetComponentsInChildren<Button>(true))
            {
                var image = button.GetComponent<Image>(); if (!image) continue;
                image.sprite = rounded; image.type = Image.Type.Sliced;
                bool accent = button.name == "Primary" || button.name == "Continue";
                image.color = accent ? new Color(.49f, .105f, .055f, .96f) : new Color(.12f, .18f, .19f, .85f);
                Border(button.transform, image.rectTransform.sizeDelta, "Festival button border", 0);
                var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1.38f, 1.28f, 1.10f);
                colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(.7f, .67f, .58f); colors.fadeDuration = .12f; button.colors = colors;
                var label = button.GetComponentInChildren<TMP_Text>(); if (label) label.color = new Color(1, .94f, .81f);
            }
            var rule = canvas.transform.Find("Top rule")?.GetComponent<Image>();
            if (rule) { var rt = rule.rectTransform; rt.sizeDelta = new Vector2(background.rectTransform.sizeDelta.x - 64, 2); rule.color = gold; }
            if (compact) return;
            Vector2 size = background.rectTransform.sizeDelta;
            // Small carved-frame details keep the centre quiet for readable text.
            for (int side = -1; side <= 1; side += 2)
            {
                var line = GardenUI.Box("Festival frame side", canvas.transform, new Vector2(side * (size.x / 2 - 18), 0), new Vector2(1, size.y - 64), new Color(.8f, .62f, .32f, .18f));
                line.transform.SetSiblingIndex(1);
                foreach (int end in new[] { -1, 1 })
                {
                    var flourish = GardenUI.Box("Festival frame corner", canvas.transform, new Vector2(side * (size.x / 2 - 28), end * (size.y / 2 - 27)), new Vector2(20, 2), gold);
                    flourish.transform.SetSiblingIndex(2);
                }
            }
        }
        void Border(Transform parent, Vector2 size, string name, int order)
        {
            var image = GardenUI.Box(name, parent, Vector2.zero, size, gold);
            image.sprite = stroke; image.type = Image.Type.Sliced; image.transform.SetSiblingIndex(order);
        }
        Sprite RoundedSprite(bool border)
        {
            const int size = 48; const float radius = 12;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = border ? "Lantern UI border" : "Lantern UI rounded fill", filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                Vector2 q = new Vector2(Mathf.Abs(x + .5f - size / 2f) - (size / 2f - radius), Mathf.Abs(y + .5f - size / 2f) - (size / 2f - radius));
                float distance = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
                float alpha = Mathf.Clamp01(.5f - distance);
                if (border) alpha *= 1 - Mathf.Clamp01(.5f - (distance + 1.35f));
                pixels[y * size + x] = new Color(1, 1, 1, alpha);
            }
            texture.SetPixels(pixels); texture.Apply(false, true);
            if (border) strokeTexture = texture; else roundedTexture = texture;
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 13);
        }
        void OnDestroy() { if (rounded) Destroy(rounded); if (roundedTexture) Destroy(roundedTexture); if (stroke) Destroy(stroke); if (strokeTexture) Destroy(strokeTexture); }
    }
}
