using UnityEngine;

public class StaminaPellet : MonoBehaviour
{
    public float rotateSpeed = 80f;
    public float pulseSpeed = 5f;

    Vector3 baseScale;

    void Start()
    {
        baseScale = transform.localScale;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        float s = 1f + Mathf.Sin(Time.time * pulseSpeed) * 0.15f;
        transform.localScale = baseScale * s;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        FirstPersonController fpc = other.GetComponent<FirstPersonController>();
        if (fpc != null) fpc.RefillStamina();
        Destroy(gameObject);
    }
}
