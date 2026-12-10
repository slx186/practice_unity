using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 流程界面：显示开始、暂停和结局面板，并填写用时和最快纪录。
/// 只负责显示和把按钮点击转给 MazeGame，不做流程判断。面板的样式、位置以 MazeHUD prefab 里摆的为准。
/// </summary>
public class MazeFlowPanels : MonoBehaviour
{
    [SerializeField] private MazeGame game;

    [Header("开始提示")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private Text startHint;
    [SerializeField, Min(0.01f)] private float startHintPeriod = 1.6f;
    [SerializeField] private Text startBestText;

    [Header("暂停")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;

    [Header("逃出成功")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private Text winTimeText;
    [SerializeField] private Text winBestText;
    [Tooltip("打破纪录时才显示")]
    [SerializeField] private GameObject newRecordMark;
    [SerializeField] private Button winRestartButton;

    [Header("被抓失败")]
    [SerializeField] private GameObject losePanel;
    [SerializeField] private Text loseTimeText;
    [SerializeField] private Button loseRestartButton;

    [Header("文字格式，{0} 处替换为时间（分:秒）")]
    [SerializeField] private string timeFormat = "用时 {0}";
    [SerializeField] private string bestFormat = "最快纪录 {0}";
    [SerializeField] private string loseTimeFormat = "坚持了 {0}";

    private void Awake()
    {
        resumeButton.onClick.AddListener(game.Resume);
        pauseRestartButton.onClick.AddListener(game.Restart);
        winRestartButton.onClick.AddListener(game.Restart);
        loseRestartButton.onClick.AddListener(game.Restart);
    }

    private void OnEnable()
    {
        game.StateChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        game.StateChanged -= Refresh;
    }

    private void Update()
    {
        if (game.Current != MazeGame.State.Ready) return;

        float phase = Time.unscaledTime / startHintPeriod * (2f * Mathf.PI);
        Color color = startHint.color;
        color.a = Mathf.Lerp(0.45f, 1f, 0.5f + 0.5f * Mathf.Sin(phase));
        startHint.color = color;
    }

    private void Refresh()
    {
        MazeGame.State state = game.Current;
        startPanel.SetActive(state == MazeGame.State.Ready);
        pausePanel.SetActive(state == MazeGame.State.Paused);
        winPanel.SetActive(state == MazeGame.State.Won);
        losePanel.SetActive(state == MazeGame.State.Lost);

        bool hasBest = game.BestTime > 0f;
        startBestText.gameObject.SetActive(hasBest);
        startBestText.text = string.Format(bestFormat, MazeGame.FormatTime(game.BestTime));
        winTimeText.text = string.Format(timeFormat, MazeGame.FormatTime(game.ElapsedTime));
        winBestText.text = string.Format(bestFormat, MazeGame.FormatTime(game.BestTime));
        loseTimeText.text = string.Format(loseTimeFormat, MazeGame.FormatTime(game.ElapsedTime));
        newRecordMark.SetActive(game.IsNewRecord);
    }
}
