using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家输入：键位直接在本组件的 Inspector 里设置，读取后转交给同节点的 CharacterMovement。
/// 不包含任何移动或表现逻辑。
/// </summary>
[RequireComponent(typeof(CharacterMovement))]
public class PlayerInputController : MonoBehaviour
{
    [Tooltip("左右移动：Negative 为向左，Positive 为向右，可各绑多个键")]
    [SerializeField] private InputAction move = CreateDefaultMove();

    private CharacterMovement movement;

    private static InputAction CreateDefaultMove()
    {
        var action = new InputAction("Move", InputActionType.Value, expectedControlType: "Axis");
        action.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/d")
            .With("Positive", "<Keyboard>/rightArrow");
        return action;
    }

    private void Awake()
    {
        movement = GetComponent<CharacterMovement>();
    }

    private void OnEnable()
    {
        move.Enable();
    }

    private void Update()
    {
        movement.SetMoveInput(move.ReadValue<float>());
    }

    private void OnDisable()
    {
        move.Disable();
        movement.SetMoveInput(0f);
    }
}
