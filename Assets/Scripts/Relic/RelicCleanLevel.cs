using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>清洁关：以光标射线定位刷子，按脏迹去除量推进进度并提供刷屑和声音。</summary>
public class RelicCleanLevel : RelicLevel
{
    [SerializeField] private RelicDirtMask relic;
    [Tooltip("刷子范围的显示物体（不能带碰撞体），缩放会被设为刷子直径")]
    [SerializeField] private Transform brushCursor;
    [SerializeField, Min(0.001f)] private float brushRadius = 0.025f;
    [Tooltip("满力范围占刷子半径的比例")]
    [SerializeField, Range(0f, 1f)] private float brushCore = 0.8f;
    [SerializeField, Min(0.01f)] private float mudRate = 1.5f;
    [SerializeField, Min(0.01f)] private float dustRate = 6f;
    [SerializeField, Range(0.5f, 1f)] private float completeRatio = 0.9f;
    [Tooltip("前后两帧落点超过这个距离（米）就不连成一笔")]
    [SerializeField, Min(0f)] private float maxStrokeGap = 0.04f;

    [SerializeField] private ParticleSystem debris;
    [SerializeField, Min(0f)] private float mudDebrisPerUnit = 400f;
    [SerializeField, Min(0f)] private float dustDebrisPerUnit = 150f;
    [SerializeField] private Color mudDebrisColor = new Color32(122, 90, 54, 255);
    [SerializeField] private Color dustDebrisColor = new Color32(176, 168, 152, 255);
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
    private float debrisRemainder;
    private float smoothedScrubSpeed;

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
        brushCursor.gameObject.SetActive(false);
        smoothedScrubSpeed = 0f;
        if (scrubAudio != null) scrubAudio.volume = 0f;
    }

    protected override void OnBegin()
    {
        relic.ResetDirt();
        hasLastHit = false;
        waitForScrubRelease = false;
        debrisRemainder = 0f;
    }

    private void Update()
    {
        if (ViewCamera == null) return;

        if (!IsComplete && relic.RemovedRatio >= completeRatio)
        {
            relic.FadeOutRemaining();
            Complete();
        }

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool isHeld = Inspector.IsHeld;
        bool scrubPressed = scrub.IsPressed();
        if (!scrubPressed || scrub.WasReleasedThisFrame()) waitForScrubRelease = false;
        if (scrubPressed && !isHeld) waitForScrubRelease = true;
        Ray ray = ViewCamera.ScreenPointToRay(point.ReadValue<Vector2>());
        RaycastHit hit = default;
        bool onRelic = isHeld && !IsComplete && !overUI
            && Physics.Raycast(ray, out hit, ViewCamera.farClipPlane)
            && relic.Owns(hit.collider);

        brushCursor.gameObject.SetActive(onRelic);
        if (onRelic)
        {
            brushCursor.position = hit.point;
            brushCursor.localScale = Vector3.one * (brushRadius * 2f);
        }

        bool brushing = onRelic && scrubPressed && !waitForScrubRelease;
        Inspector.Busy = brushing;
        float dt = Time.deltaTime;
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
        EmitDebris(hit, mudOut, dustOut);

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

    private void EmitDebris(RaycastHit hit, float mudOut, float dustOut)
    {
        if (debris == null) return;

        float mudCount = mudOut * mudDebrisPerUnit;
        float dustCount = dustOut * dustDebrisPerUnit;
        float count = debrisRemainder + mudCount + dustCount;
        int wholeCount = Mathf.FloorToInt(count);
        debrisRemainder = count - wholeCount;
        if (wholeCount == 0) return;

        var emit = new ParticleSystem.EmitParams
        {
            position = hit.point + hit.normal * 0.002f,
            startColor = mudCount >= dustCount ? mudDebrisColor : dustDebrisColor,
        };

        for (int i = 0; i < wholeCount; i++)
        {
            emit.velocity = hit.normal * 0.15f + Random.insideUnitSphere * 0.1f;
            debris.Emit(emit, 1);
        }
    }

    private void FadeAudio(float targetVolume, float dt)
    {
        if (scrubAudio == null) return;

        float duration = targetVolume > scrubAudio.volume ? scrubAttack : scrubRelease;
        scrubAudio.volume = Mathf.MoveTowards(scrubAudio.volume, targetVolume, scrubVolume * dt / duration);
    }
}

