using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class VRTwoHandedPaddle : MonoBehaviour
{
    [Header("Attach Point")]
    public Transform attachPoint;
    public float positionSmoothSpeed = 18f;
    public float rotationSmoothSpeed = 14f;

    private XRGrabInteractable grabInteractable;
    private readonly List<IXRSelectInteractor> activeInteractors = new List<IXRSelectInteractor>();

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();

        if (attachPoint == null)
        {
            var attachGo = new GameObject("AttachPoint");
            attachGo.transform.SetParent(transform, false);
            attachPoint = attachGo.transform;
        }

        grabInteractable.attachTransform = attachPoint;
        grabInteractable.selectMode = InteractableSelectMode.Multiple;
        grabInteractable.movementType = XRBaseInteractable.MovementType.Kinematic;

        grabInteractable.selectEntered.AddListener(OnSelectEntered);
        grabInteractable.selectExited.AddListener(OnSelectExited);
    }

    private void OnDestroy()
    {
        if (grabInteractable == null)
        {
            return;
        }

        grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
        grabInteractable.selectExited.RemoveListener(OnSelectExited);
    }

    private void Update()
    {
        if (activeInteractors.Count == 0)
        {
            return;
        }

        UpdateAttachPoint(activeInteractors.Count == 1);
    }

    private void UpdateAttachPoint(bool singleHanded)
    {
        Vector3 targetPosition = Vector3.zero;
        for (int i = 0; i < activeInteractors.Count; i++)
        {
            targetPosition += activeInteractors[i].GetAttachTransform(grabInteractable).position;
        }

        targetPosition /= activeInteractors.Count;
        attachPoint.position = Vector3.Lerp(
            attachPoint.position,
            targetPosition,
            Time.deltaTime * positionSmoothSpeed);

        if (singleHanded)
        {
            return;
        }

        Vector3 handA = activeInteractors[0].GetAttachTransform(grabInteractable).position;
        Vector3 handB = activeInteractors[1].GetAttachTransform(grabInteractable).position;
        Vector3 shaftDirection = handB - handA;

        if (shaftDirection.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(shaftDirection.normalized, Vector3.up);
        attachPoint.rotation = Quaternion.Slerp(
            attachPoint.rotation,
            targetRotation,
            Time.deltaTime * rotationSmoothSpeed);
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (!activeInteractors.Contains(args.interactorObject))
        {
            activeInteractors.Add(args.interactorObject);
        }
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        activeInteractors.Remove(args.interactorObject);
    }
}
