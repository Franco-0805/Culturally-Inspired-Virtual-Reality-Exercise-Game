using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class PaddleGrabPose : MonoBehaviour
{
    [Header("Attach Pose")]
    [Tooltip("Local position of the controller grip point on the paddle.")]
    public Vector3 localGripPosition = Vector3.zero;

    [Tooltip("Local rotation of the controller grip point on the paddle. Adjust this if the paddle is not horizontal in hand.")]
    public Vector3 localGripEuler = new Vector3(0f, 0f, 90f);

    [Header("Grab Settings")]
    public bool disableThrowOnRelease = true;
    public bool forceKinematicMovement = true;
    public bool manuallyFollowHandWhileGrabbed = true;
    public float controllerForwardClearance = 0.12f;

    [Header("Collision Shape")]
    public bool configureTightColliders = true;
    public bool ignoreBoatCollisions = true;
    public Rigidbody boatRigidbody;

    private const string AttachName = "PaddleGripAttach";

    private XRGrabInteractable grabInteractable;
    private Rigidbody paddleRigidbody;
    private Transform attachTransform;
    private IXRSelectInteractor grabbingInteractor;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        paddleRigidbody = GetComponent<Rigidbody>();

        attachTransform = FindOrCreateAttachTransform();
        ApplyAttachPose();
        ConfigureGrab();
        ConfigureCollisionShape();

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

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            attachTransform = transform.Find(AttachName);
            if (attachTransform != null)
            {
                ApplyAttachPose();
            }
        }
    }

    private Transform FindOrCreateAttachTransform()
    {
        Transform existing = transform.Find(AttachName);
        if (existing != null)
        {
            return existing;
        }

        GameObject attachObject = new GameObject(AttachName);
        Transform created = attachObject.transform;
        created.SetParent(transform, false);
        return created;
    }

    private void ApplyAttachPose()
    {
        if (attachTransform == null)
        {
            return;
        }

        attachTransform.localPosition = localGripPosition;
        attachTransform.localRotation = Quaternion.Euler(localGripEuler);
    }

    private void ConfigureGrab()
    {
        grabInteractable.attachTransform = attachTransform;
        grabInteractable.useDynamicAttach = false;
        grabInteractable.matchAttachPosition = true;
        grabInteractable.matchAttachRotation = true;
        grabInteractable.snapToColliderVolume = false;
        grabInteractable.selectMode = InteractableSelectMode.Single;
        grabInteractable.trackPosition = true;
        grabInteractable.trackRotation = true;

        if (forceKinematicMovement)
        {
            grabInteractable.movementType = XRBaseInteractable.MovementType.Kinematic;
            paddleRigidbody.isKinematic = true;
            paddleRigidbody.useGravity = false;
        }

        if (disableThrowOnRelease)
        {
            grabInteractable.throwOnDetach = false;
        }
    }

    private void ConfigureCollisionShape()
    {
        if (!configureTightColliders)
        {
            return;
        }

        DisableRootCapsuleColliders();
        Collider shaftCollider = ConfigureShaftCollider();
        Collider bladeCollider = ConfigureBladeSolidCollider();

        grabInteractable.colliders.Clear();
        if (shaftCollider != null)
        {
            grabInteractable.colliders.Add(shaftCollider);
        }
        if (bladeCollider != null)
        {
            grabInteractable.colliders.Add(bladeCollider);
        }

        if (ignoreBoatCollisions)
        {
            IgnoreBoatCollisions(shaftCollider, bladeCollider);
        }
    }

    private void DisableRootCapsuleColliders()
    {
        CapsuleCollider[] rootCapsules = GetComponents<CapsuleCollider>();
        for (int i = 0; i < rootCapsules.Length; i++)
        {
            if (rootCapsules[i] != null)
            {
                rootCapsules[i].enabled = false;
            }
        }
    }

    private Collider ConfigureShaftCollider()
    {
        CapsuleCollider[] capsules = GetComponentsInChildren<CapsuleCollider>(true);
        for (int i = 0; i < capsules.Length; i++)
        {
            CapsuleCollider capsule = capsules[i];
            if (capsule == null || capsule.transform == transform)
            {
                continue;
            }

            capsule.enabled = true;
            capsule.isTrigger = false;
            capsule.direction = 1;
            capsule.center = Vector3.zero;
            capsule.radius = 0.5f;
            capsule.height = 2f;
            return capsule;
        }

        return null;
    }

    private Collider ConfigureBladeSolidCollider()
    {
        Transform blade = transform.Find("PaddleBlade");
        if (blade == null)
        {
            return null;
        }

        BoxCollider[] bladeBoxes = blade.GetComponents<BoxCollider>();
        BoxCollider solidBox = null;

        for (int i = 0; i < bladeBoxes.Length; i++)
        {
            BoxCollider box = bladeBoxes[i];
            if (box != null && !box.isTrigger)
            {
                solidBox = box;
                break;
            }
        }

        if (solidBox == null)
        {
            solidBox = blade.gameObject.AddComponent<BoxCollider>();
        }

        solidBox.enabled = true;
        solidBox.isTrigger = false;
        solidBox.center = Vector3.zero;
        solidBox.size = Vector3.one;
        return solidBox;
    }

    private void IgnoreBoatCollisions(Collider shaftCollider, Collider bladeCollider)
    {
        if (boatRigidbody == null)
        {
            PaddlePropulsion propulsion = GetComponentInChildren<PaddlePropulsion>(true);
            if (propulsion != null)
            {
                boatRigidbody = propulsion.boatRigidbody;
            }
        }

        if (boatRigidbody == null)
        {
            GameObject boat = GameObject.Find("Boat_1");
            if (boat != null)
            {
                boatRigidbody = boat.GetComponent<Rigidbody>();
            }
        }

        if (boatRigidbody == null)
        {
            return;
        }

        Collider[] boatColliders = boatRigidbody.GetComponentsInChildren<Collider>(true);
        Collider[] paddleColliders = new Collider[] { shaftCollider, bladeCollider };

        for (int i = 0; i < paddleColliders.Length; i++)
        {
            Collider paddleCollider = paddleColliders[i];
            if (paddleCollider == null)
            {
                continue;
            }

            for (int j = 0; j < boatColliders.Length; j++)
            {
                Collider boatCollider = boatColliders[j];
                if (boatCollider != null)
                {
                    Physics.IgnoreCollision(paddleCollider, boatCollider, true);
                }
            }
        }
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        grabbingInteractor = args.interactorObject;
        FollowInteractor();
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        if (grabbingInteractor == args.interactorObject)
        {
            grabbingInteractor = null;
        }
    }

    private void LateUpdate()
    {
        if (!manuallyFollowHandWhileGrabbed || grabbingInteractor == null)
        {
            return;
        }

        FollowInteractor();
    }

    private void FollowInteractor()
    {
        if (grabbingInteractor == null || attachTransform == null)
        {
            return;
        }

        Transform handAttach = grabbingInteractor.GetAttachTransform(grabInteractable);
        if (handAttach == null)
        {
            return;
        }

        Quaternion targetRotation = handAttach.rotation * Quaternion.Inverse(attachTransform.localRotation);
        Vector3 targetPosition = handAttach.position - (targetRotation * attachTransform.localPosition);
        targetPosition += handAttach.forward * controllerForwardClearance;

        transform.SetPositionAndRotation(targetPosition, targetRotation);

        if (paddleRigidbody != null)
        {
            paddleRigidbody.position = targetPosition;
            paddleRigidbody.rotation = targetRotation;
        }
    }
}
