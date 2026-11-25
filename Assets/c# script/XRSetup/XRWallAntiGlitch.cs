using UnityEngine;
using Unity.XR.CoreUtils;

[RequireComponent(typeof(XROrigin))]
[RequireComponent(typeof(CharacterController))]
public class XRWallAntiGlitch : MonoBehaviour
{
    private XROrigin xrOrigin;
    private CharacterController characterController;
    private Vector3 lastCameraLocalPos;

    void Start()
    {
        xrOrigin = GetComponent<XROrigin>();
        characterController = GetComponent<CharacterController>();
        if (xrOrigin.Camera != null)
        {
            lastCameraLocalPos = xrOrigin.CameraInOriginSpacePos;
        }
    }

    void LateUpdate()
    {
        if (xrOrigin == null || characterController == null || xrOrigin.Camera == null)
            return;

        Vector3 currentCameraLocalPos = xrOrigin.CameraInOriginSpacePos;
        
        // Calculate how much the camera moved locally (physical walking)
        Vector3 localMovement = currentCameraLocalPos - lastCameraLocalPos;
        localMovement.y = 0; // Ignore vertical movement for wall collision

        if (localMovement.magnitude > 0.001f)
        {
            // Convert local movement to world space
            Vector3 worldMovement = xrOrigin.transform.TransformDirection(localMovement);

            // Check if this movement would hit a wall
            // We do a SphereCast from the current CharacterController center
            Vector3 rayStart = transform.position + characterController.center;
            RaycastHit hit;
            
            // We use a slightly smaller radius to avoid getting stuck on parallel walls
            float castRadius = characterController.radius * 0.9f;
            
            if (Physics.SphereCast(rayStart, castRadius, worldMovement.normalized, out hit, worldMovement.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                // We hit a wall! The user physically walked into a wall.
                // To prevent the camera from going through the wall, we move the XR Origin back by the amount they walked into the wall.
                
                // Calculate how much they penetrated the wall
                float penetration = worldMovement.magnitude - hit.distance;
                
                if (penetration > 0)
                {
                    // Move the XR Origin back
                    xrOrigin.transform.position -= worldMovement.normalized * penetration;
                }
            }
            
            // Update the CharacterController's center to match the new camera position
            // so the CharacterController follows the player's physical movement
            Vector3 newCenter = currentCameraLocalPos;
            newCenter.y = characterController.center.y; // Keep the height managed by CharacterControllerDriver
            characterController.center = newCenter;
        }

        lastCameraLocalPos = xrOrigin.CameraInOriginSpacePos;
    }
}
