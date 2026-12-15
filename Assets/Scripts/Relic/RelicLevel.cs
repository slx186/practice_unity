using System;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// 修复关卡的基类：一关修一件器物。负责关卡名称、操作说明、镜头机位和检视组件，具体玩法由子类实现。
/// 关卡由 RelicGame 激活并调用 Begin；子类达成目标时调用 Complete。
/// </summary>
public abstract class RelicLevel : MonoBehaviour
{
    [SerializeField] private string title = "";
    [SerializeField, TextArea] private string instruction = "";
    [Tooltip("结算页关卡名下的一行：年代风格 · 类别")]
    [SerializeField] private string relicType = "";
    [Tooltip("结算页的文物小知识，约 150 字")]
    [SerializeField, TextArea(5, 10)] private string relicStory = "";
    [Tooltip("本关的虚拟相机，机位和视野在场景里调整")]
    [SerializeField] private CinemachineCamera levelCamera;
    [SerializeField] private CinemachineCamera showcaseCamera;
    [Tooltip("器物的检视组件")]
    [SerializeField] private RelicInspector inspector;

    public string Title => title;
    public string Instruction => instruction;
    public string RelicType => relicType;
    public string RelicStory => relicStory;
    public bool IsComplete { get; private set; }
    /// <summary>本关进度 0–1。</summary>
    public abstract float Progress { get; }
    /// <summary>界面上显示的进度文字。</summary>
    public abstract string ProgressText { get; }

    public event Action Completed;

    protected Camera ViewCamera { get; private set; }
    protected RelicInspector Inspector => inspector;

    public void Begin(Camera viewCamera)
    {
        ViewCamera = viewCamera;
        inspector.Bind(viewCamera, levelCamera.transform);
        levelCamera.Prioritize();
        IsComplete = false;
        OnBegin();
    }

    protected abstract void OnBegin();

    protected void Complete()
    {
        if (IsComplete) return;
        IsComplete = true;
        inspector.BeginShowcase(showcaseCamera.transform);
        showcaseCamera.Prioritize();
        Completed?.Invoke();
    }
}
