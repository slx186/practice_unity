using UnityEngine;

/// <summary>
/// 角色体力。冲刺等行为每帧调用 TryDrain 消耗体力；停止消耗一段时间后按速率恢复。
/// 体力耗尽进入"力竭"，要恢复到一定比例才能再消耗，防止见底时反复点按冲刺。
/// UI 读取 Normalized / IsExhausted 显示。
/// </summary>
public class CharacterStamina : MonoBehaviour
{
    [Tooltip("最大体力")]
    [SerializeField, Min(1f)] private float maxStamina = 100f;
    [Tooltip("消耗时每秒扣多少")]
    [SerializeField, Min(0f)] private float drainPerSecond = 30f;
    [Tooltip("恢复时每秒回多少")]
    [SerializeField, Min(0f)] private float regenPerSecond = 20f;
    [Tooltip("停止消耗后多久开始恢复（秒）")]
    [SerializeField, Min(0f)] private float regenDelay = 0.8f;
    [Tooltip("力竭后恢复到最大体力的多少比例才能再次消耗")]
    [SerializeField, Range(0f, 1f)] private float recoverRatio = 0.3f;

    private float lastDrainTime = float.NegativeInfinity;

    public float Current { get; private set; }
    public float Normalized => Current / maxStamina;
    public bool IsExhausted { get; private set; }

    /// <summary>消耗 dt 秒的体力。力竭时不消耗并返回 false。</summary>
    public bool TryDrain(float dt)
    {
        if (IsExhausted) return false;

        Current = Mathf.Max(0f, Current - drainPerSecond * dt);
        lastDrainTime = Time.time;
        if (Current <= 0f)
            IsExhausted = true;
        return true;
    }

    private void Awake()
    {
        Current = maxStamina;
    }

    private void Update()
    {
        if (Time.time - lastDrainTime < regenDelay) return;

        Current = Mathf.Min(maxStamina, Current + regenPerSecond * Time.deltaTime);
        if (IsExhausted && Current >= maxStamina * recoverRatio)
            IsExhausted = false;
    }
}
