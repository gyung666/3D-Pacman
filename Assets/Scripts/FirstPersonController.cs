using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    public enum ViewMode { FirstPerson, ThirdPerson }

    public float walkSpeed = 2.2f;
    public float sprintSpeed = 6.5f;
    public float staminaMax = 130f;
    public float staminaDrainPerSec = 28f;
    public float staminaRegenPerSec = 10f;
    // After stamina fully empties, sprint is locked out until it regens back to this fraction —
    // without this, stamina ticking up even slightly while Shift is held re-enabled sprint for a
    // single frame at a time, which averaged out to a speed boost that never really went away.
    // Kept low so the lockout after a full drain is a couple of seconds, not a long freeze that
    // reads as "the key stopped working."
    public float staminaSprintReadyFraction = 0.15f;

    public float mouseSensitivity = 0.075f;
    // Settings-panel changes should stick across an R-restart (which destroys and re-Instantiates
    // this whole component from the Player prefab's default), not just for the life you set it on -
    // static, so it survives that reload the same way GameManager.pendingRestartStage does, but
    // still resets to the Inspector default on a fresh Editor Play session or app launch.
    static bool hasSavedMouseSensitivity;
    static float savedMouseSensitivity;

    public void SetMouseSensitivity(float value)
    {
        mouseSensitivity = value;
        savedMouseSensitivity = value;
        hasSavedMouseSensitivity = true;
    }
    public float gravity = -20f;
    public Camera playerCamera;
    public Renderer bodyRenderer;

    // Browsers can report one huge, spurious mouse.delta the instant pointer lock actually engages
    // (the movementX/Y baseline jumping from wherever the OS cursor physically was to the lock
    // origin) - without this, that one frame snaps the view sideways/around before the player has
    // even moved the mouse. maxMouseDeltaPerAxis is a second safety net for the same class of
    // glitch on any other frame (e.g. regaining window/tab focus), not just the first.
    bool wasCursorLockedLastFrame;
    public float maxMouseDeltaPerAxis = 100f;

    [Header("Audio")]
    public AudioSource staminaAudioSource;
    public AudioClip staminaUseClip;
    bool wasSprinting;

    public float eyeHeight = 1.4f;
    public float thirdPersonDistance = 3.6f;
    public float thirdPersonHeight = 0.5f;
    // How fast the third-person camera eases back OUT after a wall stops blocking it, and how fast
    // it pulls back IN when one starts blocking it. IN is intentionally much faster than OUT so the
    // camera still all but snaps to avoid clipping, but sprinting through a maze full of corners no
    // longer reads as a hard teleport-style pop every time a wall grazes the view — it eases in the
    // same way it eases out, just quickly enough that the difference isn't visible at low speed.
    public float cameraEaseInSpeed = 40f;
    public float cameraEaseOutSpeed = 12f;
    public float cameraCollisionRadius = 0.3f;
    // How fast the player model visually turns to face its movement direction in third person
    // (degrees/sec) — unused in first person, where the model IS the look direction.
    public float thirdPersonTurnSpeed = 540f;
    public ViewMode viewMode = ViewMode.FirstPerson;

    // HeadLamp's range now sits at the same physical spot (playerViewAnchor) in both view modes, so
    // the lit radius in the world is genuinely identical - but first person's camera sits right at
    // that point while third person's sits thirdPersonDistance behind it, so the SAME lit radius
    // fills a much bigger share of the screen in first person (nearby surfaces are all still "close"
    // to camera) than in third person (the same nearby surfaces are farther from camera, and more
    // distant/unlit background enters frame around them) - reads as first person "seeing farther"
    // even though the light's actual reach never changed. Giving first person a shorter range closes
    // that perceived gap instead of trying to chase it by boosting third person's (which is already
    // using the light's full authored reach).
    public float firstPersonHeadLampRange = 4.5f;
    public float thirdPersonHeadLampRange = 8f;
    Light headLamp;

    CharacterController controller;
    Transform cameraPivot;
    // Holds the AudioListener and the HeadLamp light instead of playerCamera itself. In third person
    // the camera physically orbits thirdPersonDistance behind the player to render the view, but that
    // same distance was making positional sound (sirens etc.) quieter AND the headlamp's cone land
    // somewhere other than what's on screen, since both used to just be children of the camera. This
    // anchor keeps their POSITION pinned to the player's head (cameraPivot, unaffected by the
    // third-person orbit) while still taking its ROTATION from the actual rendering camera each
    // frame, so panning/lighting still match what's on screen even though neither depends on view
    // mode-driven camera distance anymore.
    Transform playerViewAnchor;
    float verticalVelocity;
    float cameraPitch;
    float stamina;
    bool staminaLocked;
    float currentCamDist = -1f;
    // Third-person camera orbits the player independently of which way the player model is facing
    // — mouse X drives this directly instead of rotating transform, so looking around doesn't spin
    // the character. Initialized from the player's own facing so entering third person doesn't jump.
    float cameraYaw;

    public bool IsSprinting { get; private set; }
    public float StaminaFraction => staminaMax > 0f ? stamina / staminaMax : 0f;
    // What the minimap (GameManager.DrawMinimap) treats as "forward" for its egocentric rotation.
    // In first person this is always identical to transform.eulerAngles.y anyway (mouse X rotates
    // the body directly there), but in third person the body only turns to face movement while the
    // camera free-orbits on cameraYaw - using the body's yaw there would rotate the map to match
    // where you're walking, not where you're actually looking.
    public float LookYaw => viewMode == ViewMode.ThirdPerson ? cameraYaw : transform.eulerAngles.y;

    public void RefillStamina()
    {
        stamina = staminaMax;
        staminaLocked = false;
    }

    void Awake()
    {
        if (hasSavedMouseSensitivity) mouseSensitivity = savedMouseSensitivity;

        controller = GetComponent<CharacterController>();
        stamina = staminaMax;

        cameraYaw = transform.eulerAngles.y;

        GameObject pivotObj = new GameObject("CameraPivot");
        cameraPivot = pivotObj.transform;
        cameraPivot.SetParent(transform, false);
        cameraPivot.localPosition = new Vector3(0f, eyeHeight, 0f);

        GameObject anchorObj = new GameObject("PlayerViewAnchor");
        playerViewAnchor = anchorObj.transform;
        playerViewAnchor.SetParent(transform, false);
        playerViewAnchor.gameObject.AddComponent<AudioListener>();
    }

    void Start()
    {
        // playerCamera/bodyRenderer are assigned by LevelBuilder right after AddComponent,
        // which runs after this component's Awake() but before Start() — so it's safe here.
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera != null)
        {
            playerCamera.transform.SetParent(cameraPivot, false);
            playerCamera.transform.localRotation = Quaternion.identity;
            // The default near clip (0.3) is farther than the player's collision radius, so
            // standing right against a wall pushed the wall behind the clip plane and made it
            // disappear, revealing whatever was on the other side.
            playerCamera.nearClipPlane = 0.03f;

            // The scene's Main Camera comes with its own AudioListener already on it (Unity's
            // default) - only one listener may be active at a time, and it needs to be
            // playerViewAnchor's, not this one, or third person is back to sounding quieter.
            AudioListener camListener = playerCamera.GetComponent<AudioListener>();
            if (camListener != null) camListener.enabled = false;

            // HeadLamp is a child of Main Camera in the scene, at local identity - i.e. it used to
            // ride along with wherever the camera physically sat, which in third person is
            // thirdPersonDistance behind the player. That put the lit cone somewhere other than what
            // the player was actually looking at (and its 8-unit range fell off sooner from that far
            // back). Moving it onto playerViewAnchor gives it the same player-head-pinned position /
            // camera-matched rotation the AudioListener gets above.
            headLamp = playerCamera.GetComponentInChildren<Light>();
            if (headLamp != null)
            {
                headLamp.transform.SetParent(playerViewAnchor, false);
                headLamp.transform.localPosition = Vector3.zero;
                headLamp.transform.localRotation = Quaternion.identity;
            }
        }
        ApplyViewMode();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

void ApplyViewMode()
    {
        if (bodyRenderer != null) bodyRenderer.enabled = viewMode == ViewMode.ThirdPerson;
        currentCamDist = -1f; // force a fresh snap next LateUpdate instead of easing from a stale distance

        if (headLamp != null)
            headLamp.range = viewMode == ViewMode.FirstPerson ? firstPersonHeadLampRange : thirdPersonHeadLampRange;

        // Third person tracks its own free-orbit yaw separately from the player's facing; keep the
        // two in sync at the moment of switching so the view doesn't jump either direction.
        if (viewMode == ViewMode.ThirdPerson)
            cameraYaw = transform.eulerAngles.y;
        else
            transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);

        if (playerCamera == null) return;

        if (viewMode == ViewMode.FirstPerson)
        {
            playerCamera.transform.SetParent(cameraPivot, false);
            playerCamera.transform.localPosition = Vector3.zero;
            playerCamera.transform.localRotation = Quaternion.identity;
        }
    }

void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameManager.GameState.Playing)
            return;

        var mouse = Mouse.current;
        var kb = Keyboard.current;
        if (mouse == null || kb == null) return;

        if (kb.fKey.wasPressedThisFrame)
        {
            viewMode = viewMode == ViewMode.FirstPerson ? ViewMode.ThirdPerson : ViewMode.FirstPerson;
            ApplyViewMode();
        }

        bool isLocked = Cursor.lockState == CursorLockMode.Locked;
        if (isLocked)
        {
            // Skip the very first frame lock is (re)acquired - see maxMouseDeltaPerAxis's comment -
            // and clamp every other frame's delta as a general backstop against the same glitch.
            bool justLocked = isLocked && !wasCursorLockedLastFrame;
            Vector2 rawDelta = mouse.delta.ReadValue();
            rawDelta.x = Mathf.Clamp(rawDelta.x, -maxMouseDeltaPerAxis, maxMouseDeltaPerAxis);
            rawDelta.y = Mathf.Clamp(rawDelta.y, -maxMouseDeltaPerAxis, maxMouseDeltaPerAxis);
            Vector2 delta = justLocked ? Vector2.zero : rawDelta * mouseSensitivity;

            // First person: mouse X turns the character itself, since the model IS the look
            // direction there. Third person: mouse X orbits the camera around the player instead —
            // rotating transform here would spin the character every time you just looked around.
            if (viewMode == ViewMode.ThirdPerson)
                cameraYaw += delta.x;
            else
                transform.Rotate(Vector3.up * delta.x);

            cameraPitch -= delta.y;
            cameraPitch = Mathf.Clamp(cameraPitch, -60f, 75f);
            cameraPivot.localEulerAngles = new Vector3(cameraPitch, 0f, 0f);
        }
        wasCursorLockedLastFrame = isLocked;

        float h = 0f, v = 0f;
        if (kb.aKey.isPressed) h -= 1f;
        if (kb.dKey.isPressed) h += 1f;
        if (kb.sKey.isPressed) v -= 1f;
        if (kb.wKey.isPressed) v += 1f;

        bool moving = h != 0f || v != 0f;
        bool wantsSprint = moving && kb.leftShiftKey.isPressed;

        if (stamina <= 0f) staminaLocked = true;
        if (staminaLocked && stamina >= staminaMax * staminaSprintReadyFraction) staminaLocked = false;

        IsSprinting = wantsSprint && !staminaLocked && stamina > 0f;

        if (IsSprinting != wasSprinting && staminaAudioSource != null && staminaUseClip != null)
        {
            if (IsSprinting)
            {
                staminaAudioSource.clip = staminaUseClip;
                staminaAudioSource.loop = true;
                staminaAudioSource.Play();
            }
            else
            {
                staminaAudioSource.Stop();
            }
        }
        wasSprinting = IsSprinting;

        if (IsSprinting)
            stamina = Mathf.Max(0f, stamina - staminaDrainPerSec * Time.deltaTime);
        else
            stamina = Mathf.Min(staminaMax, stamina + staminaRegenPerSec * Time.deltaTime);

        float currentSpeed = IsSprinting ? sprintSpeed : walkSpeed;

        Vector3 move;
        if (viewMode == ViewMode.ThirdPerson)
        {
            // Movement is relative to the free-orbiting camera, not the character's current facing —
            // standard third-person controls. The character then visibly turns to face wherever it's
            // actually walking, independently of camera orbit.
            Quaternion camYawRot = Quaternion.Euler(0f, cameraYaw, 0f);
            move = camYawRot * new Vector3(h, 0f, v);
            move = Vector3.ClampMagnitude(move, 1f) * currentSpeed;

            if (moving)
            {
                Quaternion faceRot = Quaternion.LookRotation(new Vector3(move.x, 0f, move.z).normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, faceRot, thirdPersonTurnSpeed * Time.deltaTime);
            }
        }
        else
        {
            move = transform.right * h + transform.forward * v;
            move = Vector3.ClampMagnitude(move, 1f) * currentSpeed;
        }

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -1f;
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

void LateUpdate()
    {
        // Runs every frame in both view modes: in first person camera and cameraPivot already
        // coincide so this is a no-op in practice, but in third person it's what keeps the listener
        // and headlamp pinned to the player's head instead of drifting back with the orbiting camera.
        if (playerCamera != null && playerViewAnchor != null)
        {
            playerViewAnchor.position = cameraPivot.position;
            playerViewAnchor.rotation = playerCamera.transform.rotation;
        }

        if (viewMode != ViewMode.ThirdPerson || playerCamera == null) return;

        // Built from the free-orbit yaw/pitch rather than the player's transform, so the camera can
        // swing all the way around the character without the character itself turning to match.
        Quaternion camRot = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
        Vector3 pivotWorldPos = transform.position + Vector3.up * (eyeHeight + thirdPersonHeight);
        Vector3 desiredCamPos = pivotWorldPos + camRot * new Vector3(0f, 0f, -thirdPersonDistance);
        Vector3 aimPoint = pivotWorldPos + camRot * Vector3.forward * 5f;

        Vector3 rayStart = pivotWorldPos;
        Vector3 dir = desiredCamPos - rayStart;
        float desiredDist = dir.magnitude;
        Vector3 dirNorm = dir.normalized;

        // A zero-width ray grazing a corner edge flickers between hit/no-hit from sub-frame position
        // noise alone — measured ~5x more flip-prone than a small-radius sweep in this maze's dense,
        // one-cell-wide corridors. SphereCast trades a little precision for a lot of stability, which
        // is what actually stops the camera judder while running forward through corners.
        float targetDist = desiredDist;
        RaycastHit hit;
        if (Physics.SphereCast(rayStart, cameraCollisionRadius, dirNorm, out hit, desiredDist, ~0, QueryTriggerInteraction.Ignore))
            targetDist = Mathf.Max(hit.distance - 0.2f, 0.3f);

        if (currentCamDist < 0f) currentCamDist = targetDist;
        float easeSpeed = targetDist < currentCamDist ? cameraEaseInSpeed : cameraEaseOutSpeed;
        currentCamDist = Mathf.MoveTowards(currentCamDist, targetDist, easeSpeed * Time.deltaTime);

        Vector3 camPos = rayStart + dirNorm * currentCamDist;

        playerCamera.transform.position = camPos;
        playerCamera.transform.rotation = Quaternion.LookRotation((aimPoint - camPos).normalized, Vector3.up);
    }

    void OnGUI()
    {
        if (GameManager.Instance != null && GameManager.Instance.State == GameManager.GameState.Lost) return;

        // Same 960px-reference scaling as GameManager.OnGUI (see its UiScale comment) - this is a
        // separate OnGUI on a separate component, so it needs its own copy of the scale factor.
        float s = Mathf.Max(1f, Screen.width / 960f);
        float barWidth = 220f * s;
        float barHeight = 18f * s;
        float x = 20f * s;
        float y = Screen.height - barHeight - 20f * s;

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = Mathf.RoundToInt(14 * s);
        labelStyle.normal.textColor = Color.white;
        // Bold to match GameManager's Remaining/Stage labels and the rest of the HUD/menu chrome
        // (see GameManager.OnGUI's "right" style) - these two used to be the only plain-weight text.
        labelStyle.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(x, y - 20f * s, barWidth, 20f * s), "Stamina (Shift to run)", labelStyle);

        GUI.Box(new Rect(x, y, barWidth, barHeight), GUIContent.none);
        Color prevColor = GUI.color;
        GUI.color = IsSprinting ? new Color(1f, 0.6f, 0.1f) : new Color(0.3f, 0.9f, 0.4f);
        GUI.DrawTexture(new Rect(x + 2f * s, y + 2f * s, (barWidth - 4f * s) * StaminaFraction, barHeight - 4f * s), Texture2D.whiteTexture);
        GUI.color = prevColor;
    }
}
