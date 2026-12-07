using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

/// <summary>
/// 探索记忆（战争迷雾）：没去过的地方全黑，去过的地方保留（由环境光显示暗淡轮廓）。
///
/// 记录：一张覆盖地图的贴图，每格 PixelsPerCell × PixelsPerCell 个像素，alpha 1 = 没去过、0 = 去过。
///   视点（玩家的眼睛光源）到地面上某个像素之间没有被挡视线的碰撞体挡住、且在光源范围内，这个像素就算去过；
///   同时把它周围一格内属于墙的像素也揭开，所以走过的走廊两侧的墙顶会留在记忆里。只检查还没去过的像素。
/// 显示：用 URP 的 Decal Projector 按世界坐标投影。墙的正面随它前方的走廊一起显示；
///   URP Unlit 道具接收 DBuffer 贴花，没去过时会被涂黑。主角的 Spine 着色器不接收贴花。
///
/// 地图范围取自墙的 Tilemap；视点位置和范围取自拖进来的光源，都不另存一份。
/// 投影框的位置和大小在运行时按地图范围摆好（场景里只需放一个挂 Decal Projector 的物体）。
/// </summary>
public class ExplorationMap : MonoBehaviour
{
    [Tooltip("视点：玩家的眼睛光源。射线从它的位置出发，探索范围取它的 Range")]
    [SerializeField] private Light eye;
    [Tooltip("挡视线的物理层（墙所在的层）")]
    [SerializeField] private LayerMask occluders;
    [Tooltip("墙的 Tilemap：地图范围取自它，也用来判断哪些像素属于墙")]
    [SerializeField] private Tilemap walls;
    [Tooltip("投迷雾的贴花：材质用 URP 的 Decal 着色器，Base Map 运行时换成迷雾贴图")]
    [SerializeField] private DecalProjector fog;

    private const int PixelsPerCell = 2;
    // 视点移动超过这个距离（格）才重新检测
    private const float RecomputeDistance = 0.25f;
    // 投影框的厚度：从地面以下一点覆盖到墙顶以上
    private const float ProjectorDepth = 20f;

    private BoundsInt area;
    private Vector2 cellSize;
    private int width;
    private int height;
    private bool[] explored;
    private bool[] isWall;
    private Color32[] pixels;
    private Texture2D texture;
    private Material fogMaterial;
    private bool dirty;
    private Vector2 lastEye;
    private bool computed;

    /// <summary>点在眼睛光范围内，且视线没有被墙挡住时返回 true。</summary>
    public bool IsInSight(Vector2 point)
    {
        return IsInSight(point, eye.transform.position, eye.range);
    }

    private bool IsInSight(Vector2 point, Vector2 eyePos, float range)
    {
        return (point - eyePos).sqrMagnitude <= range * range
            && !Physics2D.Linecast(eyePos, point, occluders);
    }

    private void Awake()
    {
        walls.CompressBounds();
        area = walls.cellBounds;
        cellSize = walls.layoutGrid.cellSize;
        width = area.size.x * PixelsPerCell;
        height = area.size.y * PixelsPerCell;

        explored = new bool[width * height];
        isWall = new bool[width * height];
        pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int i = y * width + x;
            var cell = new Vector3Int(area.xMin + x / PixelsPerCell, area.yMin + y / PixelsPerCell, 0);
            isWall[i] = walls.HasTile(cell);
            pixels[i] = new Color32(0, 0, 0, 255);
        }

        texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "ExplorationMap"
        };
        texture.SetPixels32(pixels);
        texture.Apply();

        fogMaterial = new Material(fog.material) { name = "ExplorationFog (Instance)" };
        fogMaterial.SetTexture("Base_Map", texture);
        fog.material = fogMaterial;

        // 投影框正对地图：从地面上方往 +Z（朝地面）投，覆盖整个地图范围
        Vector3 min = walls.CellToWorld(area.min);
        Vector2 size = Vector2.Scale(new Vector2(area.size.x, area.size.y), cellSize);
        fog.transform.SetPositionAndRotation(
            new Vector3(min.x + size.x * 0.5f, min.y + size.y * 0.5f, -ProjectorDepth * 0.5f),
            Quaternion.identity);
        fog.size = new Vector3(size.x, size.y, ProjectorDepth + 1f);
        fog.pivot = Vector3.zero;
    }

    private void Update()
    {
        Vector2 eyePos = eye.transform.position;
        if (!computed || (eyePos - lastEye).sqrMagnitude > RecomputeDistance * RecomputeDistance)
        {
            computed = true;
            lastEye = eyePos;
            Reveal(eyePos, eye.range);
        }

        if (dirty)
        {
            dirty = false;
            texture.SetPixels32(pixels);
            texture.Apply();
        }
    }

    private void Reveal(Vector2 eyePos, float range)
    {
        Vector2 origin = walls.CellToWorld(area.min);
        Vector2 pixelSize = cellSize / PixelsPerCell;

        int x0 = Mathf.Max(0, Mathf.FloorToInt((eyePos.x - range - origin.x) / pixelSize.x));
        int x1 = Mathf.Min(width - 1, Mathf.CeilToInt((eyePos.x + range - origin.x) / pixelSize.x));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((eyePos.y - range - origin.y) / pixelSize.y));
        int y1 = Mathf.Min(height - 1, Mathf.CeilToInt((eyePos.y + range - origin.y) / pixelSize.y));

        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            int i = y * width + x;
            if (explored[i] || isWall[i]) continue;

            Vector2 point = origin + new Vector2((x + 0.5f) * pixelSize.x, (y + 0.5f) * pixelSize.y);
            if (!IsInSight(point, eyePos, range)) continue;

            MarkExplored(x, y);
            // 一格内的墙像素一起揭开：走廊两侧的墙顶留在记忆里
            for (int dy = -PixelsPerCell; dy <= PixelsPerCell; dy++)
            for (int dx = -PixelsPerCell; dx <= PixelsPerCell; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                if (isWall[ny * width + nx]) MarkExplored(nx, ny);
            }
        }
    }

    private void MarkExplored(int x, int y)
    {
        int i = y * width + x;
        if (explored[i]) return;
        explored[i] = true;
        pixels[i] = new Color32(0, 0, 0, 0);
        dirty = true;
    }

    private void OnDestroy()
    {
        if (texture != null) Destroy(texture);
        if (fogMaterial != null) Destroy(fogMaterial);
    }
}
