using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 流程界面：按 ShaftGame 的状态显示开始提示 / 暂停面板 / 结算面板，并填写层数和最高纪录。
/// 只负责显示和把按钮点击转给 ShaftGame，不做流程判断。面板的样式、位置以 ShaftHUD prefab 里摆的为准。
/// </summary>
public class ShaftFlowPanels : MonoBehaviour
{
    [SerializeField] private ShaftGame game;

    [Header("开始提示")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private Text startBestText;

    [Header("暂停")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;

    [Header("结算")]
    [SerializeField] private GameObject overPanel;
    [SerializeField] private Text overFloorText;
    [SerializeField] private Text overBestText;
    [Tooltip("打破纪录时才显示")]
    [SerializeField] private GameObject newRecordMark;
    [SerializeField] private Button overRestartButton;

    [Header("文字格式，{0} 处替换为层数")]
    [SerializeField] private string floorFormat = "本局 第 {0} 层";
    [SerializeField] private string bestFormat = "最高纪录 第 {0} 层";

    private void Awake()
    {
        resumeButton.onClick.AddListener(game.Resume);
        pauseRestartButton.onClick.AddListener(game.Restart);
        overRestartButton.onClick.AddListener(game.Restart);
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
        ShaftGame.State state = game.Current;
        startPanel.SetActive(state == ShaftGame.State.Ready);
        pausePanel.SetActive(state == ShaftGame.State.Paused);
        overPanel.SetActive(state == ShaftGame.State.Over);

        startBestText.gameObject.SetActive(game.BestFloor > 0);
        startBestText.text = string.Format(bestFormat, game.BestFloor);
        overFloorText.text = string.Format(floorFormat, game.Floor);
        overBestText.text = string.Format(bestFormat, game.BestFloor);
        newRecordMark.SetActive(game.IsNewRecord);
    }
}
