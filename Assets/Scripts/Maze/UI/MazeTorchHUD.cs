using UnityEngine;
using UnityEngine.UI;

/// <summary>在火把头顶显示交互徽章和环形进度，并显示计数和出口锁住提示。</summary>
[DefaultExecutionOrder(1)] // 镜头跟随完成后再计算徽章的屏幕坐标。
public class MazeTorchHUD : MonoBehaviour
{
    [SerializeField] private MazeGame game;
    [SerializeField] private MazeTorchLighter lighter;
    [SerializeField] private Camera cam;

    [SerializeField] private Text counter;
    [SerializeField] private RectTransform promptBadge;
    [SerializeField] private Image ringFill;
    [SerializeField] private GameObject exitLockedPanel;
    [SerializeField] private Text exitLockedHint;

    [SerializeField] private string counterFormat = "火把 {0}/{1}";
    [SerializeField] private string exitLockedFormat = "点燃全部火把才能离开 ({0}/{1})";
    [Min(0f)]
    [SerializeField] private float exitLockedDuration = 2f;

    private float exitLockedUntil;

    private void OnEnable()
    {
        game.TorchesChanged += RefreshCounter;
        game.StateChanged += RefreshState;
        game.ExitLocked += ShowExitLocked;
        RefreshCounter();
        RefreshState();
    }

    private void OnDisable()
    {
        game.TorchesChanged -= RefreshCounter;
        game.StateChanged -= RefreshState;
        game.ExitLocked -= ShowExitLocked;
    }

    private void LateUpdate()
    {
        bool playing = game.Current == MazeGame.State.Playing;
        MazeTorch target = playing ? lighter.Target : null;
        UpdateBadge(target);
        exitLockedPanel.SetActive(playing && Time.unscaledTime < exitLockedUntil);
    }

    private void UpdateBadge(MazeTorch target)
    {
        if (target == null)
        {
            promptBadge.gameObject.SetActive(false);
            return;
        }

        Vector3 screenPoint = cam.WorldToScreenPoint(target.PromptAnchor.position);
        if (screenPoint.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform, screenPoint, null, out Vector2 localPoint))
        {
            promptBadge.gameObject.SetActive(false);
            return;
        }

        promptBadge.gameObject.SetActive(true);
        promptBadge.localPosition = localPoint;
        ringFill.fillAmount = lighter.Progress;
    }

    private void RefreshState()
    {
        MazeGame.State state = game.Current;
        counter.gameObject.SetActive(state == MazeGame.State.Playing || state == MazeGame.State.Paused);
        if (state != MazeGame.State.Playing)
            exitLockedUntil = 0f;
    }

    private void RefreshCounter()
    {
        counter.text = string.Format(counterFormat, game.LitTorchCount, game.TorchCount);
    }

    private void ShowExitLocked()
    {
        exitLockedHint.text = string.Format(exitLockedFormat, game.LitTorchCount, game.TorchCount);
        exitLockedUntil = Time.unscaledTime + exitLockedDuration;
    }
}
