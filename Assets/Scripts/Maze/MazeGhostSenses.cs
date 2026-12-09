using UnityEngine;

/// <summary>感知玩家、维护追踪计时，并保存最近一次听到的声音。</summary>
[DefaultExecutionOrder(-1)]
public class MazeGhostSenses : MonoBehaviour
{
    [SerializeField] private TopDownMovement player;
    [SerializeField] private MazeGame game;
    [SerializeField] private LayerMask occluders;
    [Tooltip("鬼看见玩家的最大直线距离（格）")]
    [SerializeField, Min(0f)] private float sightRange = 10f;
    [Tooltip("丢失视线后仍能追踪玩家真实位置的时长（秒）")]
    [SerializeField, Min(0f)] private float trackTime = 3f;
    [Tooltip("鬼听见玩家冲刺的最大直线距离（格）")]
    [SerializeField, Min(0f)] private float sprintHearingRange = 5f;
    [Tooltip("鬼听见火把点燃的最大直线距离（格）")]
    [SerializeField, Min(0f)] private float torchHearingRange = 12f;

    private Collider bodyCollider;
    private Collider playerCollider;
    private float trackingRemaining;
    private Vector3 noisePosition;
    private bool hasNoise;

    public bool CanSeePlayer { get; private set; }
    public bool IsTracking => trackingRemaining > 0f;
    public Vector3 PlayerPosition => player.transform.position;
    public float SightRange => sightRange;

    private void Awake()
    {
        bodyCollider = GetComponent<Collider>();
        playerCollider = player.GetComponent<Collider>();
    }

    private void OnEnable()
    {
        game.TorchLit += OnTorchLit;
    }

    private void OnDisable()
    {
        game.TorchLit -= OnTorchLit;
        CanSeePlayer = false;
        trackingRemaining = 0f;
        hasNoise = false;
    }

    private void Update()
    {
        if (game.Current != MazeGame.State.Playing) return;

        Vector3 position = transform.position;
        Vector3 target = PlayerPosition;
        Vector3 sightStart = new Vector3(position.x, bodyCollider.bounds.center.y, position.z);
        Vector3 sightTarget = new Vector3(target.x, playerCollider.bounds.center.y, target.z);
        CanSeePlayer = LineOfSight.Check(sightStart, sightTarget, sightRange, occluders);
        bool heardSprint = player.IsSprinting && Planar.SqrDistance(target, position) <= sprintHearingRange * sprintHearingRange;
        if (CanSeePlayer || (IsTracking && heardSprint))
        {
            trackingRemaining = trackTime;
            hasNoise = false;
        }
        else
        {
            trackingRemaining = Mathf.Max(0f, trackingRemaining - Time.deltaTime);
            if (heardSprint) Hear(target);
        }
    }

    public bool TryTakeNoise(out Vector3 position)
    {
        position = noisePosition;
        bool heard = hasNoise;
        hasNoise = false;
        return heard;
    }

    private void OnTorchLit(MazeTorch torch)
    {
        Vector3 position = torch.transform.position;
        if (Planar.SqrDistance(position, transform.position) <= torchHearingRange * torchHearingRange)
            Hear(position);
    }

    private void Hear(Vector3 position)
    {
        noisePosition = position;
        hasNoise = true;
    }
}
