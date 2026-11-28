using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Simple third-person movement for the student prototype.
/// Values are exposed in the Inspector so they can be changed easily in class.
/// </summary>
public sealed class StudentMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -9.81f;

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform cameraTransform;

    private CharacterController characterController;
    private float verticalVelocity;
    private bool isGrounded;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

    /// <summary>
    /// Enables or disables player-controlled movement without removing the CharacterController.
    /// Seat interactions use this small hook so the existing movement system remains authoritative.
    /// </summary>
    public void SetMovementEnabled(bool movementEnabled)
    {
        enabled = movementEnabled;

        if (!movementEnabled && animator != null)
        {
            animator.SetFloat(SpeedHash, 0f);
        }
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (characterController == null)
        {
            return;
        }

        isGrounded = characterController.isGrounded;

        if (isGrounded && verticalVelocity < 0f)
        {
            // A small downward force keeps the controller firmly attached to slopes and the floor.
            verticalVelocity = -2f;
        }

        Vector2 input = ReadMovementInput();
        Vector3 moveDirection = GetCameraRelativeDirection(input);
        float inputAmount = Mathf.Clamp01(moveDirection.magnitude);
        bool isRunning = IsRunPressed() && inputAmount > 0.01f;
        float movementSpeed = isRunning ? runSpeed : walkSpeed;

        if (inputAmount > 0.01f)
        {
            Vector3 desiredDirection = moveDirection.normalized;
            Quaternion desiredRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                desiredRotation,
                rotationSpeed * Time.deltaTime);

            characterController.Move(desiredDirection * movementSpeed * inputAmount * Time.deltaTime);
        }

        if (IsJumpPressedThisFrame() && isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            animator?.SetTrigger(JumpHash);
        }

        verticalVelocity += gravity * Time.deltaTime;
        characterController.Move(Vector3.up * verticalVelocity * Time.deltaTime);

        UpdateAnimator(inputAmount, isRunning);
    }

    private Vector2 ReadMovementInput()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return Vector2.zero;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.aKey.isPressed) horizontal -= 1f;
        if (keyboard.dKey.isPressed) horizontal += 1f;
        if (keyboard.sKey.isPressed) vertical -= 1f;
        if (keyboard.wKey.isPressed) vertical += 1f;

        return Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
#else
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
    }

    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        if (cameraTransform == null)
        {
            return new Vector3(input.x, 0f, input.y);
        }

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
    }

    private bool IsRunPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
#else
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
    }

    private bool IsJumpPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    private void UpdateAnimator(float inputAmount, bool isRunning)
    {
        if (animator == null)
        {
            return;
        }

        float animationSpeed = inputAmount * (isRunning ? 1f : 0.5f);
        animator.SetFloat(SpeedHash, animationSpeed, 0.1f, Time.deltaTime);
        animator.SetBool(IsGroundedHash, isGrounded);
    }
}
