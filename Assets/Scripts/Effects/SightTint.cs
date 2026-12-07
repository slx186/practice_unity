using UnityEngine;

/// <summary>根据共享视线判定，在原色和记忆色之间渐变。未探索区域由贴花涂黑。</summary>
public class SightTint : MonoBehaviour
{
    [SerializeField] private ExplorationMap map;
    [SerializeField] private Renderer[] renderers = System.Array.Empty<Renderer>();
    [SerializeField] private Color visibleColor = Color.white;
    [SerializeField] private Color memoryColor = new Color(0.32f, 0.36f, 0.48f, 1f);
    [SerializeField, Min(0f)] private float fadeTime = 0.25f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private MaterialPropertyBlock properties;
    private float visibility;

    public bool AlwaysVisible { get; set; }

    private void Awake()
    {
        properties = new MaterialPropertyBlock();
        ApplyColor(memoryColor);
    }

    private void Update()
    {
        bool visible = AlwaysVisible || (map != null && map.IsInSight(transform.position));
        float target = visible ? 1f : 0f;
        if (visibility == target) return;

        visibility = fadeTime > 0f
            ? Mathf.MoveTowards(visibility, target, Time.deltaTime / fadeTime)
            : target;
        ApplyColor(Color.Lerp(memoryColor, visibleColor, visibility));
    }

    private void ApplyColor(Color color)
    {
        foreach (Renderer target in renderers)
        {
            target.GetPropertyBlock(properties);
            properties.SetColor(BaseColor, color);
            target.SetPropertyBlock(properties);
        }
    }
}
