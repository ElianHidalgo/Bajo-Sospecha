using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimal contextual prompt for the classroom milestone.
/// </summary>
public sealed class PrototypeHUD : MonoBehaviour
{
    [SerializeField] private SeatInteraction seatInteraction;
    [SerializeField] private ExamInteraction examInteraction;
    [SerializeField] private Text promptText;

    private string lastPrompt;

    private void Update()
    {
        string prompt = string.Empty;

        if (seatInteraction != null && seatInteraction.IsSitting)
        {
            prompt = "E - Levantarse\nQ / R - Mirar a los lados";
            if (examInteraction != null && examInteraction.CanStartExam)
            {
                prompt += "\nF - Iniciar examen";
            }
        }
        else if (seatInteraction != null && seatInteraction.IsPlayerInRange)
        {
            prompt = "E - Sentarse";
        }

        if (prompt == lastPrompt || promptText == null) return;

        lastPrompt = prompt;
        promptText.text = prompt;
        promptText.gameObject.SetActive(!string.IsNullOrEmpty(prompt));
    }

}
