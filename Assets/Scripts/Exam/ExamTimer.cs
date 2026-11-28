using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Basic configurable exam countdown. The test mode is exposed in the Inspector for classroom demos.
/// </summary>
public sealed class ExamTimer : MonoBehaviour
{
    [Header("Duration")]
    [SerializeField] private float examDurationMinutes = 40f;
    [SerializeField] private bool useTestTime;
    [SerializeField] private float testDurationSeconds = 60f;

    [Header("UI")]
    [SerializeField] private Text timerText;
    [SerializeField] private GameObject examPanel;
    [SerializeField] private Text statusText;

    private float remainingSeconds;
    private int lastDisplayedSecond = -1;

    public bool IsExamActive { get; private set; }
    public bool HasExamFinished { get; private set; }
    public float RemainingSeconds => remainingSeconds;

    private void Awake()
    {
        remainingSeconds = GetConfiguredDurationSeconds();
        if (examPanel != null) examPanel.SetActive(false);
        UpdateTimerText(true);
    }

    private void Update()
    {
        if (!IsExamActive) return;

        remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
        UpdateTimerText(false);

        if (remainingSeconds <= 0f)
        {
            IsExamActive = false;
            HasExamFinished = true;
            if (statusText != null) statusText.text = "Tiempo terminado";
        }
    }

    public void StartExam()
    {
        if (IsExamActive) return;

        remainingSeconds = GetConfiguredDurationSeconds();
        lastDisplayedSecond = -1;
        IsExamActive = true;
        HasExamFinished = false;

        // The prototype uses the first-person desk view instead of a modal exam window.
        if (examPanel != null) examPanel.SetActive(false);
        if (statusText != null) statusText.text = "El examen ha comenzado";
        UpdateTimerText(true);
    }

    private float GetConfiguredDurationSeconds()
    {
        return useTestTime
            ? Mathf.Max(1f, testDurationSeconds)
            : Mathf.Max(1f, examDurationMinutes * 60f);
    }

    private void UpdateTimerText(bool force)
    {
        if (timerText == null) return;

        int seconds = Mathf.CeilToInt(remainingSeconds);
        if (!force && seconds == lastDisplayedSecond) return;

        lastDisplayedSecond = seconds;
        TimeSpan time = TimeSpan.FromSeconds(seconds);
        timerText.text = $"Tiempo: {time.Minutes:00}:{time.Seconds:00}";
    }
}
