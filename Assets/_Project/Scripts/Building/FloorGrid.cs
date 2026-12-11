namespace Yawha.Building
{
    using UnityEngine;

    public sealed class FloorGrid
    {
        private readonly Vector3 origin;
        private readonly float cellSize;

        public Vector3 Origin => origin;
        public float CellSize => cellSize;

        public FloorGrid(int width, int depth, Vector3 origin, float cellSize = 1f)
        {
            Width = width;
            Depth = depth;
            this.origin = origin;
            this.cellSize = cellSize;
        }

        public int Width { get; }
        public int Depth { get; }

        public bool InBounds(Vector2Int cell) =>
            cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Depth;

        public Vector3 CellToWorldCenter(Vector2Int cell)
            => origin + new Vector3(cell.x + 0.5f, 0, cell.y + 0.5f) * cellSize;

        public bool TryWorldToCell(Vector3 world, out Vector2Int cell)
        {
            cell = new Vector2Int(
                Mathf.FloorToInt((world.x - origin.x) / cellSize), 
                Mathf.FloorToInt((world.z - origin.z) / cellSize));
            return InBounds(cell);
        }
    }
}