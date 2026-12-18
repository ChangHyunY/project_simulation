namespace Yawha.Building
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Core;

    // 바닥에 놓인 가구 목록의 주인. 놓기(건설 예정) → 완공 → 철거를 모두 여기서 한다.
    // 0.1.0에서는 직원 대신 게임 시간 타이머가 짓는다.
    public sealed class FacilityManager : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [SerializeField] private Material plannedMaterial;      // 건설 예정 반투명
        [SerializeField] private Material demolishMaterial;     // 철거 대상 표시

        [Tooltip("켜면 직원이 건설 작업으로 짓는다. 끄면 0.1.0처럼 게임 시간 타이머로 완공.")]
        [SerializeField] private bool staffBuild = true;

        [Header("디버그")]
        [Tooltip("켜면 놓자마자 완공된다.")]
        [SerializeField] private bool instantBuild;

        private readonly Dictionary<int, PlacedFacility> facilities = new();
        private int nextId = 1;
        private Transform root;

        public IReadOnlyCollection<PlacedFacility> All => facilities.Values;
        public ShopFloor Floor => floor;
        public Material DemolishMaterial => demolishMaterial;
        public bool StaffBuild => staffBuild;

        public event Action<PlacedFacility> Planned;
        public event Action<PlacedFacility> Built;
        public event Action<PlacedFacility> Removed;

        private void Awake()
        {
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            root = new GameObject("Facilities").transform;
        }

        private void Update()
        {
            var tm = TimeManager.Instance;
            if (tm == null) return;
            foreach (var f in facilities.Values)
            {
                if (f.IsBuilt || f.View == null) continue;
                float t = staffBuild
                    ? (f.Def.BuildMinutes <= 0f ? 1f : f.BuildProgress / f.Def.BuildMinutes)
                    : f.TotalMinutes <= 0 ? 1f : (tm.TotalMinutes - f.StartMinute) / (float)f.TotalMinutes;
                f.View.SetProgress(t);
            }
        }

        public PlacedFacility Get(int id) => facilities.TryGetValue(id, out var f) ? f : null;

        public PlacedFacility At(Vector2Int cell) => Get(floor.OccupantAt(cell));
        public PlacedFacility AtEdge(EdgeId e) => Get(floor.EdgeOccupantAt(e));

        // 게임 시작 때 주는 가구: 돈을 받지 않고 바로 완공. 자리가 비어 있지 않으면 null.
        public PlacedFacility PlaceFree(FacilityDef def, Vector2Int anchor, int rot)
        {
            var cells = new List<Vector2Int>();
            var front = new List<Vector2Int>();
            Footprint.GetCells(anchor, def.Size, rot, cells);
            Footprint.GetFrontCells(anchor, def.Size, rot, Footprint.FrontSideAt(rot, def.FrontSide), front);
            foreach (var c in cells)
                if (!floor.IsBuildable(c) || floor.IsOccupied(c)) return null;
            return Place(def, anchor, rot, cells, front, free: true);
        }

        // 검사는 BuildController.Evaluate가 이미 했다고 보고, 돈만 다시 확인한다.
        public PlacedFacility Place(FacilityDef def, Vector2Int anchor, int rot,
                                    IReadOnlyList<Vector2Int> cells, IReadOnlyList<Vector2Int> frontCells,
                                    bool free = false)
        {
            var wallet = Wallet.Instance;
            if (!free && wallet != null && !wallet.TrySpend(def.Cost, Ledger.Build)) return null;

            var f = new PlacedFacility(nextId++, def, anchor, rot, cells, frontCells);
            facilities.Add(f.Id, f);
            floor.Occupy(f.Cells, f.Id);
            floor.ReserveFront(f.FrontCells);

            var grid = floor.Grid;
            var s = Footprint.RotatedSize(def.Size, rot);
            var pos = grid.CellToWorldCenter(anchor) + new Vector3(s.x - 1, 0f, s.y - 1) * (grid.CellSize / 2);
            FacilityView.Create(f, root, pos, Quaternion.Euler(0f, f.Rot * 90f, 0f), plannedMaterial);
            f.View.SetPlanned(true);
            f.Free = free;

            StartBuild(f, instant: free);
            return f;
        }

        // 벽·문 하나. 검사는 BuildController가 했다고 본다.
        public PlacedFacility PlaceEdge(FacilityDef def, EdgeId edge)
        {
            var wallet = Wallet.Instance;
            if (wallet != null && !wallet.TrySpend(def.Cost, Ledger.Build)) return null;

            var f = new PlacedFacility(nextId++, def, edge);
            facilities.Add(f.Id, f);
            floor.OccupyEdge(edge, f.Id, def.EdgeKind);

            var grid = floor.Grid;
            var view = FacilityView.Create(f, root, grid.EdgeToWorldCenter(edge), Quaternion.identity, plannedMaterial);
            view.FitToEdge(edge.Axis, grid.CellSize);
            view.SetPlanned(true);

            StartBuild(f);
            return f;
        }

        // 외벽: 무료, 바로 완공, 철거 불가. ShopShell이 부른다.
        public PlacedFacility PlaceEdgeFixed(FacilityDef def, EdgeId edge)
        {
            if (floor.IsEdgeOccupied(edge)) return null;
            var f = new PlacedFacility(nextId++, def, edge) { Free = true, Fixed = true };
            facilities.Add(f.Id, f);
            floor.OccupyEdge(edge, f.Id, def.EdgeKind);

            var grid = floor.Grid;
            var view = FacilityView.Create(f, root, grid.EdgeToWorldCenter(edge), Quaternion.identity, plannedMaterial);
            view.FitToEdge(edge.Axis, grid.CellSize);
            view.SetPlanned(true);

            StartBuild(f, instant: true);
            return f;
        }

        private void StartBuild(PlacedFacility f, bool instant = false)
        {
            GridNav.Invalidate();
            Planned?.Invoke(f);

            var tm = TimeManager.Instance;
            if (instant || instantBuild || tm == null || f.Def.BuildMinutes <= 0f)
            {
                Complete(f);
                return;
            }
            if (staffBuild) return;     // 직원이 건설 작업으로 AddBuildProgress를 부른다.
            f.StartMinute = tm.TotalMinutes;
            f.TotalMinutes = Math.Max(1, (long)Math.Ceiling(f.Def.BuildMinutes));
            f.TimerId = tm.Schedule(f.Def.BuildMinutes, () => Complete(f));
        }

        // 불러오기: 돈을 받지 않고 저장된 상태(완공·건설 진행)로 놓는다. 자리가 막혀 있으면 null.
        public PlacedFacility Restore(FacilityDef def, Vector2Int anchor, int rot, bool built, float progress, bool free)
        {
            var cells = new List<Vector2Int>();
            var front = new List<Vector2Int>();
            Footprint.GetCells(anchor, def.Size, rot, cells);
            Footprint.GetFrontCells(anchor, def.Size, rot, Footprint.FrontSideAt(rot, def.FrontSide), front);
            foreach (var c in cells)
                if (!floor.Grid.InBounds(c) || floor.IsOccupied(c)) return null;

            var f = new PlacedFacility(nextId++, def, anchor, rot, cells, front) { Free = free };
            facilities.Add(f.Id, f);
            floor.Occupy(f.Cells, f.Id);
            floor.ReserveFront(f.FrontCells);
            var grid = floor.Grid;
            var s = Footprint.RotatedSize(def.Size, rot);
            var pos = grid.CellToWorldCenter(anchor) + new Vector3(s.x - 1, 0f, s.y - 1) * (grid.CellSize / 2);
            FacilityView.Create(f, root, pos, Quaternion.Euler(0f, f.Rot * 90f, 0f), plannedMaterial);
            f.View.SetPlanned(true);
            RestoreBuild(f, built, progress);
            return f;
        }

        public PlacedFacility RestoreEdge(FacilityDef def, EdgeId edge, bool built, float progress)
        {
            if (floor.IsEdgeOccupied(edge)) return null;
            var f = new PlacedFacility(nextId++, def, edge);
            facilities.Add(f.Id, f);
            floor.OccupyEdge(edge, f.Id, def.EdgeKind);
            var grid = floor.Grid;
            var view = FacilityView.Create(f, root, grid.EdgeToWorldCenter(edge), Quaternion.identity, plannedMaterial);
            view.FitToEdge(edge.Axis, grid.CellSize);
            view.SetPlanned(true);
            RestoreBuild(f, built, progress);
            return f;
        }

        private void RestoreBuild(PlacedFacility f, bool built, float progress)
        {
            GridNav.Invalidate();
            Planned?.Invoke(f);
            if (built || f.Def.BuildMinutes <= 0f)
            {
                Complete(f);
                return;
            }
            f.BuildProgress = progress;
            var tm = TimeManager.Instance;
            if (staffBuild || tm == null) return;
            // 타이머 건설: 남은 시간만큼 다시 건다
            float left = Mathf.Max(1f, f.Def.BuildMinutes - progress);
            f.StartMinute = tm.TotalMinutes - (long)progress;
            f.TotalMinutes = Math.Max(1, (long)Math.Ceiling(f.Def.BuildMinutes));
            f.TimerId = tm.Schedule(left, () => Complete(f));
        }

        // 타이머 건설의 진행 (게임 분). 직원 건설은 BuildProgress.
        public float ProgressMinutes(PlacedFacility f)
        {
            if (f.IsBuilt) return f.Def.BuildMinutes;
            if (staffBuild || TimeManager.Instance == null) return f.BuildProgress;
            return TimeManager.Instance.TotalMinutes - f.StartMinute;
        }

        // 직원 건설: 게임 분만큼 진행하고, 다 지으면 true
        public bool AddBuildProgress(PlacedFacility f, float minutes)
        {
            if (f == null || f.IsBuilt || !facilities.ContainsKey(f.Id)) return true;
            f.BuildProgress += minutes;
            if (f.BuildProgress < f.Def.BuildMinutes) return false;
            Complete(f);
            return true;
        }

        public bool Exists(PlacedFacility f) => f != null && facilities.ContainsKey(f.Id);

        // 짓는 중이든 완공 후든 칸을 비우고 비용을 모두 돌려준다 (환불 비율은 아직 미정 → 전액).
        // 외벽(Fixed)은 철거할 수 없다.
        public bool Demolish(int id)
        {
            if (!facilities.TryGetValue(id, out var f) || f.Fixed) return false;
            return Remove(f);
        }

        // 외벽 걷기 (건설 영역이 넓어질 때). ShopShell만 쓴다.
        public bool RemoveFixed(int id)
        {
            if (!facilities.TryGetValue(id, out var f) || !f.Fixed) return false;
            return Remove(f);
        }

        private bool Remove(PlacedFacility f)
        {
            int id = f.Id;

            if (!f.IsBuilt && f.TimerId != 0 && TimeManager.Instance != null)
                TimeManager.Instance.Cancel(f.TimerId);

            facilities.Remove(id);
            if (f.IsEdge) floor.ReleaseEdge(f.Edge);
            else
            {
                floor.Release(f.Cells);
                floor.ReleaseFront(f.FrontCells);
            }
            if (f.View != null) Destroy(f.View.gameObject);
            if (Wallet.Instance != null && !f.Free) Wallet.Instance.Add(f.Def.Cost, Ledger.Refund);

            GridNav.Invalidate();
            Removed?.Invoke(f);
            return true;
        }

        // 디버그: 건설 예정을 모두 바로 완공
        [ContextMenu("건설 예정 모두 완공")]
        public void CompleteAllPlanned()
        {
            var list = new List<PlacedFacility>();
            foreach (var f in facilities.Values)
                if (!f.IsBuilt) list.Add(f);
            foreach (var f in list)
            {
                if (f.TimerId != 0 && TimeManager.Instance != null) TimeManager.Instance.Cancel(f.TimerId);
                Complete(f);
            }
        }

        private void Complete(PlacedFacility f)
        {
            if (f.IsBuilt || !facilities.ContainsKey(f.Id)) return;
            f.State = FacilityState.Built;
            GridNav.Invalidate();
            f.TimerId = 0;
            if (f.View != null) f.View.SetPlanned(false);
            Built?.Invoke(f);
        }
    }
}
