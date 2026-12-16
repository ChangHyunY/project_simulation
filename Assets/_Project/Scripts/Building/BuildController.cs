namespace Yawha.Building
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.InputSystem;
    using Yawha.Core;

    public sealed class BuildController : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [SerializeField] private Camera cam;
        [SerializeField] private FacilityManager facilities;

        private GameInput input;
        private readonly List<Vector2Int> cells = new();
        private readonly List<Vector2Int> frontCells = new();

        // 벽·문: 끌어서 한 줄로 놓는다.
        private readonly List<EdgeId> edgeLine = new();
        private readonly List<PlaceResult> edgeResults = new();
        private bool dragging;
        private EdgeId dragStart;
        private readonly List<EdgeId> okEdges = new();

        public IReadOnlyList<Vector2Int> Cells => cells;
        public IReadOnlyList<Vector2Int> FrontCells => frontCells;

        public bool IsActive { get; private set; }
        public FacilityDef Selected { get; private set; }
        public int Rot { get; private set; }
        public bool HasTarget { get; private set; }
        public Vector2Int Anchor { get; private set; }
        public Vector3 TargetPosition { get; private set; }  // 발자국 중심의 월드 좌표
        public Quaternion TargetRotation { get; private set; }  // Euler(0, Rot * 90, 0)
        public Vector3 FrontPosition { get; private set; }  // 앞면 칸들의 중심(월드)
        public Quaternion FrontRotation { get; private set; }   // Euler(0, side * 90, 0)
        public PlaceResult Result { get; private set; }
        public bool IsValid => Result == PlaceResult.Ok;

        // 철거 도구: 고른 가구 대신 마우스 아래 가구를 지운다.
        public bool DemolishMode { get; private set; }
        public PlacedFacility DemolishTarget { get; private set; }
        public bool PointerOverUI { get; private set; }

        public ShopFloor Floor => floor;
        public bool IsEdgeMode => Selected != null && Selected.IsEdge;
        public IReadOnlyList<EdgeId> EdgeLine => edgeLine;
        public IReadOnlyList<PlaceResult> EdgeResults => edgeResults;
        public int EdgeValidCount { get; private set; }
        public bool IsDragging => dragging;


        public event Action<bool> ModeChanged;          // 켜짐/꺼짐
        public event Action<FacilityDef> SelectionChanged;
        public event Action<bool> DemolishModeChanged;
        public event Action<PlacedFacility> DemolishTargetChanged;
        public event Action<PlacedFacility> Placed;   // 놓기 성공

        private void Awake()
        {
            input = InputManager.Instance.Actions;
            if (cam == null) cam = Camera.main;
            if (facilities == null) facilities = FindFirstObjectByType<FacilityManager>();
        }


        private void OnEnable()
        {
            if (InputManager.Instance == null) return;
            input.Shortcuts.ToggleBuild.performed += OnToggleBuild;
            input.Build.Rotate.performed += OnRotate;
            input.Build.Cancel.performed += OnCancel;
            input.Build.Place.performed += OnPlace;
        }

        private void OnDisable()
        {
            if (InputManager.Instance == null) return;
            input.Shortcuts.ToggleBuild.performed -= OnToggleBuild;
            input.Build.Rotate.performed -= OnRotate;
            input.Build.Cancel.performed -= OnCancel;
            input.Build.Place.performed -= OnPlace;
        }

        private void Update()
        {
            HasTarget = false;
            Result = PlaceResult.OutOfArea;
            edgeLine.Clear();
            edgeResults.Clear();
            EdgeValidCount = 0;

            // 입력 콜백 안에서는 IsPointerOverGameObject가 틀린 값을 줄 수 있어서 여기서 저장해 둔다.
            PointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (!IsActive || floor == null || cam == null || PointerOverUI)
            {
                SetDemolishTarget(null);
                return;
            }
            // 버튼을 UI 위나 화면 밖에서 뗐으면 끌기를 버린다.
            var placeAction = input.Build.Place;
            if (!IsEdgeMode || (dragging && !placeAction.IsPressed() && !placeAction.WasReleasedThisFrame()))
                dragging = false;
            if (Selected == null && !DemolishMode) return;

            var grid = floor.Grid;

            Vector2 screen = input.Build.Point.ReadValue<Vector2>();
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, grid.Origin);
            if (!plane.Raycast(ray, out float enter)) return;

            var world = ray.GetPoint(enter);
            if (IsEdgeMode)
            {
                UpdateEdgeLine(grid, world);
                return;
            }

            if (!grid.TryWorldToCell(world, out var hoverCell))
            {
                SetDemolishTarget(null);
                return;
            }

            if (DemolishMode)
            {
                var target = facilities != null ? facilities.At(hoverCell) : null;
                if (target == null && facilities != null && grid.TryNearestEdge(world, out var de))
                    target = facilities.AtEdge(de);
                if (target != null && target.Fixed) target = null;     // 외벽은 철거 불가
                SetDemolishTarget(target);
                return;
            }

            var s = Footprint.RotatedSize(Selected.Size, Rot);
            int side = Footprint.FrontSideAt(Rot, Selected.FrontSide);
            Anchor = hoverCell - (s - Vector2Int.one) / 2;
            Footprint.GetCells(Anchor, Selected.Size, Rot, cells);
            Footprint.GetFrontCells(Anchor, Selected.Size, Rot, side, frontCells);
            var offset = new Vector3(s.x - 1, 0f, s.y - 1) * (grid.CellSize / 2);
            TargetPosition = grid.CellToWorldCenter(Anchor) + offset;
            TargetRotation = Quaternion.Euler(0, Rot * 90f, 0);
            Vector3 sum = Vector3.zero;
            foreach (var f in frontCells)
                sum += grid.CellToWorldCenter(f);
            FrontPosition = sum / frontCells.Count;
            FrontRotation = Quaternion.Euler(0, side * 90, 0);
            Result = Evaluate();
            HasTarget = true;
        }

        private void UpdateEdgeLine(FloorGrid grid, Vector3 world)
        {
            var place = input.Build.Place;
            bool hasHover = grid.TryNearestEdge(world, out var hover);

            if (!dragging && hasHover && place.WasPressedThisFrame())
            {
                dragging = true;
                dragStart = hover;
            }

            if (dragging) BuildEdgeLine(grid, dragStart, world, edgeLine);
            else if (hasHover) edgeLine.Add(hover);

            int gold = Wallet.Instance != null ? Wallet.Instance.Gold : int.MaxValue;
            int spend = 0;
            okEdges.Clear();
            foreach (var e in edgeLine)
            {
                var r = EvaluateEdge(e);
                if (r == PlaceResult.Ok && Selected.EdgeKind == EdgeKind.Wall)
                {
                    // 앞에서 통과한 벽까지 함께 놓았다고 치고 길을 본다.
                    okEdges.Add(e);
                    if (!AllFrontsReachable(null, okEdges, null))
                    {
                        okEdges.RemoveAt(okEdges.Count - 1);
                        r = PlaceResult.BlocksPath;
                    }
                }
                if (r == PlaceResult.Ok)
                {
                    if (spend + Selected.Cost > gold) r = PlaceResult.NotEnoughGold;
                    else { spend += Selected.Cost; EdgeValidCount++; }
                }
                edgeResults.Add(r);
            }

            HasTarget = edgeLine.Count > 0;
            Result = PlaceResult.Ok;
            foreach (var r in edgeResults)
                if (r != PlaceResult.Ok) { Result = r; break; }

            if (dragging && place.WasReleasedThisFrame())
            {
                dragging = false;
                for (int i = 0; i < edgeLine.Count; i++)
                    if (edgeResults[i] == PlaceResult.Ok) facilities.PlaceEdge(Selected, edgeLine[i]);
            }
        }

        // 시작 엣지가 놓인 격자선을 따라, 마우스가 있는 칸까지 엣지를 잇는다.
        private static void BuildEdgeLine(FloorGrid grid, EdgeId start, Vector3 world, List<EdgeId> result)
        {
            result.Clear();
            if (start.Axis == EdgeAxis.V)
            {
                int z = Mathf.Clamp(Mathf.FloorToInt((world.z - grid.Origin.z) / grid.CellSize), 0, grid.Depth - 1);
                int lo = Mathf.Min(z, start.Z), hi = Mathf.Max(z, start.Z);
                for (int i = lo; i <= hi; i++) result.Add(new EdgeId(EdgeAxis.V, start.X, i));
            }
            else
            {
                int x = Mathf.Clamp(Mathf.FloorToInt((world.x - grid.Origin.x) / grid.CellSize), 0, grid.Width - 1);
                int lo = Mathf.Min(x, start.X), hi = Mathf.Max(x, start.X);
                for (int i = lo; i <= hi; i++) result.Add(new EdgeId(EdgeAxis.H, i, start.Z));
            }
        }

        private PlaceResult EvaluateEdge(EdgeId e)
        {
            if (!floor.IsEdgeBuildable(e)) return PlaceResult.OutOfArea;
            if (floor.IsEdgeOccupied(e)) return PlaceResult.Overlap;

            var (a, b) = floor.Grid.CellsOf(e);
            int occA = floor.OccupantAt(a), occB = floor.OccupantAt(b);
            if (occA != 0 && occA == occB) return PlaceResult.Overlap;     // 가구 한가운데

            // 문은 지나갈 수 있으니 앞면을 막지 않는다.
            if (Selected.EdgeKind == EdgeKind.Wall && (FrontOf(occA, b) || FrontOf(occB, a)))
                return PlaceResult.BlocksFront;
            return PlaceResult.Ok;
        }

        // 입구에서 놓인 가구(와 새 가구) 모두의 앞면 칸 중 하나 이상에 닿을 수 있는지
        private bool AllFrontsReachable(IReadOnlyList<Vector2Int> extraCells, IReadOnlyList<EdgeId> extraEdges,
                                        IReadOnlyList<Vector2Int> newFront)
        {
            GridPath.Flood(floor, floor.Entrance, extraCells, extraEdges, out var reached);
            if (newFront != null && !AnyReached(newFront, reached)) return false;
            if (facilities == null) return true;
            foreach (var f in facilities.All)
                if (!f.IsEdge && f.FrontCells.Count > 0 && !AnyReached(f.FrontCells, reached)) return false;
            return true;
        }

        private bool AnyReached(IReadOnlyList<Vector2Int> list, bool[] reached)
        {
            foreach (var c in list)
                if (GridPath.IsReached(floor, reached, c)) return true;
            return false;
        }

        // id번 가구의 앞면 칸에 cell이 있는지
        private bool FrontOf(int id, Vector2Int cell)
        {
            if (id == 0 || facilities == null) return false;
            var f = facilities.Get(id);
            if (f == null) return false;
            foreach (var c in f.FrontCells)
                if (c == cell) return true;
            return false;
        }

        public void SetActive(bool on)
        {
            if (IsActive == on) return;
            IsActive = on;

            if (on) input.Build.Enable();
            else
            {
                input.Build.Disable();
                Select(null);
                SetDemolishMode(false);
            }

            Debug.Log($"건설 모드 {(input.Build.enabled ? "켜짐" : "꺼짐")}");
            ModeChanged?.Invoke(IsActive);
        }

        // 나중에 건설 패널 버튼이 부를 함수
        public void Select(FacilityDef def)
        {
            if (def != null && !IsActive) return;
            if (def != null) SetDemolishMode(false);
            if (Selected == def) return;
            Selected = def;
            SelectionChanged?.Invoke(def);
        }

        // 건설 패널의 철거 버튼이 부른다.
        public void SetDemolishMode(bool on)
        {
            if (on && !IsActive) return;
            if (on) Select(null);
            if (DemolishMode == on) return;
            DemolishMode = on;
            if (!on) SetDemolishTarget(null);
            DemolishModeChanged?.Invoke(on);
        }

        private void SetDemolishTarget(PlacedFacility f)
        {
            if (DemolishTarget == f) return;
            DemolishTarget = f;
            DemolishTargetChanged?.Invoke(f);
        }

        private void OnToggleBuild(InputAction.CallbackContext ctx) =>
            SetActive(!IsActive);

        private void OnRotate(InputAction.CallbackContext ctx)
        {
            if (Selected == null || Selected.IsEdge) return;
            Rot = Footprint.NormalizeRot(Rot + 1);
        }

        private void OnCancel(InputAction.CallbackContext ctx)
        {
            if (dragging) dragging = false;
            else if (Selected != null) Select(null);
            else if (DemolishMode) SetDemolishMode(false);
            else SetActive(false);
        }

        private void OnPlace(InputAction.CallbackContext ctx)
        {
            if (PointerOverUI || facilities == null) return;

            if (DemolishMode)
            {
                if (DemolishTarget != null) facilities.Demolish(DemolishTarget.Id);
                SetDemolishTarget(null);
                return;
            }

            if (IsEdgeMode) return;     // 벽·문은 Update에서 누르고 떼는 것으로 처리
            if (!HasTarget || !IsValid) return;
            var placed = facilities.Place(Selected, Anchor, Rot, cells, frontCells);
            if (placed == null) return;
            // 다음 프레임 Evaluate에서 겹침으로 빨갛게 바뀐다. 같은 가구 선택은 그대로 둔다.
            Placed?.Invoke(placed);
        }

        private PlaceResult Evaluate()
        {
            foreach (var c in cells)
                if (!floor.IsBuildable(c))
                    return PlaceResult.OutOfArea;

            foreach (var c in cells)
                if (floor.IsOccupied(c)) return PlaceResult.Overlap;

            // 가구 안쪽을 가로지르는 벽·문
            var grid = floor.Grid;
            foreach (var c in cells)
            {
                var right = c + Vector2Int.right;
                var up = c + Vector2Int.up;
                if (cells.Contains(right) && floor.IsEdgeOccupied(grid.EdgeBetween(c, right))) return PlaceResult.Overlap;
                if (cells.Contains(up) && floor.IsEdgeOccupied(grid.EdgeBetween(c, up))) return PlaceResult.Overlap;
            }

            foreach (var c in frontCells)
                if (!floor.IsBuildable(c) || floor.IsOccupied(c))
                    return PlaceResult.FrontBlocked;

            // 가구와 앞면 칸 사이에 벽이 있으면 직원이 닿지 못한다.
            foreach (var fc in frontCells)
                foreach (var c in cells)
                    if ((fc - c).sqrMagnitude == 1 && floor.BlocksMove(grid.EdgeBetween(c, fc)))
                        return PlaceResult.FrontBlocked;

            foreach (var c in cells)
                if (floor.IsFrontReserved(c))
                    return PlaceResult.BlocksFront;

            if (!AllFrontsReachable(cells, null, frontCells))
                return PlaceResult.BlocksPath;

            if (Wallet.Instance != null && !Wallet.Instance.CanAfford(Selected.Cost))
                return PlaceResult.NotEnoughGold;

            return PlaceResult.Ok;
        }
    }
}