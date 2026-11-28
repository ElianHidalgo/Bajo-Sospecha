using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
public sealed class JuicyDemoController : MonoBehaviour
{
    [Header("Goal")]
    [SerializeField, Min(1)] private int crystalsToCollect = 6;

    [Header("HUD")]
    [SerializeField] private Text counterLabel;
    [SerializeField] private Text statusLabel;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private RectTransform counterBadge;

    [Header("Feedback")]
    [SerializeField] private CameraShake cameraShake;
    [SerializeField] private ParticleSystem collectionBurst;

    private int crystalsCollected;
    private Vector3 counterBaseScale = Vector3.one;
    private Coroutine counterPunch;
    private bool completed;

    private void Awake()
    {
        if (counterBadge != null)
        {
            counterBaseScale = counterBadge.localScale;
        }

        if (completionPanel != null)
        {
            completionPanel.SetActive(false);
        }

        RefreshHud();
    }

    private void Update()
    {
        if (!completed || !RestartPressed())
        {
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void CollectCrystal(Vector3 position)
    {
        if (completed)
        {
            return;
        }

        crystalsCollected = Mathf.Min(crystalsCollected + 1, crystalsToCollect);

        if (collectionBurst != null)
        {
            collectionBurst.transform.position = position;
            collectionBurst.Emit(28);
        }

        cameraShake?.Shake();
        RefreshHud();
        PlayCounterPunch();

        if (crystalsCollected >= crystalsToCollect)
        {
            completed = true;
            if (statusLabel != null)
            {
                statusLabel.text = "¡Aula recargada! Presiona R para jugar otra vez.";
            }

            if (completionPanel != null)
            {
                completionPanel.SetActive(true);
            }

            if (collectionBurst != null)
            {
                collectionBurst.transform.position = position;
                collectionBurst.Emit(48);
            }

            cameraShake?.Shake(1.6f);
        }
    }

    private void RefreshHud()
    {
        if (counterLabel != null)
        {
            counterLabel.text = "CRISTALES  " + crystalsCollected.ToString("00") + " / " + crystalsToCollect.ToString("00");
        }

        if (statusLabel != null && !completed)
        {
            statusLabel.text = "Encuentra los cristales brillantes por toda el aula.";
        }
    }

    private void PlayCounterPunch()
    {
        if (counterBadge == null)
        {
            return;
        }

        if (counterPunch != null)
        {
            StopCoroutine(counterPunch);
        }

        counterPunch = StartCoroutine(PunchCounter());
    }

    private IEnumerator PunchCounter()
    {
        const float duration = 0.18f;
        float time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float pulse = Mathf.Sin(Mathf.Clamp01(time / duration) * Mathf.PI);
            counterBadge.localScale = counterBaseScale * (1f + pulse * 0.16f);
            yield return null;
        }

        counterBadge.localScale = counterBaseScale;
        counterPunch = null;
    }

    private static bool RestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }
}
