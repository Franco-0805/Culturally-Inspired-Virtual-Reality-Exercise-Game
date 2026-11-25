using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class DragonBoatRaceManager : MonoBehaviour
{
    public static DragonBoatRaceManager Instance;

    [Header("Scene")]
    public string finishLineName = "FinishLine";

    [Header("Finish")]
    public Vector3 finishForwardDirection = Vector3.right;

    [Header("UI")]
    public float uiWorldScale = 0.0018f;
    public Vector3 timerLocalPosition = new Vector3(0.48f, 0.30f, 1.25f);
    public Vector3 resultLocalPosition = new Vector3(0f, 0f, 1.35f);

    private bool _raceRunning;
    private bool _raceFinished;
    private float _startTime;
    private float _finishTime;
    private TextMeshProUGUI _timerText;
    private GameObject _timerCanvas;
    private GameObject _resultCanvas;
    private Transform _cameraTransform;
    private Transform _finishLine;
    private BoatDriving _boatDriving;
    private Button _replayButton;
    private bool _reloadRequested;
    private TextMeshProUGUI _historyText;
    private DragonBoatFirestoreService _firestoreService;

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

        if (FindObjectOfType<DragonBoatRaceManager>() != null)
            return;

        GameObject go = new GameObject("DragonBoatRaceManager");
        go.AddComponent<DragonBoatRaceManager>();
    }

    private void Awake()
    {
        Instance = this;
        EnsureEventSystem();
        ConfigureFinishLine();
        EnsureFirestoreService();
    }

    private void Update()
    {
        if (_raceRunning && _timerText != null)
            _timerText.text = RaceResultUtility.FormatTime(Time.time - _startTime);

        if (_raceRunning)
            CheckFinishLineCrossing();
    }

    public void StartRace()
    {
        var festival=FindObjectOfType<FYP2.Dragon.DragonBoatFestival>();
        if(festival){festival.OnBoarded();return;}
        if (_raceRunning || _raceFinished)
            return;

        _raceRunning = true;
        _startTime = Time.time;
        FindBoatIfNeeded();
        EnsureCamera();
        ShowTimer();
    }

    public void FinishRace()
    {
        if (!_raceRunning || _raceFinished)
            return;

        _raceRunning = false;
        _raceFinished = true;
        _finishTime = Time.time - _startTime;

        if (_timerCanvas != null)
            _timerCanvas.SetActive(false);

        ShowResultPanel();
    }

    private void ConfigureFinishLine()
    {
        GameObject finishLine = GameObject.Find(finishLineName);
        if (finishLine == null)
            return;

        _finishLine = finishLine.transform;

        Collider[] colliders = finishLine.GetComponents<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
                colliders[i].enabled = false;
        }
    }

    private void CheckFinishLineCrossing()
    {
        if (_finishLine == null)
            ConfigureFinishLine();

        FindBoatIfNeeded();

        if (_finishLine == null || _boatDriving == null)
            return;

        Vector3 direction = Vector3.ProjectOnPlane(finishForwardDirection, Vector3.up);
        if (direction.sqrMagnitude < 0.001f)
            direction = Vector3.right;
        direction.Normalize();

        Vector3 boatPosition = _boatDriving.transform.position;
        float distancePastLine = Vector3.Dot(boatPosition - _finishLine.position, direction);
        if (distancePastLine >= 0f)
            FinishRace();
    }

    private void FindBoatIfNeeded()
    {
        if (_boatDriving != null)
            return;

        _boatDriving = FindObjectOfType<BoatDriving>();
    }

    private void ShowTimer()
    {
        if (_timerCanvas == null)
        {
            _timerCanvas = CreateHeadLockedCanvas("RaceTimerCanvas", new Vector2(240f, 72f), timerLocalPosition);

            Image background = _timerCanvas.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.55f);
            background.raycastTarget = false;

            RectTransform rect = _timerCanvas.GetComponent<RectTransform>();
            _timerText = CreateText("TimerText", rect, new Vector2(0.5f, 0.5f), new Vector2(220f, 56f), 34f, TextAlignmentOptions.Center);
            _timerText.fontStyle = FontStyles.Bold;
        }

        _timerCanvas.SetActive(true);
        _timerText.text = "00:00";
    }

    private void ShowResultPanel()
    {
        EnsureCamera();

        if (_resultCanvas != null)
            Destroy(_resultCanvas);

        _resultCanvas = CreateHeadLockedCanvas("RaceResultCanvas", new Vector2(760f, 560f), resultLocalPosition);
        _resultCanvas.AddComponent<GraphicRaycaster>();
        _resultCanvas.AddComponent<TrackedDeviceGraphicRaycaster>();

        Image background = _resultCanvas.AddComponent<Image>();
        background.color = new Color(0.03f, 0.06f, 0.08f, 0.78f);

        RectTransform root = _resultCanvas.GetComponent<RectTransform>();

        TextMeshProUGUI title = CreateText("Title", root, new Vector2(0.5f, 0.84f), new Vector2(680f, 70f), 42f, TextAlignmentOptions.Center);
        title.text = "Congratulations!";
        title.fontStyle = FontStyles.Bold;

        string timeText = RaceResultUtility.FormatTime(_finishTime);
        int score = RaceResultUtility.CalculateScore(_finishTime);
        int stars = RaceResultUtility.CalculateStars(score);

        TextMeshProUGUI body = CreateText("Body", root, new Vector2(0.5f, 0.63f), new Vector2(640f, 150f), 29f, TextAlignmentOptions.Center);
        body.text = "You crossed the finish line.\nTime: " + timeText + "\nScore: " + score.ToString() + "/100\nStars: " + BuildStars(stars);

        _historyText = CreateText("HistoryText", root, new Vector2(0.5f, 0.33f), new Vector2(660f, 150f), 22f, TextAlignmentOptions.Center);
        _historyText.text = "Loading race history...";

        EnsureFirestoreService();
        if (_firestoreService != null)
        {
            int playTimeSeconds = Mathf.RoundToInt(_finishTime);
            _firestoreService.UploadRaceResult(score, stars, playTimeSeconds, timeText, _firestoreService.FetchRecentHistory);
        }

        _replayButton = CreateButton("ReplayButton", root, new Vector2(380f, 54f), new Vector2(260f, 64f), "Play Again");
        _replayButton.onClick.AddListener(ReloadCurrentScene);
    }

    private string BuildStars(int count)
    {
        if (count <= 1)
            return "*";
        if (count == 2)
            return "* *";

        return "* * *";
    }

    private GameObject CreateHeadLockedCanvas(string name, Vector2 size, Vector3 localPosition)
    {
        EnsureCamera();

        GameObject canvasObject = new GameObject(name);
        canvasObject.transform.SetParent(_cameraTransform, false);
        canvasObject.transform.localPosition = localPosition;
        canvasObject.transform.localRotation = Quaternion.identity;
        canvasObject.transform.localScale = Vector3.one * uiWorldScale;

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;

        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        return canvasObject;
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

    private Button CreateButton(string name, RectTransform parent, Vector2 position, Vector2 size, string label)
    {
        GameObject buttonObject = new GameObject(name);
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.18f);

        Button button = buttonObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0.18f);
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.34f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.48f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        TextMeshProUGUI buttonText = CreateText("Label", rect, new Vector2(0.5f, 0.5f), size, 25f, TextAlignmentOptions.Center);
        buttonText.text = label;
        buttonText.fontStyle = FontStyles.Bold;
        return button;
    }

    private void ReloadCurrentScene()
    {
        if (_reloadRequested)
            return;

        _reloadRequested = true;

        if (_replayButton != null)
        {
            _replayButton.interactable = false;
            _replayButton.onClick.RemoveAllListeners();
        }

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        StartCoroutine(ReloadCurrentSceneNextFrame());
    }

    private IEnumerator ReloadCurrentSceneNextFrame()
    {
        yield return null;

#if UNITY_EDITOR
        UnityEditor.Selection.activeObject = null;
#endif

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (_replayButton != null)
            _replayButton.onClick.RemoveAllListeners();

        if (_firestoreService != null)
            _firestoreService.HistoryTextReady -= OnHistoryTextReady;

        if (Instance == this)
            Instance = null;
    }

    private void EnsureFirestoreService()
    {
        if (_firestoreService != null)
            return;

        _firestoreService = FindObjectOfType<DragonBoatFirestoreService>();
        if (_firestoreService == null)
        {
            GameObject serviceObject = new GameObject("DragonBoatFirestoreService");
            _firestoreService = serviceObject.AddComponent<DragonBoatFirestoreService>();
        }

        _firestoreService.HistoryTextReady -= OnHistoryTextReady;
        _firestoreService.HistoryTextReady += OnHistoryTextReady;
    }

    private void OnHistoryTextReady(string historyText)
    {
        if (_historyText != null)
            _historyText.text = historyText;
    }

    private void EnsureCamera()
    {
        if (_cameraTransform != null)
            return;

        Camera camera = Camera.main;
        if (camera != null)
            _cameraTransform = camera.transform;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = FindObjectOfType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject go = new GameObject("EventSystem");
            eventSystem = go.AddComponent<EventSystem>();
        }

        XRUIInputModule inputModule = eventSystem.GetComponent<XRUIInputModule>();
        if (inputModule == null)
            inputModule = eventSystem.gameObject.AddComponent<XRUIInputModule>();

        inputModule.enableBuiltinActionsAsFallback = true;
    }
}
