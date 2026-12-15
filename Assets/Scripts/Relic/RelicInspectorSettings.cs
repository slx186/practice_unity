using UnityEngine;
using UnityEngine.Serialization;

/// <summary>两关共用的检视手感参数。</summary>
[CreateAssetMenu(menuName = "Relic/Inspector Settings", fileName = "RelicInspectorSettings")]
public class RelicInspectorSettings : ScriptableObject
{
    [SerializeField, Min(0f)] private float degreesPerScreenHeight = 180f;
    [SerializeField, Min(0.01f)] private float inertiaTime = 0.15f;
    [SerializeField, Min(0f)] private float keyRotateSpeed = 120f;
    [SerializeField, Min(0.01f)] private float liftDuration = 0.25f;
    [FormerlySerializedAs("settleDuration")]
    [SerializeField, Min(0.01f)] private float showcaseDuration = 0.8f;
    [SerializeField, Min(0f)] private float showcaseSpinSpeed = 12f;
    [SerializeField, Min(0.01f)] private float showcaseSpinRamp = 1f;
    [SerializeField, Min(0f)] private float showcaseIdleDelay = 3f;
    [SerializeField, Min(0.01f)] private float focusDuration = 0.35f;
    [SerializeField, Min(0.01f)] private float resetDuration = 0.3f;
    [SerializeField, Range(0f, 1f)] private float zoomInFraction = 0.2f;
    [SerializeField, Min(0.01f)] private float minZoomDistance = 0.1f;
    [SerializeField, Range(0f, 1f)] private float zoomOutFraction = 0.25f;

    public float DegreesPerScreenHeight => degreesPerScreenHeight;
    public float InertiaTime => inertiaTime;
    public float KeyRotateSpeed => keyRotateSpeed;
    public float LiftDuration => liftDuration;
    public float ShowcaseDuration => showcaseDuration;
    public float ShowcaseSpinSpeed => showcaseSpinSpeed;
    public float ShowcaseSpinRamp => showcaseSpinRamp;
    public float ShowcaseIdleDelay => showcaseIdleDelay;
    public float FocusDuration => focusDuration;
    public float ResetDuration => resetDuration;
    public float ZoomInFraction => zoomInFraction;
    public float MinZoomDistance => minZoomDistance;
    public float ZoomOutFraction => zoomOutFraction;
}
