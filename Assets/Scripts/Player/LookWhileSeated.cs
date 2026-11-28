using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Smoothly orbits the existing third-person camera while the player is seated.
/// Q looks left and R looks right; releasing either key returns to the front.
/// </summary>
public sealed class LookWhileSeated : MonoBehaviour
{
    [SerializeField] private SeatInteraction seatInteraction;
    [SerializeField] private StudentCameraFollow cameraFollow;
    [SerializeField] private float lookAngle = 30f;
    [SerializeField] private float lookSmoothSpeed = 8f;

    private float currentYaw;

    private void Awake()
    {
        if (seatInteraction == null) seatInteraction = GetComponent<SeatInteraction>();
        if (cameraFollow == null && Camera.main != null) cameraFollow = Camera.main.GetComponent<StudentCameraFollow>();
    }

    private void Update()
    {
        float targetYaw = 0f;

        if (seatInteraction != null && seatInteraction.IsSitting)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.qKey.isPressed) targetYaw = -lookAngle;
                else if (keyboard.rKey.isPressed) targetYaw = lookAngle;
            }
#else
            if (Input.GetKey(KeyCode.Q)) targetYaw = -lookAngle;
            else if (Input.GetKey(KeyCode.R)) targetYaw = lookAngle;
#endif
        }

        currentYaw = Mathf.MoveTowards(currentYaw, targetYaw, lookSmoothSpeed * lookAngle * Time.deltaTime);
        if (cameraFollow != null) cameraFollow.SetLookYaw(currentYaw);
    }

    private void OnDisable()
    {
        if (cameraFollow != null) cameraFollow.SetLookYaw(0f);
    }
}
