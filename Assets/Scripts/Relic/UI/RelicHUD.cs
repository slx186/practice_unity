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
    [SerializeField] private Image progressFill;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;

    [Header("修复完成")]
    [SerializeField] private GameObject completePanel;
    [SerializeField] private CanvasGroup completeGroup;
    [SerializeField] private Text completeTitle;
    [SerializeField] private Text completeType;
    [SerializeField] private Text completeStory;
    [SerializeField] private Text completeTime;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button completeRestartButton;
    [SerializeField] private Button completeMenuButton;

    [Header("文字格式")]
    [Tooltip("{0} = 用时（分:秒）")]
    [SerializeField] private string completeFormat = "用时 {0}";
    [SerializeField, Min(0f)] private float completeDelay = 1.2f;
    [SerializeField, Min(0.01f)] private float completeFade = 0.3f;

    private float completedAt;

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
        if (game.Current == RelicGame.State.Playing)
        {
            RefreshProgress(game.CurrentLevel);
        }
        else if (game.Current == RelicGame.State.Completed)
        {
            float progress = (Time.time - completedAt - completeDelay) / completeFade;
            completeGroup.alpha = Mathf.Clamp01(progress);
            // Gate pointer input without applying the disabled tint during the fade.
            completeGroup.blocksRaycasts = progress >= 1f;
        }
    }

    private void Refresh()
    {
        RelicGame.State state = game.Current;
        menuPanel.SetActive(state == RelicGame.State.Menu);
        playPanel.SetActive(state == RelicGame.State.Playing);
        completePanel.SetActive(state == RelicGame.State.Completed);

        RelicLevel level = game.CurrentLevel;
        if (level == null) return;
        titleText.text = level.Title;
        instructionText.text = level.Instruction;
        RefreshProgress(level);
        if (state == RelicGame.State.Completed)
        {
            completedAt = Time.time;
            completeTitle.text = level.Title;
            completeType.text = level.RelicType;
            completeStory.text = level.RelicStory;
            completeTime.text = string.Format(completeFormat, RelicGame.FormatTime(game.ElapsedTime));
            nextButton.gameObject.SetActive(game.HasNextLevel);
            completeGroup.alpha = 0f;
            completeGroup.blocksRaycasts = false;
        }
    }

    private void RefreshProgress(RelicLevel level)
    {
        progressText.text = level.ProgressText;
        progressFill.fillAmount = level.Progress;
    }
}
