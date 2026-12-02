using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 玩法流程：等待开始 → 进行中（可暂停）→ 结束。
/// - 等待开始：平台不动、角色不能操作，按开始键进入游戏；
/// - 进行中：平台每升过若干块算下了一层，层数变化时按配置切换难度阶段；按暂停键暂停 / 继续；
/// - 结束：角色死亡（由场景里的 DamageZone 触发）后停止平台层、冻结角色，记录最高层数；按重开键重载场景。
/// 界面只读取这里的状态和数据来显示，不参与流程判断。
/// </summary>
public class ShaftGame : MonoBehaviour
{
    public enum State { Ready, Playing, Paused, Over }

    private const string BestFloorKey = "Shaft.BestFloor";

    [SerializeField] private ShaftConfig config;
    [SerializeField] private CharacterHealth player;
    [SerializeField] private RisingPlatforms platforms;
    [Tooltip("开始游戏的按键，默认任意键")]
    [SerializeField] private InputAction start = new InputAction("Start", InputActionType.Button, "<Keyboard>/anyKey");
    [Tooltip("暂停 / 继续的按键")]
    [SerializeField] private InputAction pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
    [Tooltip("重开当前关卡的按键，可绑多个键")]
    [SerializeField] private InputAction restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");

    public State Current { get; private set; } = State.Ready;
    /// <summary>当前层数，从 1 开始。</summary>
    public int Floor { get; private set; } = 1;
    /// <summary>本机保存的最高层数（本局结束时若打破纪录会更新）。</summary>
    public int BestFloor { get; private set; }
    /// <summary>本局是否打破了纪录。</summary>
    public bool IsNewRecord { get; private set; }

    public event Action StateChanged;
    public event Action FloorChanged;

    private PlayerInputController playerInput;
    private int passedPlatforms;

    private void Awake()
    {
        BestFloor = PlayerPrefs.GetInt(BestFloorKey, 0);
        playerInput = player.GetComponent<PlayerInputController>();
        platforms.Stage = config.StageAt(Floor);
    }

    private void OnEnable()
    {
        player.Died += OnPlayerDied;
        platforms.PlatformPassed += OnPlatformPassed;
        start.Enable();
        pause.Enable();
        restart.Enable();
    }

    private void OnDisable()
    {
        player.Died -= OnPlayerDied;
        platforms.PlatformPassed -= OnPlatformPassed;
        start.Disable();
        pause.Disable();
        restart.Disable();
    }

    private void Start()
    {
        playerInput.enabled = false;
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
                if (restart.WasPressedThisFrame()) Restart();
                else if (pause.WasPressedThisFrame()) Pause();
                break;
            case State.Paused:
                if (restart.WasPressedThisFrame()) Restart();
                else if (pause.WasPressedThisFrame()) Resume();
                break;
            case State.Over:
                if (restart.WasPressedThisFrame()) Restart();
                break;
        }
    }

    public void Pause()
    {
        if (Current != State.Playing) return;
        Time.timeScale = 0f;
        playerInput.enabled = false;
        SetState(State.Paused);
    }

    public void Resume()
    {
        if (Current != State.Paused) return;
        Time.timeScale = 1f;
        playerInput.enabled = true;
        SetState(State.Playing);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void BeginPlay()
    {
        platforms.Rising = true;
        playerInput.enabled = true;
        SetState(State.Playing);
    }

    private void SetState(State state)
    {
        Current = state;
        StateChanged?.Invoke();
    }

    private void OnPlatformPassed()
    {
        if (Current == State.Over || ++passedPlatforms % config.platformsPerFloor != 0) return;
        Floor++;
        platforms.Stage = config.StageAt(Floor);
        FloorChanged?.Invoke();
    }

    private void OnPlayerDied()
    {
        platforms.enabled = false;
        playerInput.enabled = false;
        if (player.TryGetComponent(out Rigidbody2D body)) body.simulated = false;

        if (Floor > BestFloor)
        {
            BestFloor = Floor;
            IsNewRecord = true;
            PlayerPrefs.SetInt(BestFloorKey, BestFloor);
            PlayerPrefs.Save();
        }
        SetState(State.Over);
    }
}
