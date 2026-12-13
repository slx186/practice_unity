using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>捧起器物，在镜头空间自由旋转，并控制平移检视和放回。</summary>
[DefaultExecutionOrder(-50)]
public class RelicInspector : MonoBehaviour
{
    [SerializeField] private RelicInspectorSettings settings;
    [SerializeField] private Transform pivot;
    [SerializeField] private Transform holdPoint;
    [SerializeField, Min(0.01f)] private float focusDistance = 0.32f;

    [SerializeField] private InputAction liftClick = new InputAction("LiftClick", InputActionType.Button, "<Mouse>/leftButton");
    [SerializeField] private InputAction rotateHold = new InputAction("RotateHold", InputActionType.Button, "<Mouse>/rightButton");
    [SerializeField] private InputAction look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
    [SerializeField] private InputAction zoom = new InputAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y");
    [SerializeField] private InputAction keyRotate = CreateKeyRotate();
    [SerializeField] private InputAction focus = CreateFocus();
    [SerializeField] private InputAction reset = new InputAction("Reset", InputActionType.Button, "<Keyboard>/space");
    [SerializeField] private InputAction point = new InputAction("Point", InputActionType.Value, "<Mouse>/position");

    private const float StopSpeed = 1f;
    private const int DragSampleCount = 3;

    private enum Transition { None, Focus, Reset, Settle }

    private Camera viewCamera;
    private Transform levelCamera;
    private Vector3 cameraHome;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private bool busy;
    private bool lifted;
    private bool blendLiftRotation;
    private float liftElapsed;
    private Quaternion liftRotation;
    private Transition transition;
    private float transitionElapsed;
    private float transitionDuration;
    private Quaternion rotationFrom;
    private Quaternion rotationTo;
    private Vector3 cameraFrom;
    private Vector3 cameraTo;
    private Vector3 settleFrom;

    private readonly Vector2[] dragAngles = new Vector2[DragSampleCount];
    private readonly float[] dragTimes = new float[DragSampleCount];
    private int dragCount;
    private int dragIndex;
    private Vector2 angularVelocity;

    public bool IsHeld => lifted && liftElapsed >= settings.LiftDuration && transition != Transition.Settle;

    public bool Busy
    {
        set
        {
            busy = value;
            if (value) StopInertia();
        }
    }

    private static InputAction CreateKeyRotate()
    {
        var action = new InputAction("KeyRotate", InputActionType.Value, expectedControlType: "Vector2");
        action.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        action.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        return action;
    }

    private static InputAction CreateFocus()
    {
        var action = new InputAction("Focus", InputActionType.Button, "<Keyboard>/f");
        action.AddBinding("<Mouse>/middleButton");
        return action;
    }

    private void Awake()
    {
        restPosition = pivot.position;
        restRotation = pivot.rotation;
    }

    private void OnEnable()
    {
        liftClick.Enable();
        rotateHold.Enable();
        look.Enable();
        zoom.Enable();
        keyRotate.Enable();
        focus.Enable();
        reset.Enable();
        point.Enable();
    }

    private void OnDisable()
    {
        liftClick.Disable();
        rotateHold.Disable();
        look.Disable();
        zoom.Disable();
        keyRotate.Disable();
        focus.Disable();
        reset.Disable();
        point.Disable();
        StopInertia();
    }

    public void Bind(Camera camera, Transform virtualCamera)
    {
        viewCamera = camera;
        if (levelCamera == null) cameraHome = virtualCamera.position;
        levelCamera = virtualCamera;
        levelCamera.position = cameraHome;
        pivot.SetPositionAndRotation(restPosition, restRotation);
        transition = Transition.None;
        lifted = false;
        Busy = false;
        StopInertia();
        Physics.SyncTransforms();
    }

    public void PresentRest()
    {
        settleFrom = pivot.position;
        StartTransition(Transition.Settle, settings.SettleDuration, restRotation, cameraHome);
    }

    private void LateUpdate()
    {
        if (viewCamera == null) return;

        Vector3 previousPosition = pivot.position;
        Quaternion previousRotation = pivot.rotation;
        Step(Time.deltaTime);
        // 关卡下一帧的射线需要命中渲染时的器物姿态。
        if (!pivot.position.Equals(previousPosition) || !pivot.rotation.Equals(previousRotation))
            Physics.SyncTransforms();
    }

    private void Step(float dt)
    {
        if (transition == Transition.None)
        {
            if (reset.WasPressedThisFrame())
            {
                blendLiftRotation = false;
                StartTransition(Transition.Reset, settings.ResetDuration, restRotation, cameraHome);
            }
            else if (focus.WasPressedThisFrame() && TryHitRelic(out RaycastHit hit))
            {
                BeginLift();
                blendLiftRotation = false;
                Vector3 targetCamera = holdPoint.position - levelCamera.forward * focusDistance;
                Vector3 toCamera = (targetCamera - holdPoint.position).normalized;
                Quaternion targetRotation = Quaternion.FromToRotation(hit.normal, toCamera) * pivot.rotation;
                StartTransition(Transition.Focus, settings.FocusDuration, targetRotation, targetCamera);
            }
            else if (!lifted && liftClick.WasPressedThisFrame()
                && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                && TryHitRelic(out _))
            {
                BeginLift();
                blendLiftRotation = false;
            }
        }

        if (transition != Transition.None)
        {
            if (transition != Transition.Settle) StepLift(dt);
            StepTransition(dt);
            return;
        }

        float scroll = zoom.ReadValue<float>();
        if (Mathf.Abs(scroll) > 0.01f) Zoom(scroll > 0f);

        Vector2 angles = ReadRotation(dt);
        if (angles != Vector2.zero)
        {
            BeginLift();
            Quaternion rotation = Quaternion.AngleAxis(-angles.x, levelCamera.up)
                * Quaternion.AngleAxis(angles.y, levelCamera.right);
            if (blendLiftRotation && liftElapsed < settings.LiftDuration)
                liftRotation = rotation * liftRotation;
            else
                pivot.rotation = rotation * pivot.rotation;
        }

        if (StepLift(dt) && blendLiftRotation)
        {
            // 随捧起逐渐应用旋转，避免快速起手时器物大幅倾入垫子。
            float turn = Mathf.InverseLerp(0.5f, 1f, liftElapsed / settings.LiftDuration);
            pivot.rotation = Quaternion.Slerp(restRotation, liftRotation, Ease(turn));
        }
    }

    private Vector2 ReadRotation(float dt)
    {
        Vector2 keys = keyRotate.ReadValue<Vector2>() * (settings.KeyRotateSpeed * dt);
        if (rotateHold.IsPressed())
        {
            Vector2 drag = look.ReadValue<Vector2>() * (settings.DegreesPerScreenHeight / Mathf.Max(1, Screen.height));
            if (!busy && dt > 0f)
            {
                dragAngles[dragIndex] = drag;
                dragTimes[dragIndex] = dt;
                dragIndex = (dragIndex + 1) % DragSampleCount;
                dragCount = Mathf.Min(dragCount + 1, DragSampleCount);
            }
            return drag + keys;
        }

        if (dragCount > 0)
        {
            Vector2 totalAngle = Vector2.zero;
            float totalTime = 0f;
            for (int i = 0; i < dragCount; i++)
            {
                totalAngle += dragAngles[i];
                totalTime += dragTimes[i];
            }

            angularVelocity = totalAngle / totalTime;
            dragCount = 0;
            dragIndex = 0;
        }

        if (angularVelocity.sqrMagnitude < StopSpeed * StopSpeed)
        {
            angularVelocity = Vector2.zero;
            return keys;
        }

        float decay = Mathf.Exp(-dt / settings.InertiaTime);
        Vector2 inertia = angularVelocity * (settings.InertiaTime * (1f - decay));
        angularVelocity *= decay;
        if (angularVelocity.sqrMagnitude < StopSpeed * StopSpeed) angularVelocity = Vector2.zero;
        return keys + inertia;
    }

    private void StopInertia()
    {
        dragCount = 0;
        dragIndex = 0;
        angularVelocity = Vector2.zero;
    }

    private void BeginLift()
    {
        if (lifted) return;

        lifted = true;
        blendLiftRotation = true;
        liftElapsed = 0f;
        liftRotation = pivot.rotation;
    }

    private bool StepLift(float dt)
    {
        if (!lifted || liftElapsed >= settings.LiftDuration) return false;

        liftElapsed = Mathf.Min(liftElapsed + dt, settings.LiftDuration);
        pivot.position = Vector3.Lerp(restPosition, holdPoint.position, Ease(liftElapsed / settings.LiftDuration));
        return true;
    }

    private void StartTransition(Transition mode, float duration, Quaternion targetRotation, Vector3 targetCamera)
    {
        StopInertia();
        transition = mode;
        transitionElapsed = 0f;
        transitionDuration = duration;
        rotationFrom = pivot.rotation;
        rotationTo = targetRotation;
        cameraFrom = levelCamera.position;
        cameraTo = targetCamera;
    }

    private void StepTransition(float dt)
    {
        transitionElapsed = Mathf.Min(transitionElapsed + dt, transitionDuration);
        float t = transitionElapsed / transitionDuration;
        levelCamera.position = Vector3.Lerp(cameraFrom, cameraTo, Ease(t));

        if (transition == Transition.Settle)
        {
            // 先在高处转正，再落下，给倒置的器物留出空间。
            pivot.rotation = Quaternion.Slerp(rotationFrom, restRotation, Ease(Mathf.Min(2f * t, 1f)));
            pivot.position = Vector3.Lerp(settleFrom, restPosition, Ease(Mathf.Max(2f * t - 1f, 0f)));
        }
        else
        {
            pivot.rotation = Quaternion.Slerp(rotationFrom, rotationTo, Ease(t));
        }

        if (t < 1f) return;
        if (transition == Transition.Settle) lifted = false;
        transition = Transition.None;
    }

    private bool TryHitRelic(out RaycastHit hit)
    {
        Ray ray = viewCamera.ScreenPointToRay(point.ReadValue<Vector2>());
        return Physics.Raycast(ray, out hit, viewCamera.farClipPlane) && hit.collider.transform.IsChildOf(pivot);
    }

    private void Zoom(bool zoomIn)
    {
        if (!zoomIn)
        {
            Vector3 next = Vector3.Lerp(levelCamera.position, cameraHome, settings.ZoomOutFraction);
            levelCamera.position = (next - cameraHome).sqrMagnitude < 0.000001f ? cameraHome : next;
            return;
        }

        Vector3 target = TryHitRelic(out RaycastHit hit) ? hit.point : pivot.position;
        Vector3 offset = target - levelCamera.position;
        float distance = offset.magnitude;
        if (distance <= settings.MinZoomDistance) return;

        float travel = Mathf.Min(distance * settings.ZoomInFraction, distance - settings.MinZoomDistance);
        levelCamera.position += offset * (travel / distance);
    }

    private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
}

