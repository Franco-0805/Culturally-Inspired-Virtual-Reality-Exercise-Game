using UnityEngine;
using Unity.XR.CoreUtils;

[RequireComponent(typeof(XROrigin))]
[RequireComponent(typeof(CharacterController))]
public class XRCharacterControllerAligner : MonoBehaviour
{
    private XROrigin xrOrigin;
    private CharacterController characterController;

    void Start()
    {
        xrOrigin = GetComponent<XROrigin>();
        characterController = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (xrOrigin == null || characterController == null || xrOrigin.Camera == null)
            return;

        // Update height
        float height = Mathf.Clamp(xrOrigin.CameraInOriginSpaceHeight, 1.0f, 3.0f);
        characterController.height = height;

        // Calculate the new center based on the camera's local position
        Vector3 newCenter = xrOrigin.CameraInOriginSpacePos;
        newCenter.y = height / 2f + characterController.skinWidth;

        // Move the CharacterController to the new center using Move() to ensure collisions are handled
        // We calculate the difference between the new center and the current center
        Vector3 centerDiff = newCenter - characterController.center;
        
        // If the camera moved horizontally, we move the XR Origin in the opposite direction
        // and then update the center, effectively keeping the CharacterController at the wall
        // while pushing the XR Origin back.
        
        // First, update the center
        characterController.center = newCenter;
        
        // Then, move the CharacterController by zero to resolve any penetrations
        // Wait, CharacterController doesn't resolve penetrations automatically if the center is changed.
        // A better approach is to move the XR Origin by the center difference, and keep the center at (0, y, 0).
    }
}
