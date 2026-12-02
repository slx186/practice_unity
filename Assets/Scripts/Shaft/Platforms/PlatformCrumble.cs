using System.Collections;
using UnityEngine;

/// <summary>
/// 易碎平台：角色落上来后先抖动一段时间，然后碎掉（碰撞和外观一起关掉，播放同节点 AudioSource 上的音效），角色随之掉落。
/// 抖动只作用于图像节点，不动碰撞框，站在上面的角色不受影响。平台被对象池重新启用时恢复原状。
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class PlatformCrumble : PlatformEffect
{
    [Tooltip("落上去后多久碎掉（秒），这段时间内平台抖动")]
    [SerializeField, Min(0f)] private float delay = 0.4f;
    [Tooltip("抖动的图像节点（只抖图，不动碰撞）")]
    [SerializeField] private Transform visual;
    [Tooltip("抖动幅度（单位）")]
    [SerializeField, Min(0f)] private float shakeAmplitude = 0.05f;

    private Collider2D platformCollider;
    private Renderer[] renderers;
    private AudioSource sound;
    private Vector3 visualOrigin;
    private bool crumbling;

    private void Awake()
    {
        platformCollider = GetComponent<Collider2D>();
        renderers = GetComponentsInChildren<Renderer>();
        sound = GetComponent<AudioSource>();
        visualOrigin = visual.localPosition;
    }

    private void OnEnable()
    {
        crumbling = false;
        visual.localPosition = visualOrigin;
        platformCollider.enabled = true;
        foreach (Renderer r in renderers) r.enabled = true;
    }

    protected override void OnLanded(Rigidbody2D character)
    {
        if (crumbling) return;
        crumbling = true;
        StartCoroutine(Crumble());
    }

    private IEnumerator Crumble()
    {
        for (float t = 0f; t < delay; t += Time.deltaTime)
        {
            visual.localPosition = visualOrigin + Vector3.right * Random.Range(-shakeAmplitude, shakeAmplitude);
            yield return null;
        }
        visual.localPosition = visualOrigin;
        platformCollider.enabled = false;
        foreach (Renderer r in renderers) r.enabled = false;
        sound.Play();
    }
}
