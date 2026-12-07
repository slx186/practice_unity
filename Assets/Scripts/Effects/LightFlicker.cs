using UnityEngine;

/// <summary>用连续噪声改变灯光强度和可选物体的本地高度，模拟火光跳动。</summary>
public class LightFlicker : MonoBehaviour
{
    [SerializeField] private Light target;
    [SerializeField] private Transform scaleTarget;
    [SerializeField, Range(0f, 1f)] private float intensityAmount = 0.15f;
    [SerializeField, Range(0f, 1f)] private float scaleAmount = 0.06f;
    [SerializeField, Min(0f)] private float speed = 6f;

    private float baseIntensity;
    private Vector3 baseScale;
    private float noiseOffset;

    private void Awake()
    {
        if (target != null) baseIntensity = target.intensity;
        if (scaleTarget != null) baseScale = scaleTarget.localScale;
        noiseOffset = Random.Range(0f, 1000f);
    }

    private void Update()
    {
        float flicker = Mathf.Clamp01(Mathf.PerlinNoise(noiseOffset, Time.time * speed)) * 2f - 1f;
        if (target != null)
            target.intensity = baseIntensity * (1f + flicker * intensityAmount);
        if (scaleTarget != null)
            scaleTarget.localScale = new Vector3(baseScale.x, baseScale.y * (1f + flicker * scaleAmount), baseScale.z);
    }

    private void OnDisable()
    {
        if (target != null) target.intensity = baseIntensity;
        if (scaleTarget != null) scaleTarget.localScale = baseScale;
    }
}
