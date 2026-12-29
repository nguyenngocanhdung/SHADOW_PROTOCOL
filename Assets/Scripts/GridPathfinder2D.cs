using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bộ tìm đường A* trên lưới 2D (không cần bake NavMesh), tự động kiểm tra vật cản
/// trực tiếp qua Physics2D (Wall, Props, LaserGate đang đóng...) và làm mượt đường đi
/// để Guard đi vòng qua tường/vật cản một cách tự nhiên.
/// </summary>
public static class GridPathfinder2D
{
    private const float DefaultCellSize = 0.5f;
    private const float DefaultAgentRadius = 0.24f;
    private const int DefaultMaxExpandedNodes = 900;

    private static readonly Vector2Int[] Directions =
    {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),
        new Vector2Int(1, 1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, 1),
        new Vector2Int(-1, -1)
    };

    private static readonly float[] DirectionCosts =
    {
        1f, 1f, 1f, 1f,
        1.41421356f, 1.41421356f, 1.41421356f, 1.41421356f
    };

    /// <summary>
    /// Tìm đường từ startWorld tới goalWorld, tránh mọi collider rắn (bỏ qua Trigger, Player, Guard).
    /// Trả về true nếu tìm thấy đường đi và ghi danh sách điểm vào resultPath.
    /// </summary>
    public static bool FindPath(
        Vector2 startWorld,
        Vector2 goalWorld,
        GameObject self,
        List<Vector2> resultPath,
        float cellSize = DefaultCellSize,
        float agentRadius = DefaultAgentRadius,
        int maxExpandedNodes = DefaultMaxExpandedNodes)
    {
        resultPath.Clear();

        // Nếu đường thẳng không có vật cản nào -> đi thẳng luôn, không cần chạy A*
        if (HasClearLine(startWorld, goalWorld, agentRadius, self))
        {
            resultPath.Add(goalWorld);
            return true;
        }

        Dictionary<Vector2Int, bool> walkableCache = new Dictionary<Vector2Int, bool>(256);

        Vector2Int startCell = WorldToCell(startWorld, cellSize);
        Vector2Int goalCell = WorldToCell(goalWorld, cellSize);

        // Nếu Guard hoặc Player đang đứng sát tường làm tâm ô bị chạm nhẹ -> tìm ô trống gần nhất
        if (!IsCellWalkable(startCell, cellSize, agentRadius, self, walkableCache))
        {
            if (!TryFindNearestWalkableCell(startCell, 2, cellSize, agentRadius, self, walkableCache, out startCell))
            {
                return false;
            }
        }

        if (!IsCellWalkable(goalCell, cellSize, agentRadius, self, walkableCache))
        {
            if (!TryFindNearestWalkableCell(goalCell, 3, cellSize, agentRadius, self, walkableCache, out goalCell))
            {
                return false;
            }
        }

        if (startCell == goalCell)
        {
            resultPath.Add(CellToWorld(goalCell, cellSize));
            return true;
        }

        Dictionary<Vector2Int, float> gScore = new Dictionary<Vector2Int, float>(256);
        Dictionary<Vector2Int, float> fScore = new Dictionary<Vector2Int, float>(256);
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>(256);
        HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();
        List<Vector2Int> openList = new List<Vector2Int>(128);
        HashSet<Vector2Int> openSet = new HashSet<Vector2Int>();

        gScore[startCell] = 0f;
        fScore[startCell] = Heuristic(startCell, goalCell);
        openList.Add(startCell);
        openSet.Add(startCell);

        int expanded = 0;
        bool found = false;

        while (openList.Count > 0 && expanded < maxExpandedNodes)
        {
            int bestIdx = 0;
            float bestF = fScore[openList[0]];
            for (int i = 1; i < openList.Count; i++)
            {
                float f = fScore[openList[i]];
                if (f < bestF)
                {
                    bestF = f;
                    bestIdx = i;
                }
            }

            Vector2Int current = openList[bestIdx];
            if (current == goalCell)
            {
                found = true;
                break;
            }

            // Swap-remove O(1)
            int lastIdx = openList.Count - 1;
            openList[bestIdx] = openList[lastIdx];
            openList.RemoveAt(lastIdx);
            openSet.Remove(current);
            closedSet.Add(current);
            expanded++;

            float currentG = gScore[current];

            for (int d = 0; d < Directions.Length; d++)
            {
                Vector2Int step = Directions[d];
                Vector2Int neighbor = current + step;

                if (closedSet.Contains(neighbor)) continue;

                if (!IsCellWalkable(neighbor, cellSize, agentRadius, self, walkableCache)) continue;

                // Chống cắt góc tường khi đi chéo: cả 2 ô vuông góc kề bên phải trống
                if (step.x != 0 && step.y != 0)
                {
                    Vector2Int sideA = new Vector2Int(current.x + step.x, current.y);
                    Vector2Int sideB = new Vector2Int(current.x, current.y + step.y);
                    if (!IsCellWalkable(sideA, cellSize, agentRadius, self, walkableCache) ||
                        !IsCellWalkable(sideB, cellSize, agentRadius, self, walkableCache))
                    {
                        continue;
                    }
                }

                float tentativeG = currentG + DirectionCosts[d];
                if (!gScore.TryGetValue(neighbor, out float existingG) || tentativeG < existingG)
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    fScore[neighbor] = tentativeG + Heuristic(neighbor, goalCell);

                    if (openSet.Add(neighbor))
                    {
                        openList.Add(neighbor);
                    }
                }
            }
        }

        if (!found)
        {
            return false;
        }

        // Dựng lại đường đi thô từ goalCell ngược về startCell
        List<Vector2> rawPath = new List<Vector2>(64);
        Vector2Int node = goalCell;
        while (node != startCell)
        {
            rawPath.Add(CellToWorld(node, cellSize));
            node = cameFrom[node];
        }
        rawPath.Reverse();

        // Thay điểm cuối bằng vị trí đích chính xác nếu nối thẳng được từ điểm trước đó
        if (rawPath.Count > 0)
        {
            Vector2 prev = rawPath.Count >= 2 ? rawPath[rawPath.Count - 2] : startWorld;
            if (HasClearLine(prev, goalWorld, agentRadius, self))
            {
                rawPath[rawPath.Count - 1] = goalWorld;
            }
        }

        // Làm mượt đường đi (string-pulling) để Guard đi tự nhiên, không zic-zac
        SmoothPath(startWorld, rawPath, agentRadius, self, resultPath);
        return resultPath.Count > 0;
    }

    private static void SmoothPath(
        Vector2 startWorld,
        List<Vector2> rawPath,
        float agentRadius,
        GameObject self,
        List<Vector2> smoothed)
    {
        smoothed.Clear();
        if (rawPath.Count == 0) return;

        Vector2 anchor = startWorld;
        int i = 0;

        while (i < rawPath.Count)
        {
            int furthest = i;
            for (int j = rawPath.Count - 1; j > i; j--)
            {
                if (HasClearLine(anchor, rawPath[j], agentRadius, self))
                {
                    furthest = j;
                    break;
                }
            }

            smoothed.Add(rawPath[furthest]);
            anchor = rawPath[furthest];
            i = furthest + 1;
        }
    }

    private static bool TryFindNearestWalkableCell(
        Vector2Int origin,
        int maxRadius,
        float cellSize,
        float agentRadius,
        GameObject self,
        Dictionary<Vector2Int, bool> cache,
        out Vector2Int result)
    {
        for (int r = 1; r <= maxRadius; r++)
        {
            Vector2Int best = origin;
            float bestDistSqr = float.PositiveInfinity;
            bool found = false;

            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;

                    Vector2Int candidate = new Vector2Int(origin.x + dx, origin.y + dy);
                    if (!IsCellWalkable(candidate, cellSize, agentRadius, self, cache)) continue;

                    float distSqr = dx * dx + dy * dy;
                    if (distSqr < bestDistSqr)
                    {
                        bestDistSqr = distSqr;
                        best = candidate;
                        found = true;
                    }
                }
            }

            if (found)
            {
                result = best;
                return true;
            }
        }

        result = origin;
        return false;
    }

    private static bool IsCellWalkable(
        Vector2Int cell,
        float cellSize,
        float agentRadius,
        GameObject self,
        Dictionary<Vector2Int, bool> cache)
    {
        if (cache.TryGetValue(cell, out bool cached))
        {
            return cached;
        }

        Vector2 worldPos = CellToWorld(cell, cellSize);
        Collider2D[] hits = Physics2D.OverlapCircleAll(worldPos, agentRadius);

        bool walkable = true;
        for (int i = 0; i < hits.Length; i++)
        {
            if (IsBlockingCollider(hits[i], self))
            {
                walkable = false;
                break;
            }
        }

        cache[cell] = walkable;
        return walkable;
    }

    public static bool HasClearLine(Vector2 from, Vector2 to, float agentRadius, GameObject self)
    {
        Vector2 delta = to - from;
        float distance = delta.magnitude;
        if (distance <= 0.05f) return true;

        RaycastHit2D[] hits = Physics2D.CircleCastAll(from, agentRadius, delta / distance, distance);
        for (int i = 0; i < hits.Length; i++)
        {
            if (IsBlockingCollider(hits[i].collider, self))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsBlockingCollider(Collider2D col, GameObject self)
    {
        if (col == null || col.isTrigger) return false;
        if (self != null && col.gameObject == self) return false;
        if (col.GetComponent<PlayerMovement>() != null) return false;
        if (col.GetComponent<GuardMovement>() != null) return false;
        return true;
    }

    private static Vector2Int WorldToCell(Vector2 worldPos, float cellSize)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / cellSize),
            Mathf.RoundToInt(worldPos.y / cellSize)
        );
    }

    private static Vector2 CellToWorld(Vector2Int cell, float cellSize)
    {
        return new Vector2(cell.x * cellSize, cell.y * cellSize);
    }

    private static float Heuristic(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        int min = dx < dy ? dx : dy;
        int max = dx > dy ? dx : dy;
        return (max - min) + 1.41421356f * min;
    }
}
