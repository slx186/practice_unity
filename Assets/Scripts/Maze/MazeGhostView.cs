using UnityEngine;

/// <summary>控制鬼的抽泣声、立牌运动和地面影子。</summary>
[RequireComponent(typeof(MazeGhostBrain))]
public class MazeGhostView : MonoBehaviour
{
    [SerializeField] private MazeGame game;
    [SerializeField] private Transform body;
    [SerializeField] private Transform shadow;
    [SerializeField] private AudioSource breath;
    [SerializeField, Range(0f, 1f)] private float roamVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float pursuitVolume = 1f;
    [SerializeField] private float roamPitch = 1f;
    [SerializeField] private float pursuitPitch = 1.2f;
    [SerializeField, Min(0f)] private float blendTime = 0.5f;

    [Header("立牌动作")]
    [SerializeField, Min(0f)] private float hoverHeight = 0.6f;
    [SerializeField, Min(0f)] private float bobHeight = 0.5f;
    [SerializeField, Min(0.01f)] private float bobPeriod = 2.2f;
    [SerializeField, Min(0f)] private float swayAngle = 3f;
    [SerializeField] private Vector2 twitchInterval = new Vector2(2f, 4f);
    [SerializeField, Min(0f)] private float twitchOffset = 0.15f;

    private const float TwitchDuration = 0.08f;

    private MazeGhostBrain brain;
    private TopDownMovement motor;
    private Renderer bodyRenderer;
    private Vector3 bodyScale;
    private Vector3 bodyPosition;
    private Quaternion bodyRotation;
    private Vector3 shadowScale;
    private bool pursuing;
    // 表现层使用独立随机源，避免干扰 AI 选路。
    private readonly System.Random twitchRandom = new System.Random();
    private float nextTwitchTime;
    private float twitchUntil;
    private float twitchDirection;
    private bool hiddenThisFrame;
    private Vector2 blendStart;
    private Vector2 blendTarget;
    private float blendDuration;
    private float blendElapsed;

    private void Awake()
    {
        brain = GetComponent<MazeGhostBrain>();
        motor = GetComponent<TopDownMovement>();
        bodyRenderer = body.GetComponent<Renderer>();
        bodyScale = body.localScale;
        bodyPosition = body.localPosition;
        bodyRotation = body.localRotation;
        shadowScale = shadow.localScale;
    }

    private void OnEnable()
    {
        pursuing = IsPursuing(brain.CurrentState);
        if (pursuing) ScheduleTwitch();
        breath.volume = pursuing ? pursuitVolume : roamVolume;
        breath.pitch = pursuing ? pursuitPitch : roamPitch;
        blendDuration = 0f;
        breath.Play();
        brain.StateChanged += OnGhostStateChanged;
        game.StateChanged += OnGameStateChanged;
    }

    private void OnDisable()
    {
        brain.StateChanged -= OnGhostStateChanged;
        game.StateChanged -= OnGameStateChanged;
        breath.Stop();
        if (hiddenThisFrame) bodyRenderer.enabled = true;
        hiddenThisFrame = false;
        twitchUntil = 0f;
    }

    private void LateUpdate()
    {
        if (hiddenThisFrame) bodyRenderer.enabled = true;
        hiddenThisFrame = false;
        if (game.Current == MazeGame.State.Paused) return;

        UpdateBody();
        if (blendElapsed >= blendDuration) return;

        blendElapsed += Time.deltaTime;
        ApplyBreath(Vector2.Lerp(blendStart, blendTarget, blendElapsed / blendDuration));
    }

    private void OnGhostStateChanged(MazeGhostBrain.State state)
    {
        bool nowPursuing = IsPursuing(state);
        if (nowPursuing == pursuing) return;

        pursuing = nowPursuing;
        BlendBreath(pursuing ? pursuitVolume : roamVolume, pursuing ? pursuitPitch : roamPitch, blendTime);
        if (pursuing) ScheduleTwitch();
        else twitchUntil = 0f;
    }

    private void UpdateBody()
    {
        float time = Time.time;
        float phase = time * (2f * Mathf.PI / bobPeriod);
        float bob = Mathf.Sin(phase);
        float sway = Mathf.Cos(phase / 1.3f) * swayAngle;
        bool canTwitch = pursuing && game.Current == MazeGame.State.Playing;
        if (canTwitch && time >= nextTwitchTime)
        {
            twitchDirection = twitchRandom.Next(2) == 0 ? -1f : 1f;
            twitchUntil = time + TwitchDuration;
            hiddenThisFrame = true;
            bodyRenderer.enabled = false;
            ScheduleTwitch();
        }

        float offset = canTwitch && time < twitchUntil ? twitchOffset * twitchDirection : 0f;
        body.localPosition = bodyPosition + new Vector3(offset, hoverHeight + bob * bobHeight, 0f);
        body.localRotation = bodyRotation * Quaternion.Euler(0f, 0f, sway);
        body.localScale = new Vector3(bodyScale.x * motor.FacingX, bodyScale.y, bodyScale.z);
        float shadowSize = Mathf.Lerp(1f, 0.85f, (bob + 1f) * 0.5f);
        shadow.localScale = new Vector3(shadowScale.x * shadowSize, shadowScale.y * shadowSize, shadowScale.z);
    }

    private void ScheduleTwitch()
    {
        nextTwitchTime = Time.time + Mathf.Lerp(twitchInterval.x, twitchInterval.y, (float)twitchRandom.NextDouble());
    }

    private void OnGameStateChanged()
    {
        if (game.Current == MazeGame.State.Won)
            BlendBreath(0f, breath.pitch, 1f);
    }

    private void BlendBreath(float volume, float pitch, float duration)
    {
        blendStart = new Vector2(breath.volume, breath.pitch);
        blendTarget = new Vector2(volume, pitch);
        blendDuration = duration;
        blendElapsed = 0f;
        if (duration <= 0f) ApplyBreath(blendTarget);
    }

    private void ApplyBreath(Vector2 volumeAndPitch)
    {
        breath.volume = volumeAndPitch.x;
        breath.pitch = volumeAndPitch.y;
    }

    private static bool IsPursuing(MazeGhostBrain.State state)
    {
        return state == MazeGhostBrain.State.Chase || state == MazeGhostBrain.State.Track;
    }
}
