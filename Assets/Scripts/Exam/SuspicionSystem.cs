using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Small suspicion value for the prototype. P adds ten points for testing;
/// future systems can call AddSuspicion directly.
/// </summary>
public sealed class SuspicionSystem : MonoBehaviour
{
    [Header("Value")]
    [SerializeField] private float maxSuspicion = 100f;
    [SerializeField] private float testIncrease = 10f;

    [Header("UI")]
    [SerializeField] private Image suspicionFill;
    [SerializeField] private Text suspicionText;
    [SerializeField] private Text discoveredMessage;
    [SerializeField] private float discoveredMessageDuration = 2.5f;

    private float currentSuspicion;
    private float messageTimer;

    public float CurrentSuspicion => currentSuspicion;

    private void Awake()
    {
        if (discoveredMessage != null) discoveredMessage.gameObject.SetActive(false);
        RefreshUI();
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
#else
        if (Input.GetKeyDown(KeyCode.P))
#endif
        {
            AddSuspicion(testIncrease);
        }

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f && discoveredMessage != null)
            {
                discoveredMessage.gameObject.SetActive(false);
            }
        }
    }

    public void AddSuspicion(float amount)
    {
        currentSuspicion = Mathf.Clamp(currentSuspicion + Mathf.Max(0f, amount), 0f, maxSuspicion);
        RefreshUI();

        if (currentSuspicion >= maxSuspicion)
        {
            ShowDiscoveredMessage();
        }
    }

    public void ReduceSuspicion(float amount)
    {
        currentSuspicion = Mathf.Clamp(currentSuspicion - Mathf.Max(0f, amount), 0f, maxSuspicion);
        RefreshUI();
    }

    private void RefreshUI()
    {
        float normalized = maxSuspicion <= 0f ? 0f : currentSuspicion / maxSuspicion;
        if (suspicionFill != null) suspicionFill.fillAmount = normalized;
        if (suspicionText != null) suspicionText.text = $"Sospecha: {Mathf.RoundToInt(currentSuspicion)}%";
    }

    private void ShowDiscoveredMessage()
    {
        if (discoveredMessage == null) return;

        discoveredMessage.text = "Has sido descubierto";
        discoveredMessage.gameObject.SetActive(true);
        messageTimer = discoveredMessageDuration;
    }
}
