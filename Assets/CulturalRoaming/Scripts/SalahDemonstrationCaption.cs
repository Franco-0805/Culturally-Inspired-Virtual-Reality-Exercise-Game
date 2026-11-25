using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CulturalRoaming
{
    /// <summary>Short Malay teaching captions timed to the imported 37.733s salah clip.</summary>
    public sealed class SalahDemonstrationCaption : MonoBehaviour
    {
        // Boundaries measured from abdul male.fbx. Normalized time keeps captions
        // synchronized with Animator speed, pause and its self-transition restart.
        static readonly float[] Starts = { 0, 1.8f, 3.6f, 6.7f, 8.6f, 10.8f, 12.8f, 15.4f,
            16.7f, 19.4f, 22.2f, 24.4f, 26.7f, 28.7f, 30.7f, 35.3f };
        static readonly string[] Titles = { "Takbiratul ihram", "Qiyam", "Rukuk", "Iktidal",
            "Sujud pertama", "Duduk antara dua sujud", "Sujud kedua", "Bangun untuk rakaat kedua",
            "Qiyam · Rakaat kedua", "Rukuk", "Iktidal", "Sujud pertama", "Duduk antara dua sujud",
            "Sujud kedua", "Tahiyat akhir", "Salam" };
        static readonly string[] Tips = {
            "Angkat kedua-dua tangan dan ucapkan Allahu Akbar.",
            "Berdiri tegak. Letakkan tangan kanan di atas tangan kiri dan pandang tempat sujud.",
            "Letakkan kedua-dua tangan pada lutut. Ratakan belakang dan tenangkan badan.",
            "Bangun daripada rukuk dan berdiri tegak seketika.",
            "Letakkan dahi dan hidung, kedua-dua tapak tangan, lutut serta hujung jari kaki di lantai.",
            "Duduk dengan tenang. Letakkan kedua-dua tangan di atas paha.",
            "Sujud sekali lagi dengan tenang seperti sujud pertama.",
            "Bangun dengan tenang untuk meneruskan rakaat berikutnya.",
            "Berdiri tegak dan letakkan tangan kanan di atas tangan kiri.",
            "Letakkan kedua-dua tangan pada lutut. Ratakan belakang dan tenangkan badan.",
            "Bangun daripada rukuk dan berdiri tegak seketika.",
            "Letakkan dahi dan hidung, kedua-dua tapak tangan, lutut serta hujung jari kaki di lantai.",
            "Duduk dengan tenang. Letakkan kedua-dua tangan di atas paha.",
            "Sujud sekali lagi dengan tenang seperti sujud pertama.",
            "Duduk untuk membaca tahiyat akhir dengan tenang.",
            "Palingkan kepala ke kanan, kemudian ke kiri sambil memberi salam." };
        Animator animator;
        CulturalRoamingModule module;
        Canvas canvas;
        TextMeshProUGUI text;
        Image backgroundImage;
        SalahRecitation closingRecitation;
        int displayed = -1;
        Vector3 anchor;
        public string CurrentTitle => displayed >= 0 ? Titles[displayed] : "";
        public static int StageAt(float seconds)
        {
            for (int i = Starts.Length - 1; i >= 0; --i) if (seconds >= Starts[i]) return i;
            return 0;
        }
        public void Initialize(CulturalRoamingModule owner)
        {
            module = owner;
            animator = GetComponent<Animator>();
            var root = new GameObject("Salah movement explanation", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = owner.origin.Camera;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(660, 205); rect.localScale = Vector3.one * .0016f;
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(rect, false);
            backgroundImage = background.GetComponent<Image>();
            backgroundImage.color = new Color(.035f, .095f, .09f, .95f);
            backgroundImage.raycastTarget = false;
            Stretch((RectTransform)background.transform, Vector2.zero);
            var label = new GameObject("Movement and technique", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(rect, false); Stretch((RectTransform)label.transform, new Vector2(32, 20));
            text = label.GetComponent<TextMeshProUGUI>(); text.fontSize = 27; text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1, .95f, .79f); text.raycastTarget = false;
            closingRecitation = new SalahRecitation(rect, new Vector2(0, -132));
            // A stable overhead anchor: it never follows the head down into sujud.
            anchor = transform.position + Vector3.up * 2.16f;
            root.SetActive(false);
        }
        static void Stretch(RectTransform rect, Vector2 margin)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = margin; rect.offsetMax = -margin; }
        void LateUpdate()
        {
            if (!canvas || !module || !animator) return;
            var camera = module.origin.Camera;
            bool visible = module.InMalay && !module.IsTravelling && camera &&
                (camera.transform.position - transform.position).sqrMagnitude <= 49f;
            canvas.gameObject.SetActive(visible);
            if (!visible) return;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (animator.IsInTransition(0)) state = animator.GetNextAnimatorStateInfo(0);
            float seconds = Mathf.Clamp01(state.normalizedTime) * 37.73334f;
            int stage = StageAt(seconds);
            if (displayed != stage)
            {
                displayed = stage;
                // The player tutorial stops after one rakaat. Its closing recitations
                // belong to these two poses in the longer demonstrator animation.
                if (stage >= 14)
                {
                    backgroundImage.rectTransform.offsetMin = new Vector2(0, -170);
                    text.rectTransform.offsetMin = new Vector2(32, 105);
                    closingRecitation.Show(stage == 14 ? SalahRecitation.Phrase.Tahiyat : SalahRecitation.Phrase.Salam);
                }
                else
                {
                    backgroundImage.rectTransform.offsetMin = Vector2.zero;
                    text.rectTransform.offsetMin = new Vector2(32, 20);
                    closingRecitation.Hide();
                }
                string heading = stage < 14 ? "<size=18><color=#99C9BB>PANDUAN SOLAT</color></size>\n" : "";
                text.text = heading + "<b>" + Titles[stage] + "</b>\n<size=24>" + Tips[stage] + "</size>";
            }
            canvas.transform.position = anchor;
            canvas.transform.rotation = Quaternion.LookRotation(anchor - camera.transform.position, Vector3.up);
        }
        void OnDisable() { if (canvas) canvas.gameObject.SetActive(false); }
        void OnDestroy() { if (canvas) Destroy(canvas.gameObject); }
    }
}
