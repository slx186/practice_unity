using System.Collections;
using UnityEngine;

/// <summary>
/// 器物的一块碎片。prefab 里拼好的样子就是正确位置：Awake 时记下自己相对父节点（器物根）的位置和朝向。
/// 碎片的中心取自模型的渲染包围盒，拿起、摆放都以中心对准，不另存尺寸。
/// 高亮通过材质的 _EmissionColor 实现。
/// </summary>
public class RelicShard : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Tooltip("底座：开局留在原位，不能拿起")]
    [SerializeField] private bool isBase;

    private Transform home;
    private Vector3 targetLocalPosition;
    private Quaternion targetLocalRotation;
    private Vector3 localCenter;
    private Vector3 homeCenter;
    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private Vector3 restCenter;
    private Quaternion restRotation;
    private Coroutine moving;

    public bool IsBase => isBase;
    public bool IsPlaced { get; private set; } = true;
    public bool IsMoving => moving != null;

    /// <summary>碎片中心当前的世界坐标。</summary>
    public Vector3 WorldCenter => transform.TransformPoint(localCenter);
    /// <summary>正确位置上碎片中心的世界坐标（跟随器物转动）。</summary>
    public Vector3 TargetWorldCenter => home.TransformPoint(homeCenter);
    /// <summary>正确位置上碎片的世界朝向。</summary>
    public Quaternion TargetWorldRotation => home.rotation * targetLocalRotation;

    private void Awake()
    {
        home = transform.parent;
        targetLocalPosition = transform.localPosition;
        targetLocalRotation = transform.localRotation;
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();

        Vector3 center = WorldBounds().center;
        localCenter = transform.InverseTransformPoint(center);
        homeCenter = home.InverseTransformPoint(center);
    }

    /// <summary>从器物上取下，挂到 looseParent 下（不跟转台转）。</summary>
    public void Detach(Transform looseParent)
    {
        transform.SetParent(looseParent, true);
        IsPlaced = false;
    }

    /// <summary>以朝向 rotation 平放在 groundPoint 上，并记为休息位置。</summary>
    public void RestAt(Vector3 groundPoint, Quaternion rotation)
    {
        SetPoseByCenter(groundPoint, rotation);
        float lift = groundPoint.y - WorldBounds().min.y + 0.002f;
        transform.position += Vector3.up * lift;
        restCenter = transform.TransformPoint(localCenter);
        restRotation = rotation;
    }

    /// <summary>让碎片中心位于 center，朝向为 rotation。</summary>
    public void SetPoseByCenter(Vector3 center, Quaternion rotation)
    {
        transform.rotation = rotation;
        transform.position += center - transform.TransformPoint(localCenter);
    }

    public void ReturnToRest(float duration)
    {
        StopMoving();
        moving = StartCoroutine(MoveTo(restCenter, restRotation, duration));
    }

    /// <summary>装回正确位置。</summary>
    public void Place()
    {
        StopMoving();
        transform.SetParent(home, false);
        transform.localPosition = targetLocalPosition;
        transform.localRotation = targetLocalRotation;
        IsPlaced = true;
        SetHighlight(Color.black);
    }

    public void SetHighlight(Color color)
    {
        foreach (Renderer target in renderers)
        {
            target.GetPropertyBlock(block);
            block.SetColor(EmissionColorId, color);
            target.SetPropertyBlock(block);
        }
    }

    /// <summary>亮一下再淡出。</summary>
    public void Flash(Color color, float duration) => StartCoroutine(FlashRoutine(color, duration));

    private IEnumerator FlashRoutine(Color color, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetHighlight(Color.Lerp(color, Color.black, Mathf.SmoothStep(0f, 1f, t / duration)));
            yield return null;
        }
        SetHighlight(Color.black);
    }

    private void StopMoving()
    {
        if (moving == null) return;
        StopCoroutine(moving);
        moving = null;
    }

    private IEnumerator MoveTo(Vector3 center, Quaternion rotation, float duration)
    {
        Vector3 startCenter = transform.TransformPoint(localCenter);
        Quaternion startRotation = transform.rotation;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            SetPoseByCenter(Vector3.Lerp(startCenter, center, k), Quaternion.Slerp(startRotation, rotation, k));
            yield return null;
        }
        SetPoseByCenter(center, rotation);
        moving = null;
    }

    private Bounds WorldBounds()
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }
}
