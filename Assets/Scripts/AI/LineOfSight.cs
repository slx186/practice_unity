using UnityEngine;

/// <summary>按距离和阻挡层判断两点间的视线。</summary>
public static class LineOfSight
{
    public static bool Check(Vector3 from, Vector3 to, float range, LayerMask occluders)
    {
        return (to - from).sqrMagnitude <= range * range
            && !Physics.Linecast(from, to, occluders, QueryTriggerInteraction.Ignore);
    }
}
