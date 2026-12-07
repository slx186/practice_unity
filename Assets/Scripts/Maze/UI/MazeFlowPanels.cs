using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 流程界面：按 MazeGame 的状态显示开始提示 / 暂停面板 / 逃出成功面板，并填写用时和最快纪录。
/// 只负责显示和把按钮点击转给 MazeGame，不做流程判断。面板的样式、位置以 MazeHUD prefab 里摆的为准。
/// </summary>
public class MazeFlowPanels : MonoBehaviour
{
    [SerializeField] private MazeGame game;

    [Header("开始提示")]
    [SerializeField] private GameObject startPanel;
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

    [Header("文字格式，{0} 处替换为时间（分:秒）")]
    [SerializeField] private string timeFormat = "用时 {0}";
    [SerializeField] private string bestFormat = "最快纪录 {0}";

    private void Awake()
    {
        resumeButton.onClick.AddListener(game.Resume);
        pauseRestartButton.onClick.AddListener(game.Restart);
        winRestartButton.onClick.AddListener(game.Restart);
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

    private void Refresh()
    {
        MazeGame.State state = game.Current;
        startPanel.SetActive(state == MazeGame.State.Ready);
        pausePanel.SetActive(state == MazeGame.State.Paused);
        winPanel.SetActive(state == MazeGame.State.Won);

        bool hasBest = game.BestTime > 0f;
        startBestText.gameObject.SetActive(hasBest);
        startBestText.text = string.Format(bestFormat, MazeGame.FormatTime(game.BestTime));
        winTimeText.text = string.Format(timeFormat, MazeGame.FormatTime(game.ElapsedTime));
        winBestText.text = string.Format(bestFormat, MazeGame.FormatTime(game.BestTime));
        newRecordMark.SetActive(game.IsNewRecord);
    }
}
