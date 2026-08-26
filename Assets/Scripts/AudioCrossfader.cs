using UnityEngine;

// Crossfades between the stage's two looping ambience tracks based on whether any ghost currently
// sees the player (GameManager.PlayerBeingChased). Both AudioSources loop and play continuously
// from Awake - only their volume moves - so the swap is a smooth fade instead of a Play()/Stop()
// restart, which would pop and always resume the chase track from its beginning.
public class AudioCrossfader : MonoBehaviour
{
    public AudioSource defaultAmbience;
    public AudioSource chaseAmbience;
    public float fadeSpeed = 1.5f; // volume/second

    void Update()
    {
        if (GameManager.Instance == null) return;
        bool chased = GameManager.Instance.PlayerBeingChased;

        if (defaultAmbience != null)
        {
            float target = chased ? 0f : 1f;
            defaultAmbience.volume = Mathf.MoveTowards(defaultAmbience.volume, target, fadeSpeed * Time.deltaTime);
        }
        if (chaseAmbience != null)
        {
            float target = chased ? 1f : 0f;
            chaseAmbience.volume = Mathf.MoveTowards(chaseAmbience.volume, target, fadeSpeed * Time.deltaTime);
        }
    }
}
