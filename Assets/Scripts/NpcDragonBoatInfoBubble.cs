using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class NpcDragonBoatInfoBubble : MonoBehaviour
{
    public Vector3 headOffset = new Vector3(0f, 2.15f, 0f);
    public Vector2 panelSize = new Vector2(640f, 300f);
    public float worldScale = 0.0024f;

    private readonly string[] _pages =
    {
        "<b>History</b>\nDragon boat racing began in ancient China over 2,000 years ago.\nTeams paddle long, narrow boats to the beat of a drum, celebrating courage, teamwork, and river traditions.",
        "<b>Gameplay</b>\nGrab the paddle with your controller and dip the blade into the water.\nPull the paddle through the water to move the boat forward in the direction of the bow."
    };

    private Canvas _canvas;
    private TextMeshProUGUI _bodyText;
    private TextMeshProUGUI _pageText;
    private int _pageIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreateForScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryCreateForScene(scene);
    }

    private static void TryCreateForScene(Scene scene)
    {
        if (scene.name.IndexOf("DragonBoat", System.StringComparison.OrdinalIgnoreCase) < 0)
            return;

        GameObject npc = FindNpc();
        if (npc == null || npc.GetComponent<NpcDragonBoatInfoBubble>() != null)
            return;

        npc.AddComponent<NpcDragonBoatInfoBubble>();
    }

    private static GameObject FindNpc()
    {
        GameObject exact = GameObject.Find("china comp");
        if (exact != null)
            return exact;

        Transform[] transforms = FindObjectsOfType<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform t = transforms[i];
            if (t != null && t.name.IndexOf("china comp", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return t.gameObject;
        }

        return null;
    }

    private void Start()
    {
        if(FindObjectOfType<FYP2.Dragon.DragonBoatFestival>()){enabled=false;return;}
        EnsureEventSystem();
        BuildBubble();
        ShowPage(0);
    }

    private void LateUpdate()
    {
        if (_canvas == null)
            return;

        _canvas.transform.position = transform.position + headOffset;

        Camera camera = Camera.main;
        if (camera != null)
        {
            Vector3 toCamera = camera.transform.position - _canvas.transform.position;
            if (toCamera.sqrMagnitude > 0.001f)
                _canvas.transform.rotation = Quaternion.LookRotation(-toCamera.normalized, Vector3.up);
        }
    }

    private void BuildBubble()
    {
        GameObject canvasObject = new GameObject("DragonBoatInfoBubble");
        canvasObject.transform.SetParent(transform, false);
        canvasObject.transform.localPosition = headOffset;
        canvasObject.transform.localRotation = Quaternion.identity;
        canvasObject.transform.localScale = Vector3.one * worldScale;

        _canvas = canvasObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;
        _canvas.sortingOrder = 20;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = panelSize;

        canvasObject.AddComponent<GraphicRaycaster>();
        canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();

        Image background = canvasObject.AddComponent<Image>();
        background.color = new Color(0.04f, 0.07f, 0.09f, 0.72f);
        background.raycastTarget = false;

        _bodyText = CreateText("InfoText", canvasRect, new Vector2(0.5f, 0.62f), new Vector2(560f, 190f), 30, TextAlignmentOptions.TopLeft);
        _bodyText.margin = new Vector4(12f, 8f, 12f, 8f);

        Button previousButton = CreateArrowButton("Previous", canvasRect, new Vector2(78f, 44f), "<");
        previousButton.onClick.AddListener(PreviousPage);

        Button nextButton = CreateArrowButton("Next", canvasRect, new Vector2(panelSize.x - 78f, 44f), ">");
        nextButton.onClick.AddListener(NextPage);

        _pageText = CreateText("PageText", canvasRect, new Vector2(0.5f, 0.15f), new Vector2(120f, 36f), 22, TextAlignmentOptions.Center);
    }

    private TextMeshProUGUI CreateText(string name, RectTransform parent, Vector2 anchor, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    private Button CreateArrowButton(string name, RectTransform parent, Vector2 position, string label)
    {
        GameObject buttonObject = new GameObject(name);
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(72f, 52f);
        rect.anchoredPosition = position;

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.18f);

        Button button = buttonObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0.18f);
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.32f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.45f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        TextMeshProUGUI arrow = CreateText("Arrow", rect, new Vector2(0.5f, 0.5f), new Vector2(72f, 52f), 34, TextAlignmentOptions.Center);
        arrow.richText = false;
        arrow.text = label;
        arrow.fontStyle = FontStyles.Bold;
        return button;
    }

    private void PreviousPage()
    {
        ShowPage(_pageIndex - 1);
    }

    private void NextPage()
    {
        ShowPage(_pageIndex + 1);
    }

    private void ShowPage(int index)
    {
        if (index < 0)
            index = _pages.Length - 1;
        if (index >= _pages.Length)
            index = 0;

        _pageIndex = index;

        if (_bodyText != null)
            _bodyText.text = _pages[_pageIndex];

        if (_pageText != null)
            _pageText.text = (_pageIndex + 1).ToString() + " / " + _pages.Length.ToString();
    }

    private static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
            return;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        XRUIInputModule inputModule = eventSystem.AddComponent<XRUIInputModule>();
        inputModule.enableBuiltinActionsAsFallback = true;
    }
}
