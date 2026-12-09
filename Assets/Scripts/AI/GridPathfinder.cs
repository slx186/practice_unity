using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>直接读取墙 Tilemap，提供四向 A*、拉直路径和 BFS 路径距离。</summary>
public class GridPathfinder : MonoBehaviour
{
    [SerializeField] private Tilemap walls;

    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down
    };

    private readonly List<Vector2Int> frontier = new List<Vector2Int>();
    private readonly Dictionary<Vector2Int, int> costs = new Dictionary<Vector2Int, int>();
    private readonly Dictionary<Vector2Int, Vector2Int> parents = new Dictionary<Vector2Int, Vector2Int>();
    private readonly Queue<Vector2Int> queue = new Queue<Vector2Int>();

    public Vector2Int WorldToCell(Vector3 point) => (Vector2Int)walls.WorldToCell(point);
    public Vector3 CellToWorld(Vector2Int cell) => walls.GetCellCenterWorld((Vector3Int)cell);

    /// <summary>from 的 Y 是拉直路径时的扫掠高度，调用方传入身体碰撞体中心的高度。</summary>
    public bool FindPath(Vector3 from, Vector3 to, List<Vector3> result, float radius)
    {
        result.Clear();
        Vector2Int start = WorldToCell(from);
        Vector2Int goal = WorldToCell(to);
        BoundsInt bounds = walls.cellBounds;
        if (!IsWalkable(start, bounds) || !IsWalkable(goal, bounds)) return false;

        frontier.Clear();
        costs.Clear();
        parents.Clear();
        frontier.Add(start);
        costs[start] = 0;
        while (frontier.Count > 0)
        {
            int bestIndex = 0;
            int bestScore = int.MaxValue;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < frontier.Count; i++)
            {
                Vector2Int cell = frontier[i];
                int distance = ManhattanDistance(cell, goal);
                int score = costs[cell] + distance;
                if (score > bestScore || (score == bestScore && distance >= bestDistance)) continue;
                bestScore = score;
                bestDistance = distance;
                bestIndex = i;
            }

            Vector2Int current = frontier[bestIndex];
            frontier.RemoveAt(bestIndex);
            if (current == goal)
            {
                for (Vector2Int cell = goal; cell != start; cell = parents[cell])
                    result.Add(CellToWorld(cell));
                if (result.Count == 0) result.Add(CellToWorld(goal));
                result.Reverse();
                Straighten(from, radius, result);
                return true;
            }

            int nextCost = costs[current] + 1;
            foreach (Vector2Int direction in Directions)
            {
                Vector2Int next = current + direction;
                if (!IsWalkable(next, bounds) || (costs.TryGetValue(next, out int oldCost) && oldCost <= nextCost))
                    continue;
                if (!frontier.Contains(next)) frontier.Add(next);
                costs[next] = nextCost;
                parents[next] = current;
            }
        }
        return false;
    }

    public void GetDistances(Vector3 from, int maxDistance, Dictionary<Vector2Int, int> result)
    {
        result.Clear();
        queue.Clear();
        Vector2Int start = WorldToCell(from);
        BoundsInt bounds = walls.cellBounds;
        if (maxDistance < 0 || !IsWalkable(start, bounds)) return;

        queue.Enqueue(start);
        result[start] = 0;
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            int distance = result[current];
            if (distance >= maxDistance) continue;
            foreach (Vector2Int direction in Directions)
            {
                Vector2Int next = current + direction;
                if (!IsWalkable(next, bounds) || result.ContainsKey(next)) continue;
                result[next] = distance + 1;
                queue.Enqueue(next);
            }
        }
    }

    private bool IsWalkable(Vector2Int cell, BoundsInt bounds)
    {
        Vector3Int tile = (Vector3Int)cell;
        return bounds.Contains(tile) && !walls.HasTile(tile);
    }

    private static int ManhattanDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    private void Straighten(Vector3 from, float radius, List<Vector3> path)
    {
        float height = from.y;
        int wallMask = 1 << walls.gameObject.layer;
        for (int i = 0; i < path.Count; i++)
        {
            for (int j = path.Count - 1; j > i; j--)
            {
                Vector3 offset = Planar.Offset(path[j], from);
                float distance = offset.magnitude;
                if (distance > 0f)
                {
                    bool blocked = radius > 0f
                        ? Physics.SphereCast(from, radius, offset / distance, out _, distance, wallMask, QueryTriggerInteraction.Ignore)
                        : Physics.Linecast(from, from + offset, wallMask, QueryTriggerInteraction.Ignore);
                    if (blocked) continue;
                }
                path.RemoveRange(i, j - i);
                break;
            }
            from = path[i];
            from.y = height;
        }
    }
}
