namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;

    // 그리드 위 BFS. 가구가 놓인 칸과 벽 엣지는 못 지나간다.
    // 배치 미리보기에서 "입구에서 모든 가구 앞면까지 갈 수 있는지"를 본다.
    public static class GridPath
    {
        private static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        private static readonly Queue<Vector2Int> queue = new();
        private static bool[] seen = System.Array.Empty<bool>();

        // extraCells/extraEdges: 아직 놓지 않은 것을 놓았다고 치고 막는다.
        public static void Flood(ShopFloor floor, Vector2Int start,
                                 IReadOnlyList<Vector2Int> extraCells, IReadOnlyList<EdgeId> extraEdges, out bool[] reached)
        {
            var grid = floor.Grid;
            int n = grid.Width * grid.Depth;
            if (seen.Length != n) seen = new bool[n];
            else System.Array.Clear(seen, 0, n);
            reached = seen;

            queue.Clear();
            if (grid.InBounds(start))
            {
                if (Blocked(floor, start, extraCells)) return;
                queue.Enqueue(start);
                seen[Index(grid, start)] = true;
            }
            else
            {
                // 입구가 격자 바로 밖(건설 영역이 격자 전체)이면 문 너머 칸들에서 시작한다.
                foreach (var d in Dirs)
                {
                    var c = start + d;
                    if (!grid.InBounds(c) || Blocked(floor, c, extraCells)) continue;
                    var e = grid.EdgeBetween(start, c);
                    if (!grid.IsValidEdge(e) || floor.BlocksMove(e) || Contains(extraEdges, e)) continue;
                    seen[Index(grid, c)] = true;
                    queue.Enqueue(c);
                }
            }

            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in Dirs)
                {
                    var next = c + d;
                    if (!grid.InBounds(next)) continue;
                    int i = Index(grid, next);
                    if (seen[i] || Blocked(floor, next, extraCells)) continue;
                    var e = grid.EdgeBetween(c, next);
                    if (floor.BlocksMove(e) || Contains(extraEdges, e)) continue;
                    seen[i] = true;
                    queue.Enqueue(next);
                }
            }
        }

        public static bool IsReached(ShopFloor floor, bool[] reached, Vector2Int c) =>
            floor.Grid.InBounds(c) && reached[Index(floor.Grid, c)];

        private static bool Blocked(ShopFloor floor, Vector2Int c, IReadOnlyList<Vector2Int> extraCells) =>
            floor.IsOccupied(c) || Contains(extraCells, c);

        private static int Index(FloorGrid grid, Vector2Int c) => c.y * grid.Width + c.x;

        private static bool Contains<T>(IReadOnlyList<T> list, T item) where T : System.IEquatable<T>
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Equals(item)) return true;
            return false;
        }
    }
}
