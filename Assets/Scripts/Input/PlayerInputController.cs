using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家输入（各玩法通用）：键位直接在本组件的 Inspector 里设置，读取后转交给同节点的移动组件（ICharacterMotor）。
/// 不包含任何移动或表现逻辑；移动组件用不到的输入（如平台跳跃的纵向、冲刺）由移动组件自行忽略。
/// </summary>
public class PlayerInputController : MonoBehaviour
{
    [Tooltip("移动：WASD、方向键、手柄左摇杆")]
    [SerializeField] private InputAction move = CreateDefaultMove();
    [Tooltip("冲刺（按住）")]
    [SerializeField] private InputAction sprint = CreateDefaultSprint();

    private ICharacterMotor motor;

    private static InputAction CreateDefaultMove()
    {
        var action = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
        action.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        action.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        action.AddBinding("<Gamepad>/leftStick");
        return action;
    }

    private static InputAction CreateDefaultSprint()
    {
        var action = new InputAction("Sprint", InputActionType.Button);
        action.AddBinding("<Keyboard>/leftShift");
        action.AddBinding("<Gamepad>/leftTrigger");
        return action;
    }

    private void Awake()
    {
        motor = GetComponent<ICharacterMotor>();
        if (motor == null)
            Debug.LogError($"{name}: PlayerInputController 需要同节点上有移动组件（ICharacterMotor）", this);
    }

    private void OnEnable()
    {
        move.Enable();
        sprint.Enable();
    }

    private void Update()
    {
        if (motor == null) return;
        motor.SetMoveInput(move.ReadValue<Vector2>());
        motor.SetSprint(sprint.IsPressed());
    }

    private void OnDisable()
    {
        move.Disable();
        sprint.Disable();
        if (motor == null) return;
        motor.SetMoveInput(Vector2.zero);
        motor.SetSprint(false);
    }
}
