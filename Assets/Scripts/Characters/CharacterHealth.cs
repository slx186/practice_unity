using System;
using UnityEngine;

/// <summary>
/// 角色血量。单位是"半颗心"：最大血量 6 = 3 颗心，受伤 1 = 扣半颗心。
/// 受伤后有一段无敌时间，期间不再扣血。血量归零即死亡。
/// 规则层（DamageZone、平台效果、LandingHeal）调用 Damage / Heal / Kill；UI 和表现层订阅事件。
/// </summary>
public class CharacterHealth : MonoBehaviour
{
    [Tooltip("最大血量，单位为半颗心（6 = 3 颗心）")]
    [SerializeField, Min(1)] private int maxHealth = 6;
    [Tooltip("受伤后的无敌时间（秒）")]
    [SerializeField, Min(0f)] private float invincibleTime = 1f;

    private float invincibleUntil;

    public int MaxHealth => maxHealth;
    public int Current { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsInvincible => Time.time < invincibleUntil;

    /// <summary>血量变化（含初始化）。</summary>
    public event Action Changed;
    /// <summary>真正扣到血时（无敌期间的碰撞不算）。</summary>
    public event Action Damaged;
    /// <summary>真正回到血时（满血时的回血不算）。</summary>
    public event Action Healed;
    public event Action Died;

    private void Awake()
    {
        Current = maxHealth;
    }

    private void Start()
    {
        Changed?.Invoke();
    }

    /// <summary>扣血；无敌或已死亡时无效。返回是否真的扣了。</summary>
    public bool Damage(int amount)
    {
        if (IsDead || IsInvincible || amount <= 0) return false;
        Current = Mathf.Max(0, Current - amount);
        invincibleUntil = Time.time + invincibleTime;
        Changed?.Invoke();
        Damaged?.Invoke();
        if (Current == 0) Die();
        return true;
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0 || Current >= maxHealth) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        Changed?.Invoke();
        Healed?.Invoke();
    }

    /// <summary>无视血量直接死亡（如掉出屏幕）。</summary>
    public void Kill()
    {
        if (IsDead) return;
        Current = 0;
        Changed?.Invoke();
        Die();
    }

    private void Die()
    {
        IsDead = true;
        Died?.Invoke();
    }
}
