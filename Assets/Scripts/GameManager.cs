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

    public System.Action OnPowerModeStart;
    public System.Action OnPowerModeEnd;
    public System.Action OnStageAdvance;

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
        if (State == GameState.Playing && powerModeTimer > 0f)
        {
            powerModeTimer -= Time.deltaTime;
            if (powerModeTimer <= 0f)
            {
                powerModeTimer = 0f;
                OnPowerModeEnd?.Invoke();
            }
        }

        if (State == GameState.StageClear)
        {
            stageClearTimer -= Time.deltaTime;
            if (stageClearTimer <= 0f)
            {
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

    public void CollectPellet()
    {
        if (State != GameState.Playing) return;
        collectedPellets++;
        if (totalPellets > 0 && collectedPellets >= totalPellets)
        {
            if (stage >= finalStage)
            {
                SceneManager.LoadScene(endingSceneName);
                return;
            }
            State = GameState.StageClear;
            stageClearTimer = stageClearDelay;
            powerModeTimer = 0f;
        }
    }

    public void ActivatePowerMode()
    {
        if (State != GameState.Playing) return;
        powerModeTimer = powerModeDuration;
        OnPowerModeStart?.Invoke();
    }

    public void PlayerCaughtByGhost()
    {
        if (State != GameState.Playing || PowerModeActive) return;
        State = GameState.Lost;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnGUI()
    {
        GUIStyle right = new GUIStyle(GUI.skin.label);
        right.fontSize = 22;
        right.alignment = TextAnchor.UpperRight;
        right.normal.textColor = Color.white;

        int remaining = Mathf.Max(0, totalPellets - collectedPellets);
        GUI.Label(new Rect(Screen.width - 320, 20, 300, 30), "남은 개수: " + remaining, right);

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
            DrawCenterMessage("STAGE " + stage + " CLEAR!", Color.yellow, "다음 스테이지 준비 중...");
        }
        else if (State == GameState.Lost)
        {
            DrawCenterMessage("YOU DIED", Color.red, "Press R to Restart");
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
