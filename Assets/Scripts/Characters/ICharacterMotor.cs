using UnityEngine;

/// <summary>
/// 角色移动组件的统一接口。平台跳跃（PlatformerMovement）和俯视（TopDownMovement）两种移动都实现它：
/// 输入层（PlayerInputController，以后的 AI）只通过它下达移动意图，表现层（SpineCharacterView）只通过它读取状态，
/// 都不关心具体是哪种移动。某种移动用不到的输入（如平台跳跃的纵向、冲刺）由实现自行忽略。
/// </summary>
public interface ICharacterMotor
{
    /// <summary>当前是否在移动。</summary>
    bool IsMoving { get; }

    /// <summary>朝向：1 = 右，-1 = 左。停下或纯上下移动时保持最后一次的左右朝向。</summary>
    float FacingX { get; }

    /// <summary>设置移动方向，各分量 -1 ~ 1。</summary>
    void SetMoveInput(Vector2 input);

    /// <summary>设置是否按住冲刺。</summary>
    void SetSprint(bool held);
}
