using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Starts the prototype exam from the player's paper with F while seated.
/// </summary>
public sealed class ExamInteraction : MonoBehaviour
{
    [SerializeField] private SeatInteraction seatInteraction;
    [SerializeField] private ExamTimer examTimer;
    [SerializeField] private Transform player;
    [SerializeField] private float interactionDistance = 2f;

    public bool CanStartExam
    {
        get
        {
            if (seatInteraction == null || examTimer == null || player == null) return false;
            return seatInteraction.IsSitting
                && !examTimer.IsExamActive
                && !examTimer.HasExamFinished
                && Vector3.Distance(player.position, transform.position) <= interactionDistance;
        }
    }

    private void Awake()
    {
        if (player == null)
        {
            GameObject student = GameObject.Find("Student");
            if (student != null) player = student.transform;
        }
    }

    private void Update()
    {
        if (CanStartExam && WasStartPressed()) examTimer.StartExam();
    }

    private static bool WasStartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F);
#endif
    }
}
