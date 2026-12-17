namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.InputSystem;
    using Yawha.Building;
    using Yawha.Customers;
    using Yawha.Production;
    using Yawha.Staff;

    // 건설 모드가 아닐 때 화면 클릭: 직원·손님 → 정보 창, 약초 가공대·물약 제조대 → 주문 창, 빈 곳 → 닫기.
    public sealed class SelectionController : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private BuildController build;
        [SerializeField] private ShopFloor floor;
        [SerializeField] private FacilityManager facilities;
        [SerializeField] private DockView dock;
        [SerializeField] private InfoPanelView info;

        private void Start()
        {
            if (cam == null) cam = Camera.main;
            if (build == null) build = FindFirstObjectByType<BuildController>();
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            if (facilities == null) facilities = FindFirstObjectByType<FacilityManager>();
            if (dock == null) dock = FindFirstObjectByType<DockView>();
            if (info == null) info = FindFirstObjectByType<InfoPanelView>();
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || cam == null) return;
            if (build != null && build.IsActive)
            {
                if (dock != null) dock.Close();
                return;
            }
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) CloseAll();
            if (!mouse.leftButton.wasPressedThisFrame || UiKit.PointerOverUI()) return;

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (Physics.Raycast(ray, out var hit, 200f))
            {
                var w = hit.collider.GetComponentInParent<Worker>();
                if (w != null) { info.Show(w); return; }
                var c = hit.collider.GetComponentInParent<Customer>();
                if (c != null) { info.Show(c); return; }
            }

            if (new Plane(Vector3.up, floor.Grid.Origin).Raycast(ray, out float enter)
                && floor.Grid.TryWorldToCell(ray.GetPoint(enter), out var cell))
            {
                var f = facilities.At(cell);
                var st = f != null && ProductionManager.Instance != null ? ProductionManager.Instance.Get(f.Id) : null;
                if (st != null && st.Role == FacilityRole.Workbench)
                {
                    dock.Open(st);
                    return;
                }
                if (st != null && st.Role == FacilityRole.Research)
                {
                    CloseAll();
                    var rp = FindFirstObjectByType<ResearchPanelView>();
                    if (rp != null) rp.Show(true);
                    return;
                }
            }
            CloseAll();
        }

        private void CloseAll()
        {
            if (dock != null) dock.Close();
            if (info != null) info.Close();
        }
    }
}
