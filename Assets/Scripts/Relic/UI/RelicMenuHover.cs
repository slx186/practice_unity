using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>选关按钮悬停时提亮对应器物，并压暗另一件器物。</summary>
public sealed class RelicMenuHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float Duration = 0.15f;
    private static readonly Color DefaultLabel = new Color32(168, 168, 168, 255);
    private static readonly Color WarmEmission = new Color(0.10f, 0.08f, 0.045f);
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private Text label;
    [SerializeField] private Graphic rule;
    [SerializeField] private RelicMenuHover other;
    [SerializeField] private Renderer[] renderers;

    private MaterialPropertyBlock block;
    private Material[][] materials;
    private Color ruleColor;
    private bool hovered;
    private float highlight;
    private float dim;

    private void Awake()
    {
        ruleColor = rule.color;
        block = new MaterialPropertyBlock();
        materials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++) materials[i] = renderers[i].sharedMaterials;
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    private void Update()
    {
        float step = Time.unscaledDeltaTime / Duration;
        float nextHighlight = Mathf.MoveTowards(highlight, hovered ? 1f : 0f, step);
        float nextDim = Mathf.MoveTowards(dim, !hovered && other.hovered ? 1f : 0f, step);
        if (nextHighlight == highlight && nextDim == dim) return;

        highlight = nextHighlight;
        dim = nextDim;
        Refresh();
    }

    private void OnDisable()
    {
        hovered = false;
        highlight = 0f;
        dim = 0f;
        Refresh();
    }

    private void Refresh()
    {
        float light = Mathf.SmoothStep(0f, 1f, highlight);
        float tint = Mathf.SmoothStep(1f, 0.6f, dim);
        label.color = Color.Lerp(DefaultLabel, Color.white, light);
        ruleColor.a = Mathf.Lerp(0.35f, 1f, light);
        rule.color = ruleColor;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            for (int slot = 0; slot < materials[i].Length; slot++)
            {
                Material material = materials[i][slot];
                Color baseColor = material.GetColor(BaseColorId);
                Color emission = material.GetColor(EmissionColorId);
                block.SetColor(BaseColorId, new Color(baseColor.r * tint, baseColor.g * tint, baseColor.b * tint, baseColor.a));
                block.SetColor(EmissionColorId, emission + WarmEmission * light);
                renderer.SetPropertyBlock(highlight > 0f || dim > 0f ? block : null, slot);
            }
        }
    }
}
