using UnityEngine;

/// <summary>
/// 循环滚动：挂在纵向无缝平铺的贴图节点上（SpriteRenderer 的 Draw Mode = Tiled），
/// 以"平台层当前上升速度 × 倍率"向上移动，每移动一块贴图的高度就退回一块，形成无限向上滚动的效果。
/// 平台层停住（开局前、暂停、死亡）时随之停住；难度提速时自动跟着变快。
/// 贴图高度需不小于"画面高度 + 2 块贴图高度"，否则滚动时边缘会露出来。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ScrollingLoop : MonoBehaviour
{
    [Tooltip("提供速度的平台层")]
    [SerializeField] private RisingPlatforms platforms;
    [Tooltip("相对平台上升速度的倍率：墙用 1（与平台同步），远景背景小于 1（产生纵深感）")]
    [SerializeField, Min(0f)] private float speedMultiplier = 1f;

    private Vector3 origin;
    private float tileHeight;
    private float offset;

    private void Awake()
    {
        origin = transform.localPosition;
        tileHeight = GetComponent<SpriteRenderer>().sprite.bounds.size.y;
    }

    private void Update()
    {
        offset = Mathf.Repeat(offset + platforms.CurrentSpeed * speedMultiplier * Time.deltaTime, tileHeight);
        transform.localPosition = origin + Vector3.up * offset;
    }
}
