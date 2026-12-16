namespace Yawha.Building
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    public class GridDebugView : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [SerializeField] private Camera cam;
        private bool hasHover;
        private Vector2Int hoverCell;

        [SerializeField] private FacilityDef store; // 1×1
        [SerializeField] private FacilityDef brew;  // 2×1
        [SerializeField] private FacilityDef bed;   // 1×2

        private EdgeId? hoverEdge;

        [SerializeField] private BuildController controller;

        private void Awake()
        {
            if (cam == null) cam = Camera.main;
        }

        private void OnDrawGizmos()
        {
            if (floor == null) return;
            var grid = floor.Grid;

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

            // 점유된 칸은 파랗게, 앞면 예약 칸은 옅은 노랑, 건설 영역 밖 칸은 어둡게
            var outsideColor = new Color(0.1f, 0.1f, 0.1f, 0.35f);
            var occupiedColor = new Color(0.2f, 0.4f, 1f, 0.5f);
            var reservedColor = new Color(1f, 0.85f, 0.2f, 0.25f);
            var areaFlat = new Vector3(grid.CellSize, 0.01f, grid.CellSize);
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var c = new Vector2Int(x, z);
                    if (floor.IsOccupied(c))
                    {
                        Gizmos.color = occupiedColor;
                        Gizmos.DrawCube(grid.CellToWorldCenter(c) + lift * 0.5f, areaFlat);
                    }
                    else if (floor.IsFrontReserved(c))
                    {
                        Gizmos.color = reservedColor;
                        Gizmos.DrawCube(grid.CellToWorldCenter(c) + lift * 0.5f, areaFlat);
                    }
                    else if (!floor.IsBuildable(c))
                    {
                        Gizmos.color = outsideColor;
                        Gizmos.DrawCube(grid.CellToWorldCenter(c) + lift * 0.5f, areaFlat);
                    }
                }
            }

            // 입구 칸 (길 막힘 검사의 시작점)
            Gizmos.color = new Color(0.31f, 0.82f, 0.71f, 0.6f);
            Gizmos.DrawCube(grid.CellToWorldCenter(floor.Entrance) + lift, flat);

            // 놓인 벽(빨강 계열)과 문(초록 계열)
            for (int z = 0; z <= grid.Depth; z++)
                for (int x = 0; x <= grid.Width; x++)
                {
                    DrawEdgeGizmo(grid, new EdgeId(EdgeAxis.V, x, z), lift);
                    DrawEdgeGizmo(grid, new EdgeId(EdgeAxis.H, x, z), lift);
                }

            // 가구를 고르지 않았을 때만 마우스 칸을 노랗게 (앞면 노랑과 겹치지 않게)
            if (hasHover && (controller == null || !controller.HasTarget))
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

            if (controller != null && controller.HasTarget)
            {
                Gizmos.color = new Color(0.2f, 0.8f, 0.3f, 0.6f);
                var center = Vector3.zero;
                foreach (var c in controller.Cells)
                {
                    var p = grid.CellToWorldCenter(c);
                    Gizmos.DrawCube(p + lift, flat);
                    center += p;
                }
                center /= controller.Cells.Count;

                Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
                foreach (var c in controller.FrontCells)
                    Gizmos.DrawCube(grid.CellToWorldCenter(c) + lift, flat);

                Gizmos.color = Color.blue;
                var forward = controller.FrontRotation * Vector3.forward;
                Gizmos.DrawRay(center + lift * 5, forward * grid.CellSize);
            }

            Gizmos.color = prevColor;
        }

        private void DrawEdgeGizmo(FloorGrid grid, EdgeId e, Vector3 lift)
        {
            if (!grid.IsValidEdge(e)) return;
            var kind = floor.EdgeKindAt(e);
            if (kind == EdgeKind.None) return;
            Gizmos.color = kind == EdgeKind.Wall ? new Color(0.8f, 0.3f, 0.2f, 0.8f) : new Color(0.3f, 0.8f, 0.3f, 0.8f);
            var size = e.Axis == EdgeAxis.V ? new Vector3(0.1f, 0.1f, grid.CellSize) : new Vector3(grid.CellSize, 0.1f, 0.1f);
            Gizmos.DrawCube(grid.EdgeToWorldCenter(e) + lift, size);
        }

        private void Update()
        {
            hasHover = false;
            hoverEdge = null;

            if (controller == null || floor == null) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) controller.Select(store);
                if (kb.digit2Key.wasPressedThisFrame) controller.Select(brew);
                if (kb.digit3Key.wasPressedThisFrame) controller.Select(bed);
            }

            if (Mouse.current == null || cam == null) return;

            var grid = floor.Grid;
            var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.up, grid.Origin);
            if (!plane.Raycast(ray, out float enter)) return;

            var point = ray.GetPoint(enter);
            hasHover = grid.TryWorldToCell(point, out hoverCell);
            if (grid.TryNearestEdge(point, out var e))
                hoverEdge = e;
        }
    }
}
