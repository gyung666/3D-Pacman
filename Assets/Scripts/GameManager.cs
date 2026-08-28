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
    // "Stage Clear.wav" was originally one 8s file with the "cleared!" chime up front, a ~4s gap,
    // then a "next stage ready" chime at the end - meant to span the whole stageClearDelay, but
    // playing it as a single PlayOneShot means the second chime always lands ~6.3s after clearing
    // regardless of how long the transition actually takes, not in sync with the next stage
    // actually spawning. Split into two clips (see Assets/Audio/Stage Clear Start.wav / Stage Clear
    // Next.wav) so each half can be fired at the moment it actually corresponds to.
    public AudioClip stageClearNextClip;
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
                if (sfxSource != null && stageClearNextClip != null) sfxSource.PlayOneShot(stageClearNextClip);
                OnStageAdvance?.Invoke();
            }
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        if (State == GameState.Lost && kb.rKey.wasPressedThisFrame)
        {
            RestartCurrentStage();
            return;
        }

        // Settings only opens mid-run - the Lost screen already has its own Restart/Main Menu
        // buttons, and StageClear is a brief non-interactive transition.
        // Tab, not Esc - Esc exits browser fullscreen in the WebGL build, which made the settings
        // panel unreachable/annoying to open there (see PROJECT_NOTES.md).
        if (kb.tabKey.wasPressedThisFrame && State == GameState.Playing)
        {
            SetSettingsOpen(!settingsOpen);
        }
    }

    // Shared by the R-key shortcut (Lost screen) and the Settings panel's "Restart Stage" button
    // (mid-run) - both need to reload with pendingRestartStage set to the stage actually being
    // played/died on, not LevelBuilder's default startingStage (see pendingRestartStage's comment).
    void RestartCurrentStage()
    {
        // sfxSource.PlayOneShot() here would be silent: SceneManager.LoadScene() right below is
        // synchronous, so it unloads (and destroys) sfxSource's GameObject before the clip ever
        // gets a chance to actually be heard. PlayClipAcrossSceneReload spawns a throwaway,
        // DontDestroyOnLoad'd AudioSource instead, which survives the reload and self-destructs
        // once the clip finishes.
        if (restartClip != null) PlayClipAcrossSceneReload(restartClip);
        pendingRestartStage = stage;
        Time.timeScale = 1f; // in case this fires from the paused Settings panel
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Opening pauses the sim (Time.timeScale = 0, so ghosts/player/timers all freeze - Update()
    // itself keeps running every rendered frame regardless, which is what lets this menu and its
    // slider keep responding while paused) and frees the cursor so the panel is clickable; closing
    // reverses both. Cursor.lockState is also exposed as its own button inside the panel (see
    // DrawSettingsPanel) so sensitivity can be tuned while actually locked, without leaving the menu.
    public bool settingsOpen;
    void SetSettingsOpen(bool open)
    {
        settingsOpen = open;
        Time.timeScale = open ? 0f : 1f;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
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

    // How far inside the ring's own edge an off-range pellet's ping dot sits, so it reads as "on
    // the rim" without being clipped by the ring texture's own soft edge-fade (see
    // BuildMinimapCircleTexture's edgeFade).
    public float minimapEdgePingInset = 6f;

    // Egocentric radar, not a top-down map: the player's dot never moves from dead center and never
    // rotates, and every pellet within minimapRadius is plotted relative to the player then rotated
    // by -yaw so "ahead" is always "up" on screen - the world spins/slides under the fixed player dot
    // as you turn or move, exactly like the reference video. Pellets beyond minimapRadius don't get
    // skipped outright any more - they're pinned to the ring's rim in their true direction (just like
    // an off-screen radar ping), so "which way are the last few pellets" is always answerable without
    // ever revealing exactly how far away they are or what's between here and there.
    void DrawMinimap()
    {
        if (minimapPlayer == null) return;
        if (minimapCircleTexture == null) BuildMinimapCircleTexture();

        float s = UiScale;
        Rect mapRect = new Rect(20f * s, 20f * s, minimapSize * s, minimapSize * s);
        Vector2 center = new Vector2(mapRect.x + mapRect.width * 0.5f, mapRect.y + mapRect.height * 0.5f);
        float mapRadiusPixels = mapRect.width * 0.5f;
        float pixelsPerUnit = mapRadiusPixels / minimapRadius;

        GUI.color = Color.white;
        GUI.DrawTexture(mapRect, minimapCircleTexture);

        float yawDeg = minimapPlayerController != null ? minimapPlayerController.LookYaw : minimapPlayer.eulerAngles.y;
        float yawRad = yawDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(yawRad);
        float sin = Mathf.Sin(yawRad);

        foreach (Vector3 pos in minimapPellets)
        {
            Vector3 delta = pos - minimapPlayer.position;
            float dx = delta.x, dz = delta.z;

            // World delta -> player-local space (localX = right, localZ = forward), i.e. the inverse
            // of the player's own yaw rotation, then forward maps to "up" on screen (-Y).
            float localX = dx * cos - dz * sin;
            float localZ = dx * sin + dz * cos;
            float dist = Mathf.Sqrt(localX * localX + localZ * localZ);

            Vector2 offsetPixels;
            float dotRadius;
            if (dist <= minimapRadius)
            {
                offsetPixels = new Vector2(localX, -localZ) * pixelsPerUnit;
                dotRadius = 1.5f * s;
                GUI.color = new Color(1f, 1f, 1f, 0.9f);
            }
            else
            {
                // Same direction, just clamped onto the rim instead of the true (hidden) distance -
                // a ping, not a position fix.
                Vector2 dir = dist > 0.0001f ? new Vector2(localX, -localZ) / dist : Vector2.up;
                offsetPixels = dir * (mapRadiusPixels - minimapEdgePingInset * s);
                dotRadius = 1.2f * s;
                GUI.color = new Color(1f, 1f, 1f, 0.65f);
            }

            Vector2 p = center + offsetPixels;
            GUI.DrawTexture(new Rect(p.x - dotRadius, p.y - dotRadius, dotRadius * 2f, dotRadius * 2f), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;

        // Player marker: always exactly at center, never rotated - it's the one fixed point everything
        // else moves around.
        GUI.color = Color.red;
        GUI.DrawTexture(new Rect(center.x - 4f * s, center.y - 4f * s, 8f * s, 8f * s), Texture2D.whiteTexture);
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

    // Every fixed pixel size in this class's OnGUI methods is authored against a 960px-wide
    // reference (the fixed resolution this HUD was originally tuned at) and multiplied by this
    // scale - without it, the HUD reads fine in a small itch.io embed but stays pinned at the same
    // tiny pixel size once fullscreened on a much higher-resolution display. Only scales up, never
    // down, since the reference size already looked right at 960px and smaller.
    float UiScale => Mathf.Max(1f, Screen.width / 960f);

    void OnGUI()
    {
        DrawMinimap();
        float s = UiScale;

        GUIStyle right = new GUIStyle(GUI.skin.label);
        right.fontSize = Mathf.RoundToInt(22 * s);
        right.alignment = TextAnchor.UpperRight;
        right.normal.textColor = Color.white;
        // Bold to match every other piece of HUD/menu chrome (SETTINGS, YOU DIED, STAGE CLEAR!,
        // the stamina label) - this and the stamina label used to be the only plain-weight text.
        right.fontStyle = FontStyle.Bold;

        int remaining = Mathf.Max(0, totalPellets - collectedPellets);
        GUI.Label(new Rect(Screen.width - 320 * s, 20 * s, 300 * s, 30 * s), "Remaining: " + remaining, right);

        GUIStyle stageStyle = new GUIStyle(right);
        stageStyle.fontSize = Mathf.RoundToInt(16 * s);
        GUI.Label(new Rect(Screen.width - 320 * s, 50 * s, 300 * s, 24 * s), "Stage " + stage, stageStyle);

        if (PowerModeActive)
        {
            GUIStyle pStyle = new GUIStyle(right);
            pStyle.normal.textColor = Color.cyan;
            // Wider box than the Remaining/Stage labels above (same right edge, extends further
            // left) - "POWER MODE 12.3s" is long enough at this font size to clip past the screen
            // edge in the narrower 300px box those use.
            GUI.Label(new Rect(Screen.width - 440 * s, 74 * s, 420 * s, 24 * s), "POWER MODE " + powerModeTimer.ToString("F1") + "s", pStyle);
        }

        if (State == GameState.StageClear)
        {
            // English, like every other IMGUI string here (see DrawSettingsPanel's comment) - this
            // used to be Korean and got visibly clipped/mangled specifically in the WebGL build,
            // where the legacy IMGUI built-in font falls back to tofu for Hangul it doesn't cover.
            string sub = stage >= finalStage ? "Preparing ending..." : "Preparing next stage...";
            DrawCenterMessage("STAGE " + stage + " CLEAR!", Color.yellow, sub);
        }
        else if (State == GameState.Lost)
        {
            DrawCenterMessage("YOU DIED", Color.red, "Press R to Restart");
            DrawBackToMainMenuButton();
        }

        if (settingsOpen) DrawSettingsPanel();
    }

    // Matches MainMenu.unity's HowToPlayButton look (dark navy panel + thin cyan glow border + bold
    // cyan-white text) as closely as plain IMGUI can - that button uses real uGUI Image/Outline
    // components, which have no IMGUI equivalent, so the border is approximated with a slightly
    // larger cyan rect drawn behind the navy one instead of a true 4-directional outline.
    static readonly Color MainMenuButtonBg = new Color(0.08f, 0.10f, 0.16f, 0.85f);
    static readonly Color MainMenuButtonBorder = new Color(0.4f, 0.9f, 1f, 0.9f);
    static readonly Color MainMenuButtonText = new Color(0.75f, 0.9f, 0.97f);
    // Blended toward the cyan border so a press reads as "lighting up" rather than just darkening.
    static readonly Color MainMenuButtonBgPressed = Color.Lerp(MainMenuButtonBg, MainMenuButtonBorder, 0.35f);
    Texture2D mainMenuButtonBgTexture;
    Texture2D mainMenuButtonBgPressedTexture;

    void DrawBackToMainMenuButton()
    {
        float s = UiScale;
        float w = 320f * s, h = 62f * s;
        Rect r = new Rect(Screen.width / 2f - w * 0.5f, Screen.height / 2f + 70f * s, w, h);
        if (DrawMenuButton(r, "Return To MainMenu")) ReturnToMainMenu();
    }

    // mainMenuButtonClip (same asset as MainMenuUI's Play button), not restartClip - and the same
    // reload-survives-the-clip trick as R-restart, since this button triggers the exact same
    // synchronous-LoadScene-cuts-audio situation. Shared by the Lost screen's button and the
    // Settings panel's (see DrawSettingsPanel) - both send the player to the main menu the same way.
    void ReturnToMainMenu()
    {
        if (mainMenuButtonClip != null) PlayClipAcrossSceneReload(mainMenuButtonClip);
        Time.timeScale = 1f; // in case this fires from the paused Settings panel
        SceneManager.LoadScene(mainMenuSceneName);
    }

    // Draws one MainMenu-styled button (see the class comment above MainMenuButtonBg) at the given
    // Rect and returns whether it was clicked this frame - shared by every button in this class so
    // they all look identical regardless of which screen (Lost, Settings) they're drawn from.
    bool DrawMenuButton(Rect r, string label)
    {
        float s = UiScale;
        if (mainMenuButtonBgTexture == null)
        {
            mainMenuButtonBgTexture = new Texture2D(1, 1);
            mainMenuButtonBgTexture.SetPixel(0, 0, MainMenuButtonBg);
            mainMenuButtonBgTexture.Apply();
        }
        if (mainMenuButtonBgPressedTexture == null)
        {
            mainMenuButtonBgPressedTexture = new Texture2D(1, 1);
            mainMenuButtonBgPressedTexture.SetPixel(0, 0, MainMenuButtonBgPressed);
            mainMenuButtonBgPressedTexture.Apply();
        }

        GUI.color = MainMenuButtonBorder;
        GUI.DrawTexture(new Rect(r.x - s, r.y - s, r.width + 2f * s, r.height + 2f * s), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle style = new GUIStyle(GUI.skin.button);
        style.fontSize = Mathf.RoundToInt(24 * s);
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.background = mainMenuButtonBgTexture;
        style.hover.background = mainMenuButtonBgTexture;
        style.active.background = mainMenuButtonBgPressedTexture;
        style.normal.textColor = MainMenuButtonText;
        style.hover.textColor = MainMenuButtonText;
        style.active.textColor = MainMenuButtonText;

        return GUI.Button(r, label, style);
    }

    // Mid-run pause/options screen - opened and closed via Tab (see SetSettingsOpen). All text is
    // in English on purpose (matches the rest of the game's UI/HowToPlay screen).
    void DrawSettingsPanel()
    {
        float s = UiScale;

        // Dims the frozen game behind the panel so it reads as a paused overlay rather than text
        // floating over a screenshot of whatever was on screen when Esc was pressed.
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float panelW = 440f * s;
        float panelH = 420f * s;
        float px = Screen.width / 2f - panelW * 0.5f;
        float py = Screen.height / 2f - panelH * 0.5f;

        GUI.color = MainMenuButtonBorder;
        GUI.DrawTexture(new Rect(px - s, py - s, panelW + 2f * s, panelH + 2f * s), Texture2D.whiteTexture);
        GUI.color = MainMenuButtonBg;
        GUI.DrawTexture(new Rect(px, py, panelW, panelH), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = Mathf.RoundToInt(30 * s);
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = MainMenuButtonText;
        GUI.Label(new Rect(px, py + 18f * s, panelW, 40f * s), "SETTINGS", titleStyle);

        float contentX = px + 30f * s;
        float contentW = panelW - 60f * s;

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = Mathf.RoundToInt(18 * s);
        labelStyle.normal.textColor = MainMenuButtonText;

        FirstPersonController fpc = minimapPlayerController;
        if (fpc != null)
        {
            float sliderY = py + 90f * s;
            GUI.Label(new Rect(contentX, sliderY, contentW, 26f * s),
                "Mouse Sensitivity: " + fpc.mouseSensitivity.ToString("F3"), labelStyle);
            fpc.SetMouseSensitivity(GUI.HorizontalSlider(
                new Rect(contentX, sliderY + 32f * s, contentW, 20f * s),
                fpc.mouseSensitivity, 0.02f, 0.3f));
        }

        float buttonW = contentW;
        float buttonH = 46f * s;
        float buttonGap = 14f * s;
        float buttonY = py + 190f * s;

        // Exposed as its own button (not just implied by opening/closing this panel) so sensitivity
        // can be felt out while actually locked - lock here, drag to test, unlock to touch the
        // slider again, all without leaving the panel.
        bool locked = Cursor.lockState == CursorLockMode.Locked;
        if (DrawMenuButton(new Rect(contentX, buttonY, buttonW, buttonH), locked ? "Unlock Cursor" : "Lock Cursor"))
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }
        buttonY += buttonH + buttonGap;

        if (DrawMenuButton(new Rect(contentX, buttonY, buttonW, buttonH), "Restart Stage"))
            RestartCurrentStage();
        buttonY += buttonH + buttonGap;

        if (DrawMenuButton(new Rect(contentX, buttonY, buttonW, buttonH), "Return To MainMenu"))
            ReturnToMainMenu();

        GUIStyle hintStyle = new GUIStyle(GUI.skin.label);
        hintStyle.fontSize = Mathf.RoundToInt(14 * s);
        hintStyle.alignment = TextAnchor.MiddleCenter;
        hintStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(px, py + panelH - 30f * s, panelW, 24f * s), "Press TAB to Resume", hintStyle);
    }

    void DrawCenterMessage(string title, Color color, string sub)
    {
        float s = UiScale;
        GUIStyle bigStyle = new GUIStyle(GUI.skin.label);
        bigStyle.fontSize = Mathf.RoundToInt(48 * s);
        bigStyle.alignment = TextAnchor.MiddleCenter;
        bigStyle.normal.textColor = color;
        DrawOutlinedLabel(new Rect(Screen.width / 2f - 300 * s, Screen.height / 2f - 80 * s, 600 * s, 100 * s), title, bigStyle);

        GUIStyle subStyle = new GUIStyle(bigStyle);
        subStyle.fontSize = Mathf.RoundToInt(24 * s);
        subStyle.normal.textColor = Color.white;
        DrawOutlinedLabel(new Rect(Screen.width / 2f - 300 * s, Screen.height / 2f + 20 * s, 600 * s, 40 * s), sub, subStyle);
    }

    // This text draws directly over the live (frozen) 3D scene with no dimming backdrop behind it
    // (unlike DrawSettingsPanel, which dims first) - a bright ghost/wall right behind the player at
    // the moment of death can wash out plain white/light-colored text entirely. A black outline
    // guarantees contrast against any background color instead of just picking a color that's
    // "usually" safe.
    void DrawOutlinedLabel(Rect rect, string text, GUIStyle style)
    {
        GUIStyle shadow = new GUIStyle(style);
        shadow.normal.textColor = new Color(0f, 0f, 0f, 0.9f);
        float o = Mathf.Max(1f, 2f * UiScale);
        GUI.Label(new Rect(rect.x - o, rect.y - o, rect.width, rect.height), text, shadow);
        GUI.Label(new Rect(rect.x + o, rect.y - o, rect.width, rect.height), text, shadow);
        GUI.Label(new Rect(rect.x - o, rect.y + o, rect.width, rect.height), text, shadow);
        GUI.Label(new Rect(rect.x + o, rect.y + o, rect.width, rect.height), text, shadow);
        GUI.Label(new Rect(rect.x - o, rect.y, rect.width, rect.height), text, shadow);
        GUI.Label(new Rect(rect.x + o, rect.y, rect.width, rect.height), text, shadow);
        GUI.Label(new Rect(rect.x, rect.y - o, rect.width, rect.height), text, shadow);
        GUI.Label(new Rect(rect.x, rect.y + o, rect.width, rect.height), text, shadow);
        GUI.Label(rect, text, style);
    }
}
