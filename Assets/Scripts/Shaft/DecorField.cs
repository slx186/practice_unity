using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 墙外装饰：在场景里两个标记点之间的横向范围内随机摆放装饰（水晶等），
/// 跟随平台层速度 × 倍率向上移动，升过回收线就回收，在生成线下方补新的。
/// 种类、横向位置、竖向间距、是否翻转都随机，打破墙面底图固定周期循环带来的重复感。
/// 外观（排序、颜色、材质）以子物体里的样板 SpriteRenderer 为准；竖向范围沿用平台的生成线和回收线。
/// </summary>
public class DecorField : MonoBehaviour
{
    [Tooltip("提供速度的平台层")]
    [SerializeField] private RisingPlatforms platforms;
    [Tooltip("相对平台上升速度的倍率：与墙在同一平面时用 1")]
    [SerializeField, Min(0f)] private float speedMultiplier = 1f;

    [Header("外观")]
    [Tooltip("装饰外观样板（排序、颜色、材质），本身保持隐藏，生成时复制它")]
    [SerializeField] private SpriteRenderer template;
    [Tooltip("可出现的装饰贴图，每次随机选一张")]
    [SerializeField] private Sprite[] sprites;
    [Tooltip("勾选后每个装饰随机水平翻转，增加变化")]
    [SerializeField] private bool randomFlip = true;

    [Header("范围")]
    [Tooltip("装饰中心的横向范围：在这两个标记点的 x 之间随机")]
    [SerializeField] private Transform left;
    [SerializeField] private Transform right;
    [Tooltip("最下面的装饰高过这条线时，在它下方补新装饰")]
    [SerializeField] private Transform spawnLine;
    [Tooltip("装饰整个升过这条线即回收")]
    [SerializeField] private Transform recycleLine;

    [Header("密度")]
    [Tooltip("相邻两个装饰的最小竖向间距（单位）")]
    [SerializeField, Min(0.1f)] private float gapMin = 2.5f;
    [Tooltip("相邻两个装饰的最大竖向间距（单位）")]
    [SerializeField, Min(0.1f)] private float gapMax = 5f;

    private readonly List<SpriteRenderer> live = new List<SpriteRenderer>();
    private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
    private float lowestY;

    private void Start()
    {
        template.gameObject.SetActive(false);
        // 开局从回收线往下铺满，画面一开始就有装饰
        lowestY = recycleLine.position.y;
        FillBelow();
    }

    private void Update()
    {
        float dy = platforms.CurrentSpeed * speedMultiplier * Time.deltaTime;
        if (dy != 0f)
        {
            foreach (SpriteRenderer sr in live)
                sr.transform.position += Vector3.up * dy;
            lowestY += dy;
        }
        RecycleAbove();
        FillBelow();
    }

    private void FillBelow()
    {
        while (lowestY > spawnLine.position.y)
        {
            lowestY -= Random.Range(gapMin, gapMax);
            Spawn(lowestY);
        }
    }

    private void RecycleAbove()
    {
        float limit = recycleLine.position.y;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            SpriteRenderer sr = live[i];
            if (sr.bounds.min.y <= limit) continue;
            live.RemoveAt(i);
            sr.gameObject.SetActive(false);
            pool.Push(sr);
        }
    }

    private void Spawn(float y)
    {
        SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : Instantiate(template, transform);
        sr.sprite = sprites[Random.Range(0, sprites.Length)];
        sr.flipX = randomFlip && Random.value < 0.5f;
        sr.transform.position = new Vector3(Random.Range(left.position.x, right.position.x), y, 0f);
        sr.gameObject.SetActive(true);
        live.Add(sr);
    }
}
