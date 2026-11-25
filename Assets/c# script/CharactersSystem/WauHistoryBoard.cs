using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The optional cultural introduction shown before a visit's first Wau round.</summary>
public sealed class WauHistoryBoard
{
    readonly Canvas canvas;
    readonly Button skip, proceed;

    public bool IsOpen => canvas && canvas.gameObject.activeInHierarchy;

    public WauHistoryBoard(Transform head, TMP_FontAsset font)
    {
        var size = new Vector2(760, 450);
        canvas = GardenUI.Canvas("Wau Bulan History Board", head, size, .002f, head.GetComponent<Camera>(), font);
        canvas.transform.localPosition = new Vector3(0, -.035f, 1.63f);
        canvas.sortingOrder = 340;
        var root = canvas.transform;
        GardenUI.Box("History background", root, Vector2.zero, size, new Color(.035f, .085f, .095f, .98f));
        GardenUI.Box("Gold edge", root, new Vector2(0, 221), new Vector2(760, 8), GardenUI.Gold);
        GardenUI.Text("Exhibit label", root, "PADANG WAU  /  CULTURAL HERITAGE", new Vector2(0, 179),
            new Vector2(680, 28), 18, font, GardenUI.Gold);
        var heading = GardenUI.Text("History heading", root, "Wau Bulan", new Vector2(0, 132), new Vector2(680, 58),
            42, font, GardenUI.Paper);
        heading.fontStyle = FontStyles.Bold;
        GardenUI.Text("History text", root,
            "Wau Bulan is part of Kelantan's traditional kite-flying heritage. Makers shape bamboo into a light frame and decorate it with layered cut paper.\n\n" +
            "Craftsman Shafie Jusoh learned by watching others make and fly wau in the rice fields. Kraftangan Malaysia named him a master craftsperson in 2006.",
            new Vector2(0, 6), new Vector2(664, 185), 24, font, GardenUI.Paper, TextAlignmentOptions.TopLeft);
        GardenUI.Text("Exhibit attribution", root, "Source: Kraftangan Malaysia · Profiles of Shafie Jusoh and Samat bin Man",
            new Vector2(0, -102), new Vector2(680, 31), 16, font, GardenUI.Muted);
        skip = GardenUI.Button("Skip History", root, "SKIP", new Vector2(-155, -167), new Vector2(260, 58), font);
        proceed = GardenUI.Button("Continue from History", root, "CONTINUE", new Vector2(155, -167),
            new Vector2(260, 58), font, true);
        skip.onClick.AddListener(Close);
        proceed.onClick.AddListener(Close);
    }

    void Close()
    {
        if (canvas) canvas.gameObject.SetActive(false);
    }

    public bool TryGetButton(Ray ray, float maxDistance, out Button button, out float distance)
    {
        button = null;
        distance = maxDistance;
        if (!IsOpen) return false;
        if (Hits(skip, ray, maxDistance, out distance)) button = skip;
        else if (Hits(proceed, ray, maxDistance, out distance)) button = proceed;
        return button != null;
    }

    static bool Hits(Button button, Ray ray, float maxDistance, out float distance)
    {
        var rect = (RectTransform)button.transform;
        return new Plane(rect.forward, rect.position).Raycast(ray, out distance) &&
            distance <= maxDistance && rect.rect.Contains(rect.InverseTransformPoint(ray.GetPoint(distance)));
    }
}
