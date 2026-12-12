using System;
using UnityEngine;

/// <summary>
/// 修复关卡的基类：一关修一件器物。负责关卡名称、操作说明、镜头机位和转台，具体玩法由子类实现。
/// 关卡由 RelicGame 激活并调用 Begin；子类达成目标时调用 Complete。
/// </summary>
public abstract class RelicLevel : MonoBehaviour
{
    [SerializeField] private string title = "";
    [SerializeField, TextArea] private string instruction = "";
    [Tooltip("本关的镜头位置和朝向，在场景里摆")]
    [SerializeField] private Transform cameraPoint;
    [Tooltip("放器物的转台")]
    [SerializeField] private RelicTurntable turntable;

    public string Title => title;
    public string Instruction => instruction;
    public bool IsComplete { get; private set; }
    /// <summary>本关进度 0–1。</summary>
    public abstract float Progress { get; }
    /// <summary>界面上显示的进度文字。</summary>
    public abstract string ProgressText { get; }

    public event Action Completed;

    protected Camera ViewCamera { get; private set; }
    protected RelicTurntable Turntable => turntable;

    public void Begin(Camera viewCamera)
    {
        ViewCamera = viewCamera;
        viewCamera.transform.SetPositionAndRotation(cameraPoint.position, cameraPoint.rotation);
        turntable.Bind(viewCamera);
        IsComplete = false;
        OnBegin();
    }

    protected abstract void OnBegin();

    protected void Complete()
    {
        if (IsComplete) return;
        IsComplete = true;
        Completed?.Invoke();
    }
}
