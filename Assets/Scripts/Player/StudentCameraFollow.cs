using UnityEngine;

/// <summary>
/// Small configurable third-person camera. No extra package is required.
/// Adjust Target, Offset and Look Height from the Inspector.
/// </summary>
public sealed class StudentCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.8f, -5.5f);
    [SerializeField] private Vector3 firstPersonSeatedOffset = new Vector3(0f, 0.05f, -0.04f);
    [SerializeField] private float positionSmoothTime = 0.12f;
    [SerializeField] private float lookHeight = 1.1f;
    [SerializeField] private float seatedLookDownAngle = 10f;
    [SerializeField] private float lookYaw;
    private bool isSeated;

    private Vector3 positionVelocity;

    /// <summary>
    /// Adds a small horizontal orbit around the student. It is used only for the seated look prototype.
    /// </summary>
    public void SetLookYaw(float yaw)
    {
        lookYaw = Mathf.Clamp(yaw, -45f, 45f);
    }

    public void SetSeated(bool seated)
    {
        isSeated = seated;
        if (!seated) lookYaw = 0f;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 baseOffset = isSeated ? firstPersonSeatedOffset : offset;
        Vector3 rotatedOffset = Quaternion.Euler(0f, lookYaw, 0f) * baseOffset;
        Vector3 desiredPosition = target.position + rotatedOffset;
        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref positionVelocity,
            positionSmoothTime);

        if (isSeated)
        {
            Vector3 viewDirection = Quaternion.Euler(seatedLookDownAngle, lookYaw, 0f) * target.forward;
            transform.rotation = Quaternion.LookRotation(viewDirection, Vector3.up);
        }
        else
        {
            transform.LookAt(target.position + Vector3.up * lookHeight);
        }
    }
}
