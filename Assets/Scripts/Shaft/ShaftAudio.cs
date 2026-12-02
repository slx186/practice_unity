using UnityEngine;

/// <summary>
/// 角色与流程音效：监听角色的受伤 / 回血 / 死亡和 ShaftGame 的开始 / 结算，用同节点的 AudioSource 播放对应音效。
/// 平台自己的音效（弹簧、碎裂）挂在各平台 prefab 上，不在这里。
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class ShaftAudio : MonoBehaviour
{
    [SerializeField] private ShaftGame game;
    [SerializeField] private CharacterHealth player;

    [Header("音效")]
    [SerializeField] private AudioClip start;
    [SerializeField] private AudioClip hurt;
    [SerializeField] private AudioClip heal;
    [SerializeField] private AudioClip death;
    [Tooltip("结算时打破纪录才播放")]
    [SerializeField] private AudioClip newRecord;

    private AudioSource source;
    private ShaftGame.State previous = ShaftGame.State.Ready;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        game.StateChanged += OnStateChanged;
        player.Damaged += OnDamaged;
        player.Healed += OnHealed;
        player.Died += OnDied;
    }

    private void OnDisable()
    {
        game.StateChanged -= OnStateChanged;
        player.Damaged -= OnDamaged;
        player.Healed -= OnHealed;
        player.Died -= OnDied;
    }

    private void OnStateChanged()
    {
        ShaftGame.State current = game.Current;
        if (previous == ShaftGame.State.Ready && current == ShaftGame.State.Playing) Play(start);
        else if (current == ShaftGame.State.Over && game.IsNewRecord) Play(newRecord);
        previous = current;
    }

    private void OnDamaged()
    {
        if (!player.IsDead) Play(hurt);
    }

    private void OnHealed() => Play(heal);
    private void OnDied() => Play(death);

    private void Play(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip);
    }
}
