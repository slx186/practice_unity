using UnityEngine;

/// <summary>
/// 俯视角色移动：通过 Rigidbody 在 XZ 平面驱动 8 方向速度，碰撞由物理系统负责。
/// 冲刺时速度乘以倍率；同节点有 CharacterStamina 时冲刺会消耗体力，体力不足则不能冲刺。
/// 只管运动这类逻辑状态，不碰动画/渲染；由输入或 AI 通过 SetMoveInput / SetSprint 驱动。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class TopDownMovement : MonoBehaviour, ICharacterMotor
{
    [Tooltip("行走速度（单位/秒）")]
    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [Tooltip("冲刺时的速度倍率")]
    [SerializeField, Min(1f)] private float sprintMultiplier = 1.7f;

    private Rigidbody body;
    private CharacterStamina stamina;
    private Vector2 moveInput;
    private bool sprintHeld;

    public bool IsMoving => moveInput != Vector2.zero;
    public float FacingX { get; private set; } = 1f;

    /// <summary>本物理帧是否真的在冲刺（按着冲刺、在移动且体力允许）。</summary>
    public bool IsSprinting { get; private set; }
    public float SpeedScale { get; set; } = 1f;

    /// <summary>设置移动方向，长度超过 1 时会被截断（斜向不会更快）。</summary>
    public void SetMoveInput(Vector2 input)
    {
        moveInput = Vector2.ClampMagnitude(input, 1f);
        if (moveInput.x != 0f)
            FacingX = Mathf.Sign(moveInput.x);
    }

    /// <summary>设置是否按住冲刺。</summary>
    public void SetSprint(bool held)
    {
        sprintHeld = held;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        stamina = GetComponent<CharacterStamina>();
    }

    private void OnDisable()
    {
        moveInput = Vector2.zero;
        sprintHeld = false;
        IsSprinting = false;
        body.linearVelocity = Vector3.zero;
    }

    private void FixedUpdate()
    {
        IsSprinting = sprintHeld && IsMoving
                      && (stamina == null || stamina.TryDrain(Time.fixedDeltaTime));
        Vector3 direction = new Vector3(moveInput.x, 0f, moveInput.y);
        body.linearVelocity = direction * (moveSpeed * (IsSprinting ? sprintMultiplier : 1f) * SpeedScale);
    }
}
