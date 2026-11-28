using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class CollectibleCrystal : MonoBehaviour
{
    [SerializeField] private JuicyDemoController demoController;
    [SerializeField] private Transform display;
    [SerializeField, Min(0f)] private float bobHeight = 0.18f;
    [SerializeField, Min(0f)] private float bobSpeed = 2.4f;
    [SerializeField, Min(0f)] private float rotationSpeed = 55f;

    private Vector3 baseLocalPosition;
    private float phaseOffset;
    private bool collected;

    private void Awake()
    {
        if (display == null)
        {
            display = transform;
        }

        baseLocalPosition = display.localPosition;
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        if (collected || display == null)
        {
            return;
        }

        float time = Time.time * bobSpeed + phaseOffset;
        display.localPosition = baseLocalPosition + Vector3.up * (Mathf.Sin(time) * bobHeight);
        display.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.Self);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || other.GetComponentInParent<StudentMovement>() == null)
        {
            return;
        }

        collected = true;
        if (demoController != null)
        {
            demoController.CollectCrystal(transform.position);
        }

        Collider trigger = GetComponent<Collider>();
        if (trigger != null)
        {
            trigger.enabled = false;
        }

        foreach (Renderer crystalRenderer in GetComponentsInChildren<Renderer>())
        {
            crystalRenderer.enabled = false;
        }

        Destroy(gameObject, 0.08f);
    }
}
