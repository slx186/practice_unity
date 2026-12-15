using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>选关按钮悬停时，对应器物轻轻抬起并变亮，名字放大、细线变亮。其他器物不变。</summary>
public sealed class RelicMenuHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private Text label;
    [SerializeField] private Graphic rule;
    [Tooltip("悬停时变亮的器物")]
    [SerializeField] private Renderer[] renderers;
    [Tooltip("悬停时抬起的物体；放在垫子上的碎片不列入")]
    [SerializeField] private Transform[] lifted;

    [SerializeField, Min(0.01f)] private float duration = 0.2f;
    [Tooltip("抬起高度（米）")]
    [SerializeField, Min(0f)] private float liftHeight = 0.02f;
    [Tooltip("器物本色的亮度倍数")]
    [SerializeField, Min(1f)] private float brightness = 1.25f;
    [SerializeField, ColorUsage(false, true)] private Color glow = new Color(0.14f, 0.115f, 0.07f);
    [SerializeField, Min(1f)] private float labelScale = 1.1f;

    private MaterialPropertyBlock block;
    private Material[][] materials;
    private Vector3[] restPositions;
    private Color ruleColor;
    private bool hovered;
    private float highlight;

    private void Awake()
    {
        ruleColor = rule.color;
        block = new MaterialPropertyBlock();
        materials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++) materials[i] = renderers[i].sharedMaterials;
        restPositions = new Vector3[lifted.Length];
        for (int i = 0; i < lifted.Length; i++) restPositions[i] = lifted[i].position;
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    private void Update()
    {
        float next = Mathf.MoveTowards(highlight, hovered ? 1f : 0f, Time.unscaledDeltaTime / duration);
        if (next == highlight) return;

        highlight = next;
        Refresh();
    }

    private void OnDisable()
    {
        hovered = false;
        if (highlight == 0f) return;
        highlight = 0f;
        Refresh();
    }

    private void Refresh()
    {
        float t = Mathf.SmoothStep(0f, 1f, highlight);
        label.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, labelScale, t);
        Color color = ruleColor;
        color.a = Mathf.Lerp(ruleColor.a, 1f, t);
        rule.color = color;

        for (int i = 0; i < lifted.Length; i++)
            if (lifted[i] != null) lifted[i].position = restPositions[i] + Vector3.up * (liftHeight * t);

        float tint = Mathf.Lerp(1f, brightness, t);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            for (int slot = 0; slot < materials[i].Length; slot++)
            {
                Material material = materials[i][slot];
                Color baseColor = material.GetColor(BaseColorId);
                block.SetColor(BaseColorId, new Color(baseColor.r * tint, baseColor.g * tint, baseColor.b * tint, baseColor.a));
                block.SetColor(EmissionColorId, material.GetColor(EmissionColorId) + glow * t);
                renderers[i].SetPropertyBlock(t > 0f ? block : null, slot);
            }
        }
    }
}
