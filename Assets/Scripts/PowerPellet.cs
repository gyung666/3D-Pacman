using UnityEngine;

public class PowerPellet : MonoBehaviour
{
    public float rotateSpeed = 60f;
    public float pulseSpeed = 4f;
    public AudioClip eatClip;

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
        if (GameManager.Instance != null) GameManager.Instance.ActivatePowerMode();
        if (eatClip != null) AudioSource.PlayClipAtPoint(eatClip, transform.position);
        Destroy(gameObject);
    }
}
