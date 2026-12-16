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

            // 입력 콜백 안에서는 IsPointerOverGameObject가 틀린 값을 줄 수 있어서 여기서 저장해 둔다.
            PointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (!IsActive || floor == null || cam == null || PointerOverUI)
            {
                SetDemolishTarget(null);
                return;
            }
            if (Selected == null && !DemolishMode) return;

            var grid = floor.Grid;

            Vector2 screen = input.Build.Point.ReadValue<Vector2>();
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, grid.Origin);
            if (!plane.Raycast(ray, out float enter)) return;

            var world = ray.GetPoint(enter);
            if (!grid.TryWorldToCell(world, out var hoverCell))
            {
                SetDemolishTarget(null);
                return;
            }

            if (DemolishMode)
            {
                SetDemolishTarget(facilities != null ? facilities.At(hoverCell) : null);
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
            if (Selected == null) return;
            Rot = Footprint.NormalizeRot(Rot + 1);
        }

        private void OnCancel(InputAction.CallbackContext ctx)
        {
            if (Selected != null) Select(null);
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

            foreach (var c in frontCells)
                if (!floor.IsBuildable(c) || floor.IsOccupied(c))
                    return PlaceResult.FrontBlocked;

            foreach (var c in cells)
                if (floor.IsFrontReserved(c))
                    return PlaceResult.BlocksFront;

            if (Wallet.Instance != null && !Wallet.Instance.CanAfford(Selected.Cost))
                return PlaceResult.NotEnoughGold;

            return PlaceResult.Ok;
        }
    }
}