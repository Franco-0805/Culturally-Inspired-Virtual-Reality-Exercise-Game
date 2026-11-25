using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>Connects XR select or an Editor Game view click to next/previous page movement.</summary>
public sealed class QuranPageTurnButton : MonoBehaviour
{
    [SerializeField] QuranPageTurner controller;
    [SerializeField] bool previous;
    XRSimpleInteractable interactable;

    public void Configure(QuranPageTurner pageTurner, bool turnBack)
    {
        controller = pageTurner;
        previous = turnBack;
    }

    void Awake()
    {
        // The project's controller rays ignore triggers. Keep the page surface raycastable
        // even when loading a scene saved with an older trigger-based interaction zone.
        var pageCollider = GetComponent<BoxCollider>();
        if (pageCollider != null) pageCollider.isTrigger = false;
        interactable = GetComponent<XRSimpleInteractable>();
        if (interactable != null)
        {
            interactable.selectEntered.AddListener(OnSelected);
            interactable.activated.AddListener(OnActivated);
        }
    }

    void OnDestroy()
    {
        if (interactable != null)
        {
            interactable.selectEntered.RemoveListener(OnSelected);
            interactable.activated.RemoveListener(OnActivated);
        }
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        Flip();
    }

    void OnActivated(ActivateEventArgs args) { Flip(); }

    void OnMouseDown()
    {
        Flip();
    }

    void Flip()
    {
        if (controller == null) return;
        if (previous) controller.TurnPrevious(); else controller.TurnNext();
    }
}
