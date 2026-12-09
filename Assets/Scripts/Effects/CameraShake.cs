using UnityEngine;

/// <summary>
/// 震屏：收到目标角色的受伤事件或由其他脚本触发，摄像机在自身画面平面内偏移。
/// 只晃游戏画面（屏幕空间的 UI 不受影响）；随游戏时间推进，暂停时停住。
/// </summary>
public class CameraShake : MonoBehaviour
{
    [Tooltip("受伤时自动震屏的角色，可留空，由其他脚本调用 Shake()")]
    [SerializeField] private CharacterHealth target;
    [Tooltip("最大偏移（单位）")]
    [SerializeField, Min(0f)] private float amplitude = 0.15f;
    [Tooltip("持续时间（秒）")]
    [SerializeField, Min(0.01f)] private float duration = 0.2f;

    private Vector3 origin;
    private float remaining;

    private void Awake()
    {
        origin = transform.localPosition;
    }

    private void OnEnable()
    {
        if (target != null) target.Damaged += Shake;
    }

    private void OnDisable()
    {
        if (target != null) target.Damaged -= Shake;
        transform.localPosition = origin;
    }

    public void Shake()
    {
        remaining = duration;
    }

    private void LateUpdate()
    {
        if (remaining <= 0f) return;
        remaining -= Time.deltaTime;
        float strength = Mathf.Max(0f, remaining / duration) * amplitude;
        transform.localPosition = origin + transform.localRotation * (Vector3)Random.insideUnitCircle * strength;
    }
}
