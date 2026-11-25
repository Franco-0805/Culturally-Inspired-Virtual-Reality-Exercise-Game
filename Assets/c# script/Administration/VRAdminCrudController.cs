using FYP2.LocalData;
using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;
using UnityEngine.Networking; 
using System;
using System.Text.RegularExpressions;

public class VRAdminCrudController : MonoBehaviour
{
    [Header("🛠️ Admin Panel & Status UI")]
    public GameObject adminPanelObject;      
    public TextMeshProUGUI statusTipText;     

    [Header("🚪 Back To Navigation Menu Binding")]
    public GameObject adminMenuPanelObject;  

    [Header("🎵 BGM Control Component")]
    [Tooltip("Drag your BGM_Dropdown from Content list here")]
    public TMP_Dropdown bgmDropdown; 

    [Header("🔊 Volume Control Component")]
    [Tooltip("Drag your Volume Slider here")]
    public Slider volumeSlider;             
    [Tooltip("Drag your Vol Percentage Text (TMP) here")]
    public TMP_Text volumeText;             

    [Header("⏱️ Spawn Speed Control Component (New)")]
    [Tooltip("Drag your Spawn Speed Slider here")]
    public Slider spawnSpeedSlider;         // 新增：空中标记生成速度滑动条
    [Tooltip("Drag your Speed Text (TMP) here")]
    public TMP_Text spawnSpeedText;         // 新增：速度/间隔文本显示（例：Speed: 2s）

    private LocalDocumentDatabase db;
    private string pendingStatusText = "";


    private bool shouldUpdateUI = false;

    // Initialization lock to prevent blank local data from overwriting cloud on startup
    private bool isInitializingFields = false; 


    // Debounce timer variables to prevent excessive API requests while typing
    private string lastChangedDocId = "";
    private string lastChangedText = "";
    private float debounceTimer = 0f;
    private bool isTimerActive = false;

    // Local cache to prevent redundant uploads of identical text strings
    private Dictionary<string, string> lastSyncedTextCache = new Dictionary<string, string>();
    private LocalListener globalSettingsListener;
    private List<LocalListener> festivalDocListeners = new List<LocalListener>();
    private readonly string[] festivalDocIds = { "wau_introduction", "hari_raya_greeting", "cny_greeting", "deepavali_greeting" };

    void Awake()
    {
        // Force injection of Project ID and Database URL to resolve the missing URL warning


        db = LocalDocumentDatabase.DefaultInstance;
    }

    void Start()
    {
        // Event binding is bypassed in Start() because the panel is hidden initially,
        // which would cause VR Raycast interaction to fail.
    }

    void OnEnable()
    {
        if (db == null)
        {


            db = LocalDocumentDatabase.DefaultInstance;
        }
        
        // Reset timer states to prevent deadlock conditions
        isTimerActive = false;
        debounceTimer = 0f;

        // Dynamically bind event listeners only when the Admin Panel becomes active
        if (adminPanelObject != null && adminPanelObject.activeSelf)
        {
            BindUISelectionAndClickEvents();
            StartRealtimeFirestoreListeners();

            try {
                StartCoroutine(FetchActiveTextsFromCloud());
            } catch (Exception) {
                Debug.LogWarning("Initial cloud sync bypassed to protect flying state.");
            }
        }
    }

    void OnDisable()
    {
        StopRealtimeFirestoreListeners();
    }

    void Update()
    {
        // Render status text safely on the main thread
        if (shouldUpdateUI)
        {
            if (statusTipText != null) statusTipText.text = pendingStatusText;
            shouldUpdateUI = false;
        }

        // Core safety debounce timer logic
        if (isTimerActive)
        {
            debounceTimer -= Time.deltaTime;
            if (debounceTimer <= 0f)
            {
                isTimerActive = false; 
                
                // Verify if the input string has actually changed compared to the cached value
                if (lastSyncedTextCache.ContainsKey(lastChangedDocId) && lastSyncedTextCache[lastChangedDocId] == lastChangedText)
                {
                    return; // Intercept redundant requests
                }

                ExecuteSafeTranslationAndSave(lastChangedDocId, lastChangedText);
            }
        }
    }

    private void BindUISelectionAndClickEvents()
    {
        // Bind event listeners for text input fields
        TMP_InputField[] allInputs = adminPanelObject.GetComponentsInChildren<TMP_InputField>(true);
        foreach (var input in allInputs)
        {
            string name = input.gameObject.name;
            if (name.StartsWith("Input_EN_"))
            {
                string docId = name.Replace("Input_EN_", "");
                
                input.onValueChanged.RemoveAllListeners();
                input.onValueChanged.AddListener((currentText) => {
                    if (isInitializingFields) return; // Ignore value changes triggered during cloud fetch echo

                    lastChangedDocId = docId;
                    lastChangedText = currentText;  //every time you type an extra character into the VR input field, these few lines of code will ruthlessly reset the countdown timer back to 0.8 seconds, forcefully intercepting and blocking the upload request.
                    debounceTimer = 0.8f;
                    isTimerActive = true; 

                    pendingStatusText = $"[Typing] Long text editing in [{docId}]...";
                    shouldUpdateUI = true;
                });
            }
        }

        // Bind event listeners for selection and utility buttons
        Button[] allButtons = adminPanelObject.GetComponentsInChildren<Button>(true);
        foreach (var btn in allButtons)
        {
            string btnName = btn.gameObject.name;
            if (btnName == "Btn_Finish")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(FromAdminBackToAdminMenu);
            }
            else if (btnName.StartsWith("Btn_Choose_"))
            {
                string docId = btnName.Replace("Btn_Choose_", "");
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => ChooseFestivalToDisplay(docId));
            }
        }

        // Bind event listeners for the BGM Dropdown menu
        if (bgmDropdown != null)
        {
            bgmDropdown.onValueChanged.RemoveAllListeners();
            bgmDropdown.onValueChanged.AddListener((index) =>
            {
                if (isInitializingFields) return;
                int targetBgmIndex = index + 1;
                SwitchGlobalBGMFromAdmin(targetBgmIndex);
            });
            Debug.Log("[Admin] BGM Dropdown event listener bound successfully.");
        }
        
        // 动态绑定音量 Slider 监听事件
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveAllListeners();
            volumeSlider.onValueChanged.AddListener((currentVolume) =>
            {
                if (isInitializingFields) return;
                UpdateVolumeToFirebase(currentVolume);
            });
            Debug.Log("[Admin] Volume Slider event listener bound successfully.");
        }

        // 新增：动态绑定生成速度 Slider 监听事件
        if (spawnSpeedSlider != null)
        {
            spawnSpeedSlider.onValueChanged.RemoveAllListeners();
            spawnSpeedSlider.onValueChanged.AddListener((currentInterval) =>
            {
                if (isInitializingFields) return;
                UpdateSpawnSpeedToFirebase(currentInterval);
            });
            Debug.Log("[Admin] Spawn Speed Slider event listener bound successfully.");
        }
    }


// streaming data listeners for real-time UI updates when cloud data changes, ensuring admin always sees the latest state without manual refreshes
//and emboiment of no-sql
    private void StartRealtimeFirestoreListeners()
    {
        if (db == null) return;

        StopRealtimeFirestoreListeners(); 

        LocalDocument globalConfigRef = db.Collection("game_configs").Document("global_settings");
        //globalsettinglisterner is a persistent listener that watches for any changes in the global_settings document, which includes critical game parameters like current BGM index, volume level, spawn interval, and active festival. Whenever a change is detected, it triggers the ApplyGlobalSettingsSnapshot method to update the admin panel UI in real-time, ensuring that administrators always have the most up-to-date information without needing to manually refresh or re-enter the panel. This listener is essential for maintaining synchronization between the cloud configuration and the local admin interface, especially in a multi-admin scenario where changes can be made from different devices.
        globalSettingsListener = globalConfigRef.Listen(snapshot =>
        {
            if (snapshot != null && snapshot.Exists)
            {
                UnityMainThreadDispatcher.Instance().Enqueue(() => ApplyGlobalSettingsSnapshot(snapshot));
            }
        });

        foreach (string docId in festivalDocIds)
        {
            LocalDocument festivalRef = db.Collection("game_configs").Document(docId);
            var listener = festivalRef.Listen(snapshot =>
            {
                if (snapshot != null && snapshot.Exists)
                {
                    UnityMainThreadDispatcher.Instance().Enqueue(() => ApplyFestivalDocumentSnapshot(docId, snapshot));
                }
            });
            festivalDocListeners.Add(listener);
        }
    }

    private void StopRealtimeFirestoreListeners()
    {
        if (globalSettingsListener != null)
        {
            globalSettingsListener.Stop();
            globalSettingsListener = null;
        }

        foreach (var listener in festivalDocListeners)
        {
            if (listener != null)
            {
                listener.Stop();
            }
        }
        festivalDocListeners.Clear();
    }

    private void ApplyGlobalSettingsSnapshot(LocalSnapshot snapshot)
    {
        bool restoreGuard = !isInitializingFields;
        if (restoreGuard) isInitializingFields = true;

        try
        {
            if (bgmDropdown != null && snapshot.ContainsField("current_bgm_index"))
            {
                int cloudIndex = Convert.ToInt32(snapshot.GetValue<long>("current_bgm_index"));
                int dropdownIndex = Mathf.Clamp(cloudIndex - 1, 0, bgmDropdown.options.Count - 1);
                if (bgmDropdown.value != dropdownIndex)
                {
                    bgmDropdown.value = dropdownIndex;
                }
            }

            if (volumeSlider != null && snapshot.ContainsField("current_bgm_volume"))
            {
                float cloudVolume = Mathf.Clamp01(Convert.ToSingle(snapshot.GetValue<double>("current_bgm_volume")));
                if (!Mathf.Approximately(volumeSlider.value, cloudVolume))
                {
                    volumeSlider.value = cloudVolume;
                }
                if (volumeText != null)
                {
                    volumeText.text = $"Vol: {Mathf.RoundToInt(cloudVolume * 100)}%";
                }
            }

            if (spawnSpeedSlider != null && snapshot.ContainsField("spawn_interval"))
            {
                float cloudInterval = Mathf.Clamp(Convert.ToSingle(snapshot.GetValue<double>("spawn_interval")), 1f, 5f);
                if (!Mathf.Approximately(spawnSpeedSlider.value, cloudInterval))
                {
                    spawnSpeedSlider.value = cloudInterval;
                }
                if (spawnSpeedText != null)
                {
                    spawnSpeedText.text = $"Speed: {cloudInterval:F1}s";
                }
            }

            if (snapshot.ContainsField("current_active_festival"))
            {
                pendingStatusText = $"<color=cyan>[LOCAL] Current active festival: {snapshot.GetValue<string>("current_active_festival")}</color>";
                shouldUpdateUI = true;
            }
        }
        finally
        {
            if (restoreGuard) isInitializingFields = false;
        }
    }

    private void ApplyFestivalDocumentSnapshot(string docId, LocalSnapshot snapshot)
    {
        if (!snapshot.ContainsField("active_EN")) return;

        string cloudEnglishText = snapshot.GetValue<string>("active_EN");
        lastSyncedTextCache[docId] = cloudEnglishText;

        bool restoreGuard = !isInitializingFields;
        if (restoreGuard) isInitializingFields = true;

        try
        {
            string inputName = $"Input_EN_{docId}";
            GameObject inputObj = GameObject.Find(inputName);
            if (inputObj != null)
            {
                TMP_InputField inputField = inputObj.GetComponent<TMP_InputField>();
                if (inputField != null && inputField.text != cloudEnglishText)
                {
                    inputField.text = cloudEnglishText;
                    pendingStatusText = $"<color=cyan>[LOCAL] [{docId}] English text updated.</color>";
                    shouldUpdateUI = true;
                }
            }
        }
        finally
        {
            if (restoreGuard) isInitializingFields = false;
        }
    }

    // Broadcast the selected BGM index to the global_settings node in Firestore
    public void SwitchGlobalBGMFromAdmin(int bgmIndex)
    {
        pendingStatusText = $"[Syncing] Uploading Broadcast Signal: BGM #{bgmIndex}..."; 
        shouldUpdateUI = true;

        Dictionary<string, object> bgmConfig = new Dictionary<string, object>
        {
            { "current_bgm_index", bgmIndex }
        };

        db.Collection("game_configs").Document("global_settings")
          .SetAsync(bgmConfig, LocalSetOptions.MergeAll).ContinueWith(task =>
          {
              UnityMainThreadDispatcher.Instance().Enqueue(() => 
              {
                  if (task.IsCompleted && !task.IsFaulted)
                  {
                      pendingStatusText = $"<color=green>[SUCCESS] Global BGM #{bgmIndex} deployed!</color>"; 
                      shouldUpdateUI = true;
                      Debug.Log($"[Firebase] BGM broadcast updated to: {bgmIndex}");
                  }
                  else
                  {
                      pendingStatusText = "<color=red>[FAILED] Sync Failed. Check internet or security rules!</color>";
                      shouldUpdateUI = true;
                  }
              });
          });
    }

    // 将实时音量数据打包合流写入本地 Firestore 节点
    private void UpdateVolumeToFirebase(float volumeValue)
    {
        if (volumeText != null)
        {
            volumeText.text = $"Vol: {Mathf.RoundToInt(volumeValue * 100)}%";
        }

        if (db == null) return;

        pendingStatusText = $"[Syncing] Adjusting Master Volume: {Mathf.RoundToInt(volumeValue * 100)}%...";
        shouldUpdateUI = true;

        Dictionary<string, object> volumeData = new Dictionary<string, object>
        {
            { "current_bgm_volume", (double)volumeValue } 
        };

        db.Collection("game_configs").Document("global_settings")
          .SetAsync(volumeData, LocalSetOptions.MergeAll).ContinueWith(task =>
          {
              UnityMainThreadDispatcher.Instance().Enqueue(() =>
              {
                  if (task.IsCompleted && !task.IsFaulted)
                  {
                      pendingStatusText = $"<color=green>[SUCCESS] Volume synchronized: {Mathf.RoundToInt(volumeValue * 100)}%</color>";
                      shouldUpdateUI = true;
                  }
                  else
                  {
                      pendingStatusText = "<color=red>[FAILED] Volume sync failed!</color>";
                      shouldUpdateUI = true;
                  }
              });
          });
    }

    // 新增：将实时空中目标刷新间隔（难度）数据合流写入本地
    private void UpdateSpawnSpeedToFirebase(float intervalValue)
    {
        // 🛠️ 代码级防御双重保险：无视 Slider 的故障，强制把传入的数据卡在 1.0s 到 5.0s 之间
        intervalValue = Mathf.Clamp(intervalValue, 1f, 5f);

        // 1. 实时更新本地 UI 文本显示（保留1位小数，比如 "Speed: 2.5s"）
        if (spawnSpeedText != null)
        {
            spawnSpeedText.text = $"Speed: {intervalValue:F1}s";
        }

        if (db == null) return;

        pendingStatusText = $"[Syncing] Customizing Spawn Interval: {intervalValue:F1}s...";
        shouldUpdateUI = true;

        Dictionary<string, object> speedData = new Dictionary<string, object>
        {
            { "spawn_interval", (double)intervalValue } // 追加新字段 spawn_interval，决不影响已有字段
        };

        db.Collection("game_configs").Document("global_settings")
          .SetAsync(speedData, LocalSetOptions.MergeAll).ContinueWith(task =>
          {
              UnityMainThreadDispatcher.Instance().Enqueue(() =>
              {
                  if (task.IsCompleted && !task.IsFaulted)
                  {
                      pendingStatusText = $"<color=green>[SUCCESS] Spawn interval synced: {intervalValue:F1}s</color>";
                      shouldUpdateUI = true;
                      Debug.Log($"[Firebase] Spawn interval updated to: {intervalValue}");
                  }
                  else
                  {
                      pendingStatusText = "<color=red>[FAILED] Speed sync failed. Check Firebase rules!</color>";
                      shouldUpdateUI = true;
                  }
              });
          });
    }
    
    // Multi-segment regular expression translation handler with hash garbage filter
    private void ExecuteSafeTranslationAndSave(string festivalDocID, string newText)
    {
        if (string.IsNullOrEmpty(newText)) return;

        pendingStatusText = $"[Translating] Requesting Google API for [{festivalDocID}]...";
        shouldUpdateUI = true;

   //invoke the free tier Google Translate API to get an instant translation of the English text into Malay, which will then be saved together as a pair in the Firestore document. The API response is a complex nested array structure, so we use a regular expression to extract only the translated text segments while filtering out any irrelevant hash-like strings that may appear in longer texts. This ensures that we store clean and accurate translations in our database without any extraneous data.
        string url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=en&tl=ms&dt=t&q={UnityWebRequest.EscapeURL(newText)}";

        UnityWebRequest webRequest = UnityWebRequest.Get(url);
        var operation = webRequest.SendWebRequest();

        operation.completed += (op) => 
        {
            string fullCombinedMalayText = "";

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string json = webRequest.downloadHandler.text;
                    
                    if (!string.IsNullOrEmpty(json) && json.StartsWith("[[["))
                    {
                        MatchCollection matches = Regex.Matches(json, @"\""([^\""\\]|\\.)*\""");
                        
                        for (int i = 0; i < matches.Count; i++)
                        {
                            string matchValue = matches[i].Value.Trim('"');
                            
                            if (matchValue == "en" || matchValue == "ms") break;

                            if (i % 2 == 0)
                            {
                                if (matchValue.Length > 20 && Regex.IsMatch(matchValue, @"^[a-fA-F0-9]+$")) {
                                    continue;
                                }

                                string unescapedPart = Regex.Unescape(matchValue);
                                fullCombinedMalayText += unescapedPart;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Translation parsing error: " + ex.Message);
                }
            }

            if (string.IsNullOrEmpty(fullCombinedMalayText))
            {
                fullCombinedMalayText = "Selamat Datang!";
            }

            fullCombinedMalayText = fullCombinedMalayText.Trim('"');
            lastSyncedTextCache[festivalDocID] = newText;

            Dictionary<string, object> updateData = new Dictionary<string, object>
            {
                { "active_EN", newText },
                { "active_MY", fullCombinedMalayText } 
            };

            db.Collection("game_configs").Document(festivalDocID).UpdateAsync(updateData).ContinueWith(task =>
            {
                if (task.IsCompleted && !task.IsFaulted)
                {
                    UnityMainThreadDispatcher.Instance().Enqueue(() => {
                        pendingStatusText = $"<color=green>[SUCCESS] [{festivalDocID}] text synced successfully!</color>"; 
                        shouldUpdateUI = true;
                    });
                }
                else
                {
                    db.Collection("game_configs").Document(festivalDocID).SetAsync(updateData, LocalSetOptions.MergeAll);
                }
            });

            webRequest.Dispose(); 
        };
    }

    // Fetch cloud documents to populate fields on setup loop
    private IEnumerator FetchActiveTextsFromCloud()
    {
        isInitializingFields = true;
        pendingStatusText = "[Syncing] Fetching configurations from Firestore..."; 
        shouldUpdateUI = true;

        string[] festivals = { "wau_introduction", "hari_raya_greeting", "cny_greeting", "deepavali_greeting" };

        foreach (string docId in festivals)
        {
            var docRef = db.Collection("game_configs").Document(docId);
            var task = docRef.GetSnapshotAsync();

            yield return new WaitUntil(() => task.IsCompleted);

            if (task.IsCompleted && !task.IsFaulted && task.Result.Exists)
            {
                LocalSnapshot snapshot = task.Result;
                if (snapshot.ContainsField("active_EN"))
                {
                    string cloudText = snapshot.GetValue<string>("active_EN");
                    
                    lastSyncedTextCache[docId] = cloudText;

                    string inputName = $"Input_EN_{docId}";
                    GameObject inputObj = GameObject.Find(inputName);
                    if (inputObj != null)
                    {
                        TMP_InputField inputField = inputObj.GetComponent<TMP_InputField>();
                        if (inputField != null)
                        {
                            inputField.text = cloudText;
                        }
                    }
                }
            }
        }

        pendingStatusText = "<color=green>[SUCCESS] Cloud synchronization complete.</color>"; 
        shouldUpdateUI = true;
        isInitializingFields = false;
    }

    // Triggered by festival choose buttons to update active routing scene reference
    public void ChooseFestivalToDisplay(string festivalDocID)
    {
        pendingStatusText = $"[Syncing] Broadcasting active switch signal to Control Node..."; 
        shouldUpdateUI = true;

        Dictionary<string, object> globalConfig = new Dictionary<string, object>
        {
            { "current_active_festival", festivalDocID }
        };

        db.Collection("game_configs").Document("global_settings").UpdateAsync(globalConfig).ContinueWith(task =>
        {
            if (task.IsCompleted && !task.IsFaulted)
            {
                UnityMainThreadDispatcher.Instance().Enqueue(() => {
                    pendingStatusText = $"<color=green>[SUCCESS] Wau Scene deployed! Selected panel: [{festivalDocID}]</color>"; 
                    shouldUpdateUI = true;
                });
            }
            else
            {
                db.Collection("game_configs").Document("global_settings").SetAsync(globalConfig, LocalSetOptions.MergeAll);
            }
        });
    }

    public void FromAdminBackToAdminMenu()
    {
        if (adminPanelObject != null) adminPanelObject.SetActive(false);
        if (adminMenuPanelObject != null) adminMenuPanelObject.SetActive(true);
        if (VirtualKeyboard.Instance != null) VirtualKeyboard.Instance.Hide();
    } 
}