namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;

    // 격자 길찾기 (A*, 8방향). NavMesh 대신 건설과 같은 데이터를 쓴다:
    // 가구가 놓인 칸(건설 예정 포함)은 못 지나가고, 완공된 벽이 있는 테두리도 못 지나간다. 문은 지나간다.
    // 가게 격자 바깥으로 Margin칸까지는 빈 땅으로 보고 걸을 수 있다 (가게 앞 길).
    // 대각선은 양옆 두 칸이 모두 비어 있고 벽이 없을 때만 간다 (모서리를 자르지 않음).
    public static class GridNav
    {
        public const int Margin = 4;

        // 가구·벽이 바뀔 때마다 오른다. 걷는 중인 이동기가 길을 다시 찾는 데 쓴다.
        public static int Version { get; private set; }
        public static void Invalidate() => Version++;

        private static ShopFloor floor;
        private static FacilityManager facilities;

        private struct Node { public float g; public int parent; public bool closed, open; }
        private static Node[] nodes = System.Array.Empty<Node>();
        private static readonly List<int> openList = new();
        private static readonly List<Vector2Int> cells = new();

        private static readonly Vector2Int[] Dirs =
        {
            new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
            new(1, 1), new(1, -1), new(-1, 1), new(-1, -1),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            floor = null;
            facilities = null;
            Version = 0;
        }

        private static bool Ready()
        {
            if (floor == null) floor = Object.FindFirstObjectByType<ShopFloor>();
            if (facilities == null) facilities = Object.FindFirstObjectByType<FacilityManager>();
            return floor != null;
        }

        private static int W => floor.Grid.Width + Margin * 2;
        private static int D => floor.Grid.Depth + Margin * 2;
        private static bool InArea(Vector2Int c) => c.x >= -Margin && c.y >= -Margin && c.x < floor.Grid.Width + Margin && c.y < floor.Grid.Depth + Margin;
        private static int Index(Vector2Int c) => (c.y + Margin) * W + (c.x + Margin);
        private static Vector2Int CellAt(int i) => new(i % W - Margin, i / W - Margin);

        public static Vector2Int WorldToCell(Vector3 p)
        {
            var g = floor.Grid;
            return new Vector2Int(Mathf.FloorToInt((p.x - g.Origin.x) / g.CellSize), Mathf.FloorToInt((p.z - g.Origin.z) / g.CellSize));
        }

        public static Vector3 CellCenter(Vector2Int c) => floor.Grid.CellToWorldCenter(c);

        private static bool CellBlocked(Vector2Int c) => floor.Grid.InBounds(c) && floor.IsOccupied(c);

        // 완공된 벽만 막는다 (건설 예정 벽은 지을 때까지 지나간다)
        private static bool EdgeBlocked(Vector2Int a, Vector2Int b)
        {
            var e = floor.Grid.EdgeBetween(a, b);
            if (floor.EdgeKindAt(e) != EdgeKind.Wall) return false;
            if (facilities == null) return true;
            var f = facilities.AtEdge(e);
            return f == null || f.IsBuilt;
        }

        private static bool CanStep(Vector2Int a, Vector2Int d, Vector2Int goal)
        {
            var b = a + d;
            if (!InArea(b)) return false;
            if (b != goal && CellBlocked(b)) return false;
            if (d.x == 0 || d.y == 0) return !EdgeBlocked(a, b);
            var sx = a + new Vector2Int(d.x, 0);
            var sz = a + new Vector2Int(0, d.y);
            if (CellBlocked(sx) || CellBlocked(sz)) return false;
            return !EdgeBlocked(a, sx) && !EdgeBlocked(sx, b) && !EdgeBlocked(a, sz) && !EdgeBlocked(sz, b);
        }

        // from → to 길을 찾아 points에 지나갈 점을 넣는다 (from은 빼고, 마지막은 to 그대로).
        // 걸을 수 있는 구역 밖의 점은 가장 가까운 구역 칸까지 곧게 간다고 본다.
        public static bool FindPath(Vector3 from, Vector3 to, List<Vector3> points)
        {
            points.Clear();
            if (!Ready()) { points.Add(to); return true; }

            var s = Clamp(WorldToCell(from));
            var t = Clamp(WorldToCell(to));
            if (s == t) { points.Add(to); return true; }

            int n = W * D;
            if (nodes.Length != n) nodes = new Node[n];
            else System.Array.Clear(nodes, 0, n);
            openList.Clear();

            int si = Index(s), ti = Index(t);
            nodes[si].open = true;
            nodes[si].parent = -1;
            openList.Add(si);
            bool found = false;

            while (openList.Count > 0)
            {
                int best = 0;
                float bf = float.MaxValue;
                for (int k = 0; k < openList.Count; k++)
                {
                    int i = openList[k];
                    float f = nodes[i].g + Heuristic(CellAt(i), t);
                    if (f < bf) { bf = f; best = k; }
                }
                int cur = openList[best];
                openList[best] = openList[openList.Count - 1];
                openList.RemoveAt(openList.Count - 1);
                if (cur == ti) { found = true; break; }
                nodes[cur].closed = true;
                var c = CellAt(cur);

                foreach (var d in Dirs)
                {
                    if (!CanStep(c, d, t)) continue;
                    int ni = Index(c + d);
                    if (nodes[ni].closed) continue;
                    float g = nodes[cur].g + (d.x != 0 && d.y != 0 ? 1.4142f : 1f);
                    if (nodes[ni].open && g >= nodes[ni].g) continue;
                    nodes[ni].g = g;
                    nodes[ni].parent = cur;
                    if (!nodes[ni].open) { nodes[ni].open = true; openList.Add(ni); }
                }
            }
            if (!found) return false;

            cells.Clear();
            for (int i = ti; i != -1 && i != si; i = nodes[i].parent) cells.Add(CellAt(i));
            cells.Reverse();

            // 같은 방향으로 이어지는 칸은 건너뛴다
            var prev = s;
            for (int k = 0; k < cells.Count - 1; k++)
            {
                var dir = cells[k] - prev;
                var next = cells[k + 1] - cells[k];
                if (dir != next) points.Add(CellCenter(cells[k]));
                prev = cells[k];
            }
            points.Add(to);
            return true;
        }

        private static float Heuristic(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x), dz = Mathf.Abs(a.y - b.y);
            return Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz);
        }

        private static Vector2Int Clamp(Vector2Int c) => new(
            Mathf.Clamp(c.x, -Margin, floor.Grid.Width + Margin - 1),
            Mathf.Clamp(c.y, -Margin, floor.Grid.Depth + Margin - 1));

        // 그 점이 걸을 수 있는 칸인가
        public static bool IsWalkable(Vector3 p)
        {
            if (!Ready()) return true;
            var c = WorldToCell(p);
            return InArea(c) && !CellBlocked(c);
        }
    }
}
