using UnityEngine;

/// <summary>
/// 落地回血：挂在角色上。每踩到若干块不同的安全平台（挂了 PlatformHeal 的平台）回一次血；
/// 同一块平台反复落地（如在弹簧上连续弹跳）只计一次；受伤后计数清零重新开始。
/// </summary>
[RequireComponent(typeof(CharacterHealth))]
public class ShaftLandingHeal : MonoBehaviour
{
    [Tooltip("每踩多少块安全平台回一次血")]
    [SerializeField, Min(1)] private int landingsPerHeal = 3;
    [Tooltip("每次回复量，单位为半颗心")]
    [SerializeField, Min(1)] private int healAmount = 1;

    private CharacterHealth health;
    private int count;
    private GameObject lastPlatform;

    private void Awake()
    {
        health = GetComponent<CharacterHealth>();
    }

    private void OnEnable()
    {
        health.Damaged += ResetCount;
    }

    private void OnDisable()
    {
        health.Damaged -= ResetCount;
    }

    /// <summary>由安全平台在角色落上来时调用。</summary>
    public void CountLanding(GameObject platform)
    {
        if (platform == lastPlatform) return;
        lastPlatform = platform;

        if (++count < landingsPerHeal) return;
        count = 0;
        health.Heal(healAmount);
    }

    private void ResetCount()
    {
        count = 0;
    }
}
