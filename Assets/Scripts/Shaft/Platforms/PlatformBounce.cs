using UnityEngine;

/// <summary>弹簧：落到本平台时把角色向上弹起，并播放同节点 AudioSource 上的音效。</summary>
[RequireComponent(typeof(AudioSource))]
public class PlatformBounce : PlatformEffect
{
    [Tooltip("弹起的初速度（单位/秒），越大弹得越高")]
    [SerializeField, Min(0f)] private float bounceSpeed = 10f;

    private AudioSource sound;

    private void Awake()
    {
        sound = GetComponent<AudioSource>();
    }

    protected override void OnLanded(Rigidbody2D character)
    {
        if (!character.TryGetComponent(out PlatformerMovement movement)) return;
        movement.Launch(bounceSpeed);
        sound.Play();
    }
}
