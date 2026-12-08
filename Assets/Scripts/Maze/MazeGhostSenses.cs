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

    private float trackingRemaining;
    private Vector2 noisePosition;
    private bool hasNoise;

    public bool CanSeePlayer { get; private set; }
    public bool IsTracking => trackingRemaining > 0f;
    public Vector2 PlayerPosition => player.transform.position;
    public float SightRange => sightRange;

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

        Vector2 position = transform.position;
        Vector2 target = PlayerPosition;
        CanSeePlayer = LineOfSight.Check(position, target, sightRange, occluders);
        bool heardSprint = player.IsSprinting && (target - position).sqrMagnitude <= sprintHearingRange * sprintHearingRange;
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

    public bool TryTakeNoise(out Vector2 position)
    {
        position = noisePosition;
        bool heard = hasNoise;
        hasNoise = false;
        return heard;
    }

    private void OnTorchLit(MazeTorch torch)
    {
        Vector2 position = torch.transform.position;
        if ((position - (Vector2)transform.position).sqrMagnitude <= torchHearingRange * torchHearingRange)
            Hear(position);
    }

    private void Hear(Vector2 position)
    {
        noisePosition = position;
        hasNoise = true;
    }
}
