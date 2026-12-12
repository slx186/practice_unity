using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 转台：右键拖动转动器物（左右拖绕竖轴转，上下拖前后俯仰），A/D 或左右方向键也能转；滚轮推拉镜头（改视野角）。
/// 转动的是 pivot，器物摆在 pivot 下面；俯仰轴是镜头的水平右方向，所以总是朝镜头前后倾。
/// </summary>
public class RelicTurntable : MonoBehaviour
{
    [Tooltip("转动的节点，器物放在它下面。它的位置就是旋转中心")]
    [SerializeField] private Transform pivot;
    [Tooltip("右键横向拖动每像素转的角度")]
    [SerializeField, Min(0f)] private float yawPerPixel = 0.3f;
    [Tooltip("右键纵向拖动每像素俯仰的角度")]
    [SerializeField, Min(0f)] private float pitchPerPixel = 0.2f;
    [Tooltip("俯仰范围（度）：正数 = 顶部朝镜头倾")]
    [SerializeField] private Vector2 pitchRange = new Vector2(-20f, 50f);
    [Tooltip("按键转动速度（度/秒）")]
    [SerializeField, Min(0f)] private float keyYawSpeed = 90f;
    [Tooltip("进入关卡时的镜头视野角（度）")]
    [SerializeField, Range(5f, 80f)] private float defaultFov = 32f;
    [Tooltip("滚轮缩放的视野角范围（度）")]
    [SerializeField] private Vector2 fovRange = new Vector2(14f, 40f);
    [Tooltip("滚轮每格改变的视野角（度）")]
    [SerializeField, Min(0f)] private float fovPerNotch = 2f;

    [Tooltip("按住转动")]
    [SerializeField] private InputAction rotateHold = new InputAction("RotateHold", InputActionType.Button, "<Mouse>/rightButton");
    [Tooltip("拖动量")]
    [SerializeField] private InputAction look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
    [Tooltip("缩放")]
    [SerializeField] private InputAction zoom = new InputAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y");
    [Tooltip("按键转动：负 = 向左，正 = 向右")]
    [SerializeField] private InputAction keyYaw = CreateDefaultKeyYaw();

    private Camera viewCamera;
    private Quaternion baseRotation;
    private float yaw;
    private float pitch;

    public bool IsDragging => isActiveAndEnabled && rotateHold.IsPressed();

    private static InputAction CreateDefaultKeyYaw()
    {
        var action = new InputAction("KeyYaw", InputActionType.Value, expectedControlType: "Axis");
        action.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
        action.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
        return action;
    }

    private void Awake()
    {
        baseRotation = pivot.rotation;
    }

    private void OnEnable()
    {
        rotateHold.Enable();
        look.Enable();
        zoom.Enable();
        keyYaw.Enable();
    }

    private void OnDisable()
    {
        rotateHold.Disable();
        look.Disable();
        zoom.Disable();
        keyYaw.Disable();
    }

    public void Bind(Camera camera)
    {
        viewCamera = camera;
        viewCamera.fieldOfView = defaultFov;
        yaw = 0f;
        pitch = 0f;
        Apply();
    }

    private void Update()
    {
        if (viewCamera == null) return;

        if (rotateHold.IsPressed())
        {
            Vector2 delta = look.ReadValue<Vector2>();
            // 向右拖时朝镜头的一面跟着向右转；向下拖时顶部朝镜头倾
            yaw -= delta.x * yawPerPixel;
            pitch -= delta.y * pitchPerPixel;
        }
        yaw -= keyYaw.ReadValue<float>() * keyYawSpeed * Time.deltaTime;
        pitch = Mathf.Clamp(pitch, pitchRange.x, pitchRange.y);

        float scroll = zoom.ReadValue<float>();
        if (Mathf.Abs(scroll) > 0.01f)
        {
            float fov = viewCamera.fieldOfView - Mathf.Sign(scroll) * fovPerNotch;
            viewCamera.fieldOfView = Mathf.Clamp(fov, fovRange.x, fovRange.y);
        }

        Apply();
    }

    private void Apply()
    {
        Vector3 right = viewCamera.transform.right;
        right.y = 0f;
        if (right.sqrMagnitude < 1e-6f) right = Vector3.right;
        right.Normalize();
        pivot.rotation = Quaternion.AngleAxis(-pitch, right) * Quaternion.AngleAxis(yaw, Vector3.up) * baseRotation;
    }
}
