using UnityEngine;

/// <summary>
/// 角色通用移动：通过 Rigidbody2D 驱动水平速度，并限制最大下落速度。
/// 重力、碰撞由物理系统负责（刚体的 Gravity Scale、角色身上的 Collider2D）。
/// 只管运动这类逻辑状态，不碰动画/渲染；由输入或 AI 通过 ICharacterMotor.SetMoveInput 驱动（只用横向分量），表现层自行读取 IsMoving / FacingX。
/// 外部效果（传送带、弹簧、被击落）通过 AddCarry / Launch / DropThroughPlatform 施加。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlatformerMovement : MonoBehaviour, ICharacterMotor
{
    [Tooltip("水平移动速度（单位/秒）")]
    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [Tooltip("最大下落速度（单位/秒），防止下落越来越快")]
    [SerializeField, Min(0.1f)] private float maxFallSpeed = 12f;

    private const float FromAboveTolerance = 0.05f;

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private Collider2D lastGround;   // 最近一次从上方落上去的碰撞框（平台、弹簧等）
    private Collider2D droppingThrough;
    private float moveX;
    private float carryX;

    /// <summary>当前是否在移动。</summary>
    public bool IsMoving => moveX != 0f;

    /// <summary>朝向：1 = 右，-1 = 左。停下时保持最后一次的朝向。</summary>
    public float FacingX { get; private set; } = 1f;

    /// <summary>设置移动方向。平台跳跃只用横向分量，纵向忽略。</summary>
    public void SetMoveInput(Vector2 input)
    {
        moveX = Mathf.Clamp(input.x, -1f, 1f);
        if (moveX != 0f)
            FacingX = Mathf.Sign(moveX);
    }

    /// <summary>平台跳跃没有冲刺，忽略。</summary>
    public void SetSprint(bool held) { }

    /// <summary>本物理帧额外叠加的水平速度（如传送带），每帧需重新施加。</summary>
    public void AddCarry(float speedX)
    {
        carryX += speedX;
    }

    /// <summary>以给定速度向上弹起（如弹簧）。</summary>
    public void Launch(float upSpeed)
    {
        Vector2 v = body.linearVelocity;
        v.y = upSpeed;
        body.linearVelocity = v;
    }

    /// <summary>
    /// 被击落：穿过最近一次站上去的那块平台往下掉（站着时就是脚下的平台，弹在半空时就是刚弹起的那块）。
    /// 只针对这一块，角色整个掉到它下沿以下即恢复碰撞，下面的平台照常能接住角色。
    /// </summary>
    public void DropThroughPlatform()
    {
        if (lastGround == null || !lastGround.isActiveAndEnabled) return;
        StopDropping();
        droppingThrough = lastGround;
        Physics2D.IgnoreCollision(bodyCollider, droppingThrough, true);
    }

    private void StopDropping()
    {
        if (droppingThrough != null)
            Physics2D.IgnoreCollision(bodyCollider, droppingThrough, false);
        droppingThrough = null;
    }

    /// <summary>upper 是否站在 lower 的顶面上（底边不低于对方顶边）。</summary>
    public static bool IsOnTopOf(Collider2D upper, Collider2D lower)
    {
        return upper.bounds.min.y >= lower.bounds.max.y - FromAboveTolerance;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsOnTopOf(bodyCollider, collision.collider))
            lastGround = collision.collider;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
    }

    private void OnDisable()
    {
        StopDropping();
    }

    private void FixedUpdate()
    {
        // 已经整个掉到那块平台下面（或它已碎掉、被回收）就恢复碰撞
        if (droppingThrough != null &&
            (!droppingThrough.isActiveAndEnabled || bodyCollider.bounds.max.y < droppingThrough.bounds.min.y))
            StopDropping();

        Vector2 v = body.linearVelocity;
        v.x = moveX * moveSpeed + carryX;
        v.y = Mathf.Max(v.y, -maxFallSpeed);
        body.linearVelocity = v;
        carryX = 0f;
    }
}
