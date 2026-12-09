using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>按威胁度驱动心跳、色调、镜头脉冲与眼睛光，播放出场和被抓反馈。</summary>
public class MazeDread : MonoBehaviour
{
    [SerializeField] private MazeGame game;
    [SerializeField] private MazeGhostBrain ghost;
    [SerializeField] private Transform player;
    [SerializeField] private Volume volume;
    [SerializeField] private Light eye;
    [SerializeField] private Camera cam;
    [SerializeField] private CameraShake shake;
    [SerializeField] private AudioSource heartbeat;
    [SerializeField] private AudioSource stinger;
    [SerializeField] private AudioClip spawnCue;
    [SerializeField] private AudioClip caughtHit;

    [Header("威胁度")]
    [SerializeField, Min(0.01f)] private float dreadRange = 10f;
    [SerializeField, Range(0f, 1f)] private float roamMax = 0.5f;
    [SerializeField, Range(0f, 1f)] private float pursuitMin = 0.6f;
    [SerializeField, Min(0f)] private float riseTime = 0.5f;
    [SerializeField, Min(0f)] private float fallTime = 2.5f;

    [Header("心跳和画面压力")]
    [SerializeField, Range(0f, 1f)] private float heartbeatThreshold = 0.15f;
    [SerializeField] private Vector2 heartbeatPitch = new Vector2(0.8f, 1.5f);
    [SerializeField, Range(-100f, 0f)] private float desaturation = -70f;
    [SerializeField] private Color coldTint = new Color(0.8f, 0.88f, 1f);
    [SerializeField] private float[] beatOffsets = { 0.042f, 0.318f };
    [SerializeField, Range(0f, 0.1f)] private float pulseZoom = 0.03f;
    [SerializeField, Min(0.001f)] private float pulseDecay = 0.12f;
    [SerializeField, Range(0f, 1f)] private float flickerThreshold = 0.7f;
    [SerializeField, Range(0f, 1f)] private float flickerDepth = 0.6f;

    [Header("被抓演出")]
    [SerializeField] private Color caughtTint = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private float flashExposure = 1.2f;
    [SerializeField] private float caughtExposure = -1f;

    private ColorAdjustments colorAdjustments;
    private float baseEyeIntensity;
    private float baseOrthographicSize;
    private float dread;
    private float caughtElapsed;

    private void Awake()
    {
        baseEyeIntensity = eye.intensity;
        baseOrthographicSize = cam.orthographicSize;
        volume.profile.TryGet(out colorAdjustments);
    }

    private void OnEnable()
    {
        ghost.Spawned += OnGhostSpawned;
        game.StateChanged += OnGameStateChanged;
        heartbeat.volume = 0f;
        heartbeat.pitch = heartbeatPitch.x;
        heartbeat.Play();
    }

    private void OnDisable()
    {
        ghost.Spawned -= OnGhostSpawned;
        game.StateChanged -= OnGameStateChanged;
        heartbeat.Stop();
        stinger.Stop();
    }

    private void Update()
    {
        switch (game.Current)
        {
            case MazeGame.State.Playing:
            case MazeGame.State.Won:
                UpdateDread(game.Current == MazeGame.State.Playing && ghost.gameObject.activeInHierarchy);
                break;
            case MazeGame.State.Caught:
                caughtElapsed += Time.deltaTime;
                if (colorAdjustments != null)
                    colorAdjustments.postExposure.value = Mathf.Lerp(flashExposure, caughtExposure,
                        game.CaughtDuration > 0f ? caughtElapsed / game.CaughtDuration : 1f);
                break;
        }
    }

    private void UpdateDread(bool ghostPresent)
    {
        bool pursuing = ghostPresent && (ghost.CurrentState == MazeGhostBrain.State.Chase ||
                                        ghost.CurrentState == MazeGhostBrain.State.Track);
        float target = 0f;
        if (ghostPresent)
        {
            float distance = Mathf.Sqrt(Planar.SqrDistance(player.position, ghost.transform.position));
            float proximity = 1f - Mathf.Clamp01(distance / dreadRange);
            target = pursuing ? Mathf.Lerp(pursuitMin, 1f, proximity) : roamMax * proximity;
        }

        float blendTime = target > dread ? riseTime : fallTime;
        dread = blendTime > 0f ? Mathf.MoveTowards(dread, target, Time.deltaTime / blendTime) : target;

        float heartbeatLevel = Mathf.InverseLerp(heartbeatThreshold, 1f, dread);
        heartbeat.volume = heartbeatLevel;
        heartbeat.pitch = Mathf.Lerp(heartbeatPitch.x, heartbeatPitch.y, heartbeatLevel);

        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.value = Mathf.Lerp(0f, desaturation, dread);
            colorAdjustments.colorFilter.value = Color.Lerp(Color.white, coldTint, dread);
        }

        cam.orthographicSize = baseOrthographicSize * (1f - pulseZoom * heartbeatLevel * PulseEnvelope(heartbeatLevel));
        float dip = dread > flickerThreshold
            ? Mathf.InverseLerp(0.6f, 1f, Mathf.PerlinNoise(Time.time * 5f, 0.4f))
            : 0f;
        eye.intensity = baseEyeIntensity * (1f - flickerDepth * dip);
    }

    private float PulseEnvelope(float heartbeatLevel)
    {
        if (heartbeatLevel <= 0f || !heartbeat.isPlaying) return 0f;

        float position = heartbeat.time;
        float length = heartbeat.clip.length;
        float sinceBeat = float.PositiveInfinity;
        foreach (float beat in beatOffsets)
        {
            if (beat < 0f || beat >= length) continue;
            float elapsed = position - beat;
            sinceBeat = Mathf.Min(sinceBeat, elapsed < 0f ? elapsed + length : elapsed);
        }
        return Mathf.Exp(-sinceBeat / pulseDecay);
    }

    private void OnGhostSpawned()
    {
        stinger.PlayOneShot(spawnCue);
    }

    private void OnGameStateChanged()
    {
        switch (game.Current)
        {
            case MazeGame.State.Caught:
                stinger.PlayOneShot(caughtHit);
                shake.Shake();
                heartbeat.Stop();
                cam.orthographicSize = baseOrthographicSize;
                eye.intensity = baseEyeIntensity;
                caughtElapsed = 0f;
                if (colorAdjustments != null)
                {
                    colorAdjustments.colorFilter.value = caughtTint;
                    colorAdjustments.postExposure.value = flashExposure;
                }
                break;
            case MazeGame.State.Lost:
                if (colorAdjustments != null)
                    colorAdjustments.postExposure.value = caughtExposure;
                break;
        }
    }
}
