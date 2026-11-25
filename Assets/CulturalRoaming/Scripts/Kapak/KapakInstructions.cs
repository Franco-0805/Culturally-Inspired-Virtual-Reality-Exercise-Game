using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace CulturalRoaming
{
    public sealed class KapakInstructions : MonoBehaviour
    {
        public Camera playerCamera;
        public Renderer[] tables;
        public float activationDistance = 2f;
        public bool Acknowledged { get; private set; }
        public bool IsVisible => panel && panel.activeSelf;
        GameObject panel;
        void Start() { BuildPanel(); }
        void Update()
        {
            if (Acknowledged || !playerCamera || tables == null) return;
            bool near = false;
            foreach (var table in tables)
            {
                if (!table || !table.gameObject.activeInHierarchy) continue;
                var p = playerCamera.transform.position;
                p.y = table.bounds.center.y;
                if (Vector3.Distance(table.bounds.ClosestPoint(p), p) <= activationDistance) { near = true; break; }
            }
            if (near && !IsVisible) Show();
            else if (!near && IsVisible) panel.SetActive(false);
        }
        public void Show()
        {
            if (Acknowledged || !playerCamera) return;
            if (!panel) BuildPanel();
            var forward = Vector3.ProjectOnPlane(playerCamera.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) forward = Vector3.forward;
            panel.transform.position = playerCamera.transform.position + forward * 1.35f - Vector3.up * .08f;
            panel.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            panel.SetActive(true);
        }
        public void Dismiss() { Acknowledged = true; if (panel) panel.SetActive(false); }
        void OnDisable() { if (panel) panel.SetActive(false); }
        void OnDestroy() { if (panel) Destroy(panel); }
        void BuildPanel()
        {
            panel = new GameObject("Axe Throwing Instructions", typeof(RectTransform), typeof(Canvas), typeof(TrackedDeviceGraphicRaycaster));
            panel.transform.SetParent(transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(760, 530);
            rect.localScale = Vector3.one * .0015f;
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = playerCamera;
            canvas.sortingOrder = 310;
            Block(rect, "Panel", Vector2.zero, new Vector2(760,530), new Color(.025f,.055f,.075f,.98f));
            Block(rect, "Accent", new Vector2(0,255), new Vector2(760,10), new Color(.95f,.65f,.22f));
            Label(rect,"AXE THROWING",new Vector2(0,197),new Vector2(690,60),38,FontStyles.Bold);
            Label(rect,"Five scoring throws. Watch for pop-up targets and a flying star.",new Vector2(0,142),new Vector2(690,40),23);
            Label(rect,"1. Point at an axe and hold GRIP to pick it up.\n\n2. Use the curved line to preview your throw.\n\n3. Swing your arm and release GRIP to throw.\n\n4. Hit a target to knock it down.",new Vector2(0,-4),new Vector2(660,235),23);
            Label(rect,"Stay off the grass. Each hit earns 5 points.",new Vector2(0,-153),new Vector2(690,35),20);
            var button = Block(rect,"Start Throwing",new Vector2(0,-215),new Vector2(360,60),new Color(.12f,.48f,.54f));
            button.gameObject.AddComponent<Button>().onClick.AddListener(Dismiss);
            Label(button,"GOT IT - LET'S THROW",Vector2.zero,new Vector2(350,55),23,FontStyles.Bold);
            // XR selection is also supported as a fallback, independent of UI module routing.
            var collider = button.gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(360,60,15);
            button.gameObject.AddComponent<XRSimpleInteractable>().selectEntered.AddListener(_=>Dismiss());
            panel.SetActive(false);
        }
        static RectTransform Block(Transform parent,string name,Vector2 position,Vector2 size,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));
            var rect=go.GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchoredPosition=position;rect.sizeDelta=size;
            go.GetComponent<Image>().color=color;return rect;
        }
        static void Label(Transform parent,string text,Vector2 position,Vector2 size,float fontSize,FontStyles style=FontStyles.Normal)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));var rect=go.GetComponent<RectTransform>();
            rect.SetParent(parent,false);rect.anchoredPosition=position;rect.sizeDelta=size;
            var label=go.GetComponent<TextMeshProUGUI>();label.text=text;label.fontSize=fontSize;label.fontStyle=style;
            label.color=Color.white;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
        }
    }
}
