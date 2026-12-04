using UnityEngine;

/// <summary>
/// 伤害区：挂在带 Trigger 碰撞框的物体上，角色进入时扣血（或直接死亡）。
/// 作用范围就是碰撞框本身，在场景里摆多大就多大。
/// 可选击落：让角色穿过刚站过的那块平台往下掉（顶部尖刺用，避免被平台或弹簧一直顶在尖刺上）。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DamageZone : MonoBehaviour
{
    [Tooltip("扣血量，单位为半颗心")]
    [SerializeField, Min(0)] private int damage = 1;
    [Tooltip("勾选后无视血量直接死亡（如底部掉出区）")]
    [SerializeField] private bool instantKill;
    [Tooltip("勾选后把角色击落：穿过刚站过的那块平台往下掉，下面的平台照常接住")]
    [SerializeField] private bool dropThrough;

    private void OnTriggerEnter2D(Collider2D other)
    {
        Rigidbody2D body = other.attachedRigidbody;
        if (body == null || !body.TryGetComponent(out CharacterHealth health)) return;

        if (instantKill) health.Kill();
        else health.Damage(damage);

        if (dropThrough && !health.IsDead && body.TryGetComponent(out PlatformerMovement movement))
            movement.DropThroughPlatform();
    }
}
