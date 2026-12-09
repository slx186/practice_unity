using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>在游荡、追击、追踪和搜索之间切换，并沿路径驱动鬼的移动。</summary>
[RequireComponent(typeof(TopDownMovement), typeof(Rigidbody))]
[RequireComponent(typeof(MazeGhostSenses), typeof(CapsuleCollider))]
public class MazeGhostBrain : MonoBehaviour
{
    public enum State { Roam, Chase, Track, Search }

    [Header("场景引用")]
    [SerializeField] private GridPathfinder pathfinder;
    [SerializeField] private MazeGame game;

    [Header("速度")]
    [Tooltip("游荡和搜索速度占追击速度的比例")]
    [SerializeField, Range(0.1f, 1f)] private float roamSpeedScale = 0.5f;
    [Tooltip("每点燃一个火把，累加到速度倍率上的数值")]
    [SerializeField, Min(0f)] private float speedBonusPerTorch = 0.05f;

    [Header("游荡")]
    [Tooltip("游荡目的地到玩家的最小路径距离（格）")]
    [SerializeField, Min(0)] private int roamMinDistance = 12;
    [Tooltip("喘息期外游荡目的地到玩家的最大路径距离（格）")]
    [SerializeField, Min(0)] private int roamMaxDistance = 30;
    [Tooltip("搜索结束后放宽游荡目的地距离上限的时长（秒）")]
    [SerializeField, Min(0f)] private float relaxDuration = 15f;

    [Header("搜索")]
    [Tooltip("搜索目的地到搜索中心的最大路径距离（格）")]
    [SerializeField, Min(0)] private int searchRadius = 6;
    [Tooltip("一次搜索的总时长，包含前往搜索中心的时间（秒）")]
    [SerializeField, Min(0f)] private float searchDuration = 10f;

    private const float ArrivalDistance = 0.15f;
    private const float StuckDistance = 0.1f;
    private const float StuckTime = 1f;
    private const float RepathInterval = 0.3f;
    // 扫掠半径取碰撞体 X、Z 半轴中较大的一个，再减去余量，避免从重叠墙体开始。
    private const float StraightenSkin = 0.1f;

    private readonly List<Vector3> route = new List<Vector3>();
    private readonly Dictionary<Vector2Int, int> distances = new Dictionary<Vector2Int, int>();
    private readonly List<Vector2Int> candidates = new List<Vector2Int>();
    private readonly List<Vector2Int> searchDestinations = new List<Vector2Int>();
    private MazeGhostSenses senses;
    private TopDownMovement motor;
    private Rigidbody body;
    private CapsuleCollider bodyCollider;
    private float straightenRadius;
    private int waypoint;
    private Vector3 destination;
    private float repathRemaining;
    private float searchRemaining;
    private float relaxRemaining;
    private Vector3 lastMovingPosition;
    private float stuckElapsed;
    private bool following;

    public State CurrentState { get; private set; }
    public event Action Caught;
    public event Action<State> StateChanged;
    public event Action Spawned;

    private void Awake()
    {
        senses = GetComponent<MazeGhostSenses>();
        motor = GetComponent<TopDownMovement>();
        body = GetComponent<Rigidbody>();
        bodyCollider = GetComponent<CapsuleCollider>();
        Vector3 extents = bodyCollider.bounds.extents;
        straightenRadius = Mathf.Max(0f, Mathf.Max(extents.x, extents.z) - StraightenSkin);
    }

    public void Spawn(Transform[] spawns)
    {
        pathfinder.GetDistances(senses.PlayerPosition, int.MaxValue, distances);
        Transform farthest = spawns[0];
        int farthestDistance = -1;
        foreach (Transform spawn in spawns)
        {
            if (!distances.TryGetValue(pathfinder.WorldToCell(spawn.position), out int distance) ||
                distance <= farthestDistance) continue;

            farthest = spawn;
            farthestDistance = distance;
        }

        // 两个都设：刚体位置要到下一次物理步才同步回 Transform，而同一帧选路线读的是 Transform。
        transform.position = farthest.position;
        body.position = farthest.position;
        motor.enabled = true;
        relaxRemaining = 0f;
        EnterRoam();
        Spawned?.Invoke();
    }

    private void Update()
    {
        if (game.Current != MazeGame.State.Playing) return;

        if (CurrentState == State.Roam)
            relaxRemaining = Mathf.Max(0f, relaxRemaining - Time.deltaTime);
        UpdateState();
        bool pursuing = CurrentState == State.Chase || CurrentState == State.Track;
        motor.SpeedScale = (pursuing ? 1f : roamSpeedScale) * (1f + speedBonusPerTorch * game.LitTorchCount);
        if (pursuing)
        {
            repathRemaining -= Time.deltaTime;
            if (repathRemaining <= 0f)
            {
                BuildRoute(senses.PlayerPosition);
                repathRemaining = RepathInterval;
            }
        }
        else if (!following)
        {
            AdvanceDestination();
        }

        FollowRoute();
    }

    private void UpdateState()
    {
        if (senses.CanSeePlayer)
        {
            EnterPursuit(State.Chase);
        }
        else if (senses.IsTracking)
        {
            EnterPursuit(State.Track);
        }
        else if (CurrentState == State.Track || CurrentState == State.Chase)
        {
            EnterSearch(transform.position);
        }
        else if (senses.TryTakeNoise(out Vector3 noise))
        {
            EnterSearch(noise);
        }
        else if (CurrentState == State.Search)
        {
            searchRemaining -= Time.deltaTime;
            if (searchRemaining <= 0f)
            {
                EnterRoam();
                relaxRemaining = relaxDuration;
            }
        }
    }

    private void EnterPursuit(State state)
    {
        senses.TryTakeNoise(out _);
        if (CurrentState == state) return;

        SetState(state);
        relaxRemaining = 0f;
        repathRemaining = 0f;
    }

    private void EnterRoam()
    {
        SetState(State.Roam);
        following = false;
    }

    private void EnterSearch(Vector3 center)
    {
        SetState(State.Search);
        searchRemaining = searchDuration;
        relaxRemaining = 0f;
        searchDestinations.Clear();
        pathfinder.GetDistances(center, searchRadius, distances);
        searchDestinations.AddRange(distances.Keys);
        BuildRoute(center);
    }

    private void SetState(State state)
    {
        if (CurrentState == state) return;

        CurrentState = state;
        StateChanged?.Invoke(state);
    }

    private void AdvanceDestination()
    {
        Vector2Int current = pathfinder.WorldToCell(transform.position);
        if (CurrentState == State.Search)
        {
            int currentIndex = searchDestinations.IndexOf(current);
            int count = searchDestinations.Count - (currentIndex >= 0 ? 1 : 0);
            if (count > 0)
            {
                int index = UnityEngine.Random.Range(0, count);
                if (currentIndex >= 0 && index >= currentIndex) index++;
                BuildRoute(pathfinder.CellToWorld(searchDestinations[index]));
            }
            return;
        }

        int maxDistance = relaxRemaining > 0f ? int.MaxValue : roamMaxDistance;
        pathfinder.GetDistances(senses.PlayerPosition, maxDistance, distances);
        candidates.Clear();
        foreach (var pair in distances)
        {
            if (pair.Value >= roamMinDistance && pair.Key != current) candidates.Add(pair.Key);
        }
        if (candidates.Count == 0)
        {
            pathfinder.GetDistances(transform.position, int.MaxValue, distances);
            foreach (Vector2Int cell in distances.Keys)
            {
                if (cell != current) candidates.Add(cell);
            }
        }
        if (candidates.Count > 0)
            BuildRoute(pathfinder.CellToWorld(candidates[UnityEngine.Random.Range(0, candidates.Count)]));
    }

    private void BuildRoute(Vector3 goal)
    {
        destination = goal;
        Vector3 start = transform.position;
        start.y = bodyCollider.bounds.center.y;
        following = pathfinder.FindPath(start, goal, route, straightenRadius);
        waypoint = 0;
    }

    private void FollowRoute()
    {
        Vector3 position = transform.position;
        Vector2 direction = Vector2.zero;
        if (following)
        {
            while (waypoint < route.Count && Planar.SqrDistance(route[waypoint], position) < ArrivalDistance * ArrivalDistance)
                waypoint++;
            Vector3 target = waypoint < route.Count ? route[waypoint] : destination;
            Vector3 offset = Planar.Offset(target, position);
            following = offset.sqrMagnitude >= ArrivalDistance * ArrivalDistance;
            if (following) direction = new Vector2(offset.x, offset.z).normalized;
        }
        motor.SetMoveInput(direction);

        if (!following || Planar.SqrDistance(position, lastMovingPosition) >= StuckDistance * StuckDistance)
        {
            stuckElapsed = 0f;
            lastMovingPosition = position;
        }
        else if ((stuckElapsed += Time.deltaTime) >= StuckTime)
        {
            stuckElapsed = 0f;
            BuildRoute(destination);
        }
    }

    private void OnDisable()
    {
        motor.SetMoveInput(Vector2.zero);
        motor.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;
        if (!isActiveAndEnabled || game.Current != MazeGame.State.Playing ||
            body == null || !body.TryGetComponent(out PlayerInputController _)) return;

        Caught?.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        switch (CurrentState)
        {
            case State.Chase: Gizmos.color = Color.red; break;
            case State.Track: Gizmos.color = Color.magenta; break;
            case State.Search: Gizmos.color = Color.yellow; break;
            default: Gizmos.color = Color.cyan; break;
        }
        if (TryGetComponent(out MazeGhostSenses ghostSenses))
            Gizmos.DrawWireSphere(transform.position, ghostSenses.SightRange);

        Vector3 from = transform.position;
        for (int i = waypoint; following && i < route.Count; i++)
        {
            Gizmos.DrawLine(from, route[i]);
            from = route[i];
        }
    }
}
