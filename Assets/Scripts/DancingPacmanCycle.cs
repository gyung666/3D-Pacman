using UnityEngine;

// Cycles through a fixed sequence of dance models forever - each entry is its own model with its
// own baked-in Animator (VARCO exports one Animator Controller per dance clip, not one controller
// with multiple states), so "switch dance" here just means disable the current model and enable
// the next one. Advances the instant the current dance's clip finishes one full loop, not on a
// fixed timer, so the switch always lands on a clean loop boundary no matter how long each clip is.
public class DancingPacmanCycle : MonoBehaviour
{
    public GameObject[] danceModels;

    int currentIndex;
    Animator currentAnimator;
    // Animator.normalizedTime keeps climbing past 1.0 every extra loop rather than wrapping back
    // to 0 - comparing its floor against the value captured at activation (always 0, since a
    // freshly enabled Animator starts its state at time 0) is what actually detects "one full
    // loop has now elapsed" without misfiring in the first frame after switching.
    int startLoopCount;

    void OnEnable()
    {
        // Whichever comes first, wires up correctly: OnEnable() fires the instant
        // AddComponent() runs (before EndingSceneSetup has assigned danceModels yet), so this is
        // a no-op then and EndingSceneSetup.SpawnDancer() calls Init() explicitly right after
        // assigning the array. If danceModels is ever assigned before this component is enabled
        // instead, OnEnable() alone is enough.
        Init();
    }

    public void Init()
    {
        if (danceModels == null || danceModels.Length == 0) return;
        currentIndex = 0;
        ActivateCurrent();
    }

    void ActivateCurrent()
    {
        for (int i = 0; i < danceModels.Length; i++)
            if (danceModels[i] != null)
                danceModels[i].SetActive(i == currentIndex);

        currentAnimator = danceModels[currentIndex] != null
            ? danceModels[currentIndex].GetComponentInChildren<Animator>()
            : null;
        startLoopCount = currentAnimator != null
            ? Mathf.FloorToInt(currentAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime)
            : 0;
    }

    void Update()
    {
        if (danceModels == null || danceModels.Length == 0 || currentAnimator == null) return;

        float normalizedTime = currentAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        if (Mathf.FloorToInt(normalizedTime) > startLoopCount)
        {
            currentIndex = (currentIndex + 1) % danceModels.Length;
            ActivateCurrent();
        }
    }
}
