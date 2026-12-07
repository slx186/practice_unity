using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 迷宫玩法流程：等待开始 → 进行中（可暂停）→ 逃出成功。
/// - 等待开始：角色不能操作，按开始键进入游戏；
/// - 进行中：计时；按暂停键暂停 / 继续；重开键只在暂停和逃出成功时生效，进行中按了不算（避免误触）；
/// - 逃出成功：玩家进入出口（MazeExit）后停止计时、冻结角色，记录最快用时；按重开键重载场景。
/// 界面只读取这里的状态和数据来显示，不参与流程判断。
/// </summary>
public class MazeGame : MonoBehaviour
{
    public enum State { Ready, Playing, Paused, Won }

    private const string BestTimeKey = "Maze.BestTime";

    [Tooltip("玩家的输入组件：不在游戏中时关闭")]
    [SerializeField] private PlayerInputController player;
    [SerializeField] private MazeExit exit;
    [Tooltip("开始游戏的按键，默认任意键")]
    [SerializeField] private InputAction start = new InputAction("Start", InputActionType.Button, "<Keyboard>/anyKey");
    [Tooltip("暂停 / 继续的按键")]
    [SerializeField] private InputAction pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
    [Tooltip("重开当前关卡的按键")]
    [SerializeField] private InputAction restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");

    public State Current { get; private set; } = State.Ready;
    /// <summary>本局用时（秒），只在进行中累计。</summary>
    public float ElapsedTime { get; private set; }
    /// <summary>本机保存的最快用时（秒），0 = 还没有纪录。</summary>
    public float BestTime { get; private set; }
    /// <summary>本局是否打破了纪录。</summary>
    public bool IsNewRecord { get; private set; }

    public event Action StateChanged;

    /// <summary>把秒数格式化为 分:秒.十分之一秒。</summary>
    public static string FormatTime(float seconds)
    {
        int minutes = (int)(seconds / 60f);
        return $"{minutes:00}:{seconds - minutes * 60f:00.0}";
    }

    private void Awake()
    {
        BestTime = PlayerPrefs.GetFloat(BestTimeKey, 0f);
    }

    private void OnEnable()
    {
        exit.Reached += OnExitReached;
        start.Enable();
        pause.Enable();
        restart.Enable();
    }

    private void OnDisable()
    {
        exit.Reached -= OnExitReached;
        start.Disable();
        pause.Disable();
        restart.Disable();
    }

    private void Start()
    {
        player.enabled = false;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private void Update()
    {
        switch (Current)
        {
            case State.Ready:
                if (start.WasPressedThisFrame()) BeginPlay();
                break;
            case State.Playing:
                // 进行中不响应重开，避免误触；要重开先暂停
                ElapsedTime += Time.deltaTime;
                if (pause.WasPressedThisFrame()) Pause();
                break;
            case State.Paused:
                if (restart.WasPressedThisFrame()) Restart();
                else if (pause.WasPressedThisFrame()) Resume();
                break;
            case State.Won:
                if (restart.WasPressedThisFrame()) Restart();
                break;
        }
    }

    public void Pause()
    {
        if (Current != State.Playing) return;
        Time.timeScale = 0f;
        player.enabled = false;
        SetState(State.Paused);
    }

    public void Resume()
    {
        if (Current != State.Paused) return;
        Time.timeScale = 1f;
        player.enabled = true;
        SetState(State.Playing);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void BeginPlay()
    {
        player.enabled = true;
        SetState(State.Playing);
    }

    private void SetState(State state)
    {
        Current = state;
        StateChanged?.Invoke();
    }

    private void OnExitReached()
    {
        if (Current != State.Playing) return;
        player.enabled = false;

        if (BestTime <= 0f || ElapsedTime < BestTime)
        {
            BestTime = ElapsedTime;
            IsNewRecord = true;
            PlayerPrefs.SetFloat(BestTimeKey, BestTime);
            PlayerPrefs.Save();
        }
        SetState(State.Won);
    }
}
