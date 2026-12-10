using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 迷宫玩法流程：等待开始 → 进行中（可暂停）→ 逃出成功或播放被抓演出后失败。
/// - 等待开始：角色不能操作，按开始键进入游戏；
/// - 进行中：首个火把点燃时生成鬼，全部点燃后开门。
/// - 结局：停止计时和双方移动，逃出时比较最快用时。暂停和结局时可重开。
/// 界面只读取这里的状态和数据来显示，不参与流程判断。
/// </summary>
// 先处理暂停再更新点火进度，避免按下暂停的同一帧恰好点燃火把。
[DefaultExecutionOrder(-2)]
public class MazeGame : MonoBehaviour
{
    public enum State { Ready, Playing, Paused, Won, Lost, Caught }

    private const string BestTimeKey = "Maze.BestTime";

    [Tooltip("玩家的输入组件：不在游戏中时关闭")]
    [SerializeField] private PlayerInputController player;
    [SerializeField] private MazeExit exit;
    [SerializeField] private MazeTorch[] torches = Array.Empty<MazeTorch>();
    [SerializeField] private MazeGhostBrain ghost;
    [SerializeField] private Transform[] ghostSpawns = Array.Empty<Transform>();
    [Tooltip("被抓演出时长（秒），结束后进入失败")]
    [SerializeField, Min(0f)] private float caughtDuration = 0.5f;
    [Tooltip("开始游戏的按键，默认任意键")]
    [SerializeField] private InputAction start = new InputAction("Start", InputActionType.Button, "<Keyboard>/anyKey");
    [Tooltip("暂停 / 继续的按键")]
    [SerializeField] private InputAction pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
    [Tooltip("重开当前关卡的按键")]
    [SerializeField] private InputAction restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");

    private float caughtRemaining;

    public State Current { get; private set; } = State.Ready;
    public InputAction PauseAction => pause;
    public InputAction RestartAction => restart;
    public float CaughtDuration => caughtDuration;
    /// <summary>本局用时（秒），只在进行中累计。</summary>
    public float ElapsedTime { get; private set; }
    /// <summary>本机保存的最快用时（秒），0 = 还没有纪录。</summary>
    public float BestTime { get; private set; }
    /// <summary>本局是否打破了纪录。</summary>
    public bool IsNewRecord { get; private set; }
    public int LitTorchCount { get; private set; }
    public int TorchCount => torches.Length;

    public event Action StateChanged;
    public event Action TorchesChanged;
    public event Action<MazeTorch> TorchLit;
    public event Action ExitLocked;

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
        exit.LockedReached += OnLockedExitReached;
        foreach (MazeTorch torch in torches)
            torch.Lit += OnTorchLit;
        if (ghost != null) ghost.Caught += OnGhostCaught;
        start.Enable();
        pause.Enable();
        restart.Enable();
    }

    private void OnDisable()
    {
        exit.Reached -= OnExitReached;
        exit.LockedReached -= OnLockedExitReached;
        foreach (MazeTorch torch in torches)
            torch.Lit -= OnTorchLit;
        if (ghost != null) ghost.Caught -= OnGhostCaught;
        start.Disable();
        pause.Disable();
        restart.Disable();
    }

    private void Start()
    {
        player.enabled = false;
        RefreshTorches();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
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
            case State.Caught:
                caughtRemaining -= Time.deltaTime;
                if (caughtRemaining <= 0f) SetState(State.Lost);
                break;
            case State.Won:
            case State.Lost:
                if (restart.WasPressedThisFrame()) Restart();
                break;
        }
    }

    public void Pause()
    {
        if (Current != State.Playing) return;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        player.enabled = false;
        SetState(State.Paused);
    }

    public void Resume()
    {
        if (Current != State.Paused) return;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        player.enabled = true;
        SetState(State.Playing);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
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

    private void OnTorchLit(MazeTorch torch)
    {
        bool firstTorch = LitTorchCount == 0;
        RefreshTorches();
        if (firstTorch && LitTorchCount == 1 && Current == State.Playing)
            SpawnGhost();
        TorchLit?.Invoke(torch);
    }

    private void SpawnGhost()
    {
        if (ghost == null || ghostSpawns.Length == 0) return;

        ghost.gameObject.SetActive(true);
        ghost.Spawn(ghostSpawns);
    }

    private void RefreshTorches()
    {
        int count = 0;
        foreach (MazeTorch torch in torches)
        {
            if (torch.IsLit) count++;
        }

        if (count == TorchCount)
            exit.Open();
        if (count == LitTorchCount) return;

        LitTorchCount = count;
        TorchesChanged?.Invoke();
    }

    private void OnLockedExitReached()
    {
        if (Current == State.Playing)
            ExitLocked?.Invoke();
    }

    private void OnExitReached()
    {
        if (Current != State.Playing) return;

        if (BestTime <= 0f || ElapsedTime < BestTime)
        {
            BestTime = ElapsedTime;
            IsNewRecord = true;
            PlayerPrefs.SetFloat(BestTimeKey, BestTime);
            PlayerPrefs.Save();
        }
        EndRound(State.Won);
    }

    private void OnGhostCaught()
    {
        if (Current != State.Playing) return;

        caughtRemaining = caughtDuration;
        EndRound(State.Caught);
    }

    /// <summary>结束本局：停止玩家输入和鬼，切到结局状态。</summary>
    private void EndRound(State result)
    {
        player.enabled = false;
        if (ghost != null) ghost.enabled = false;
        SetState(result);
    }
}
