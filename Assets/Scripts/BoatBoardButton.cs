using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// </summary>
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(XRSimpleInteractable))]
public class BoatBoardButton : MonoBehaviour
{
    [Header("引用")]
    [Tooltip("Boat_1 上的 BoatDriving 组件")]
    public BoatDriving boatDriving;

    [Header("颜色反馈")]
    public Color normalColor = new Color(0.04f, 0.08f, 0.22f, 0.92f);
    public Color hoverColor  = new Color(0.08f, 0.80f, 0.30f, 1.00f);

    private XRSimpleInteractable _interactable;
    private Renderer _renderer;
    private MaterialPropertyBlock _mpb;
    private bool _activated;

    private void Awake()
    {
        _interactable = GetComponent<XRSimpleInteractable>();
        _renderer     = GetComponent<Renderer>();
        _mpb          = new MaterialPropertyBlock();

        _interactable.hoverEntered.AddListener(_ => SetColor(hoverColor));
        _interactable.hoverExited.AddListener(_ => SetColor(normalColor));
        _interactable.selectEntered.AddListener(_ => Activate());
    }

    private void OnDestroy()
    {
        if (_interactable == null) return;
        _interactable.hoverEntered.RemoveAllListeners();
        _interactable.hoverExited.RemoveAllListeners();
        _interactable.selectEntered.RemoveAllListeners();
    }

    private void Start() => SetColor(normalColor);

    private void Activate()
    {
        if (_activated) return;
        _activated = true;
        SetColor(hoverColor);
        boatDriving?.Board();
    }

    private void SetColor(Color c)
    {
        if (_renderer == null) return;
        _mpb.SetColor("_BaseColor", c);
        _mpb.SetColor("_Color",     c);
        _renderer.SetPropertyBlock(_mpb);
    }
}
