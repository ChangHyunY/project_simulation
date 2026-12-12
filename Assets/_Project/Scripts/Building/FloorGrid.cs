namespace Yawha.Building
{
    using System;
    using Unity.Collections;
    using UnityEditor.ShaderGraph.Internal;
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

        public bool TryNearestEdge(Vector3 world, out EdgeId edge)
        {
            float fx = (world.x - origin.x) / cellSize;
            float fz = (world.z - origin.z) / cellSize;
            var cell = new Vector2Int(Mathf.FloorToInt(fx), Mathf.FloorToInt(fz));

            float lx = fx - cell.x, lz = fz - cell.y;
            float dx = Mathf.Min(lx, 1f - lx);
            float dz = Mathf.Min(lz, 1f - lz);

            edge = dx < dz ?
                new EdgeId(EdgeAxis.V, lx < 0.5f ? cell.x : cell.x + 1, cell.y) :
                new EdgeId(EdgeAxis.H, cell.x, lz < 0.5f ? cell.y : cell.y + 1);

            return IsValidEdge(edge);
        }

        public bool IsValidEdge(EdgeId e)
        {
            if (e.Axis == EdgeAxis.V) return e.X >= 0 && e.X <= Width && e.Z >= 0 && e.Z < Depth;
            else return e.X >= 0 && e.X < Width && e.Z >= 0 && e.Z <= Depth;
        }

        public EdgeId EdgeBetween(Vector2Int a, Vector2Int b)
        {
            var d = b - a;
            if (d.y == 0 && Mathf.Abs(d.x) == 1) return new EdgeId(EdgeAxis.V, Mathf.Max(a.x, b.x), a.y);
            if (d.x == 0 && Mathf.Abs(d.y) == 1) return new EdgeId(EdgeAxis.H, a.x, Mathf.Max(a.y, b.y));
            throw new ArgumentException($"{a}와 {b}는 이웃이 아니에요");
        }

        public (Vector2Int a, Vector2Int b) CellsOf(EdgeId e)
        {
            if (e.Axis == EdgeAxis.V) return (new Vector2Int(e.X - 1, e.Z), new Vector2Int(e.X, e.Z));
            else return (new Vector2Int(e.X, e.Z - 1), new Vector2Int(e.X, e.Z));
        }

        public Vector3 EdgeToWorldCenter(EdgeId e)
        {
            return e.Axis == EdgeAxis.V ?
                origin + new Vector3(e.X, 0, e.Z + 0.5f) * cellSize :
                origin + new Vector3(e.X + 0.5f, 0, e.Z) * cellSize;
        }
    }
}