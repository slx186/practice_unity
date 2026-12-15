using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 拼接关：器物只留底座在垫子上，其余碎片摊在托盘上。按住左键拿起碎片，拖到器物上对应的缺口，
/// 光标离缺口足够近时松手即拼上（碎片变绿表示能拼），缺口在背面或侧面也可以；否则碎片回到托盘。碎片全部拼上即完成。
/// 拿起时碎片转到它在器物上的正确朝向，所以玩家要做的是找对缺口的位置。
/// </summary>
[DefaultExecutionOrder(110)]
public class RelicAssemblyLevel : RelicLevel
{
    private const float SnapDuration = 0.1f;
    private const float PickTurnDuration = 0.15f;

    [Tooltip("拼好的器物根节点，碎片（RelicShard）都在它下面，摆的样子就是正确位置")]
    [SerializeField] private Transform relicRoot;
    [Tooltip("托盘上放碎片的点，按顺序分配给碎片")]
    [SerializeField] private Transform[] trayPoints = new Transform[0];
    [Tooltip("松手时光标离缺口多近能拼上（占屏幕高度的比例）")]
    [SerializeField, Range(0.01f, 0.3f)] private float snapScreenRatio = 0.10f;
    [Tooltip("没拼上时碎片飞回托盘的时长（秒）")]
    [SerializeField, Min(0.01f)] private float returnDuration = 0.25f;
    [Tooltip("光标指着碎片 / 拿着碎片时的高亮")]
    [SerializeField, ColorUsage(false, true)] private Color hoverColor = new Color(0.22f, 0.18f, 0.1f);
    [Tooltip("拿着的碎片可以拼上时的高亮")]
    [SerializeField, ColorUsage(false, true)] private Color snapColor = new Color(0.05f, 0.4f, 0.1f);
    [Tooltip("拼上瞬间的闪光颜色，随后淡出；最后一片拼上时整件器物一起闪")]
    [SerializeField, ColorUsage(false, true)] private Color placeColor = new Color(0.5f, 0.4f, 0.2f);
    [SerializeField, Min(0.01f)] private float placeFlashDuration = 0.4f;
    [Tooltip("拼上时的瓷片轻碰声")]
    [SerializeField] private AudioSource placeAudio;

    [Tooltip("拿起（按住）")]
    [SerializeField] private InputAction grab = new InputAction("Grab", InputActionType.Button, "<Mouse>/leftButton");
    [Tooltip("光标位置")]
    [SerializeField] private InputAction point = new InputAction("Point", InputActionType.Value, "<Mouse>/position");

    private RelicShard[] shards = new RelicShard[0];
    private RelicShard hovered;
    private RelicShard held;
    private int looseTotal;
    private int placedCount;
    private Vector2 lockedCursor;
    private Vector2 displayedCenter;
    private Vector2 slideFromOffset;
    private float slideElapsed;
    private bool wasSnapping;
    private bool justUnlocked;
    private Quaternion pickRotation;
    private float pickElapsed;

    public override float Progress => looseTotal > 0 ? (float)placedCount / looseTotal : 1f;
    public override string ProgressText => $"已拼合 {placedCount}/{looseTotal} 片";

    private void OnEnable()
    {
        grab.Enable();
        point.Enable();
    }

    private void OnDisable()
    {
        Inspector.UnlockFragmentCursor();
        Inspector.Busy = false;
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

        if (IsComplete) return;

        Vector2 cursor = point.ReadValue<Vector2>();
        if (held == null)
        {
            RelicShard over = PickShard(ViewCamera.ScreenPointToRay(cursor));
            SetHovered(over);
            if (over != null && grab.WasPressedThisFrame())
            {
                held = over;
                hovered = null;
                displayedCenter = ViewCamera.WorldToScreenPoint(over.WorldCenter);
                slideFromOffset = displayedCenter - cursor;
                slideElapsed = 0f;
                pickRotation = over.transform.rotation;
                pickElapsed = 0f;
                wasSnapping = false;
                Inspector.BeginLift();
            }
        }

        Inspector.Busy = held != null;
        if (held == null) return;

        justUnlocked = false;
        if (Inspector.IsRotating && Application.isFocused)
        {
            if (!Inspector.IsFragmentCursorLocked)
            {
                lockedCursor = cursor;
                Inspector.LockFragmentCursor(cursor);
            }
        }
        else if (Inspector.IsFragmentCursorLocked)
        {
            Inspector.UnlockFragmentCursor();
            justUnlocked = true;
        }

        if (grab.IsPressed()) return;

        if (Inspector.IsFragmentCursorLocked || justUnlocked) cursor = lockedCursor;
        bool canSnap = CanSnap(held, cursor);
        Inspector.UnlockFragmentCursor();

        if (canSnap)
        {
            held.Place();
            placedCount++;
            PlayPlaceFeedback(held);
            if (placedCount >= looseTotal) Complete();
        }
        else
        {
            held.SetHighlight(Color.black);
            held.ReturnToRest(returnDuration);
        }
        held = null;
        Inspector.Busy = false;
    }

    // 用 Cinemachine 更新后的机位投影碎片，锁定和解锁时都沿用实际显示位置。
    private void LateUpdate()
    {
        if (held == null) return;

        bool locked = Inspector.IsFragmentCursorLocked;
        Vector2 cursor = locked || justUnlocked ? lockedCursor : point.ReadValue<Vector2>();
        bool canSnap = CanSnap(held, cursor);
        held.SetHighlight(canSnap ? snapColor : hoverColor);
        Vector3 target = held.TargetWorldCenter;
        if (!locked)
        {
            if (canSnap != wasSnapping || justUnlocked)
            {
                slideFromOffset = displayedCenter - cursor;
                slideElapsed = 0f;
            }
            else
            {
                slideElapsed = Mathf.Min(slideElapsed + Time.deltaTime, SnapDuration);
            }

            Vector2 targetOffset = canSnap ? (Vector2)ViewCamera.WorldToScreenPoint(target) - cursor : Vector2.zero;
            float t = Mathf.SmoothStep(0f, 1f, slideElapsed / SnapDuration);
            displayedCenter = cursor + Vector2.Lerp(slideFromOffset, targetOffset, t);
            wasSnapping = canSnap;
        }

        Ray ray = ViewCamera.ScreenPointToRay(displayedCenter);
        var plane = new Plane(-ViewCamera.transform.forward, target);
        if (plane.Raycast(ray, out float enter))
        {
            pickElapsed = Mathf.Min(pickElapsed + Time.deltaTime, PickTurnDuration);
            float turn = Mathf.SmoothStep(0f, 1f, pickElapsed / PickTurnDuration);
            held.SetPoseByCenter(ray.GetPoint(enter), Quaternion.Slerp(pickRotation, held.TargetWorldRotation, turn));
        }
    }

    private void PlayPlaceFeedback(RelicShard placed)
    {
        placeAudio.pitch = Random.Range(0.94f, 1.06f);
        placeAudio.Play();

        if (placedCount < looseTotal)
        {
            placed.Flash(placeColor, placeFlashDuration);
            return;
        }
        foreach (RelicShard shard in shards) shard.Flash(placeColor, placeFlashDuration);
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
        return screen.z > 0f && Vector2.Distance(screen, cursor) <= snapScreenRatio * Screen.height;
    }

    private void SetHovered(RelicShard shard)
    {
        if (hovered == shard) return;
        if (hovered != null) hovered.SetHighlight(Color.black);
        hovered = shard;
        if (hovered != null) hovered.SetHighlight(hoverColor);
    }
}
