using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class CameraShake : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float duration = 0.18f;
    [SerializeField, Min(0f)] private float amplitude = 0.12f;

    private Vector3 baseLocalPosition;
    private float timeRemaining;
    private float currentAmplitude;

    private void Awake()
    {
        baseLocalPosition = transform.localPosition;
    }

    public void Shake(float multiplier = 1f)
    {
        if (multiplier <= 0f)
        {
            return;
        }

        timeRemaining = Mathf.Max(timeRemaining, duration);
        currentAmplitude = Mathf.Max(currentAmplitude, amplitude * multiplier);
    }

    private void LateUpdate()
    {
        if (timeRemaining <= 0f)
        {
            transform.localPosition = baseLocalPosition;
            currentAmplitude = 0f;
            return;
        }

        timeRemaining -= Time.unscaledDeltaTime;
        float fade = Mathf.Clamp01(timeRemaining / Mathf.Max(duration, 0.01f));
        Vector2 offset = Random.insideUnitCircle * currentAmplitude * fade;
        transform.localPosition = baseLocalPosition + new Vector3(offset.x, offset.y, 0f);
    }

    private void OnDisable()
    {
        transform.localPosition = baseLocalPosition;
        timeRemaining = 0f;
        currentAmplitude = 0f;
    }
}
