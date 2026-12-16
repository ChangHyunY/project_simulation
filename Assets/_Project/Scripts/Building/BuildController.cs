namespace Yawha.Building
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.InputSystem;
    using Yawha.Core;

    public sealed class BuildController : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [SerializeField] private Camera cam;

        private GameInput input;
        private readonly List<Vector2Int> cells = new();
        private readonly List<Vector2Int> frontCells = new();

        private int nextId = 1;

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


        public event Action<bool> ModeChanged;          // 켜짐/꺼짐
        public event Action<FacilityDef> SelectionChanged;

        private void Awake()
        {
            input = InputManager.Instance.Actions;
            if (cam == null) cam = Camera.main;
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

            if (!IsActive || Selected == null || floor == null || cam == null) return;

            var grid = floor.Grid;

            Vector2 screen = input.Build.Point.ReadValue<Vector2>();
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, grid.Origin);
            if (!plane.Raycast(ray, out float enter)) return;

            var world = ray.GetPoint(enter);
            if (!grid.TryWorldToCell(world, out var hoverCell)) return;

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
            }

            Debug.Log($"건설 모드 {(input.Build.enabled ? "켜짐" : "꺼짐")}");
            ModeChanged?.Invoke(IsActive);
        }

        // 나중에 건설 패널 버튼이 부를 함수
        public void Select(FacilityDef def)
        {
            if (def != null && !IsActive) return;
            if (Selected == def) return;
            Selected = def;
            SelectionChanged?.Invoke(def);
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
            else SetActive(false);
        }

        // 지금은 로그만 (실제 놓기는 5단계)
        private void OnPlace(InputAction.CallbackContext ctx)
        {
            if (!HasTarget) return;
            if (!IsValid)
            {
                Debug.Log($"놓을 수 없습니다: {Result}");
                return;
            }
            floor.Occupy(cells, nextId++);
            floor.ReserveFront(frontCells);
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