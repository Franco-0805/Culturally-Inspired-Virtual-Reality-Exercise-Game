using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    /// <summary>Shows a short lesson above the NPC after each completed Quran page turn.</summary>
    public sealed class PrayerGuideNpc : MonoBehaviour
    {
        static readonly string[] Lessons =
        {
            "Stand beside the demonstrator in the same row, called a saf. Face the qibla together. Takbir begins the prayer, with raised hands and the words ‘Allahu Akbar’, meaning ‘God is greatest’.",
            "Qiyam is the standing position. Worshippers recite Al-Fatihah, the opening chapter of the Quran, and may recite other verses.",
            "In rukuk, worshippers bow with their hands on their knees. They then rise and stand upright again, a position called i'tidal.",
            "In sujud, worshippers prostrate with their forehead, hands, knees and toes on the ground. They sit briefly before a second prostration.",
            "A rak'ah is a unit of prayer that includes standing, bowing and two prostrations. The number of units varies between the daily prayers.",
            "After the final sitting and recitation, the prayer ends with salam. Worshippers turn their heads and offer a greeting of peace.",
            "Wudu is ritual washing before prayer. It includes washing the hands, face and feet, and wiping the head in a prescribed sequence.",
            "Muslims pray facing the qibla, the direction of the Kaaba in Mecca. A prayer mat provides a clean place to pray.",
            "Dress modestly, keep your clothes and prayer space clean, and avoid unnecessary talking or movement during salah.",
            "Respect people who are praying: avoid walking directly in front of them. Daily prayer also has prescribed time windows.",
            "The Quran is treated with respect. Reading and reflecting on it is a separate practice from the movements of the five daily prayers."
        };

        QuranPageTurner book;
        [SerializeField] Transform lessonStop;
        CulturalRoamingModule module;
        Camera view;
        XRSimpleInteractable interactable;
        Canvas bubble;
        TextMeshProUGUI message;
        Texture2D bubbleTexture;
        Sprite bubbleSprite;
        int lessonIndex;
        float hideAt;
        Animator animator;
        PrayerMatArea prayerMat;
        Vector3 startPosition;
        Vector3 destination;
        int guideStage;
        float stageStarted;
        float onMatSeconds;
        bool teaching;
        bool speaking;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            if (interactable) interactable.selectEntered.AddListener(OnSelected);
        }

        void Start()
        {
            module = FindObjectOfType<CulturalRoamingModule>();
            view = module && module.origin ? module.origin.Camera : Camera.main;
            book = module && module.malayArea
                ? module.malayArea.GetComponentInChildren<QuranPageTurner>(true) : null;
            if (book) book.PageTurned += OnPageTurned;
            animator = GetComponentInChildren<Animator>(true);
            prayerMat = module && module.malayArea ? module.malayArea.GetComponentInChildren<PrayerMatArea>(true) : null;
            startPosition = new Vector3(268.2f, transform.position.y, 14.8f);
            destination = lessonStop ? lessonStop.position : new Vector3(272.22f, transform.position.y, 10.7f);
            transform.position = startPosition;
            BuildBubble();
        }

        void OnPageTurned(int pageIndex, bool forward)
        {
            if (!module || !module.InMalay || !teaching) return;
            ShowLesson(lessonIndex++ % Lessons.Length);
        }

        public void InviteQuranReading()
        {
            if (!bubble || !module || !module.InMalay) return;
            teaching = true;
            ShowMessage("You have completed the prayer demonstration. Turn a page of the Quran at the side of the prayer hall to continue.", 12f);
            if (animator && animator.HasState(0, Animator.StringToHash("Talking")))
            {
                animator.SetBool("Walking", false);
                animator.CrossFade("Talking", .2f);
                speaking = true;
            }
        }

        void OnSelected(SelectEnterEventArgs _) { ShowLesson(lessonIndex % Lessons.Length); }

        void Update()
        {
            if (!bubble) return;
            if (!module || !module.InMalay)
            {
                bubble.gameObject.SetActive(false);
                if (guideStage != 0)
                {
                    guideStage = 0;
                    teaching = false;
                    speaking = false;
                    onMatSeconds = 0;
                    transform.position = startPosition;
                    if (animator) { animator.SetBool("Walking", false); animator.Play("Idle"); }
                }
                return;
            }
            if (Time.time >= hideAt)
            {
                bubble.gameObject.SetActive(false);
                if (speaking && animator)
                {
                    speaking = false;
                    animator.CrossFade("Idle", .2f);
                }
            }
            UpdateGuide();
            if (view && bubble.gameObject.activeSelf)
                bubble.transform.rotation = Quaternion.LookRotation(
                    bubble.transform.position - view.transform.position, Vector3.up);
            if (view && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame &&
                Vector3.Distance(view.transform.position, transform.position) < 2.5f)
                ShowLesson(lessonIndex % Lessons.Length);
        }

        void UpdateGuide()
        {
            if (!view || !animator) return;
            var player = view.transform.position;
            var floorPlayer = new Vector3(player.x, transform.position.y, player.z);
            if (guideStage == 0 && player.x >= 266.7f && player.x < 269.4f &&
                Mathf.Abs(player.z - 14.27f) < 2.2f)
            {
                guideStage = 1;
                stageStarted = Time.time;
                var direction = floorPlayer - transform.position;
                if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(direction);
                animator.Play("Greeting", 0, 0f);
                ShowMessage("Assalamualaikum, welcome. Please follow me to the prayer area.", 5f);
            }
            else if (guideStage == 1 && Time.time - stageStarted >= 5f)
            {
                var heading = Quaternion.LookRotation(destination - transform.position);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, heading, 240f * Time.deltaTime);
                if (Quaternion.Angle(transform.rotation, heading) > 1f) return;
                guideStage = 2;
                animator.SetBool("Walking", true);
                animator.CrossFade("Walk", .2f);
            }
            else if (guideStage == 2)
            {
                var direction = destination - transform.position;
                if (direction.sqrMagnitude > .00001f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 180f * Time.deltaTime);
                    transform.position = Vector3.MoveTowards(transform.position, destination, 1.57f * Time.deltaTime);
                }
                else
                {
                    guideStage = 3;
                    animator.SetBool("Walking", false);
                    animator.CrossFade("Idle", .2f);
                    ShowMessage("Take your place beside the demonstrator. Stand along the carpet line and face the kiblat sign together.", 6f);
                }
            }
            if (guideStage == 3 || (guideStage == 1 && Time.time - stageStarted < 5f))
            {
                var directionToPlayer = floorPlayer - transform.position;
                if (directionToPlayer.sqrMagnitude > .01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(directionToPlayer), 180f * Time.deltaTime);
            }
            if (!teaching && guideStage == 3 && prayerMat)
            {
                onMatSeconds = prayerMat.PlayerOnMat ? onMatSeconds + Time.deltaTime : 0f;
                if (onMatSeconds >= 4f)
                {
                    teaching = true;
                    ShowLesson(lessonIndex++ % Lessons.Length);
                }
            }
        }

        void ShowMessage(string text, float seconds)
        {
            message.text = text;
            hideAt = Time.time + seconds;
            bubble.gameObject.SetActive(true);
        }

        void ShowLesson(int index)
        {
            if (!bubble || !module || !module.InMalay) return;
            message.text = Lessons[index];
            hideAt = Time.time + 15f;
            bubble.gameObject.SetActive(true);
            if (teaching && guideStage == 3 && animator && animator.HasState(0, Animator.StringToHash("Talking")))
            {
                if (!speaking) animator.CrossFade("Talking", .2f);
                speaking = true;
            }
        }

        void BuildBubble()
        {
            var root = new GameObject("Prayer Guide Speech Bubble", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            // Anchor the bubble's pointer just above the animated head in world units.
            var head = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            float headTop = head ? head.position.y + .16f : transform.position.y + 1.72f;
            root.transform.position = new Vector3(transform.position.x, headTop + .13f, transform.position.z);
            root.transform.localScale = Vector3.one * .0015f;
            bubble = root.GetComponent<Canvas>();
            bubble.renderMode = RenderMode.WorldSpace;
            bubble.worldCamera = view;
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(720, 300);
            bubbleTexture = MakeBubbleTexture();
            bubbleSprite = Sprite.Create(bubbleTexture, new Rect(0, 0, bubbleTexture.width,
                bubbleTexture.height), new Vector2(.5f, .5f), 100f);
            var image = new GameObject("White Bubble", typeof(RectTransform), typeof(Image));
            var imageRect = image.GetComponent<RectTransform>();
            imageRect.SetParent(rect, false);
            imageRect.sizeDelta = rect.sizeDelta;
            image.GetComponent<Image>().sprite = bubbleSprite;
            image.GetComponent<Image>().raycastTarget = false;
            var textObject = new GameObject("Lesson", typeof(RectTransform), typeof(TextMeshProUGUI));
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.SetParent(rect, false);
            textRect.anchoredPosition = new Vector2(0, 18);
            textRect.sizeDelta = new Vector2(640, 210);
            message = textObject.GetComponent<TextMeshProUGUI>();
            message.fontSize = 27;
            message.enableAutoSizing = true;
            message.fontSizeMin = 20;
            message.fontSizeMax = 27;
            message.alignment = TextAlignmentOptions.Center;
            message.color = new Color(.12f, .19f, .17f);
            message.raycastTarget = false;
            root.SetActive(false);
        }

        static Texture2D MakeBubbleTexture()
        {
            const int width = 720, height = 300;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            var edge = new Color32(182, 151, 88, 255);
            var paper = new Color32(252, 248, 237, 255);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x - 359.5f) - 316f, 0f);
                float dy = Mathf.Max(Mathf.Abs(y - 165f) - 99f, 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                bool insidePanel = distance <= 30f;
                bool insidePointer = y < 36 && y >= 8 && Mathf.Abs(x - 360f) <= (y - 8f) * .75f;
                if (!insidePanel && !insidePointer) continue;
                bool border = insidePanel && distance > 27f;
                if (insidePointer && !insidePanel)
                    border = Mathf.Abs(x - 360f) > (y - 8f) * .75f - 2f;
                pixels[y * width + x] = border ? edge : paper;
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        void OnDestroy()
        {
            if (book) book.PageTurned -= OnPageTurned;
            if (interactable) interactable.selectEntered.RemoveListener(OnSelected);
            if (bubbleSprite) Destroy(bubbleSprite);
            if (bubbleTexture) Destroy(bubbleTexture);
        }
    }
}
