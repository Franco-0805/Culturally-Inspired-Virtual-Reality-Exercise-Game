using UnityEngine;

public class VRRightHandPaddle : MonoBehaviour
{
    [Header("Hand Reference")]
    public Transform rightHand;

    [Header("Grip Offset")]
    public Vector3 localPositionOffset = new Vector3(0f, -0.05f, 0.25f);
    public Vector3 localEulerOffset = new Vector3(90f, 0f, 0f);

    private void Reset()
    {
        rightHand = transform.parent;
    }

    private void LateUpdate()
    {
        if (rightHand == null)
        {
            return;
        }

        transform.position = rightHand.TransformPoint(localPositionOffset);
        transform.rotation = rightHand.rotation * Quaternion.Euler(localEulerOffset);
    }
}
