using UnityEngine;

/// <summary>
/// 传送带：角色站在本平台顶面上时，持续被带着水平移动。
/// 正数向右、负数向左。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PlatformConveyor : MonoBehaviour
{
    [Tooltip("带动速度（单位/秒），正数向右，负数向左")]
    [SerializeField] private float speed = 2f;

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.rigidbody == null || !PlatformEffect.IsFromAbove(collision)) return;
        if (collision.rigidbody.TryGetComponent(out PlatformerMovement movement))
            movement.AddCarry(speed);
    }
}
