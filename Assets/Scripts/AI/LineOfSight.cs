using UnityEngine;

/// <summary>按距离和阻挡层判断两点间的视线。</summary>
public static class LineOfSight
{
    public static bool Check(Vector2 from, Vector2 to, float range, LayerMask occluders)
    {
        return (to - from).sqrMagnitude <= range * range
            && !Physics2D.Linecast(from, to, occluders);
    }
}
