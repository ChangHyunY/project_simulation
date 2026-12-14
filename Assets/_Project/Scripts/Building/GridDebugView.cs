namespace Yawha.Building
{
    using System.Collections.Generic;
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

        [SerializeField] private FacilityDef store; // 1×1
        [SerializeField] private FacilityDef brew;  // 2×1
        [SerializeField] private FacilityDef bed;   // 1×2

        private readonly List<Vector2Int> footCells = new();
        private readonly List<Vector2Int> frontCells = new();
        private bool hasFoot;

        private EdgeId? hoverEdge;

        [SerializeField] private BuildController controller;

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
            var flat = new Vector3(grid.CellSize, 0.02f, grid.CellSize);

            // 가구를 고르지 않았을 때만 마우스 칸을 노랗게 (앞면 노랑과 겹치지 않게)
            if (hasHover && !hasFoot)
            {
                Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.5f);
                Gizmos.DrawCube(grid.CellToWorldCenter(hoverCell) + lift, flat);
            }

            if (hoverEdge is EdgeId e)
            {
                var size = e.Axis == EdgeAxis.V ?
                    new Vector3(0.08f, 0.05f, grid.CellSize) :
                    new Vector3(grid.CellSize, 0.05f, 0.08f);
                Gizmos.color = Color.red;
                Gizmos.DrawCube(grid.EdgeToWorldCenter(e) + lift, size);
            }

            if (hasFoot)
            {
                Gizmos.color = new Color(0.2f, 0.8f, 0.3f, 0.6f);
                var center = Vector3.zero;
                foreach (var c in footCells)
                {
                    var p = grid.CellToWorldCenter(c);
                    Gizmos.DrawCube(p + lift, flat);
                    center += p;
                }
                center /= footCells.Count;

                Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
                foreach (var c in frontCells)
                    Gizmos.DrawCube(grid.CellToWorldCenter(c) + lift, flat);

                Gizmos.color = Color.blue;
                var forward = Quaternion.Euler(0, controller.Rot * 90, 0) * Vector3.forward;
                Gizmos.DrawRay(center + lift * 5, forward * grid.CellSize);
            }

            Gizmos.color = prevColor;
        }

        private void Update()
        {
            hasHover = false;
            hasFoot = false;
            hoverEdge = null;

            if(controller == null) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) controller.Select(store);
                if (kb.digit2Key.wasPressedThisFrame) controller.Select(brew);
                if (kb.digit3Key.wasPressedThisFrame) controller.Select(bed);
            }

            if (Mouse.current == null || cam == null) return;

            var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.up, grid.Origin);
            if (!plane.Raycast(ray, out float enter)) return;

            var point = ray.GetPoint(enter);
            hasHover = grid.TryWorldToCell(point, out hoverCell);
            if (grid.TryNearestEdge(point, out var e))
                hoverEdge = e;

            if (hasHover && controller.IsActive && controller.Selected != null)
            {
                var size = controller.Selected.Size;
                var rot = controller.Rot;
                var s = Footprint.RotatedSize(size, rot);
                var anchor = hoverCell - (s - Vector2Int.one) / 2;
                Footprint.GetCells(anchor, size, rot, footCells);
                Footprint.GetFrontCells(anchor, size, rot, frontCells);
                hasFoot = true;
            }
        }
    }
}
