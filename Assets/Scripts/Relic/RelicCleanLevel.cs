using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>清洁关：以光标射线定位刷子，按脏迹去除量推进进度并提供刷屑和声音。</summary>
public class RelicCleanLevel : RelicLevel
{
    [SerializeField] private RelicDirtMask relic;
    [Tooltip("跟随屏幕光标的软毛刷图标")]
    [SerializeField] private RelicBrush brush;
    [SerializeField, Min(0.001f)] private float brushRadius = 0.03f;
    [Tooltip("满力范围占刷子半径的比例")]
    [SerializeField, Range(0f, 1f)] private float brushCore = 0.95f;
    [SerializeField, Min(0.01f)] private float mudRate = 6f;
    [SerializeField, Min(0.01f)] private float dustRate = 12f;
    [SerializeField, Range(0.5f, 1f)] private float completeRatio = 0.9f;
    [Tooltip("前后两帧落点超过这个距离（米）就不连成一笔")]
    [SerializeField, Min(0f)] private float maxStrokeGap = 0.04f;

    [SerializeField] private ParticleSystem mudDebris;
    [SerializeField] private ParticleSystem dustDebris;
    [SerializeField, Min(0f)] private float mudDebrisPerUnit = 12f;
    [SerializeField, Min(0f)] private float dustDebrisPerUnit = 4f;
    [SerializeField] private AudioSource scrubAudio;
    [SerializeField, Range(0f, 1f)] private float scrubVolume = 0.3f;
    [SerializeField, Min(0.001f)] private float fullSpeed = 0.3f;
    [SerializeField, Min(0f)] private float minMoveSpeed = 0.02f;
    [SerializeField, Min(0.001f)] private float speedSmoothing = 0.05f;
    [SerializeField, Min(0.001f)] private float scrubAttack = 0.06f;
    [SerializeField, Min(0.001f)] private float scrubRelease = 0.15f;

    [Tooltip("刷（按住）")]
    [SerializeField] private InputAction scrub = new InputAction("Scrub", InputActionType.Button, "<Mouse>/leftButton");
    [Tooltip("光标位置")]
    [SerializeField] private InputAction point = new InputAction("Point", InputActionType.Value, "<Mouse>/position");

    private Vector3 lastHit;
    private bool hasLastHit;
    private bool waitForScrubRelease;
    private float mudDebrisRemainder;
    private float dustDebrisRemainder;
    private float smoothedScrubSpeed;
    private readonly List<RaycastResult> uiHits = new();
    private PointerEventData pointerEvent;
    private EventSystem pointerEventSystem;

    public override float Progress => Mathf.Clamp01(relic.RemovedRatio / completeRatio);
    public override string ProgressText => $"清理进度 {Mathf.FloorToInt(relic.RemovedRatio * 100f)}%（目标 {Mathf.RoundToInt(completeRatio * 100f)}%）";

    private void OnEnable()
    {
        scrub.Enable();
        point.Enable();
    }

    private void OnDisable()
    {
        scrub.Disable();
        point.Disable();
        if (brush) brush.Hide();
        if (relic) relic.SetBrushRing(default, brushRadius, false, false);
        smoothedScrubSpeed = 0f;
        if (scrubAudio != null) scrubAudio.volume = 0f;
    }

    protected override void OnBegin()
    {
        relic.ResetDirt();
        hasLastHit = false;
        waitForScrubRelease = false;
        mudDebrisRemainder = 0f;
        dustDebrisRemainder = 0f;
    }

    private void Update()
    {
        if (ViewCamera == null) return;

        if (!IsComplete && relic.RemovedRatio >= completeRatio)
        {
            relic.PlayCompletionEffect();
            Complete();
        }

        bool isHeld = Inspector.IsHeld;
        Vector2 screenPoint = point.ReadValue<Vector2>();
        bool overUI = isHeld && !IsComplete && IsOverUI(screenPoint);
        bool scrubPressed = scrub.IsPressed();
        if (!scrubPressed || scrub.WasReleasedThisFrame()) waitForScrubRelease = false;
        if (scrubPressed && !isHeld) waitForScrubRelease = true;
        Ray ray = ViewCamera.ScreenPointToRay(screenPoint);
        RaycastHit hit = default;
        bool onRelic = isHeld && !IsComplete && !overUI
            && Physics.Raycast(ray, out hit, ViewCamera.farClipPlane)
            && relic.Owns(hit.collider);

        bool pressed = scrubPressed && !waitForScrubRelease;
        bool brushing = onRelic && pressed;
        Inspector.Busy = brushing;
        float dt = Time.deltaTime;
        relic.SetBrushRing(hit.point, brushRadius, onRelic, brushing);
        if (brush)
        {
            if (isHeld && !IsComplete && !overUI)
                brush.Show(screenPoint, ViewCamera, onRelic ? hit.point : null, pressed, brushing, dt);
            else
                brush.Hide();
        }
        if (!brushing || dt <= 0f)
        {
            hasLastHit = false;
            smoothedScrubSpeed = 0f;
            FadeAudio(0f, dt);
            return;
        }

        float moveDistance = hasLastHit ? Vector3.Distance(lastHit, hit.point) : 0f;
        Vector3 from = hasLastHit && moveDistance <= maxStrokeGap ? lastHit : hit.point;
        float mudAmount = mudRate * dt;
        float dustAmount = dustRate * dt;
        Vector2 local = relic.SampleDirt(hit.textureCoord);
        float mudOut = Mathf.Min(local.x, mudAmount);
        float dustOut = Mathf.Min(local.y, dustAmount);
        relic.Paint(from, hit.point, ray.direction, brushRadius, brushCore, mudAmount, dustAmount);
        Vector3 stroke = Vector3.ProjectOnPlane(hit.point - from, hit.normal).normalized;
        EmitDebris(mudDebris, hit, mudOut * mudDebrisPerUnit, ref mudDebrisRemainder,
            stroke * 0.3f + hit.normal * 0.11f, 0.065f);
        EmitDebris(dustDebris, hit, dustOut * dustDebrisPerUnit, ref dustDebrisRemainder,
            stroke * 0.16f + hit.normal * 0.04f, 0.035f);

        if (!hasLastHit && scrubAudio != null && scrubAudio.clip != null)
        {
            scrubAudio.volume = 0f;
            scrubAudio.timeSamples = Random.Range(0, scrubAudio.clip.samples);
        }

        float speedBlend = 1f - Mathf.Exp(-dt / speedSmoothing);
        smoothedScrubSpeed = Mathf.Lerp(smoothedScrubSpeed, moveDistance / dt, speedBlend);
        float speed01 = Mathf.InverseLerp(minMoveSpeed, fullSpeed, smoothedScrubSpeed);
        FadeAudio(scrubVolume * speed01, dt);

        lastHit = hit.point;
        hasLastHit = true;
    }

    private bool IsOverUI(Vector2 screenPoint)
    {
        var eventSystem = EventSystem.current;
        if (!eventSystem) return false;
        if (pointerEventSystem != eventSystem)
        {
            pointerEventSystem = eventSystem;
            pointerEvent = new PointerEventData(eventSystem);
        }

        // 用本帧的光标位置做 UI 检测，与刷子和器物射线使用同一位置。
        pointerEvent.position = screenPoint;
        eventSystem.RaycastAll(pointerEvent, uiHits);
        bool overUI = false;
        foreach (var hit in uiHits)
        {
            if (hit.module is not GraphicRaycaster) continue;
            overUI = true;
            break;
        }
        uiHits.Clear();
        return overUI;
    }

    private static void EmitDebris(ParticleSystem system, RaycastHit hit, float amount,
        ref float remainder, Vector3 velocity, float spread)
    {
        if (!system) return;
        float count = remainder + amount;
        int wholeCount = Mathf.FloorToInt(count);
        remainder = count - wholeCount;
        if (wholeCount == 0) return;

        var emit = new ParticleSystem.EmitParams { position = hit.point + hit.normal * 0.002f };
        for (int i = 0; i < wholeCount; i++)
        {
            emit.velocity = velocity + Random.insideUnitSphere * spread;
            system.Emit(emit, 1);
        }
    }

    private void FadeAudio(float targetVolume, float dt)
    {
        if (scrubAudio == null) return;

        float duration = targetVolume > scrubAudio.volume ? scrubAttack : scrubRelease;
        scrubAudio.volume = Mathf.MoveTowards(scrubAudio.volume, targetVolume, scrubVolume * dt / duration);
    }
}

