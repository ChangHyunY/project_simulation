namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.InputSystem;
    using Yawha.Building;
    using Yawha.Customers;
    using Yawha.Staff;

    // 건설 모드가 아닐 때 화면 클릭: 직원·손님·가구·벽·문 → 정보창, 빈 바닥 → 정보창 닫기(바닥은 선택 안 됨).
    // Esc는 HudTopRightView가 한곳에서 처리한다.
    public sealed class SelectionController : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private BuildController build;
        [SerializeField] private ShopFloor floor;
        [SerializeField] private FacilityManager facilities;
        [SerializeField] private InfoPanelView info;
        [SerializeField] private float edgePickDistance = 0.3f;   // 벽 중심선에서 이 거리(칸 크기 비율) 안이면 벽 선택

        private void Start()
        {
            if (cam == null) cam = Camera.main;
            if (build == null) build = FindFirstObjectByType<BuildController>();
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            if (facilities == null) facilities = FindFirstObjectByType<FacilityManager>();
            if (info == null) info = FindFirstObjectByType<InfoPanelView>();
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || cam == null || info == null) return;
            if (build != null && build.IsActive) return;
            if (!mouse.leftButton.wasPressedThisFrame || UiKit.PointerOverUI()) return;

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (Physics.Raycast(ray, out var hit, 200f))
            {
                var w = hit.collider.GetComponentInParent<Worker>();
                if (w != null) { info.Select(w); return; }
                var c = hit.collider.GetComponentInParent<Customer>();
                if (c != null) { info.Select(c); return; }
            }

            if (floor != null && facilities != null
                && new Plane(Vector3.up, floor.Grid.Origin).Raycast(ray, out float enter))
            {
                var p = ray.GetPoint(enter);
                var grid = floor.Grid;

                // 벽·문: 칸 테두리 가까이를 눌렀을 때
                if (grid.TryNearestEdge(p, out var e))
                {
                    var center = grid.EdgeToWorldCenter(e);
                    var d = p - center;
                    d.y = 0;
                    var wall = facilities.AtEdge(e);
                    if (wall != null && d.magnitude <= edgePickDistance * grid.CellSize * 1.8f
                        && DistanceToEdgeLine(p, center, grid, e) <= edgePickDistance * grid.CellSize)
                    {
                        info.Select(wall);
                        return;
                    }
                }

                if (grid.TryWorldToCell(p, out var cell))
                {
                    var f = facilities.At(cell);
                    if (f != null) { info.Select(f); return; }
                }
            }
            info.Clear();
        }

        // 엣지는 두 칸 사이 선분. 선분에 수직인 거리만 본다.
        private static float DistanceToEdgeLine(Vector3 p, Vector3 center, FloorGrid grid, EdgeId e)
        {
            var cells = grid.CellsOf(e);
            var a = grid.CellToWorldCenter(cells.a);
            var b = grid.CellToWorldCenter(cells.b);
            var normal = b - a;
            normal.y = 0;
            if (normal.sqrMagnitude < 1e-6f) return float.MaxValue;
            return Mathf.Abs(Vector3.Dot(p - center, normal.normalized));
        }
    }
}
