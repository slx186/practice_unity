using System;
using UnityEngine;

/// <summary>
/// 迷宫出口：根据开关状态显示门和灯。玩家进入 Trigger 时报告 Reached 或 LockedReached。
/// 开门时机和胜负由 MazeGame 处理。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class MazeExit : MonoBehaviour
{
    [SerializeField] private GameObject lockedVisuals;
    [SerializeField] private GameObject openVisuals;

    public bool IsOpen { get; private set; }

    public event Action Reached;
    public event Action LockedReached;

    private void Awake()
    {
        RefreshVisuals();
    }

    public void Open()
    {
        IsOpen = true;
        RefreshVisuals();
    }

    private void RefreshVisuals()
    {
        lockedVisuals.SetActive(!IsOpen);
        openVisuals.SetActive(IsOpen);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Rigidbody2D body = other.attachedRigidbody;
        if (body == null || !body.TryGetComponent(out PlayerInputController _)) return;

        if (IsOpen)
            Reached?.Invoke();
        else
            LockedReached?.Invoke();
    }
}
