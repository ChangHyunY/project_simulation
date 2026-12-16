namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;

    public sealed class ShopFloor : MonoBehaviour
    {
        [SerializeField] private int width = 12;
        [SerializeField] private int depth = 9;
        [SerializeField] private float cellSize = 1f;

        [SerializeField] private TownDef town;
        [SerializeField] private int floorIndex = 0;

        private int[] occupant;     // 칸마다 놓인 것의 번호, 0 = 비어있음.
        private int[] frontReserved;    // 칸마다 이 칸을 앞면으로 쓰는 가구 수

        private FloorGrid grid;
        public FloorGrid Grid
        {
            get
            {
                if (grid == null || grid.Origin != transform.position)
                    grid = new FloorGrid(width, depth, transform.position, cellSize);
                return grid;
            }
        }

        private void OnValidate() => grid = null;

        public bool IsBuildable(Vector2Int cell)
        {
            if (!Grid.InBounds(cell)) return false;
            return town == null || town.IsInBuildArea(floorIndex, cell);
        }

        public bool IsOccupied(Vector2Int cell) => OccupantAt(cell) != 0;

        public int OccupantAt(Vector2Int cell)
        {
            if (!Grid.InBounds(cell)) return 0;
            EnsureOccupant();
            return occupant[Index(cell)];
        }

        public void Occupy(IReadOnlyList<Vector2Int> cells, int id)
        {
            if (id <= 0)
            {
                Debug.LogError($"id {id}는 1 이상이여야 합니다.");
                return;
            }
            EnsureOccupant();
            foreach (var c in cells)
            {
                if (!Grid.InBounds(c)) continue;
                var i = Index(c);
                if (occupant[i] != 0)
                    Debug.LogError($"칸 {c}에 이미 {occupant[i]}번이 있어요.");
                occupant[i] = id;
            }
        }

        public void Release(IReadOnlyList<Vector2Int> cells)
        {
            EnsureOccupant();
            foreach (var c in cells)
            {
                if (!Grid.InBounds(c)) continue;
                occupant[Index(c)] = 0;
            }
        }

        private int Index(Vector2Int c) => c.y * Grid.Width + c.x;

        private void EnsureOccupant()
        {
            int n = Grid.Width * Grid.Depth;
            if (occupant == null || occupant.Length != n)
                occupant = new int[n];
            if (frontReserved == null || frontReserved.Length != n)
                frontReserved = new int[n];
        }

        public bool IsFrontReserved(Vector2Int cell)
        {
            if (!Grid.InBounds(cell)) return false;
            EnsureOccupant();
            return frontReserved[Index(cell)] > 0;
        }

        public void ReserveFront(IReadOnlyList<Vector2Int> cells)
        {
            EnsureOccupant();
            foreach (var c in cells)
            {
                if (!Grid.InBounds(c)) continue;
                frontReserved[Index(c)]++;
            }
        }

        public void ReleaseFront(IReadOnlyList<Vector2Int> cells)
        {
            EnsureOccupant();
            foreach (var c in cells)
            {
                if (!Grid.InBounds(c)) continue;
                int i = Index(c);
                frontReserved[i] = Mathf.Max(0, frontReserved[i] - 1);
            }
        }
    }
}