using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    /// <summary>Cultural context on hover, using each axe's existing grab interactable.</summary>
    public sealed class KapakCultureInfo : MonoBehaviour
    {
        const string Introduction = "<color=#E5BE76><b>KAPAK — THE AXE</b></color>\n\n" +
            "<b>A TOOL IN EVERYDAY LIFE</b>\nKapak is the Malay word for axe. A sharp metal blade on a wooden handle is used to fell trees and split wood, including firewood. It connects with the practical work of village life.\n\n" +
            "<b>IN THE MALAY LANGUAGE</b>\nThe proverb 'habis kapak berganti beliung' describes someone who works very diligently, changing tools to keep working.\n\n" +
            "The target-throwing challenge here is a game adaptation of the tool, not a claim that axe throwing is a traditional Malay sport.";
        CulturalRoamingModule module;
        KapakAxe[] axes;
        KapakChallenge challenge;
        KapakAxe current;
        Transform panel;
        TMP_Text label;
        float hideAt;

        public void Initialize(CulturalRoamingModule owner)
        {
            module = owner;
            challenge = owner.malayArea.GetComponentInChildren<KapakChallenge>(true);
            axes = owner.malayArea.GetComponentsInChildren<KapakAxe>(true);
            foreach (var axe in axes)
            {
                axe.hoverEntered.AddListener(OnHover);
                axe.hoverExited.AddListener(OnExit);
                axe.selectEntered.AddListener(OnGrab);
            }
            var root = new GameObject("Kapak cultural information", typeof(RectTransform), typeof(Canvas));
            panel = root.transform; panel.SetParent(transform, false);
            panel.localScale = Vector3.one * .0016f;
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(760, 470);
            var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(panel, false);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(760, 470);
            card.GetComponent<Image>().color = new Color(.035f, .12f, .13f, .97f);
            card.GetComponent<Image>().raycastTarget = false;
            var text = new GameObject("Kapak introduction", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(panel, false);
            label = text.GetComponent<TextMeshProUGUI>();
            label.rectTransform.sizeDelta = new Vector2(700, 420);
            label.fontSize = 24;
            label.color = new Color(1, .94f, .79f);
            label.alignment = TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            label.text = Introduction;
            root.SetActive(false);
        }
        void OnHover(HoverEnterEventArgs args)
        {
            var axe = args.interactableObject as KapakAxe;
            if (!(args.interactorObject is XRRayInteractor) || !axe || axe.isSelected || axe.InFlight ||
                !module.InMalay || module.IsTravelling || (challenge && challenge.ScoringThrows > 0) || Vector3.Distance(module.origin.Camera.transform.position, axe.transform.position) > 8f) return;
            current = axe; hideAt = float.PositiveInfinity;
            panel.gameObject.SetActive(true);
        }
        void OnExit(HoverExitEventArgs args)
        {
            if (args.interactableObject as KapakAxe == current && current && !current.isHovered)
                hideAt = Time.unscaledTime + 1.5f;
        }
        void OnGrab(SelectEnterEventArgs args)
        {
            // Clear immediately when the player starts the throwing interaction.
            current = null;
            panel.gameObject.SetActive(false);
        }
        void LateUpdate()
        {
            if (!panel) return;
            if (!module.InMalay || module.IsTravelling || (challenge && challenge.ScoringThrows > 0) || !current || !current.isActiveAndEnabled || current.isSelected ||
                current.InFlight || Time.unscaledTime >= hideAt || Vector3.Distance(module.origin.Camera.transform.position, current.transform.position) > 8f)
            { panel.gameObject.SetActive(false); return; }
            if (!panel.gameObject.activeSelf) return;
            var eye = module.origin.Camera.transform;
            var direction = current.transform.position - eye.position; direction.y = 0;
            panel.position = eye.position + direction.normalized * Mathf.Clamp(direction.magnitude, 1.5f, 2.3f) + Vector3.up * .08f;
            panel.rotation = Quaternion.LookRotation(panel.position - eye.position, Vector3.up);
        }
        void OnDisable() { if (panel) panel.gameObject.SetActive(false); }
        void OnDestroy()
        {
            if (axes == null) return;
            foreach (var axe in axes)
            {
                if (!axe) continue;
                axe.hoverEntered.RemoveListener(OnHover);
                axe.hoverExited.RemoveListener(OnExit);
                axe.selectEntered.RemoveListener(OnGrab);
            }
        }
    }
}
