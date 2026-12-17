namespace Yawha.Production
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;

    // 완공된 가구마다 Station을 만들고, 창고·진열 재고를 한곳에서 찾게 해 준다.
    // 게임 시작 때 약초가 든 보관함 하나를 놓는다 (기획서 초반 흐름 1).
    [DefaultExecutionOrder(-10)]
    public sealed class ProductionManager : MonoBehaviour
    {
        [SerializeField] private FacilityManager facilities;

        [Header("시작 보관함")]
        [SerializeField] private FacilityDef startStorage;
        [SerializeField] private Vector2Int startAnchor = new(1, 6);
        [Tooltip("0:+Z 1:+X 2:-Z 3:-X. 뒤쪽 벽에 붙이고 앞면이 가게 안을 보게")]
        [SerializeField, Range(0, 3)] private int startRot = 2;
        [SerializeField] private List<ItemAmount> startItems = new();

        [Header("아이템 (UI 순서)")]
        [SerializeField] private List<ItemDef> items = new();

        private readonly Dictionary<int, Station> stations = new();

        public static ProductionManager Instance { get; private set; }

        public IReadOnlyCollection<Station> All => stations.Values;
        public IReadOnlyList<ItemDef> Items => items;
        public FacilityManager Facilities => facilities;

        // 산농원(약초밭): 첫 손님 응대가 끝나면 열린다.
        public bool HerbFieldOpen { get; private set; }
        public event Action HerbFieldOpened;

        public event Action StockChanged;           // 창고·진열 수량이 바뀌면
        public event Action<Station> StationAdded;
        public event Action<Station> StationRemoved;

        private void Awake()
        {
            Instance = this;
            if (facilities == null) facilities = FindFirstObjectByType<FacilityManager>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            facilities.Built += OnBuilt;
            facilities.Removed += OnRemoved;
        }

        private void OnDisable()
        {
            facilities.Built -= OnBuilt;
            facilities.Removed -= OnRemoved;
        }

        private void Start()
        {
            if (startStorage == null || Yawha.Save.SaveManager.Loading) return;
            var f = facilities.PlaceFree(startStorage, startAnchor, startRot);
            if (f == null)
            {
                Debug.LogWarning("[Production] 시작 보관함을 놓지 못했어요 (자리 확인)", this);
                return;
            }
            var st = Get(f.Id);
            if (st == null) return;
            foreach (var a in startItems) st.Stock.Add(a.item, a.count);
        }

        public Station Get(int facilityId) => stations.TryGetValue(facilityId, out var s) ? s : null;

        public void OpenHerbField()
        {
            if (HerbFieldOpen) return;
            HerbFieldOpen = true;
            HerbFieldOpened?.Invoke();
        }

        // 불러오기: 알림 없이 약초밭 상태만 맞춘다.
        public void RestoreHerbField(bool open) => HerbFieldOpen = open;

        private void OnBuilt(PlacedFacility f)
        {
            if (f.IsEdge || f.Def.Role == FacilityRole.None) return;
            var st = new Station(f, facilities.Floor.Grid);
            stations[f.Id] = st;
            st.Stock.Changed += RaiseStock;
            StationAdded?.Invoke(st);
            RaiseStock();
        }

        // 철거하면 안에 있던 물건은 다른 보관함으로 옮기고, 자리가 없으면 사라진다.
        private void OnRemoved(PlacedFacility f)
        {
            if (!stations.TryGetValue(f.Id, out var st)) return;
            stations.Remove(f.Id);
            st.Stock.Changed -= RaiseStock;
            foreach (var inv in new[] { st.Stock, st.Input, st.Output })
                foreach (var kv in new List<KeyValuePair<ItemDef, int>>(inv.Items))
                    StoreAnywhere(kv.Key, kv.Value);
            StationRemoved?.Invoke(st);
            RaiseStock();
        }

        private void RaiseStock() => StockChanged?.Invoke();

        // ---- 찾기 ----

        public IEnumerable<Station> OfRole(FacilityRole role)
        {
            foreach (var s in stations.Values)
                if (s.Role == role) yield return s;
        }

        public bool AnyBuilt(FacilityRole role)
        {
            foreach (var s in stations.Values)
                if (s.Role == role) return true;
            return false;
        }

        // 창고(보관함) 전체 수량
        public int StorageCount(ItemDef item)
        {
            int n = 0;
            foreach (var s in OfRole(FacilityRole.Storage)) n += s.Stock.Count(item);
            return n;
        }

        public int StorageAvailable(ItemDef item)
        {
            int n = 0;
            foreach (var s in OfRole(FacilityRole.Storage)) n += s.Stock.Available(item);
            return n;
        }

        public int DisplayCount(ItemDef item = null)
        {
            int n = 0;
            foreach (var s in OfRole(FacilityRole.Display))
                n += item == null ? s.Stock.Total : s.Stock.Count(item);
            return n;
        }

        public int StorageFree()
        {
            int n = 0;
            foreach (var s in OfRole(FacilityRole.Storage)) n += s.Stock.Free;
            return n;
        }

        // 가까운 순으로 고르지 않고 가장 많이 가진 곳을 고른다 (직원 왕복을 줄이려고).
        public Station StorageWith(ItemDef item, int min = 1)
        {
            Station best = null;
            foreach (var s in OfRole(FacilityRole.Storage))
            {
                int a = s.Stock.Available(item);
                if (a >= min && (best == null || a > best.Stock.Available(item))) best = s;
            }
            return best;
        }

        public Station StorageWithSpace(Vector3 near)
        {
            Station best = null;
            float bd = float.MaxValue;
            foreach (var s in OfRole(FacilityRole.Storage))
            {
                if (s.Stock.Free <= 0) continue;
                float d = (s.StaffPoint - near).sqrMagnitude;
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        // 보관함 어디든 넣는다. 넣지 못한 수를 돌려준다.
        public int StoreAnywhere(ItemDef item, int amount)
        {
            foreach (var s in OfRole(FacilityRole.Storage))
            {
                if (amount <= 0) break;
                amount -= s.Stock.Add(item, amount);
            }
            return amount;
        }
    }
}
