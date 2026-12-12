namespace Yawha.Building
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    public class GridDebugView : MonoBehaviour
    {
        [SerializeField] private int width = 12;
        [SerializeField] private int depth = 9;
        [SerializeField] private float cellSize = 1f;
        private FloorGrid grid;

        [SerializeField] private Camera cam;
        private bool hasHover;
        private Vector2Int hoverCell;

        private EdgeId? hoverEdge;

        private FloorGrid Build() => new FloorGrid(width, depth, transform.position, cellSize);

        private void OnValidate() => grid = Build();

        private void Awake()
        {
            grid = Build();
            if (cam == null) cam = Camera.main;
        }

        private void OnDrawGizmos()
        {
            if (grid == null || grid.Origin != transform.position)
                grid = Build();

            var lift = Vector3.up * 0.01f;
            for (int z = 0; z <= grid.Depth; ++z)
            {
                var start = grid.Origin + lift + grid.CellSize * z * Vector3.forward;
                var to = start + grid.CellSize * grid.Width * Vector3.right;
                Gizmos.DrawLine(start, to);
            }

            for (int x = 0; x <= grid.Width; ++x)
            {
                var start = grid.Origin + lift + grid.CellSize * x * Vector3.right;
                var to = start + grid.Depth * grid.CellSize * Vector3.forward;
                Gizmos.DrawLine(start, to);
            }

            var prevColor = Gizmos.color;
            if (hasHover)
            {
                Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.5f);
                Gizmos.DrawCube(grid.CellToWorldCenter(hoverCell) + lift, new Vector3(grid.CellSize, 0.02f, grid.CellSize));
                Gizmos.color = prevColor;
            }

            if (hoverEdge is EdgeId e)
            {
                var size = e.Axis == EdgeAxis.V ?
                    new Vector3(0.08f, 0.05f, grid.CellSize) :
                    new Vector3(grid.CellSize, 0.05f, 0.08f);
                Gizmos.color = Color.red;
                Gizmos.DrawCube(grid.EdgeToWorldCenter(e) + lift, size);
                Gizmos.color = prevColor;
            }
        }

        private void Update()
        {
            hasHover = false;
            hoverEdge = null;
            if (Mouse.current == null || cam == null) return;

            var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.up, grid.Origin);
            if (plane.Raycast(ray, out float enter))
            {
                var p = ray.GetPoint(enter);
                hasHover = grid.TryWorldToCell(p, out hoverCell);
                if (grid.TryNearestEdge(p, out var e))
                    hoverEdge = e;
            }
        }
    }
}