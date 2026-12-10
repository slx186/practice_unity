using UnityEngine;
using UnityEngine.UI;

/// <summary>显示本局目标、操作键位和关键时刻的提示。</summary>
public class MazeGuide : MonoBehaviour
{
    [SerializeField] private MazeGame game;
    [SerializeField] private PlayerInputController player;
    [SerializeField] private MazeGhostBrain ghost;
    [SerializeField] private Text[] keyTexts;

    [Header("当前目标")]
    [SerializeField] private Text objective;
    [SerializeField] private string objectiveFormat;
    [SerializeField] private string exitOpenText;
    [SerializeField] private Color exitOpenColor;

    [Header("开局操作条")]
    [SerializeField] private CanvasGroup controlsBar;
    [SerializeField, Min(0f)] private float controlsFadeTime = 1f;

    [Header("关键提示")]
    [SerializeField] private GameObject hintBar;
    [SerializeField] private Text hintText;
    [SerializeField] private string ghostAppearedText;
    [SerializeField] private string allLitText;
    [SerializeField] private string exitLockedFormat;
    [SerializeField, Min(0f)] private float hintDuration = 2.5f;

    private Color objectiveColor;
    private float controlsFadeRemaining;
    private float hintUntil;

    private void Awake()
    {
        objectiveColor = objective.color;
        string move = InputActionDisplay.Keyboard(player.MoveAction);
        string sprint = InputActionDisplay.Keyboard(player.SprintAction);
        string interact = InputActionDisplay.Keyboard(player.InteractAction);
        string pause = InputActionDisplay.Keyboard(game.PauseAction);
        string restart = InputActionDisplay.Keyboard(game.RestartAction);

        foreach (Text label in keyTexts)
        {
            label.text = label.text.Replace("{move}", move)
                .Replace("{sprint}", sprint)
                .Replace("{interact}", interact)
                .Replace("{pause}", pause)
                .Replace("{restart}", restart);
        }
    }

    private void OnEnable()
    {
        game.StateChanged += RefreshState;
        game.TorchesChanged += RefreshTorches;
        game.ExitLocked += OnExitLocked;
        if (ghost != null) ghost.Spawned += OnGhostSpawned;

        RefreshObjective();
        RefreshState();
    }

    private void OnDisable()
    {
        game.StateChanged -= RefreshState;
        game.TorchesChanged -= RefreshTorches;
        game.ExitLocked -= OnExitLocked;
        if (ghost != null) ghost.Spawned -= OnGhostSpawned;
    }

    private void Update()
    {
        if (controlsFadeRemaining > 0f)
        {
            controlsFadeRemaining = Mathf.Max(0f, controlsFadeRemaining - Time.unscaledDeltaTime);
            controlsBar.alpha = controlsFadeRemaining / controlsFadeTime;
            controlsBar.gameObject.SetActive(controlsFadeRemaining > 0f);
        }

        if (hintBar.activeSelf && Time.unscaledTime >= hintUntil)
            hintBar.SetActive(false);
    }

    private void RefreshState()
    {
        bool playing = game.Current == MazeGame.State.Playing;
        objective.gameObject.SetActive(playing || game.Current == MazeGame.State.Paused);
        controlsBar.gameObject.SetActive(playing && game.LitTorchCount == 0);
        controlsBar.alpha = 1f;
        if (playing) return;

        controlsFadeRemaining = 0f;
        hintBar.SetActive(false);
    }

    private void RefreshObjective()
    {
        bool exitOpen = game.LitTorchCount == game.TorchCount;
        objective.text = exitOpen
            ? exitOpenText
            : string.Format(objectiveFormat, game.LitTorchCount, game.TorchCount);
        objective.color = exitOpen ? exitOpenColor : objectiveColor;
    }

    private void RefreshTorches()
    {
        RefreshObjective();
        if (game.Current != MazeGame.State.Playing) return;

        if (game.LitTorchCount == 1)
        {
            controlsFadeRemaining = controlsFadeTime;
            if (controlsFadeRemaining <= 0f)
                controlsBar.gameObject.SetActive(false);
        }

        if (game.LitTorchCount == game.TorchCount)
            ShowHint(allLitText);
    }

    private void OnGhostSpawned()
    {
        ShowHint(ghostAppearedText);
    }

    private void OnExitLocked()
    {
        ShowHint(string.Format(exitLockedFormat, game.LitTorchCount, game.TorchCount));
    }

    private void ShowHint(string message)
    {
        if (game.Current != MazeGame.State.Playing) return;

        hintText.text = message;
        hintUntil = Time.unscaledTime + hintDuration;
        hintBar.SetActive(hintDuration > 0f);
    }
}
