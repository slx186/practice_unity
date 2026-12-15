using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>捧起器物，在镜头空间自由旋转，并控制平移检视和完成展示。</summary>
[DefaultExecutionOrder(-50)]
public class RelicInspector : MonoBehaviour
{
    [SerializeField] private RelicInspectorSettings settings;
    [SerializeField] private Transform pivot;
    [SerializeField] private Transform holdPoint;
    [SerializeField, Min(0.01f)] private float focusDistance = 0.32f;
    [SerializeField] private bool horizontalOnly;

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

    private enum Transition { None, Focus, Reset, Showcase, Recenter }

    private Camera viewCamera;
    private Transform controlCamera;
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
    private Vector3 showcaseFrom;
    private bool showcasing;
    private bool showcaseLeftDrag;
    private bool spinning;
    private float spinElapsed;
    private float idleElapsed;

    private readonly Vector2[] dragAngles = new Vector2[DragSampleCount];
    private readonly float[] dragTimes = new float[DragSampleCount];
    private int dragCount;
    private int dragIndex;
    private Vector2 angularVelocity;
    private bool fragmentCursorLocked;
    private Vector2 fragmentCursor;

    public bool IsHeld => lifted && liftElapsed >= settings.LiftDuration;
    public bool IsRotating => rotateHold.IsPressed();
    public bool IsFragmentCursorLocked => fragmentCursorLocked;

    private bool LimitRotation => horizontalOnly && !showcasing;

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
        UnlockFragmentCursor();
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
        controlCamera = virtualCamera;
        cameraHome = virtualCamera.position;
        showcasing = false;
        showcaseLeftDrag = false;
        pivot.SetPositionAndRotation(restPosition, restRotation);
        transition = Transition.None;
        lifted = false;
        Busy = false;
        StopInertia();
        Physics.SyncTransforms();
    }

    public void BeginShowcase(Transform showcaseCamera)
    {
        UnlockFragmentCursor();
        // Cinemachine blends from the current repair-camera pose. Only the showcase camera moves now.
        controlCamera = showcaseCamera;
        cameraHome = showcaseCamera.position;
        showcaseFrom = pivot.position;
        showcasing = true;
        lifted = true;
        blendLiftRotation = false;
        liftElapsed = settings.LiftDuration;
        showcaseLeftDrag = false;
        StartTransition(Transition.Showcase, settings.ShowcaseDuration, restRotation, cameraHome);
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
        if (showcasing)
        {
            StepShowcase(dt);
            return;
        }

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
                FocusOn(hit);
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
            StepLift(dt);
            StepTransition(dt);
            return;
        }

        float scroll = zoom.ReadValue<float>();
        if (Mathf.Abs(scroll) > 0.01f) Zoom(scroll > 0f);

        Vector2 angles = ReadRotation(dt, rotateHold.IsPressed(), keyRotate.ReadValue<Vector2>());
        if (angles != Vector2.zero)
        {
            BeginLift();
            Quaternion rotation = LimitRotation
                ? Quaternion.AngleAxis(-angles.x, Vector3.up)
                : Quaternion.AngleAxis(-angles.x, controlCamera.up) * Quaternion.AngleAxis(angles.y, controlCamera.right);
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

    private void StepShowcase(float dt)
    {
        if (transition == Transition.Showcase)
        {
            StepTransition(dt);
            return;
        }

        if (!liftClick.IsPressed())
            showcaseLeftDrag = false;
        else if (liftClick.WasPressedThisFrame())
            showcaseLeftDrag = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();

        if (reset.WasPressedThisFrame())
        {
            RecenterShowcase();
            return;
        }

        float scroll = zoom.ReadValue<float>();
        bool scrolling = Mathf.Abs(scroll) > 0.01f;
        bool dragging = showcaseLeftDrag || rotateHold.IsPressed();
        Vector2 keys = keyRotate.ReadValue<Vector2>();
        bool manual = dragging || scrolling || keys != Vector2.zero;

        if (transition == Transition.Recenter)
        {
            if (!manual)
            {
                StepTransition(dt);
                return;
            }
            transition = Transition.None;
        }

        if (scrolling) Zoom(scroll > 0f);
        Vector2 angles = ReadRotation(dt, dragging, keys);
        if (angles != Vector2.zero)
        {
            Quaternion turn = Quaternion.AngleAxis(-angles.x, controlCamera.up)
                * Quaternion.AngleAxis(angles.y, controlCamera.right);
            pivot.rotation = turn * pivot.rotation;
        }

        if (manual || angles != Vector2.zero || angularVelocity != Vector2.zero)
        {
            spinning = false;
            idleElapsed = 0f;
            return;
        }

        if (!spinning)
        {
            idleElapsed += dt;
            if (idleElapsed >= settings.ShowcaseIdleDelay) RecenterShowcase();
            return;
        }

        spinElapsed = Mathf.Min(spinElapsed + dt, settings.ShowcaseSpinRamp);
        float speed = settings.ShowcaseSpinSpeed * (spinElapsed / settings.ShowcaseSpinRamp);
        pivot.Rotate(Vector3.up, speed * dt, Space.World);
    }

    private void RecenterShowcase()
    {
        // Keep the world-up twist relative to the rest pose while removing tilt.
        Quaternion relative = pivot.rotation * Quaternion.Inverse(restRotation);
        float length = Mathf.Sqrt(relative.y * relative.y + relative.w * relative.w);
        // At exactly 180 degrees of tilt every upright heading is equally close.
        Quaternion yaw = length > 0.0001f
            ? new Quaternion(0f, relative.y / length, 0f, relative.w / length)
            : Quaternion.AngleAxis(relative.eulerAngles.y, Vector3.up);
        StartTransition(Transition.Recenter, settings.ShowcaseDuration, yaw * restRotation, cameraHome);
    }

    private Vector2 ReadRotation(float dt, bool dragging, Vector2 keyInput)
    {
        if (LimitRotation)
            keyInput = keyInput.x == 0f ? Vector2.zero : new Vector2(Mathf.Sign(keyInput.x), 0f);
        Vector2 keys = keyInput * (settings.KeyRotateSpeed * dt);
        if (dragging)
        {
            Vector2 drag = look.ReadValue<Vector2>() * (settings.DegreesPerScreenHeight / Mathf.Max(1, Screen.height));
            if (LimitRotation) drag.y = 0f;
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

    public void LockFragmentCursor(Vector2 cursor)
    {
        if (fragmentCursorLocked) return;
        fragmentCursor = cursor;
        fragmentCursorLocked = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void UnlockFragmentCursor()
    {
        if (!fragmentCursorLocked) return;
        fragmentCursorLocked = false;
        Cursor.lockState = CursorLockMode.None;
        Mouse.current?.WarpCursorPosition(fragmentCursor);
        Cursor.visible = true;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) UnlockFragmentCursor();
    }

    public void BeginLift()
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
        cameraFrom = controlCamera.position;
        cameraTo = targetCamera;
    }

    private void StepTransition(float dt)
    {
        transitionElapsed = Mathf.Min(transitionElapsed + dt, transitionDuration);
        float t = transitionElapsed / transitionDuration;
        controlCamera.position = Vector3.Lerp(cameraFrom, cameraTo, Ease(t));

        if (transition == Transition.Showcase)
            pivot.position = Vector3.Lerp(showcaseFrom, holdPoint.position, Ease(t));

        pivot.rotation = Quaternion.Slerp(rotationFrom, rotationTo, Ease(t));

        if (t < 1f) return;
        if (showcasing)
        {
            spinning = true;
            spinElapsed = 0f;
            idleElapsed = 0f;
        }
        transition = Transition.None;
    }

    private bool TryHitRelic(out RaycastHit hit)
    {
        Vector2 cursor = fragmentCursorLocked ? fragmentCursor : point.ReadValue<Vector2>();
        Ray ray = viewCamera.ScreenPointToRay(cursor);
        return Physics.Raycast(ray, out hit, viewCamera.farClipPlane) && hit.collider.transform.IsChildOf(pivot);
    }

    private void FocusOn(RaycastHit hit)
    {
        if (LimitRotation)
        {
            Vector3 normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up);
            Vector3 toCamera = Vector3.ProjectOnPlane(controlCamera.position - holdPoint.position, Vector3.up);
            float yaw = Vector3.SignedAngle(normal, toCamera, Vector3.up);
            StartTransition(Transition.Focus, settings.FocusDuration,
                Quaternion.AngleAxis(yaw, Vector3.up) * pivot.rotation, controlCamera.position);
            return;
        }

        Vector3 targetCamera = holdPoint.position - controlCamera.forward * focusDistance;
        Quaternion targetRotation = Quaternion.FromToRotation(hit.normal, (targetCamera - holdPoint.position).normalized)
            * pivot.rotation;
        StartTransition(Transition.Focus, settings.FocusDuration, targetRotation, targetCamera);
    }

    private void Zoom(bool zoomIn)
    {
        if (!zoomIn)
        {
            Vector3 next = Vector3.Lerp(controlCamera.position, cameraHome, settings.ZoomOutFraction);
            controlCamera.position = (next - cameraHome).sqrMagnitude < 0.000001f ? cameraHome : next;
            return;
        }

        Vector3 target = TryHitRelic(out RaycastHit hit) ? hit.point : pivot.position;
        Vector3 offset = target - controlCamera.position;
        float distance = offset.magnitude;
        if (distance <= settings.MinZoomDistance) return;

        float travel = Mathf.Min(distance * settings.ZoomInFraction, distance - settings.MinZoomDistance);
        controlCamera.position += offset * (travel / distance);
    }

    private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
}

