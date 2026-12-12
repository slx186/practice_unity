using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 修复玩法界面：选关面板、修复中的说明与进度、完成面板。
/// 只负责显示和把按钮点击转给 RelicGame，不做流程判断。面板的样式、位置以 RelicHUD prefab 里摆的为准。
/// </summary>
public class RelicHUD : MonoBehaviour
{
    [SerializeField] private RelicGame game;

    [Header("选关")]
    [SerializeField] private GameObject menuPanel;
    [Tooltip("按关卡顺序排列，按钮文字取关卡名")]
    [SerializeField] private Button[] levelButtons = new Button[0];

    [Header("修复中")]
    [SerializeField] private GameObject playPanel;
    [SerializeField] private Text titleText;
    [SerializeField] private Text instructionText;
    [SerializeField] private Text progressText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;

    [Header("修复完成")]
    [SerializeField] private GameObject completePanel;
    [SerializeField] private Text completeText;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button completeRestartButton;
    [SerializeField] private Button completeMenuButton;

    [Header("文字格式")]
    [Tooltip("{0} = 关卡名，{1} = 用时（分:秒）")]
    [SerializeField] private string completeFormat = "{0}\n修复完成  用时 {1}";

    private void Awake()
    {
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int index = i;
            levelButtons[i].onClick.AddListener(() => game.StartLevel(index));
            bool exists = i < game.LevelCount;
            levelButtons[i].gameObject.SetActive(exists);
            if (exists) levelButtons[i].GetComponentInChildren<Text>().text = game.GetLevel(i).Title;
        }
        restartButton.onClick.AddListener(game.RestartLevel);
        menuButton.onClick.AddListener(game.BackToMenu);
        nextButton.onClick.AddListener(game.NextLevel);
        completeRestartButton.onClick.AddListener(game.RestartLevel);
        completeMenuButton.onClick.AddListener(game.BackToMenu);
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
        RelicLevel level = game.CurrentLevel;
        if (level != null) progressText.text = level.ProgressText;
    }

    private void Refresh()
    {
        RelicGame.State state = game.Current;
        menuPanel.SetActive(state == RelicGame.State.Menu);
        playPanel.SetActive(state != RelicGame.State.Menu);
        completePanel.SetActive(state == RelicGame.State.Completed);

        RelicLevel level = game.CurrentLevel;
        if (level == null) return;
        titleText.text = level.Title;
        instructionText.text = level.Instruction;
        completeText.text = string.Format(completeFormat, level.Title, RelicGame.FormatTime(game.ElapsedTime));
        nextButton.gameObject.SetActive(game.HasNextLevel);
    }
}
