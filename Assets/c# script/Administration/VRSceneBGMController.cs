using FYP2.LocalData;
using UnityEngine;
using System;

public class VRSceneBGMController : MonoBehaviour
{
    [Header("🎵 Audio Source Component")]
    [Tooltip("Drag the AudioSource component that plays global scene music here")]
    public AudioSource bgmAudioSource;

    [Header("💿 Music Tracks Library")]
    [Tooltip("Track 1: Traditional Gamelan")]
    public AudioClip bgmTrack1;
    [Tooltip("Track 2: Festive Modern")]
    public AudioClip bgmTrack2;

    private LocalDocumentDatabase db;
    private LocalListener bgmListenerRegistration;

    void Awake()
    {
        // Establish safe connection profiles to match project database nodes


        db = LocalDocumentDatabase.DefaultInstance;
    }

    void OnEnable()
    {
        // Start live real-time network tracking on the centralized global_settings document
        StartRealtimeBGMListener();
    }

    void OnDisable()
    {
        // Clean up the listener socket upon scene exit to prevent memory leaks or thread crashes
        if (bgmListenerRegistration != null)
        {
            bgmListenerRegistration.Stop();
            Debug.Log("[BGM Receiver] Real-time Firestore socket safely closed.");
        }
    }

    private void StartRealtimeBGMListener()
    {
        if (db == null) return;

        LocalDocument globalConfigRef = db.Collection("game_configs").Document("global_settings");

        // Open a direct live stream connection to Firestore
        bgmListenerRegistration = globalConfigRef.Listen(snapshot =>
        {
            if (snapshot != null && snapshot.Exists)
            {
                // ------------------- 1. 实时切歌逻辑 -------------------
                if (snapshot.ContainsField("current_bgm_index"))
                {
                    long rawIndex = snapshot.GetValue<long>("current_bgm_index");
                    int bgmIndex = Convert.ToInt32(rawIndex);

                    Debug.Log($"[BGM Receiver] Broadcast signal caught! Executing switch to Track #{bgmIndex}");
                    
                    // Switch audio track on the Unity main thread safely
                    ExecuteLocalTrackSwitch(bgmIndex);
                }

                // ------------------- 2. 新增：实时音量接收与控制 -------------------
                if (snapshot.ContainsField("current_bgm_volume"))
                {
                    try
                    {
                        // 从 Firebase 中读取双精度浮点数（Firestore默认浮点数格式）
                        double cloudVolume = snapshot.GetValue<double>("current_bgm_volume");
                        
                        // 转换为 Unity 的标准 float 类型
                        float targetVolume = Convert.ToSingle(cloudVolume);

                        // 安全限幅：限制音量绝对在 0.0 到 1.0 之间，防止意外爆音
                        targetVolume = Mathf.Clamp01(targetVolume);

                        if (bgmAudioSource != null)
                        {
                            // 核心：直接改写物理喇叭组件的本地 volume 属性！
                            bgmAudioSource.volume = targetVolume;
                            Debug.Log($"[BGM Receiver] 收到本地音量更新指令，当前物理喇叭音量已实时调整为: {targetVolume * 100}%");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[BGM Receiver] 解析本地音量数据时出错: {ex.Message}");
                    }
                }
            }
        });
    }

    private void ExecuteLocalTrackSwitch(int bgmIndex)
    {
        if (bgmAudioSource == null)
        {
            Debug.LogError("[BGM Receiver] Critical Error: AudioSource component slot is empty!");
            return;
        }

        // Logic routing based on index state maps from the Admin Dropdown selection
        switch (bgmIndex)
        {
            case 1: // Option A -> Traditional Gamelan
                PlayAudioTrack(bgmTrack1);
                break;

            case 2: // Option B -> Festive Modern
                PlayAudioTrack(bgmTrack2);
                break;

            case 3: // Option C -> Mute Audio Channel
                MuteAudioChannel();
                break;

            default:
                Debug.LogWarning($"[BGM Receiver] Unrecognized audio code received: {bgmIndex}");
                break;
        }
    }

    private void PlayAudioTrack(AudioClip targetClip)
    {
        if (targetClip == null)
        {
            Debug.LogWarning("[BGM Receiver] Target audio clip asset is missing. Muting instead.");
            bgmAudioSource.Stop();
            return;
        }

        // Only switch if the audio source isn't already playing this specific track
        if (bgmAudioSource.clip == targetClip && bgmAudioSource.isPlaying)
        {
            return; 
        }

        bgmAudioSource.Stop();
        bgmAudioSource.clip = targetClip;
        bgmAudioSource.loop = true; // Ensure background loops seamlessly
        bgmAudioSource.Play();
        bgmAudioSource.mute = false;
        
        Debug.Log($"[BGM Receiver] System actively streaming audio file: {targetClip.name}");
    }

    private void MuteAudioChannel()
    {
        if (bgmAudioSource != null)
        {
            bgmAudioSource.mute = true;
            Debug.Log("[BGM Receiver] Global audio channel has been muted by the system administrator.");
        }
    }
}