using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState { Playing, StageClear, Lost }
    public GameState State { get; private set; } = GameState.Playing;

    public int stage = 1;
    public int totalPellets;
    public int collectedPellets;

    public float powerModeDuration = 8f;
    float powerModeTimer;
    public bool PowerModeActive => powerModeTimer > 0f;

    // 0 at the start of a stage, 1 once every pellet is collected — ghosts use this to ramp up.
    public float PelletProgress => totalPellets > 0 ? Mathf.Clamp01((float)collectedPellets / totalPellets) : 0f;

    public float stageClearDelay = 2.5f;
    float stageClearTimer;

    // Matches LevelBuilder.pelletCountByStage.Length - stage 5 is the last explicitly designed
    // difficulty step (stage 6+ just repeats stage 5's numbers forever). Clearing it is "clearing
    // the game," so that's where the ending plays instead of looping into another stage.
    public int finalStage = 5;
    public string endingSceneName = "Ending";
    public string mainMenuSceneName = "MainMenu";

    // Restarting after death used to always reopen at LevelBuilder.startingStage (stage 1 for every
    // scene except the Stage2-5 test scenes) because SceneManager.LoadScene() wipes every instance
    // field, including `stage` itself, before LevelBuilder.Awake() runs again. A static survives that
    // reload (it's only cleared by stopping Play or a domain reload) - set right before the reload
    // below, then consumed once by LevelBuilder.Awake() and reset to -1 so it doesn't leak into an
    // unrelated later Play/Restart.
    public static int pendingRestartStage = -1;

    public System.Action OnPowerModeStart;
    public System.Action OnPowerModeEnd;
    public System.Action OnStageAdvance;

    [Header("Audio (one-shots; looping ambience lives on AudioCrossfader)")]
    public AudioSource sfxSource;
    public AudioClip stageClearClip;
    public AudioClip playerDeathClip;
    public AudioClip restartClip;
    // Same clip as MainMenuUI's Play button ("UI Button Input.wav"), not restartClip - the "Return To
    // MainMenu" button reads as a forward/confirm action rather than a restart/back one.
    public AudioClip mainMenuButtonClip;
    // Loops for as long as power mode is active - started/stopped alongside the timer right below,
    // not via the OnPowerModeStart/End events (this class already owns that timer directly).
    public AudioSource auraSource;
    public AudioClip powerAuraClip;

    // How long "being chased" lingers after a ghost last saw the player, for AmbienceController's
    // crossfade - matches the spirit of Ghost.chaseMemoryDuration but kept separate since audio
    // should settle a beat sooner than a ghost gives up pathing.
    public float chaseAmbienceMemory = 1.5f;
    float lastPlayerSeenTime = -999f;
    public bool PlayerBeingChased => Time.time - lastPlayerSeenTime <= chaseAmbienceMemory;
    public void ReportPlayerSeen() { lastPlayerSeenTime = Time.time; }

    // Egocentric radar (see DrawMinimap): player is a fixed dot at dead center, never moving or
    // rotating - the world of nearby score pellets slides/spins underneath it instead. Only pellets
    // within minimapRadius world units are ever plotted, so it never reveals more of the maze's shape
    // than a small local look-around's worth (see PROJECT_NOTES.md / feedback_minimap_hud_hide_info
    // memory - deliberate, not a placeholder value).
    [Header("Minimap (top-left, circular radar)")]
    public int minimapSize = 150;
    public float minimapRadius = 14f;
    // Pellet positions are re-queried on this interval rather than every frame - there can be well
    // over a hundred of them, and their exact positions never move (only disappear when eaten), so
    // there's nothing to gain from checking every single frame.
    public float minimapRefreshInterval = 0.4f;
    float minimapRefreshTimer;
    Transform minimapPlayer;
    FirstPersonController minimapPlayerController;
    readonly List<Vector3> minimapPellets = new List<Vector3>();
    Texture2D minimapCircleTexture;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // Without this, Unity throttles Time almost to a stop whenever the game window loses OS
        // focus (e.g. alt-tabbing to take a screenshot) - ghosts/player look "frozen" until you
        // click back into the window, even though nothing is actually broken.
        Application.runInBackground = true;
    }

    void Update()
    {
        minimapRefreshTimer -= Time.deltaTime;
        if (minimapRefreshTimer <= 0f)
        {
            minimapRefreshTimer = minimapRefreshInterval;
            RefreshMinimapCache();
        }

        if (State == GameState.Playing && powerModeTimer > 0f)
        {
            powerModeTimer -= Time.deltaTime;
            if (powerModeTimer <= 0f)
            {
                powerModeTimer = 0f;
                EndPowerModeAudio();
            }
        }

        if (State == GameState.StageClear)
        {
            stageClearTimer -= Time.deltaTime;
            if (stageClearTimer <= 0f)
            {
                // Clearing the final stage used to jump straight to the Ending scene from inside
                // CollectPellet() - which cut the stage-clear sound (and the "CLEAR!" text) off
                // instantly. Routing it through the same delayed StageClear state as every other
                // stage gives both a moment to actually be seen/heard before the scene unloads.
                if (stage >= finalStage)
                {
                    SceneManager.LoadScene(endingSceneName);
                    return;
                }
                stage++;
                collectedPellets = 0;
                State = GameState.Playing;
                OnStageAdvance?.Invoke();
            }
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        if (State == GameState.Lost && kb.rKey.wasPressedThisFrame)
        {
            // sfxSource.PlayOneShot() here used to be silent: SceneManager.LoadScene() right below
            // is synchronous, so it unloads (and destroys) sfxSource's GameObject before the clip
            // ever gets a chance to actually be heard. PlayClipAcrossSceneReload spawns a throwaway,
            // DontDestroyOnLoad'd AudioSource instead, which survives the reload and self-destructs
            // once the clip finishes.
            if (restartClip != null) PlayClipAcrossSceneReload(restartClip);
            // Restart the stage the player actually died on, not stage 1 - see pendingRestartStage.
            pendingRestartStage = stage;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        if (kb.escapeKey.wasPressedThisFrame)
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }
    }

    // Re-collects every still-alive score pellet's world position for the minimap. Deliberately
    // ONLY score pellets - showing the maze layout, power/stamina pellets, or enemies here would
    // give away far more than a glance at a corner of the HUD should (see PROJECT_NOTES.md: the
    // minimap exists to help find the last few stray pellets, not to trivialize the maze or spoil
    // where anything else is).
    void RefreshMinimapCache()
    {
        if (minimapPlayer == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                minimapPlayer = p.transform;
                minimapPlayerController = p.GetComponent<FirstPersonController>();
            }
        }

        minimapPellets.Clear();
        foreach (Pellet p in FindObjectsOfType<Pellet>()) minimapPellets.Add(p.transform.position);
    }

    // Soft-edged circle, baked once and reused for the whole session - purely a backdrop panel, not
    // maze data, so it never needs re-baking on stage change.
    void BuildMinimapCircleTexture()
    {
        const int res = 128;
        minimapCircleTexture = new Texture2D(res, res, TextureFormat.RGBA32, false);
        minimapCircleTexture.filterMode = FilterMode.Bilinear;
        Vector2 center = new Vector2(res * 0.5f, res * 0.5f);
        float r = res * 0.5f;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float edgeFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(r - 6f, r, d));
                float alpha = d <= r ? 0.55f * edgeFade : 0f;
                minimapCircleTexture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
            }
        }
        minimapCircleTexture.Apply();
    }

    // Egocentric radar, not a top-down map: the player's dot never moves from dead center and never
    // rotates, and every pellet within minimapRadius is plotted relative to the player then rotated
    // by -yaw so "ahead" is always "up" on screen - the world spins/slides under the fixed player dot
    // as you turn or move, exactly like the reference video. Only pellets within minimapRadius are
    // even considered, so (together with never revealing wall layout) you can never see more of the
    // maze's shape than a small look-around's worth at a time.
    void DrawMinimap()
    {
        if (minimapPlayer == null) return;
        if (minimapCircleTexture == null) BuildMinimapCircleTexture();

        Rect mapRect = new Rect(20, 20, minimapSize, minimapSize);
        Vector2 center = new Vector2(mapRect.x + mapRect.width * 0.5f, mapRect.y + mapRect.height * 0.5f);
        float pixelsPerUnit = (mapRect.width * 0.5f) / minimapRadius;

        GUI.color = Color.white;
        GUI.DrawTexture(mapRect, minimapCircleTexture);

        float yawDeg = minimapPlayerController != null ? minimapPlayerController.LookYaw : minimapPlayer.eulerAngles.y;
        float yawRad = yawDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(yawRad);
        float sin = Mathf.Sin(yawRad);

        GUI.color = new Color(1f, 1f, 1f, 0.9f);
        foreach (Vector3 pos in minimapPellets)
        {
            Vector3 delta = pos - minimapPlayer.position;
            float dx = delta.x, dz = delta.z;
            if (dx * dx + dz * dz > minimapRadius * minimapRadius) continue;

            // World delta -> player-local space (localX = right, localZ = forward), i.e. the inverse
            // of the player's own yaw rotation, then forward maps to "up" on screen (-Y).
            float localX = dx * cos - dz * sin;
            float localZ = dx * sin + dz * cos;
            Vector2 p = center + new Vector2(localX, -localZ) * pixelsPerUnit;
            GUI.DrawTexture(new Rect(p.x - 1.5f, p.y - 1.5f, 3f, 3f), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;

        // Player marker: always exactly at center, never rotated - it's the one fixed point everything
        // else moves around.
        GUI.color = Color.red;
        GUI.DrawTexture(new Rect(center.x - 4f, center.y - 4f, 8f, 8f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // Stops the power-mode aura loop and tells every ghost to swap its flee sound/visual back to
    // normal - the only two places power mode can end (natural timeout above, and the last-pellet
    // early cutoff in CollectPellet() below) both need this, since simply letting powerModeTimer
    // hit 0 without it leaves the aura and every ghost's coward-run loop playing forever.
    void EndPowerModeAudio()
    {
        if (auraSource != null) auraSource.Stop();
        OnPowerModeEnd?.Invoke();
    }

    // Plays a one-shot clip on a temporary AudioSource that outlives the current scene, for the rare
    // case (restart) where the clip is fired in the same breath as a synchronous scene reload that
    // would otherwise destroy it mid-playback.
    static void PlayClipAcrossSceneReload(AudioClip clip)
    {
        GameObject go = new GameObject("RestartSfx (auto-destroys)");
        DontDestroyOnLoad(go);
        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.Play();
        Destroy(go, clip.length);
    }

    public void CollectPellet()
    {
        if (State != GameState.Playing) return;
        collectedPellets++;
        if (totalPellets > 0 && collectedPellets >= totalPellets)
        {
            State = GameState.StageClear;
            stageClearTimer = stageClearDelay;
            // Collecting the last pellet while a power pellet is still counting down used to just
            // zero the timer directly here, silently skipping the aura-stop/OnPowerModeEnd cleanup
            // that only lived in Update()'s natural-expiry branch above - the aura loop and every
            // ghost's coward-run sound (and scared model) would then keep going forever since nothing
            // ever told them power mode was over.
            if (powerModeTimer > 0f)
            {
                powerModeTimer = 0f;
                EndPowerModeAudio();
            }
            if (sfxSource != null && stageClearClip != null) sfxSource.PlayOneShot(stageClearClip);
        }
    }

    public void ActivatePowerMode()
    {
        if (State != GameState.Playing) return;
        powerModeTimer = powerModeDuration;
        if (auraSource != null && powerAuraClip != null)
        {
            auraSource.clip = powerAuraClip;
            auraSource.loop = true;
            auraSource.Play();
        }
        OnPowerModeStart?.Invoke();
    }

    public void PlayerCaughtByGhost()
    {
        if (State != GameState.Playing || PowerModeActive) return;
        State = GameState.Lost;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (sfxSource != null && playerDeathClip != null) sfxSource.PlayOneShot(playerDeathClip);
    }

    void OnGUI()
    {
        DrawMinimap();

        GUIStyle right = new GUIStyle(GUI.skin.label);
        right.fontSize = 22;
        right.alignment = TextAnchor.UpperRight;
        right.normal.textColor = Color.white;

        int remaining = Mathf.Max(0, totalPellets - collectedPellets);
        GUI.Label(new Rect(Screen.width - 320, 20, 300, 30), "Remaining: " + remaining, right);

        GUIStyle stageStyle = new GUIStyle(right);
        stageStyle.fontSize = 16;
        GUI.Label(new Rect(Screen.width - 320, 50, 300, 24), "Stage " + stage, stageStyle);

        if (PowerModeActive)
        {
            GUIStyle pStyle = new GUIStyle(right);
            pStyle.normal.textColor = Color.cyan;
            GUI.Label(new Rect(Screen.width - 320, 74, 300, 24), "POWER MODE " + powerModeTimer.ToString("F1") + "s", pStyle);
        }

        if (State == GameState.StageClear)
        {
            string sub = stage >= finalStage ? "엔딩 준비 중..." : "다음 스테이지 준비 중...";
            DrawCenterMessage("STAGE " + stage + " CLEAR!", Color.yellow, sub);
        }
        else if (State == GameState.Lost)
        {
            DrawCenterMessage("YOU DIED", Color.red, "Press R to Restart");
            DrawBackToMainMenuButton();
        }
    }

    // Matches MainMenu.unity's HowToPlayButton look (dark navy panel + thin cyan glow border + bold
    // cyan-white text) as closely as plain IMGUI can - that button uses real uGUI Image/Outline
    // components, which have no IMGUI equivalent, so the border is approximated with a slightly
    // larger cyan rect drawn behind the navy one instead of a true 4-directional outline.
    static readonly Color MainMenuButtonBg = new Color(0.08f, 0.10f, 0.16f, 0.85f);
    static readonly Color MainMenuButtonBorder = new Color(0.4f, 0.9f, 1f, 0.9f);
    static readonly Color MainMenuButtonText = new Color(0.75f, 0.9f, 0.97f);
    Texture2D mainMenuButtonBgTexture;

    void DrawBackToMainMenuButton()
    {
        const float w = 320f, h = 62f;
        Rect r = new Rect(Screen.width / 2f - w * 0.5f, Screen.height / 2f + 70f, w, h);

        if (mainMenuButtonBgTexture == null)
        {
            mainMenuButtonBgTexture = new Texture2D(1, 1);
            mainMenuButtonBgTexture.SetPixel(0, 0, MainMenuButtonBg);
            mainMenuButtonBgTexture.Apply();
        }

        GUI.color = MainMenuButtonBorder;
        GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle style = new GUIStyle(GUI.skin.button);
        style.fontSize = 24;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.background = mainMenuButtonBgTexture;
        style.hover.background = mainMenuButtonBgTexture;
        style.active.background = mainMenuButtonBgTexture;
        style.normal.textColor = MainMenuButtonText;
        style.hover.textColor = MainMenuButtonText;
        style.active.textColor = MainMenuButtonText;

        if (GUI.Button(r, "Return To MainMenu", style))
        {
            // mainMenuButtonClip (same asset as MainMenuUI's Play button), not restartClip - and the
            // same reload-survives-the-clip trick as R-restart, since this button triggers the exact
            // same synchronous-LoadScene-cuts-audio situation.
            if (mainMenuButtonClip != null) PlayClipAcrossSceneReload(mainMenuButtonClip);
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    void DrawCenterMessage(string title, Color color, string sub)
    {
        GUIStyle bigStyle = new GUIStyle(GUI.skin.label);
        bigStyle.fontSize = 48;
        bigStyle.alignment = TextAnchor.MiddleCenter;
        bigStyle.normal.textColor = color;
        GUI.Label(new Rect(Screen.width / 2f - 300, Screen.height / 2f - 80, 600, 100), title, bigStyle);

        GUIStyle subStyle = new GUIStyle(bigStyle);
        subStyle.fontSize = 24;
        subStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(Screen.width / 2f - 300, Screen.height / 2f + 20, 600, 40), sub, subStyle);
    }
}
