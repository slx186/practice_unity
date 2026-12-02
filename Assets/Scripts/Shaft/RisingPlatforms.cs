using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 平台层：所有平台挂在本节点下，本节点作为运动学刚体整体匀速上升，站在平台上的角色由物理托着走。
/// 平台的尺寸、碰撞、效果全部由平台 prefab 自身决定；上升速度、间距、出现哪种平台由当前难度阶段决定（由 ShaftGame 设置）。
/// 生成范围由场景里摆放的墙和两条标记线决定：最下面一块平台高过 spawnLine 就往下补一块，平台升过 recycleLine 就回收进对象池。
/// 场景里预先摆在本节点下的平台（如起始平台）同样参与上升和回收。禁用本组件即停止上升和生成。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class RisingPlatforms : MonoBehaviour
{
    [Tooltip("新平台的水平位置在两面墙的内侧之间随机")]
    [SerializeField] private Collider2D leftWall;
    [SerializeField] private Collider2D rightWall;
    [Tooltip("最下面一块平台高过这条线时，在它下方补新平台")]
    [SerializeField] private Transform spawnLine;
    [Tooltip("平台升过这条线即回收")]
    [SerializeField] private Transform recycleLine;

    /// <summary>当前难度阶段，决定上升速度、间距和出现哪种平台。</summary>
    public ShaftConfig.Stage Stage { get; set; }
    /// <summary>是否在上升（开局前静止）。</summary>
    public bool Rising { get; set; }
    /// <summary>当前实际上升速度：开局前、停用（死亡）时为 0。墙和背景的滚动跟随这个速度。</summary>
    public float CurrentSpeed => enabled && Rising ? Stage.riseSpeed : 0f;
    /// <summary>每有一块平台升过回收线触发一次。</summary>
    public event Action PlatformPassed;

    private readonly List<Transform> live = new List<Transform>();
    private readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
    private readonly Dictionary<GameObject, GameObject> prefabOf = new Dictionary<GameObject, GameObject>();
    private Rigidbody2D body;
    private Transform lowest;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeSelf) continue;
            live.Add(child);
            if (lowest == null || child.position.y < lowest.position.y)
                lowest = child;
        }
    }

    private void FixedUpdate()
    {
        if (Rising)
            body.MovePosition(body.position + Vector2.up * (Stage.riseSpeed * Time.fixedDeltaTime));
    }

    private void Update()
    {
        FillBelow();
        RecycleAbove();
    }

    private void FillBelow()
    {
        while (lowest.position.y > spawnLine.position.y)
            lowest = Spawn(Stage.PickPlatform(), lowest.position.y - Stage.PickGap());
    }

    private void RecycleAbove()
    {
        float limit = recycleLine.position.y;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            Transform t = live[i];
            if (t.position.y <= limit) continue;
            live.RemoveAt(i);
            GameObject go = t.gameObject;
            if (prefabOf.TryGetValue(go, out GameObject prefab))
            {
                go.SetActive(false);
                pools[prefab].Push(go);
            }
            else
            {
                Destroy(go); // 场景里预先摆的平台不进池
            }
            PlatformPassed?.Invoke();
        }
    }

    private Transform Spawn(GameObject prefab, float y)
    {
        if (!pools.TryGetValue(prefab, out Stack<GameObject> pool))
            pools[prefab] = pool = new Stack<GameObject>();

        GameObject go;
        if (pool.Count > 0)
        {
            go = pool.Pop();
        }
        else
        {
            go = Instantiate(prefab, transform);
            prefabOf[go] = prefab;
        }

        // 先激活再量尺寸：未激活物体的碰撞框包围盒无效。
        // 平台宽度取自它自己的碰撞框（平台的物理大小），保证整块落在两墙之间
        go.SetActive(true);
        Transform t = go.transform;
        float halfWidth = go.GetComponent<Collider2D>().bounds.extents.x;
        float minX = leftWall.bounds.max.x + halfWidth;
        float maxX = rightWall.bounds.min.x - halfWidth;
        t.position = new Vector3(UnityEngine.Random.Range(minX, maxX), y, 0f);

        live.Add(t);
        return t;
    }
}
