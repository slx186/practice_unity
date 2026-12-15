using UnityEngine;

/// <summary>将刷子图标的毛尖固定在屏幕光标上。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class RelicBrush : MonoBehaviour
{
    [SerializeField] private RectTransform icon;
    [SerializeField] private RectTransform shadow;
    [Tooltip("刷子在落点处对应的世界空间高度（米）")]
    [SerializeField, Min(0.001f)] private float worldHeight = 0.057f;
    [Tooltip("按 1080 屏高计的最小显示高度（像素）")]
    [SerializeField, Min(1f)] private float minHeight = 120f;
    [Tooltip("按 1080 屏高计的最大显示高度（像素）")]
    [SerializeField, Min(1f)] private float maxHeight = 200f;
    [Tooltip("悬停时影子的屏幕偏移（按 1080 屏高计）")]
    [SerializeField] private Vector2 hoverShadowOffset = new(-14f, -12f);
    [Tooltip("按下时影子的屏幕偏移（按 1080 屏高计）")]
    [SerializeField] private Vector2 pressedShadowOffset = new(-4f, -4f);
    [Tooltip("按压时影子偏移的过渡时间（秒）")]
    [SerializeField, Min(0.001f)] private float pressTime = 0.05f;
    [Tooltip("绕毛尖摆动的最大角度")]
    [SerializeField, Min(0f)] private float maxSwing = 10f;
    [Tooltip("刷子停止后的回正时间（秒）")]
    [SerializeField, Min(0.001f)] private float swingTime = 0.15f;
    [Tooltip("达到最大摆幅的屏幕速度（参考分辨率像素/秒）")]
    [SerializeField, Min(1f)] private float fullSwingSpeed = 600f;

    private static readonly Vector2 HandleNormal = new Vector2(1f, 1f).normalized;
    private const float ReferenceScreenHeight = 1080f;
    private RectTransform canvasRect;
    private Canvas canvas;
    private bool showing;
    private Vector2 previousPosition;
    private float brushHeight = 140f;
    private Vector2 shadowOffset;
    private float swing;

    private void Awake()
    {
        canvasRect = (RectTransform)transform;
        canvas = GetComponent<Canvas>();
        shadowOffset = hoverShadowOffset;
    }

    public void Show(Vector2 screenPoint, Camera view, Vector3? surfacePoint, bool pressed, bool brushing, float dt)
    {
        if (!isActiveAndEnabled || !icon) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 position);
        if (!showing)
        {
            showing = true;
            icon.gameObject.SetActive(true);
            Cursor.visible = false;
            previousPosition = position;
        }

        float target = 0f;
        if (brushing && dt > 0f)
        {
            float speed = Vector2.Dot(position - previousPosition, HandleNormal) / dt;
            target = Mathf.Clamp(speed / fullSwingSpeed, -1f, 1f) * maxSwing;
        }
        previousPosition = position;

        if (surfacePoint is Vector3 hit)
        {
            Vector3 upperPoint = hit + view.transform.up * worldHeight;
            float projectedHeight = view.WorldToViewportPoint(upperPoint).y - view.WorldToViewportPoint(hit).y;
            brushHeight = Mathf.Clamp(projectedHeight * ReferenceScreenHeight, minHeight, maxHeight);
        }

        // 将以 1080 屏高计的尺寸换算成当前 Canvas 的本地单位。
        float canvasUnitsPerPixel = view.pixelHeight / (ReferenceScreenHeight * canvas.scaleFactor);
        swing = Mathf.MoveTowards(swing, target, maxSwing * dt / swingTime);
        shadowOffset = Vector2.MoveTowards(shadowOffset, pressed ? pressedShadowOffset : hoverShadowOffset,
            Vector2.Distance(hoverShadowOffset, pressedShadowOffset) * dt / pressTime);
        icon.anchoredPosition = position;
        icon.localRotation = Quaternion.Euler(0f, 0f, swing);
        icon.sizeDelta = Vector2.one * (brushHeight * canvasUnitsPerPixel);
        if (shadow)
            shadow.anchoredPosition = Quaternion.Inverse(icon.localRotation) * (shadowOffset * canvasUnitsPerPixel);
    }

    public void Hide()
    {
        if (icon) icon.gameObject.SetActive(false);
        if (showing) Cursor.visible = true;
        showing = false;
        swing = 0f;
        shadowOffset = hoverShadowOffset;
    }

    private void OnDisable() => Hide();
}

