using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Simple proximity-based seat interaction for the player's desk.
/// It intentionally keeps the existing movement component and only disables it while seated.
/// </summary>
public sealed class SeatInteraction : MonoBehaviour
{
    [Header("Seat Points")]
    [SerializeField] private Transform sitPoint;
    [SerializeField] private Transform standPoint;
    [SerializeField] private float interactionDistance = 2f;

    [Header("Player References")]
    [SerializeField] private Transform player;
    [SerializeField] private StudentMovement playerMovement;
    [SerializeField] private CharacterController playerController;
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private StudentCameraFollow playerCamera;

    private static readonly int IsSittingHash = Animator.StringToHash("IsSitting");
    private bool hasSittingParameter;

    public bool IsSitting { get; private set; }

    public bool IsPlayerInRange
    {
        get
        {
            if (player == null || sitPoint == null) return false;
            if (IsSitting) return true;
            return Vector3.Distance(player.position, sitPoint.position) <= interactionDistance;
        }
    }

    private void Awake()
    {
        if (player == null)
        {
            GameObject student = GameObject.Find("Student");
            if (student != null) player = student.transform;
        }

        if (player != null)
        {
            if (playerMovement == null) playerMovement = player.GetComponent<StudentMovement>();
            if (playerController == null) playerController = player.GetComponent<CharacterController>();
            if (playerAnimator == null) playerAnimator = player.GetComponentInChildren<Animator>();
        }

        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main.GetComponent<StudentCameraFollow>();
        }

        if (playerCamera == null)
        {
            playerCamera = FindFirstObjectByType<StudentCameraFollow>();
        }

        hasSittingParameter = HasAnimatorParameter("IsSitting");
    }

    private void Update()
    {
        if (!WasInteractPressed()) return;

        if (IsSitting)
        {
            StandUp();
        }
        else if (IsPlayerInRange)
        {
            SitDown();
        }
    }

    public void SitDown()
    {
        if (IsSitting || player == null || sitPoint == null) return;

        MovePlayerTo(sitPoint);
        IsSitting = true;
        if (playerMovement != null) playerMovement.SetMovementEnabled(false);
        if (playerCamera != null) playerCamera.SetSeated(true);
        SetSittingAnimatorState(true);
    }

    public void StandUp()
    {
        if (!IsSitting || player == null || standPoint == null) return;

        MovePlayerTo(standPoint);
        IsSitting = false;
        SetSittingAnimatorState(false);
        if (playerCamera != null) playerCamera.SetSeated(false);
        if (playerMovement != null) playerMovement.SetMovementEnabled(true);
    }

    private void MovePlayerTo(Transform destination)
    {
        if (playerController != null) playerController.enabled = false;
        player.SetPositionAndRotation(destination.position, destination.rotation);
        if (playerController != null) playerController.enabled = true;
    }

    private void SetSittingAnimatorState(bool sitting)
    {
        if (playerAnimator != null && hasSittingParameter)
        {
            playerAnimator.SetBool(IsSittingHash, sitting);
        }
    }

    private bool HasAnimatorParameter(string parameterName)
    {
        if (playerAnimator == null) return false;

        foreach (AnimatorControllerParameter parameter in playerAnimator.parameters)
        {
            if (parameter.name == parameterName) return true;
        }

        return false;
    }

    private static bool WasInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }
}
