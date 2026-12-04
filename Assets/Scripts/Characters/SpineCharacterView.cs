using Spine.Unity;
using UnityEngine;

/// <summary>
/// Spine 角色的表现层：读取父级移动组件（ICharacterMotor：PlatformerMovement 或 TopDownMovement）的状态，驱动 Animator 参数和骨骼朝向；
/// 父级有 CharacterHealth 时，死亡触发 die，受伤无敌期间闪烁。
/// 挂在带 SkeletonMecanim 的 Spine 节点上。
/// </summary>
[RequireComponent(typeof(Animator), typeof(SkeletonMecanim))]
public class SpineCharacterView : MonoBehaviour
{
    [Tooltip("Spine 美术默认朝左时勾选")]
    [SerializeField] private bool artFacesLeft;

    private static readonly int RunParam = Animator.StringToHash("run");
    private static readonly int DieParam = Animator.StringToHash("die");
    private const float BlinkRate = 10f;

    private Animator animator;
    private SkeletonMecanim skeletonMecanim;
    private ICharacterMotor movement;
    private CharacterHealth health;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        skeletonMecanim = GetComponent<SkeletonMecanim>();
        movement = GetComponentInParent<ICharacterMotor>();
        health = GetComponentInParent<CharacterHealth>();
    }

    private void OnEnable()
    {
        if (health != null) health.Died += OnDied;
    }

    private void OnDisable()
    {
        if (health != null) health.Died -= OnDied;
    }

    private void OnDied()
    {
        animator.SetTrigger(DieParam);
    }

    private void Update()
    {
        if (movement == null) return;

        animator.SetBool(RunParam, movement.IsMoving);

        bool faceLeft = movement.FacingX < 0f;
        skeletonMecanim.Skeleton.ScaleX = faceLeft != artFacesLeft ? -1f : 1f;

        bool blinkOff = health != null && health.IsInvincible && !health.IsDead
                        && Mathf.Repeat(Time.time * BlinkRate, 1f) < 0.5f;
        skeletonMecanim.Skeleton.A = blinkOff ? 0.3f : 1f;
    }
}
