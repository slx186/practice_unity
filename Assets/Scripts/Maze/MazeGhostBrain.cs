using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>在游荡、追击、追踪和搜索之间切换，并沿路径驱动鬼的移动。</summary>
[RequireComponent(typeof(TopDownMovement), typeof(Rigidbody2D))]
[RequireComponent(typeof(MazeGhostSenses), typeof(CapsuleCollider2D))]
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
    // 碰撞框半宽为 0.55 时，格心离墙 0.5。留出余量可避免圆扫从重叠墙体开始。
    private const float StraightenSkin = 0.1f;

    private readonly List<Vector2> route = new List<Vector2>();
    private readonly Dictionary<Vector2Int, int> distances = new Dictionary<Vector2Int, int>();
    private readonly List<Vector2Int> candidates = new List<Vector2Int>();
    private readonly List<Vector2Int> searchDestinations = new List<Vector2Int>();
    private MazeGhostSenses senses;
    private TopDownMovement motor;
    private Rigidbody2D body;
    private float straightenRadius;
    private int waypoint;
    private Vector2 destination;
    private float repathRemaining;
    private float searchRemaining;
    private float relaxRemaining;
    private Vector2 lastMovingPosition;
    private float stuckElapsed;
    private bool following;
    private bool caught;

    public State CurrentState { get; private set; }
    public event Action Caught;

    private void Awake()
    {
        senses = GetComponent<MazeGhostSenses>();
        motor = GetComponent<TopDownMovement>();
        body = GetComponent<Rigidbody2D>();
        Vector3 extents = GetComponent<CapsuleCollider2D>().bounds.extents;
        straightenRadius = Mathf.Max(0f, Mathf.Max(extents.x, extents.y) - StraightenSkin);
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

        Vector2 position = farthest.position;
        transform.position = position;
        body.position = position;
        motor.enabled = true;
        caught = false;
        relaxRemaining = 0f;
        EnterRoam();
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
        else if (senses.TryTakeNoise(out Vector2 noise))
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

        CurrentState = state;
        relaxRemaining = 0f;
        repathRemaining = 0f;
    }

    private void EnterRoam()
    {
        CurrentState = State.Roam;
        following = false;
    }

    private void EnterSearch(Vector2 center)
    {
        CurrentState = State.Search;
        searchRemaining = searchDuration;
        relaxRemaining = 0f;
        searchDestinations.Clear();
        pathfinder.GetDistances(center, searchRadius, distances);
        searchDestinations.AddRange(distances.Keys);
        BuildRoute(center);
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

    private void BuildRoute(Vector2 goal)
    {
        destination = goal;
        following = pathfinder.FindPath(transform.position, goal, route, straightenRadius);
        waypoint = 0;
    }

    private void FollowRoute()
    {
        Vector2 position = transform.position;
        Vector2 direction = Vector2.zero;
        if (following)
        {
            while (waypoint < route.Count && (route[waypoint] - position).sqrMagnitude < ArrivalDistance * ArrivalDistance)
                waypoint++;
            Vector2 target = waypoint < route.Count ? route[waypoint] : destination;
            Vector2 offset = target - position;
            following = offset.sqrMagnitude >= ArrivalDistance * ArrivalDistance;
            if (following) direction = offset.normalized;
        }
        motor.SetMoveInput(direction);

        if (!following || (position - lastMovingPosition).sqrMagnitude >= StuckDistance * StuckDistance)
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

    private void OnTriggerEnter2D(Collider2D other)
    {
        Rigidbody2D body = other.attachedRigidbody;
        if (!isActiveAndEnabled || caught || game.Current != MazeGame.State.Playing ||
            body == null || !body.TryGetComponent(out PlayerInputController _)) return;

        caught = true;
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
