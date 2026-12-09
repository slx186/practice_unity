using UnityEngine;

/// <summary>
/// 相机跟随：挂在相机的父节点（CameraRig）上，平滑跟随目标在水平面 XZ 上的位置，Y 保持不变。
/// 相机本身作为子节点，震屏等效果只改子节点的局部位置，两者互不干扰。
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Tooltip("跟随的目标")]
    [SerializeField] private Transform target;
    [Tooltip("平滑时间（秒），0 = 硬跟随")]
    [SerializeField, Min(0f)] private float smoothTime = 0.15f;

    private Vector3 velocity;

    private void Start()
    {
        if (target != null)
            transform.position = Goal();
    }

    private void LateUpdate()
    {
        if (target == null) return;
        transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref velocity, smoothTime);
    }

    private Vector3 Goal()
    {
        Vector3 goal = target.position;
        goal.y = transform.position.y;
        return goal;
    }
}
