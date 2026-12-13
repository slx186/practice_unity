using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 拼接关：器物只留底座在垫子上，其余碎片摊在托盘上。按住左键拿起碎片，拖到器物上对应的缺口，
/// 光标离缺口足够近、缺口又朝着镜头时松手即拼上（碎片变绿表示能拼）；否则碎片回到托盘。碎片全部拼上即完成。
/// 拿起时碎片保持它在器物上的正确朝向，所以玩家要做的是找对缺口，并把缺口转到面前。
/// </summary>
public class RelicAssemblyLevel : RelicLevel
{
    [Tooltip("拼好的器物根节点，碎片（RelicShard）都在它下面，摆的样子就是正确位置")]
    [SerializeField] private Transform relicRoot;
    [Tooltip("托盘上放碎片的点，按顺序分配给碎片")]
    [SerializeField] private Transform[] trayPoints = new Transform[0];
    [Tooltip("松手时光标离缺口多近能拼上（占屏幕高度的比例）")]
    [SerializeField, Range(0.01f, 0.3f)] private float snapScreenRatio = 0.06f;
    [Tooltip("缺口要多正对镜头才能拼上：0 = 侧对也行，1 = 必须正对")]
    [SerializeField, Range(-1f, 1f)] private float minFacing = 0.2f;
    [Tooltip("没拼上时碎片飞回托盘的时长（秒）")]
    [SerializeField, Min(0.01f)] private float returnDuration = 0.25f;
    [Tooltip("光标指着碎片 / 拿着碎片时的高亮")]
    [SerializeField, ColorUsage(false, true)] private Color hoverColor = new Color(0.22f, 0.18f, 0.1f);
    [Tooltip("拿着的碎片可以拼上时的高亮")]
    [SerializeField, ColorUsage(false, true)] private Color snapColor = new Color(0.05f, 0.4f, 0.1f);

    [Tooltip("拿起（按住）")]
    [SerializeField] private InputAction grab = new InputAction("Grab", InputActionType.Button, "<Mouse>/leftButton");
    [Tooltip("光标位置")]
    [SerializeField] private InputAction point = new InputAction("Point", InputActionType.Value, "<Mouse>/position");

    private RelicShard[] shards = new RelicShard[0];
    private RelicShard hovered;
    private RelicShard held;
    private int looseTotal;
    private int placedCount;

    public override float Progress => looseTotal > 0 ? (float)placedCount / looseTotal : 1f;
    public override string ProgressText => $"已拼合 {placedCount}/{looseTotal} 片";

    private void OnEnable()
    {
        grab.Enable();
        point.Enable();
    }

    private void OnDisable()
    {
        grab.Disable();
        point.Disable();
    }

    protected override void OnBegin()
    {
        shards = relicRoot.GetComponentsInChildren<RelicShard>(true);
        looseTotal = 0;
        placedCount = 0;
        foreach (RelicShard shard in shards)
        {
            if (shard.IsBase) continue;
            Transform slot = trayPoints[looseTotal % trayPoints.Length];
            shard.Detach(transform);
            shard.RestAt(slot.position, shard.TargetWorldRotation);
            looseTotal++;
        }
    }

    private void Update()
    {
        if (ViewCamera == null) return;

        UpdateAssembly();
        Inspector.Busy = held != null;
    }

    private void UpdateAssembly()
    {
        if (IsComplete)
        {
            SetHovered(null);
            return;
        }

        Vector2 cursor = point.ReadValue<Vector2>();
        Ray ray = ViewCamera.ScreenPointToRay(cursor);

        if (held == null)
        {
            RelicShard over = PickShard(ray);
            SetHovered(over);
            if (over != null && grab.WasPressedThisFrame())
            {
                held = over;
                hovered = null;
            }
            return;
        }

        Vector3 target = held.TargetWorldCenter;
        var plane = new Plane(-ViewCamera.transform.forward, target);
        if (plane.Raycast(ray, out float enter))
            held.SetPoseByCenter(ray.GetPoint(enter), held.TargetWorldRotation);

        bool canSnap = CanSnap(held, cursor);
        held.SetHighlight(canSnap ? snapColor : hoverColor);
        if (grab.IsPressed()) return;

        if (canSnap)
        {
            held.Place();
            placedCount++;
            if (placedCount >= looseTotal) Complete();
        }
        else
        {
            held.SetHighlight(Color.black);
            held.ReturnToRest(returnDuration);
        }
        held = null;
    }

    private RelicShard PickShard(Ray ray)
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return null;
        if (!Physics.Raycast(ray, out RaycastHit hit, ViewCamera.farClipPlane)) return null;

        RelicShard shard = hit.collider.GetComponentInParent<RelicShard>();
        if (shard == null || shard.IsBase || shard.IsPlaced || shard.IsMoving) return null;
        return shard;
    }

    private bool CanSnap(RelicShard shard, Vector2 cursor)
    {
        Vector3 target = shard.TargetWorldCenter;
        Vector3 screen = ViewCamera.WorldToScreenPoint(target);
        if (screen.z <= 0f) return false;
        if (Vector2.Distance(screen, cursor) > snapScreenRatio * Screen.height) return false;

        Vector3 outward = shard.TargetWorldOutward;
        if (outward == Vector3.zero) return true;
        Vector3 toCamera = (ViewCamera.transform.position - target).normalized;
        return Vector3.Dot(outward, toCamera) >= minFacing;
    }

    private void SetHovered(RelicShard shard)
    {
        if (hovered == shard) return;
        if (hovered != null) hovered.SetHighlight(Color.black);
        hovered = shard;
        if (hovered != null) hovered.SetHighlight(hoverColor);
    }
}
