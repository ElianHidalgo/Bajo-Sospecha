using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerLandingSquash : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float squashDuration = 0.22f;
    [SerializeField, Range(0.05f, 0.4f)] private float squashAmount = 0.18f;

    private CharacterController characterController;
    private Transform animatedRoot;
    private Vector3 baseScale;
    private float squashTimeRemaining;
    private bool wasGrounded;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        Animator animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            animatedRoot = animator.transform;
            baseScale = animatedRoot.localScale;
        }

        wasGrounded = characterController.isGrounded;
    }

    private void Update()
    {
        if (animatedRoot == null)
        {
            return;
        }

        bool isGrounded = characterController.isGrounded;
        if (!wasGrounded && isGrounded)
        {
            squashTimeRemaining = squashDuration;
        }

        wasGrounded = isGrounded;

        if (squashTimeRemaining > 0f)
        {
            squashTimeRemaining -= Time.deltaTime;
            float progress = 1f - Mathf.Clamp01(squashTimeRemaining / squashDuration);
            float pulse = Mathf.Sin(progress * Mathf.PI) * squashAmount;
            animatedRoot.localScale = new Vector3(
                baseScale.x * (1f + pulse * 0.45f),
                baseScale.y * (1f - pulse),
                baseScale.z * (1f + pulse * 0.45f));
        }
        else
        {
            animatedRoot.localScale = baseScale;
        }
    }

    private void OnDisable()
    {
        if (animatedRoot != null)
        {
            animatedRoot.localScale = baseScale;
        }
    }
}
