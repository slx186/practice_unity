using UnityEngine;

/// <summary>
/// 震屏：挂在摄像机上，目标角色受伤时让摄像机小幅随机偏移，幅度逐渐衰减后回到原位。
/// 只晃游戏画面（屏幕空间的 UI 不受影响）；随游戏时间推进，暂停时停住。
/// </summary>
public class CameraShake : MonoBehaviour
{
    [Tooltip("受伤时触发震屏的角色")]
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
        target.Damaged += Shake;
    }

    private void OnDisable()
    {
        target.Damaged -= Shake;
        transform.localPosition = origin;
    }

    private void Shake()
    {
        remaining = duration;
    }

    private void LateUpdate()
    {
        if (remaining <= 0f) return;
        remaining -= Time.deltaTime;
        float strength = Mathf.Max(0f, remaining / duration) * amplitude;
        transform.localPosition = origin + (Vector3)(Random.insideUnitCircle * strength);
    }
}
