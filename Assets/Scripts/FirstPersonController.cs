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
    public float staminaRegenPerSec = 7f;
    // After stamina fully empties, sprint is locked out until it regens back to this fraction —
    // without this, stamina ticking up even slightly while Shift is held re-enabled sprint for a
    // single frame at a time, which averaged out to a speed boost that never really went away.
    // Kept low so the lockout after a full drain is a couple of seconds, not a long freeze that
    // reads as "the key stopped working."
    public float staminaSprintReadyFraction = 0.15f;

    public float mouseSensitivity = 0.15f;
    public float gravity = -20f;
    public Camera playerCamera;
    public Renderer bodyRenderer;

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
    public ViewMode viewMode = ViewMode.FirstPerson;

    CharacterController controller;
    Transform cameraPivot;
    float verticalVelocity;
    float cameraPitch;
    float stamina;
    bool staminaLocked;
    float currentCamDist = -1f;

    public bool IsSprinting { get; private set; }
    public float StaminaFraction => staminaMax > 0f ? stamina / staminaMax : 0f;

    public void RefillStamina()
    {
        stamina = staminaMax;
        staminaLocked = false;
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        stamina = staminaMax;

        GameObject pivotObj = new GameObject("CameraPivot");
        cameraPivot = pivotObj.transform;
        cameraPivot.SetParent(transform, false);
        cameraPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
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
        }
        ApplyViewMode();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void ApplyViewMode()
    {
        if (bodyRenderer != null) bodyRenderer.enabled = viewMode == ViewMode.ThirdPerson;
        currentCamDist = -1f; // force a fresh snap next LateUpdate instead of easing from a stale distance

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

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(Vector3.up * delta.x);

            cameraPitch -= delta.y;
            cameraPitch = Mathf.Clamp(cameraPitch, -60f, 75f);
            cameraPivot.localEulerAngles = new Vector3(cameraPitch, 0f, 0f);
        }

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

        if (IsSprinting)
            stamina = Mathf.Max(0f, stamina - staminaDrainPerSec * Time.deltaTime);
        else
            stamina = Mathf.Min(staminaMax, stamina + staminaRegenPerSec * Time.deltaTime);

        float currentSpeed = IsSprinting ? sprintSpeed : walkSpeed;

        Vector3 move = transform.right * h + transform.forward * v;
        move = Vector3.ClampMagnitude(move, 1f) * currentSpeed;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -1f;
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    void LateUpdate()
    {
        if (viewMode != ViewMode.ThirdPerson || playerCamera == null) return;

        // Position is derived from yaw only (not pitch), so looking up/down doesn't swing the
        // camera through the floor or ceiling. The aim point below still reacts to pitch.
        Vector3 desiredCamPos = transform.TransformPoint(new Vector3(0f, eyeHeight + thirdPersonHeight, -thirdPersonDistance));
        Vector3 aimPoint = cameraPivot.position + cameraPivot.forward * 5f;

        Vector3 rayStart = cameraPivot.position;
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

        float barWidth = 220f;
        float barHeight = 18f;
        float x = 20f;
        float y = Screen.height - barHeight - 20f;

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 14;
        labelStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(x, y - 20f, barWidth, 20f), "Stamina (Shift to run)", labelStyle);

        GUI.Box(new Rect(x, y, barWidth, barHeight), GUIContent.none);
        Color prevColor = GUI.color;
        GUI.color = IsSprinting ? new Color(1f, 0.6f, 0.1f) : new Color(0.3f, 0.9f, 0.4f);
        GUI.DrawTexture(new Rect(x + 2f, y + 2f, (barWidth - 4f) * StaminaFraction, barHeight - 4f), Texture2D.whiteTexture);
        GUI.color = prevColor;
    }
}
