using UnityEngine;

/// <summary>
/// 平台"落地效果"的基类：角色从上方落到本平台的碰撞框上时触发 OnLanded。
/// 挂在带碰撞框的平台物体上；具体效果（回血计数、弹起、碎裂）由子类实现。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public abstract class PlatformEffect : MonoBehaviour
{
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsFromAbove(collision) && collision.rigidbody != null)
            OnLanded(collision.rigidbody);
    }

    protected abstract void OnLanded(Rigidbody2D character);

    /// <summary>碰撞的另一方是否站在本平台顶面上（脚底不低于顶面）。</summary>
    public static bool IsFromAbove(Collision2D collision)
    {
        return PlatformerMovement.IsOnTopOf(collision.collider, collision.otherCollider);
    }
}
