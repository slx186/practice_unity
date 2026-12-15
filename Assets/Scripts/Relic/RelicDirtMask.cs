using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;

/// <summary>在 UV 遮罩中记录两层脏迹，按世界空间笔迹刷除，并回读统计剩余量。</summary>
[DisallowMultipleComponent]
public class RelicDirtMask : MonoBehaviour
{
    private const int InitPass = 0;
    private const int PaintPass = 1;
    private const int DilatePass = 2;

    private static readonly int InitialDirtId = Shader.PropertyToID("_InitialDirt");
    private static readonly int DirtMaskId = Shader.PropertyToID("_DirtMask");
    private static readonly int DirtVisibilityId = Shader.PropertyToID("_DirtVisibility");
    private static readonly int BrushRingId = Shader.PropertyToID("_BrushRing");
    private static readonly int BrushRingOpacityId = Shader.PropertyToID("_BrushRingOpacity");
    private static readonly int MudVisibleMinId = Shader.PropertyToID("_MudVisibleMin");
    private static readonly int DustVisibleMinId = Shader.PropertyToID("_DustVisibleMin");
    private static readonly int CompletionShineId = Shader.PropertyToID("_CompletionShine");
    private static readonly int CompletionShineStrengthId = Shader.PropertyToID("_CompletionShineStrength");
    private static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");
    private static readonly int BrushStartId = Shader.PropertyToID("_BrushStart");
    private static readonly int BrushEndId = Shader.PropertyToID("_BrushEnd");
    private static readonly int BrushDirId = Shader.PropertyToID("_BrushDir");
    private static readonly int BrushParamsId = Shader.PropertyToID("_BrushParams");

    [SerializeField] private Shader paintShader;
    [Tooltip("开局脏迹贴图：R 是泥垢，G 是浮尘")]
    [SerializeField] private Texture2D initialDirt;
    [SerializeField, Min(1)] private int resolution = 1024;
    [SerializeField, Min(0f)] private float mudWeight = 1f;
    [SerializeField, Min(0f)] private float dustWeight = 0.25f;
    [SerializeField, Min(0.05f)] private float readbackInterval = 0.1f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.4f;
    [SerializeField, Min(0.01f)] private float shineDuration = 0.8f;

    private Renderer target;
    private RenderTexture mask;
    private RenderTexture display;
    private Material paintMaterial;
    private CommandBuffer commands;
    private MaterialPropertyBlock block;
    private Color32[] samples;
    private double initialAmount;
    private bool hasSamples;
    private bool changed;
    private bool readbackPending;
    private int resetVersion;
    private float nextReadback;
    private float visibility = 1f;
    private int mudVisibleMin;
    private int dustVisibleMin;
    private int subMeshes;
    private Vector3 shineAxis;
    private float shineMin;
    private float shineMax;
    private float completionElapsed = -1f;
    private bool brushRingVisible;

    public float RemovedRatio { get; private set; }

    public bool Owns(Collider collider) => collider != null && collider.transform.IsChildOf(transform);

    private void Awake()
    {
        target = GetComponentInChildren<Renderer>();
        subMeshes = target.sharedMaterials.Length;
        Material material = target.sharedMaterial;
        mudVisibleMin = Mathf.CeilToInt(material.GetFloat(MudVisibleMinId) * 255f);
        dustVisibleMin = Mathf.CeilToInt(material.GetFloat(DustVisibleMinId) * 255f);
        shineAxis = target.transform.InverseTransformDirection(transform.up);
        Bounds bounds = target.localBounds;
        float center = Vector3.Dot(bounds.center, shineAxis);
        float extent = Vector3.Dot(bounds.extents,
            new Vector3(Mathf.Abs(shineAxis.x), Mathf.Abs(shineAxis.y), Mathf.Abs(shineAxis.z)));
        const float shineMargin = 0.04f;
        shineMin = center - extent - shineMargin;
        shineMax = center + extent + shineMargin;
        paintMaterial = new Material(paintShader) { hideFlags = HideFlags.HideAndDontSave };
        commands = new CommandBuffer { name = "RelicDirtMask" };
        block = new MaterialPropertyBlock();
    }

    private void OnDestroy()
    {
        if (mask != null) Destroy(mask);
        if (display != null) Destroy(display);
        Destroy(paintMaterial);
        commands?.Release();
    }

    public void ResetDirt()
    {
        if (mask == null)
        {
            // 半精度保留快帧率及刷子边缘的小幅扣减，回读时再转为 8 bit。
            mask = CreateTarget("RelicDirtMask", RenderTextureFormat.ARGBHalf);
            display = CreateTarget("RelicDirtDisplay", RenderTextureFormat.ARGB32);
            paintMaterial.SetTexture(MaskTexId, mask);
            samples = new Color32[mask.width * mask.height];
        }

        paintMaterial.SetTexture(InitialDirtId, initialDirt != null ? initialDirt : Texture2D.blackTexture);
        commands.Clear();
        commands.SetRenderTarget(mask);
        commands.ClearRenderTarget(false, true, Color.clear);
        DrawInUvSpace(InitPass);
        Dilate();
        Graphics.ExecuteCommandBuffer(commands);

        resetVersion++;
        hasSamples = false;
        initialAmount = 0;
        RemovedRatio = 0f;
        visibility = 1f;
        completionElapsed = -1f;
        SetBrushRing(default, 0f, false, false);
        changed = true;
        nextReadback = Time.time;
        ApplyToRenderer();
        RequestReadback();
    }

    public void Paint(Vector3 from, Vector3 to, Vector3 viewDirection, float radius, float core,
        float mudAmount, float dustAmount)
    {
        if (!hasSamples) return;

        paintMaterial.SetVector(BrushStartId, from);
        paintMaterial.SetVector(BrushEndId, to);
        paintMaterial.SetVector(BrushDirId, viewDirection.normalized);
        paintMaterial.SetVector(BrushParamsId, new Vector4(radius, Mathf.Min(core, 0.9999f), mudAmount, dustAmount));

        commands.Clear();
        commands.SetRenderTarget(mask);
        DrawInUvSpace(PaintPass);
        Dilate();
        Graphics.ExecuteCommandBuffer(commands);
        changed = true;
    }

    public Vector2 SampleDirt(Vector2 uv)
    {
        if (!hasSamples) return Vector2.zero;

        // UV 展开写入与 GPU 回读的原生行序配合，第 0 行对应 v = 0。
        int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * mask.width), 0, mask.width - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(uv.y * mask.height), 0, mask.height - 1);
        Color32 pixel = samples[y * mask.width + x];
        return new Vector2(pixel.r >= mudVisibleMin ? pixel.r / 255f : 0f,
            pixel.g >= dustVisibleMin ? pixel.g / 255f : 0f);
    }

    public void PlayCompletionEffect()
    {
        completionElapsed = 0f;
    }

    public void SetBrushRing(Vector3 center, float radius, bool visible, bool pressed)
    {
        if (!target || (!visible && !brushRingVisible)) return;
        brushRingVisible = visible;
        target.GetPropertyBlock(block);
        block.SetVector(BrushRingId, new Vector4(center.x, center.y, center.z, radius));
        block.SetFloat(BrushRingOpacityId, visible ? (pressed ? 0.5f : 0.3f) : 0f);
        target.SetPropertyBlock(block);
    }

    private void Update()
    {
        if (completionElapsed >= 0f)
        {
            completionElapsed += Time.deltaTime;
            visibility = 1f - Mathf.Clamp01(completionElapsed / fadeDuration);
            if (completionElapsed >= fadeDuration + shineDuration) completionElapsed = -1f;
            ApplyToRenderer();
        }

        RequestReadback();
    }

    private void RequestReadback()
    {
        if (!changed || readbackPending || Time.time < nextReadback) return;

        changed = false;
        readbackPending = true;
        nextReadback = Time.time + readbackInterval;
        int version = resetVersion;
        AsyncGPUReadback.Request(mask, 0, GraphicsFormat.R8G8B8A8_UNorm, request => OnReadback(request, version));
    }

    private void OnReadback(AsyncGPUReadbackRequest request, int version)
    {
        if (this == null) return;

        readbackPending = false;
        if (version != resetVersion) return;
        if (request.hasError)
        {
            changed = true;
            return;
        }

        request.GetData<Color32>().CopyTo(samples);
        long mud = 0;
        long dust = 0;
        foreach (Color32 pixel in samples)
        {
            if (pixel.b < 128) continue;

            if (pixel.r >= mudVisibleMin) mud += pixel.r;
            if (pixel.g >= dustVisibleMin) dust += pixel.g;
        }

        double remaining = mud * (double)mudWeight + dust * (double)dustWeight;
        if (!hasSamples)
        {
            initialAmount = remaining;
            hasSamples = true;
        }

        RemovedRatio = initialAmount > 0 ? Mathf.Clamp01((float)(1 - remaining / initialAmount)) : 1f;
    }

    private RenderTexture CreateTarget(string targetName, RenderTextureFormat format)
    {
        var texture = new RenderTexture(resolution, resolution, 0, format, RenderTextureReadWrite.Linear)
        {
            name = targetName,
            useMipMap = false,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.Create();
        return texture;
    }

    private void DrawInUvSpace(int pass)
    {
        for (int i = 0; i < subMeshes; i++)
            commands.DrawRenderer(target, paintMaterial, i, pass);
    }

    private void Dilate()
    {
        commands.SetRenderTarget(display);
        commands.DrawProcedural(Matrix4x4.identity, paintMaterial, DilatePass, MeshTopology.Triangles, 3);
    }

    private void ApplyToRenderer()
    {
        target.GetPropertyBlock(block);
        block.SetTexture(DirtMaskId, display);
        block.SetFloat(DirtVisibilityId, visibility);
        float shineProgress = Mathf.Clamp01((completionElapsed - fadeDuration) / shineDuration);
        float height = Mathf.Lerp(shineMin, shineMax, shineProgress);
        block.SetVector(CompletionShineId, new Vector4(shineAxis.x, shineAxis.y, shineAxis.z, height));
        block.SetFloat(CompletionShineStrengthId, completionElapsed >= fadeDuration ? 1f : 0f);
        target.SetPropertyBlock(block);
    }
}

