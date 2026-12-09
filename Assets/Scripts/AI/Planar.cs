using UnityEngine;

/// <summary>俯视玩法的水平面（XZ）计算：忽略高度差。</summary>
public static class Planar
{
    public static Vector3 Offset(Vector3 to, Vector3 from)
    {
        Vector3 offset = to - from;
        offset.y = 0f;
        return offset;
    }

    public static float SqrDistance(Vector3 a, Vector3 b) => Offset(a, b).sqrMagnitude;
}
