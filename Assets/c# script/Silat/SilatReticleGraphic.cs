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
        Material visibleMaterial;
        Vector3 previousRelative;
        float previousContactTime=-1;
        SilatHandShape handCue;
        bool wrongShape, trackingLost;
        bool guidanceMeshVisible;
        GameObject sideLabel;
        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            var label = transform.Find("Hand Label");
            if (label) sideLabel = label.gameObject;
            var shader = Resources.Load<Shader>("SilatTrainingReticle");
            if (shader && shader.isSupported)
                material = visibleMaterial = new Material(shader);
        }

        protected override void OnDestroy()
        {
            if (visibleMaterial)
            {
                if (Application.isPlaying) Destroy(visibleMaterial);
                else DestroyImmediate(visibleMaterial);
            }
            base.OnDestroy();
        }
        public bool CheckContact(Vector3 palm,bool tracked,float radius)
        {
            SetTrackingLost(!tracked);
            if(!tracked){previousContactTime=-1;flashUntil=0;SetContact(false,0);return false;}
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
            SetState(touching||Time.unscaledTime<flashUntil,amount);
            SetLabel(trackingLost ? "SHOW HAND" : touching ? "HIT" :
                handCue == SilatHandShape.Fist ? "FIST" : handCue == SilatHandShape.OpenPalm ? "PALM" : "REACH");
        }
        internal void SetHandCue(SilatHandShape expected)
        {
            if (handCue == expected) return;
            handCue = expected;
            if (sideLabel) sideLabel.SetActive(expected == SilatHandShape.Unknown);
            if (expected == SilatHandShape.Unknown) SetWrongShape(false);
            SetVerticesDirty();
        }

        internal void SetBareHandFeedback(bool tracked, bool inRange, bool matched)
        {
            previousContactTime = -1;
            flashUntil = 0;
            SetTrackingLost(!tracked);
            if (matched && !IsContacting) ContactCount++;
            IsContacting = matched;
            SetWrongShape(tracked && inRange && !matched);
            SetState(matched, 0);
            SetLabel(!tracked ? "SHOW HAND" : matched ? "MATCH" :
                handCue == SilatHandShape.Fist ? "MAKE FIST" : "OPEN PALM");
        }

        void SetLabel(string label)
        {
            if (contactLabel && contactLabel.text != label) contactLabel.text = label;
        }

        void SetTrackingLost(bool lost)
        {
            if (trackingLost == lost) return;
            trackingLost = lost;
            SetVerticesDirty();
        }

        internal void SetGuidanceMeshVisible(bool visible)
        {
            if (guidanceMeshVisible == visible) return;
            guidanceMeshVisible = visible;
            SetVerticesDirty();
        }

        internal Color GuidanceTint(bool tracked)
        {
            if (!tracked) return new Color(.43f, .56f, .66f, .30f);
            if (highlighted) return new Color(.29f, 1f, .67f, .66f);
            if (wrongShape) return new Color(1f, .56f, .24f, .60f);
            return new Color(color.r, color.g, color.b, .53f);
        }

        void SetWrongShape(bool value)
        {
            if (wrongShape == value) return;
            wrongShape = value;
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            IsContacting = false;
            flashUntil = 0;
            previousContactTime = -1;
            highlighted = false;
            handCue = SilatHandShape.Unknown;
            wrongShape = trackingLost = false;
            guidanceMeshVisible = false;
            if (sideLabel) sideLabel.SetActive(true);
        }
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
            Color baseColor = trackingLost ? new Color(.55f, .65f, .74f) : highlighted ? new Color(.3f, 1f, .72f) :
                wrongShape ? new Color(1f, .55f, .25f) : color;
            baseColor.a = 1f;
            if (guidanceMeshVisible)
            {
                // Keep the animated palm clear. The same overlay shader draws the cue even
                // when a tracked hand or controller would otherwise cover the guide.
                var backing = new Color(.018f, .03f, .045f, .88f);
                for (int i = 0; i < 4; i++)
                {
                    Arc(vh, c, radius * 1.02f, radius * .09f, i * 90 + 23, 44, backing);
                    Arc(vh, c, radius, radius * .05f, i * 90 + 25, 40, baseColor);
                }
                if (handCue != SilatHandShape.Unknown)
                {
                    Vector2 badge = c + Vector2.up * radius;
                    Arc(vh, badge, radius * .26f, radius * .26f, 0, 360, backing);
                    DrawShape(vh, badge, radius * .40f, radius * .029f, baseColor);
                }
                return;
            }
            Arc(vh, c, radius * 1.04f, radius * .14f, 0, 360, new Color(.018f, .03f, .045f, .9f));
            for (int i = 0; i < 4; i++)
                Arc(vh, c, radius, radius * .085f, i * 90 + 8, 74, baseColor);
            Color faint = baseColor; faint.a *= .3f;
            Arc(vh, c, radius * .77f, radius * .018f, 0, 360, faint);
            for (int i = 0; i < 12; i++)
                Arc(vh, c, radius * 1.1f, radius * .055f, i * 30, 2, baseColor);
            if (progress > 0)
                Arc(vh, c, radius * .9f, radius * .065f, 90, -360 * progress,
                    new Color(.3f, 1f, .72f));
            if (handCue != SilatHandShape.Unknown)
                DrawShape(vh, c, radius, radius * .037f, baseColor);
        }

        void DrawShape(VertexHelper vh, Vector2 c, float radius, float width, Color tint)
        {
            var outline = handCue == SilatHandShape.Fist ? FistOutline : PalmOutline;
            for (int i = 1; i < outline.Length; i++)
                Stroke(vh, c + radius * outline[i - 1], c + radius * outline[i], width, tint);
            if (handCue == SilatHandShape.Fist)
            {
                Stroke(vh, c + radius * new Vector2(-.32f, .06f), c + radius * new Vector2(.2f, .06f), width, tint);
                Stroke(vh, c + radius * new Vector2(.2f, .06f), c + radius * new Vector2(.31f, -.12f), width, tint);
            }
        }

        static readonly Vector2[] PalmOutline =
        {
            new Vector2(-.17f, -.40f), new Vector2(-.35f, -.17f), new Vector2(-.47f, .06f),
            new Vector2(-.39f, .14f), new Vector2(-.24f, .03f), new Vector2(-.24f, .42f),
            new Vector2(-.13f, .43f), new Vector2(-.10f, .16f), new Vector2(-.08f, .55f),
            new Vector2(.04f, .55f), new Vector2(.06f, .17f), new Vector2(.12f, .48f),
            new Vector2(.23f, .46f), new Vector2(.20f, .11f), new Vector2(.31f, .32f),
            new Vector2(.40f, .27f), new Vector2(.32f, -.15f), new Vector2(.20f, -.40f),
            new Vector2(-.17f, -.40f)
        };
        static readonly Vector2[] FistOutline =
        {
            new Vector2(-.24f, -.38f), new Vector2(-.39f, -.13f), new Vector2(-.39f, .21f),
            new Vector2(-.30f, .35f), new Vector2(-.17f, .40f), new Vector2(-.04f, .38f),
            new Vector2(.03f, .45f), new Vector2(.16f, .43f), new Vector2(.22f, .37f),
            new Vector2(.34f, .37f), new Vector2(.45f, .23f), new Vector2(.46f, -.03f),
            new Vector2(.26f, -.38f), new Vector2(-.24f, -.38f)
        };

        static void Stroke(VertexHelper vh, Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 direction = (end - start).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x) * width * .5f;
            int vertex = vh.currentVertCount;
            vh.AddVert(start - normal, color, Vector2.zero);
            vh.AddVert(start + normal, color, Vector2.zero);
            vh.AddVert(end + normal, color, Vector2.zero);
            vh.AddVert(end - normal, color, Vector2.zero);
            vh.AddTriangle(vertex, vertex + 1, vertex + 2);
            vh.AddTriangle(vertex, vertex + 2, vertex + 3);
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
