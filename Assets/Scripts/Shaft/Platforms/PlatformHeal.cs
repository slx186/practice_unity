using UnityEngine;

/// <summary>
/// 安全平台标记：角色落到本平台时，计入角色身上 ShaftLandingHeal 的回血计数。
/// 哪些平台算安全平台，就看 prefab 上挂没挂本组件；回血节奏（踩几块回多少）在角色的 ShaftLandingHeal 上调。
/// </summary>
public class PlatformHeal : PlatformEffect
{
    protected override void OnLanded(Rigidbody2D character)
    {
        if (character.TryGetComponent(out ShaftLandingHeal landingHeal))
            landingHeal.CountLanding(gameObject);
    }
}
