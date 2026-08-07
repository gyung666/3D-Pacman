using System.Collections.Generic;
using UnityEngine;

public static class MazeGrid
{
    public static float cellSize = 4f;
    public static Vector3 origin = Vector3.zero;
    public static bool[,] walkable;
    public static int width;
    public static int height;
    public static List<Vector3> openCells = new List<Vector3>();

    static readonly Vector2Int[] Dirs4 = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    public static Vector3 CellToWorld(int x, int z)
    {
        return origin + new Vector3(x * cellSize, 0f, z * cellSize);
    }

    public static Vector2Int WorldToCell(Vector3 pos)
    {
        Vector3 local = pos - origin;
        int x = Mathf.RoundToInt(local.x / cellSize);
        int z = Mathf.RoundToInt(local.z / cellSize);
        return new Vector2Int(x, z);
    }

    public static bool IsWalkable(int x, int z)
    {
        if (walkable == null) return false;
        if (x < 0 || z < 0 || x >= width || z >= height) return false;
        return walkable[x, z];
    }

    // Breadth-first distance map from a start cell, used for spawn placement and ghost "scatter" scoring.
    public static Dictionary<Vector2Int, int> BfsDistances(Vector2Int start)
    {
        var dist = new Dictionary<Vector2Int, int>();
        if (!IsWalkable(start.x, start.y)) return dist;

        dist[start] = 0;
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            Vector2Int cur = queue.Dequeue();
            int d = dist[cur];
            foreach (Vector2Int dir in Dirs4)
            {
                Vector2Int next = cur + dir;
                if (dist.ContainsKey(next)) continue;
                if (!IsWalkable(next.x, next.y)) continue;
                dist[next] = d + 1;
                queue.Enqueue(next);
            }
        }
        return dist;
    }

    // Shortest path between two walkable cells (BFS, unweighted grid). Returns null if unreachable.
    public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal, int maxNodes = 4000)
    {
        if (!IsWalkable(start.x, start.y) || !IsWalkable(goal.x, goal.y)) return null;
        if (start == goal) return new List<Vector2Int> { start };

        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        var visited = new HashSet<Vector2Int> { start };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        bool found = false;
        int processed = 0;

        while (queue.Count > 0 && processed++ < maxNodes)
        {
            Vector2Int cur = queue.Dequeue();
            if (cur == goal) { found = true; break; }
            foreach (Vector2Int dir in Dirs4)
            {
                Vector2Int next = cur + dir;
                if (visited.Contains(next)) continue;
                if (!IsWalkable(next.x, next.y)) continue;
                visited.Add(next);
                cameFrom[next] = cur;
                queue.Enqueue(next);
            }
        }

        if (!found) return null;

        var path = new List<Vector2Int> { goal };
        Vector2Int c = goal;
        while (c != start)
        {
            c = cameFrom[c];
            path.Add(c);
        }
        path.Reverse();
        return path;
    }
}
