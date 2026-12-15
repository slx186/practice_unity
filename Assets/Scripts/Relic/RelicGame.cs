using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 修复玩法流程：选关 → 修复中 → 修复完成。
/// - 场景里摆着所有关卡（RelicLevel），开局全部隐藏，选中哪关才激活哪关。
/// - 重来、下一关、返回选关都通过重新加载场景实现，要进入的关卡用静态字段跨场景记住。
/// 界面只读取这里的状态和数据来显示，不参与流程判断。
/// </summary>
[DefaultExecutionOrder(-2)]
public class RelicGame : MonoBehaviour
{
    public enum State { Menu, Playing, Completed }

    [SerializeField] private Camera viewCamera;
    [SerializeField] private GameObject menuStage;
    [Tooltip("关卡，按选关顺序排列")]
    [SerializeField] private RelicLevel[] levels = new RelicLevel[0];
    [Tooltip("返回选关")]
    [SerializeField] private InputAction back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
    [Tooltip("重来本关")]
    [SerializeField] private InputAction restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");

    // 重新加载场景后要直接进入的关卡，-1 = 回到选关
    private static int pendingLevel = -1;

    public State Current { get; private set; } = State.Menu;
    public int LevelCount => levels.Length;
    public int CurrentIndex { get; private set; } = -1;
    public RelicLevel CurrentLevel => CurrentIndex >= 0 ? levels[CurrentIndex] : null;
    public bool HasNextLevel => CurrentIndex >= 0 && CurrentIndex + 1 < levels.Length;
    /// <summary>本关用时（秒），只在修复中累计。</summary>
    public float ElapsedTime { get; private set; }
    public InputAction BackAction => back;
    public InputAction RestartAction => restart;

    public event Action StateChanged;

    public RelicLevel GetLevel(int index) => levels[index];

    /// <summary>把秒数格式化为 分:秒。</summary>
    public static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.FloorToInt(seconds);
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    private void Awake()
    {
        foreach (RelicLevel level in levels)
            level.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        back.Enable();
        restart.Enable();
    }

    private void OnDisable()
    {
        back.Disable();
        restart.Disable();
        if (CurrentLevel != null) CurrentLevel.Completed -= OnLevelCompleted;
    }

    private void Start()
    {
        int index = pendingLevel;
        pendingLevel = -1;
        if (index >= 0 && index < levels.Length) StartLevel(index);
        else SetState(State.Menu);
    }

    private void Update()
    {
        if (Current == State.Menu) return;

        if (Current == State.Playing) ElapsedTime += Time.deltaTime;
        if (back.WasPressedThisFrame()) BackToMenu();
        else if (restart.WasPressedThisFrame()) RestartLevel();
    }

    public void StartLevel(int index)
    {
        if (CurrentLevel != null)
        {
            Reload(index);
            return;
        }

        CurrentIndex = index;
        RelicLevel level = levels[index];
        level.gameObject.SetActive(true);
        level.Completed += OnLevelCompleted;
        level.Begin(viewCamera);
        ElapsedTime = 0f;
        SetState(State.Playing);
    }

    public void NextLevel()
    {
        if (HasNextLevel) Reload(CurrentIndex + 1);
    }

    public void RestartLevel()
    {
        if (CurrentLevel != null) Reload(CurrentIndex);
    }

    public void BackToMenu()
    {
        if (Current != State.Menu) Reload(-1);
    }

    private void Reload(int levelIndex)
    {
        pendingLevel = levelIndex;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnLevelCompleted()
    {
        SetState(State.Completed);
    }

    private void SetState(State state)
    {
        Current = state;
        menuStage.SetActive(state == State.Menu);
        StateChanged?.Invoke();
    }
}
