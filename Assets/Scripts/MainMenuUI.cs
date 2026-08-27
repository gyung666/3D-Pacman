using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Wires the three buttons on the main menu Canvas. Deliberately tiny - just scene loading and
// panel toggling - so it doesn't need to know anything about gameplay.
public class MainMenuUI : MonoBehaviour
{
    public GameObject mainPanel;
    public GameObject howToPlayPanel;
    public string gameplaySceneName = "Stage";

    [Header("Audio")]
    public AudioSource sfxSource;
    public AudioClip inputClip; // Play, How To Play
    public AudioClip backClip;  // Back

    public void OnPlayClicked()
    {
        // PlayOneShot() here used to be silent: SceneManager.LoadScene() right below is synchronous,
        // so it unloads (and destroys) sfxSource's GameObject before the clip ever gets a chance to
        // actually be heard. PlayClipAcrossSceneReload spawns a throwaway, DontDestroyOnLoad'd
        // AudioSource instead, which survives the reload and self-destructs once the clip finishes
        // (same fix as GameManager's Restart sound - see PROJECT_NOTES.md).
        if (inputClip != null) PlayClipAcrossSceneReload(inputClip);
        SceneManager.LoadScene(gameplaySceneName);
    }

    static void PlayClipAcrossSceneReload(AudioClip clip)
    {
        GameObject go = new GameObject("MenuSfx (auto-destroys)");
        DontDestroyOnLoad(go);
        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.Play();
        Destroy(go, clip.length);
    }

    void Start()
    {
        if (howToPlayPanel != null) StartCoroutine(PrewarmHowToPlayLayout());
    }

    // howToPlayPanel's VerticalLayoutGroup/ContentSizeFitter render broken (title cut off, button
    // missing) the very first time the panel is ever enabled in a session, no matter how long that
    // first activation stays up - it's a one-time init quirk tied to actually being processed by
    // Unity's layout/render pass at least once (a same-frame SetActive(true) immediately followed
    // by SetActive(false), with no frame in between, was measured to NOT fix it - the panel needs
    // to survive to an actual rendered frame first). Once it's happened once, every later
    // activation renders correctly instantly. So we pay for that one broken frame here, at menu
    // load, hidden via CanvasGroup so the player never sees it (or the panel at all, before
    // they've clicked How To Play).
    IEnumerator PrewarmHowToPlayLayout()
    {
        CanvasGroup group = howToPlayPanel.GetComponent<CanvasGroup>();
        if (group != null) group.alpha = 0f;
        howToPlayPanel.SetActive(true);
        yield return null;
        howToPlayPanel.SetActive(false);
        if (group != null) group.alpha = 1f;
    }

    public void OnHowToPlayClicked()
    {
        if (sfxSource != null && inputClip != null) sfxSource.PlayOneShot(inputClip);
        if (mainPanel != null) mainPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
    }

    public void OnBackClicked()
    {
        if (sfxSource != null && backClip != null) sfxSource.PlayOneShot(backClip);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(true);
    }
}
