using System;
using UnityEngine;

/// <summary>
/// 迷宫出口：挂在带 Trigger 碰撞框的物体上，玩家（带 PlayerInputController 的刚体）进入时发出 Reached。
/// 判定范围就是碰撞框本身，在场景里摆多大就多大。胜负由 MazeGame 处理，这里只报告"到了"。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class MazeExit : MonoBehaviour
{
    public event Action Reached;

    private void OnTriggerEnter2D(Collider2D other)
    {
        Rigidbody2D body = other.attachedRigidbody;
        if (body != null && body.TryGetComponent(out PlayerInputController _))
            Reached?.Invoke();
    }
}
