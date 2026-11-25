using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    /// <summary>One shared reading card for the village chickens; pointing is enough.</summary>
    public sealed class ChickenCultureInteraction : MonoBehaviour
    {
        static readonly string[] Roles = {
            "KAMPUNG LIFE\nIn Malay villages, ayam kampung (village chickens) provide meat and eggs. Small-scale chicken keeping can also support household income.",
            "MALAY COOKING\nChicken is used in Malay dishes such as ayam percik, grilled chicken with a spiced coconut sauce. Recipes differ between regions and households.",
            "FOOD AND LIVELIHOODS\nChickens provide meat and eggs, while selling birds or eggs can contribute to rural household income. Poultry keeping is shared across Malaysia's communities.",
            "A SHARED HERITAGE\nAyam means chicken in Malay; kampung means village. Village chickens connect everyday food with rural life. They are not exclusive to Malay culture."
        };
        const string Origin = "ORIGINS\nDomestic chickens descend mainly from red junglefowl native to Southeast Asia. Domestication and later movement by people spread them widely; they did not originate specifically with the Malay community.";
        CulturalRoamingModule module;
        Transform panel;
        TMP_Text label;
        ChickenCultureTarget current;
        float leaveAt;

        public void Initialize(CulturalRoamingModule owner)
        {
            module = owner;
            var root = new GameObject("Chicken cultural information", typeof(RectTransform), typeof(Canvas));
            panel = root.transform;
            panel.SetParent(transform, false);
            panel.localScale = Vector3.one * .0016f;
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(760, 430);
            var background = new GameObject("Card", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(panel, false);
            background.GetComponent<RectTransform>().sizeDelta = new Vector2(760, 430);
            var image = background.GetComponent<Image>();
            image.color = new Color(.035f, .12f, .13f, .97f);
            image.raycastTarget = false;
            var text = new GameObject("Chicken history", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(panel, false);
            label = text.GetComponent<TextMeshProUGUI>();
            label.rectTransform.sizeDelta = new Vector2(700, 380);
            label.fontSize = 26;
            label.color = new Color(1, .94f, .79f);
            label.alignment = TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            root.SetActive(false);

            int index = 0;
            foreach (var animal in owner.malayArea.GetComponentsInChildren<CoastalAnimalMotion>(true)
                         .Where(a => !a.flying && a.name.StartsWith("Village Chicken")) .OrderBy(a => a.name))
            {
                if (animal.GetComponent<ChickenCultureTarget>()) continue;
                var renderers = animal.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) continue;
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                Vector3 min = Vector3.one * float.PositiveInfinity, max = Vector3.one * float.NegativeInfinity;
                for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) for (int z = 0; z < 2; z++)
                {
                    var point = animal.transform.InverseTransformPoint(new Vector3(x == 0 ? bounds.min.x : bounds.max.x,
                        y == 0 ? bounds.min.y : bounds.max.y, z == 0 ? bounds.min.z : bounds.max.z));
                    min = Vector3.Min(min, point); max = Vector3.Max(max, point);
                }
                var box = animal.gameObject.AddComponent<BoxCollider>();
                box.center = (min + max) * .5f;
                box.size = max - min;
                var interactable = animal.gameObject.AddComponent<XRSimpleInteractable>();
                interactable.colliders.Clear(); interactable.colliders.Add(box);
                animal.gameObject.AddComponent<ChickenCultureTarget>().Initialize(this, interactable, index++ % Roles.Length);
            }
        }

        internal void PointAt(ChickenCultureTarget target, int role)
        {
            if (!module || !module.InMalay || module.IsTravelling) return;
            if (Vector3.Distance(module.origin.Camera.transform.position, target.transform.position) > 8f) return;
            current = target;
            leaveAt = float.PositiveInfinity;
            label.text = "<color=#E5BE76><b>AYAM KAMPUNG</b></color>\n" + Roles[role] + "\n\n" + Origin;
            panel.gameObject.SetActive(true);
        }
        internal void StopPointing(ChickenCultureTarget target)
        {
            if (current == target) leaveAt = Time.unscaledTime + 1.5f;
        }
        void LateUpdate()
        {
            if (!panel) return;
            if (!module.InMalay || module.IsTravelling || !current || !current.gameObject.activeInHierarchy ||
                Time.unscaledTime >= leaveAt || Vector3.Distance(module.origin.Camera.transform.position, current.transform.position) > 8f)
            { panel.gameObject.SetActive(false); return; }
            if (!panel.gameObject.activeSelf) return;
            var eye = module.origin.Camera.transform;
            var direction = current.transform.position - eye.position;
            direction.y = 0;
            panel.position = eye.position + direction.normalized * Mathf.Clamp(direction.magnitude, 1.5f, 2.3f) + Vector3.up * .08f;
            panel.rotation = Quaternion.LookRotation(panel.position - eye.position, Vector3.up);
        }
        void OnDisable() { if (panel) panel.gameObject.SetActive(false); }
    }

    public sealed class ChickenCultureTarget : MonoBehaviour
    {
        ChickenCultureInteraction owner;
        XRSimpleInteractable interactable;
        int role;
        public void Initialize(ChickenCultureInteraction host, XRSimpleInteractable target, int topic)
        {
            owner = host; interactable = target; role = topic;
            target.hoverEntered.AddListener(OnHover);
            target.hoverExited.AddListener(OnExit);
        }
        void OnHover(HoverEnterEventArgs args)
        { if (args.interactorObject is XRRayInteractor) owner.PointAt(this, role); }
        void OnExit(HoverExitEventArgs args)
        { if (!interactable.isHovered) owner.StopPointing(this); }
        void OnDisable() { if (owner) owner.StopPointing(this); }
        void OnDestroy()
        {
            if (!interactable) return;
            interactable.hoverEntered.RemoveListener(OnHover);
            interactable.hoverExited.RemoveListener(OnExit);
        }
    }
}
