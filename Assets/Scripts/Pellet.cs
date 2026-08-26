using UnityEngine;

public class Pellet : MonoBehaviour
{
    public float rotateSpeed = 90f;
    public float bobSpeed = 2f;
    public float bobHeight = 0.15f;
    // Assigned by LevelBuilder.SpawnPickups right after AddComponent - these are built procedurally
    // (no prefab to bake a clip reference onto), so the clip has to be pushed in from the one place
    // that already knows about it.
    public AudioClip eatClip;

    Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        float y = startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(transform.position.x, y, transform.position.z);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (GameManager.Instance != null) GameManager.Instance.CollectPellet();
        if (eatClip != null) AudioSource.PlayClipAtPoint(eatClip, transform.position);
        Destroy(gameObject);
    }
}
