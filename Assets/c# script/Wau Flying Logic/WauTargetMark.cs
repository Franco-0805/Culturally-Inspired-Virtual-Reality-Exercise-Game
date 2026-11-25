using UnityEngine;

public class WauTargetMark : MonoBehaviour
{
    [Header("score settings")]
    public int scoreValue = 10;  // the wua touch/interat with each ball increase 10 points
    public float lifeTime = 15f; // the score mark will be destroyed after 15 seconds

    [Header("feedback effects (Juice)")]
    public GameObject hitEffectPrefab;  // drag in the explosion/particle effect prefab
    public AudioClip hitSoundClip;       // audio effect 

    void Start()
    {
        // the score marks destroyed when time up
        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // check if the object colliding with the score mark is tagged as "Kite"
        if (other.CompareTag("Kite"))
        {
            Debug.Log($"🎯 [Completion] The wau touch the score marks！socre + {scoreValue}");

            // ⚡ core logic: add score
            if (WauGameStats.Instance != null)
            {
                WauGameStats.Instance.AddScore(10, gameObject);
            }

            // 🌟 
            PlayHitFeedback();

            // 💥 score marks complete their tasks and destroied in the scene
            Destroy(gameObject);
        }
    }

    // 🌟 这个方法专门负责“果汁”反馈
    private void PlayHitFeedback()
    {
        // 1. 生成粒子爆炸特效在当前球的位置
        if (hitEffectPrefab != null)
        {
            // 在球的位置 (transform.position) 生成特效
            Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            
            // 注意：通常特效预制体身上要挂一个自毁脚本（比如 1-2秒后销毁），防止场景塞满特效。
        }

        // 2. 播放碰撞音效
        if (hitSoundClip != null)
        {
            // 在球的位置播放一次性音效，不需要 AudioSource 组件
            AudioSource.PlayClipAtPoint(hitSoundClip, transform.position, 1.0f); // 1.0f 是音量
        }
    }
}
