using UnityEngine;
using UnityEngine.UI;

/// <summary>在火把头顶显示交互徽章和环形进度。</summary>
[DefaultExecutionOrder(1)] // 镜头跟随完成后再计算徽章的屏幕坐标。
public class MazeTorchHUD : MonoBehaviour
{
    [SerializeField] private MazeGame game;
    [SerializeField] private MazeTorchLighter lighter;
    [SerializeField] private Camera cam;

    [SerializeField] private RectTransform promptBadge;
    [SerializeField] private Image ringFill;

    private void LateUpdate()
    {
        bool playing = game.Current == MazeGame.State.Playing;
        MazeTorch target = playing ? lighter.Target : null;
        UpdateBadge(target);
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
}
