using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace Silat
{
    // Vector geometry stays crisp in VR without a texture or bloom dependency.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SilatReticleGraphic : MaskableGraphic
    {
        [Range(0, 1)] public float progress;
        public bool highlighted;
        public UnityEvent onContact = new UnityEvent();
        public TMPro.TMP_Text contactLabel;
        public bool IsContacting { get; private set; }
        public int ContactCount { get; private set; }
        float flashUntil;
        Vector3 previousRelative;
        float previousContactTime=-1;
        protected override void Awake(){base.Awake();raycastTarget=false;}
        public bool CheckContact(Vector3 palm,bool tracked,float radius)
        {
            if(!tracked){previousContactTime=-1;SetContact(false,0);return false;}
            Vector3 relative=palm-transform.position;
            if(IsContacting)radius+=.015f;
            bool hit=relative.sqrMagnitude<=radius*radius;
            if(!hit && previousContactTime>=0 && Time.time-previousContactTime<=.1f)
            {
                Vector3 delta=relative-previousRelative;
                if(delta.sqrMagnitude>0 && delta.sqrMagnitude<.25f)
                    hit=(previousRelative+delta*Mathf.Clamp01(-Vector3.Dot(previousRelative,delta)/delta.sqrMagnitude)).sqrMagnitude<=radius*radius;
            }
            previousRelative=relative;previousContactTime=Time.time;SetContact(hit,0);return hit;
        }
        public void SetContact(bool touching,float amount)
        {
            if(touching&&!IsContacting){ContactCount++;flashUntil=Time.unscaledTime+.18f;onContact.Invoke();}
            IsContacting=touching;
            if(contactLabel)contactLabel.text=touching?"HIT":"REACH";
            SetState(touching||Time.unscaledTime<flashUntil,amount);
        }
        protected override void OnDisable(){base.OnDisable();IsContacting=false;flashUntil=0;previousContactTime=-1;highlighted=false;}
        const float BurstDuration = .65f;
        float burstTime = -1;
        public bool IsBursting => burstTime >= 0;

        public void PlaySuccessBurst()
        {
            burstTime = 0;
            foreach (Transform child in transform) child.gameObject.SetActive(false);
            SetVerticesDirty();
        }
        public void ResetBurst()
        {
            burstTime = -1;
            foreach (Transform child in transform) child.gameObject.SetActive(true);
            SetVerticesDirty();
        }
        void Update()
        {
            if(!IsContacting && highlighted && Time.unscaledTime>=flashUntil)SetState(false,progress);
            if (!IsBursting) return;
            burstTime += Time.deltaTime;
            SetVerticesDirty();
            if (burstTime < BurstDuration) return;
            burstTime = -1;
            gameObject.SetActive(false);
        }

        public void SetState(bool active, float amount)
        {
            if (highlighted == active && Mathf.Approximately(progress, amount)) return;
            highlighted = active;
            progress = amount;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 c = r.center;
            float radius = Mathf.Min(r.width, r.height) * .43f;
            if (IsBursting)
            {
                float t = Mathf.Clamp01(burstTime / BurstDuration);
                Color glow = new Color(.3f, 1, .8f, (1-t)*(1-t));
                float expansion = 1 + t * 1.5f;
                Arc(vh, c, radius * expansion, radius * .04f, 0, 360, glow);
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * 22.5f + t * 25;
                    Arc(vh, c, radius * (1 + t * 2.4f), radius * .07f, angle, 5, glow);
                    Arc(vh, c, radius * (1 + t * 1.7f), radius * .025f, angle + 8, 3, glow);
                }
                return;
            }
            Color baseColor = highlighted ? new Color(.3f, 1f, .72f) : color;
            for (int i = 0; i < 4; i++)
                Arc(vh, c, radius, radius * .045f, i * 90 + 8, 74, baseColor);
            Color faint = baseColor; faint.a *= .3f;
            Arc(vh, c, radius * .77f, radius * .018f, 0, 360, faint);
            for (int i = 0; i < 12; i++)
                Arc(vh, c, radius * 1.1f, radius * .055f, i * 30, 2, baseColor);
            if (progress > 0)
                Arc(vh, c, radius * .9f, radius * .065f, 90, -360 * progress,
                    new Color(.3f, 1f, .72f));
        }

        static void Arc(VertexHelper vh, Vector2 c, float radius, float width,
            float start, float sweep, Color tint)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(sweep) / 4));
            for (int i = 0; i < steps; i++)
            {
                float a = (start + sweep * i / steps) * Mathf.Deg2Rad;
                float b = (start + sweep * (i + 1) / steps) * Mathf.Deg2Rad;
                Vector2 va = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 vb = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                int n = vh.currentVertCount;
                vh.AddVert(c + va * (radius - width), tint, Vector2.zero);
                vh.AddVert(c + va * radius, tint, Vector2.zero);
                vh.AddVert(c + vb * radius, tint, Vector2.zero);
                vh.AddVert(c + vb * (radius - width), tint, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
