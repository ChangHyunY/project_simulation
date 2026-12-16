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

        [Header("디버그")]
        [Tooltip("켜면 놓자마자 완공된다.")]
        [SerializeField] private bool instantBuild;

        private readonly Dictionary<int, PlacedFacility> facilities = new();
        private int nextId = 1;
        private Transform root;

        public IReadOnlyCollection<PlacedFacility> All => facilities.Values;
        public ShopFloor Floor => floor;
        public Material DemolishMaterial => demolishMaterial;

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
                float t = f.TotalMinutes <= 0 ? 1f : (tm.TotalMinutes - f.StartMinute) / (float)f.TotalMinutes;
                f.View.SetProgress(t);
            }
        }

        public PlacedFacility Get(int id) => facilities.TryGetValue(id, out var f) ? f : null;

        public PlacedFacility At(Vector2Int cell) => Get(floor.OccupantAt(cell));
        public PlacedFacility AtEdge(EdgeId e) => Get(floor.EdgeOccupantAt(e));

        // 검사는 BuildController.Evaluate가 이미 했다고 보고, 돈만 다시 확인한다.
        public PlacedFacility Place(FacilityDef def, Vector2Int anchor, int rot,
                                    IReadOnlyList<Vector2Int> cells, IReadOnlyList<Vector2Int> frontCells)
        {
            var wallet = Wallet.Instance;
            if (wallet != null && !wallet.TrySpend(def.Cost)) return null;

            var f = new PlacedFacility(nextId++, def, anchor, rot, cells, frontCells);
            facilities.Add(f.Id, f);
            floor.Occupy(f.Cells, f.Id);
            floor.ReserveFront(f.FrontCells);

            var grid = floor.Grid;
            var s = Footprint.RotatedSize(def.Size, rot);
            var pos = grid.CellToWorldCenter(anchor) + new Vector3(s.x - 1, 0f, s.y - 1) * (grid.CellSize / 2);
            FacilityView.Create(f, root, pos, Quaternion.Euler(0f, f.Rot * 90f, 0f), plannedMaterial);
            f.View.SetPlanned(true);

            StartBuild(f);
            return f;
        }

        // 벽·문 하나. 검사는 BuildController가 했다고 본다.
        public PlacedFacility PlaceEdge(FacilityDef def, EdgeId edge)
        {
            var wallet = Wallet.Instance;
            if (wallet != null && !wallet.TrySpend(def.Cost)) return null;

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

        private void StartBuild(PlacedFacility f)
        {
            Planned?.Invoke(f);

            var tm = TimeManager.Instance;
            if (instantBuild || tm == null || f.Def.BuildMinutes <= 0f)
            {
                Complete(f);
                return;
            }
            f.StartMinute = tm.TotalMinutes;
            f.TotalMinutes = Math.Max(1, (long)Math.Ceiling(f.Def.BuildMinutes));
            f.TimerId = tm.Schedule(f.Def.BuildMinutes, () => Complete(f));
        }

        // 짓는 중이든 완공 후든 칸을 비우고 비용을 모두 돌려준다 (환불 비율은 아직 미정 → 전액).
        public bool Demolish(int id)
        {
            if (!facilities.TryGetValue(id, out var f)) return false;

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
            if (Wallet.Instance != null) Wallet.Instance.Add(f.Def.Cost);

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
            f.TimerId = 0;
            if (f.View != null) f.View.SetPlanned(false);
            Built?.Invoke(f);
        }
    }
}
