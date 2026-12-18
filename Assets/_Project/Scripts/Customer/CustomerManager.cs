namespace Yawha.Customers
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Production;
    using Yawha.Staff;

    // 손님 등장과 판매 기록. 포션 거치대와 가판대가 모두 완공되면 손님이 오기 시작한다 (기획서 초반 흐름 5).
    // 밤(20:00–06:00) 영업은 따로 고르지 않고 직원 일정으로 정해진다 (기획서 시간과 낮밤):
    // 그 시각에 수면이 아닌 일정(일과·식사·자유)인 직원이 한 명이라도 있으면 영업, 모두 자는 시각에는 휴업.
    // 영업이면 밤 손님(경비병)과 낮밤 손님이 오고, 휴업이면 손님이 오지 않는 대신 연구 속도 보너스(ResearchMultiplier)를 준다.
    public sealed class CustomerManager : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [Tooltip("손님 사이 간격 (게임 분)")]
        [SerializeField] private Vector2 spawnGap = new(15f, 35f);
        [SerializeField] private int maxInShop = 4;
        [Tooltip("서쪽 마을 길 경로점 (칸 좌표, 격자 밖이어도 됨). 마을 끝 → 가게 앞 길 순서. 마지막 점은 가게 격자 둘레 4칸 안이어야 해요.")]
        [SerializeField] private List<Vector2> westRoad = new() { new(-16, -2), new(-2, -2) };
        [Tooltip("동쪽 마을 길 경로점. 마을 끝 → 가게 앞 길 순서.")]
        [SerializeField] private List<Vector2> eastRoad = new() { new(28, -2), new(13, -2) };

        [Header("밤 영업")]
        [Tooltip("밤에 휴업하면 연구 속도에 곱하는 값")]
        [SerializeField] private float closedNightResearch = 1.3f;

        private readonly List<Resident> roster = new();
        private readonly List<Customer> active = new();
        private float nextSpawn = 5f;
        private bool lastNightOpen;
        private Transform root;

        public static CustomerManager Instance { get; private set; }

        public IReadOnlyList<Resident> Roster => roster;
        public IReadOnlyList<Customer> Active => active;
        public int SalesCount { get; private set; }
        public int Revenue { get; private set; }
        public int SatisfiedCount { get; private set; }
        public bool Open { get; private set; }
        public Vector3 StreetWest => RoadPoint(westRoad[westRoad.Count - 1]);
        public Vector3 StreetEast => RoadPoint(eastRoad[eastRoad.Count - 1]);

        private Vector3 RoadPoint(Vector2 c) => floor.Grid.Origin + new Vector3(c.x + 0.5f, 0f, c.y + 0.5f) * floor.Grid.CellSize;

        // 마을 끝 → 가게 앞 길
        private List<Vector3> Road(List<Vector2> road)
        {
            var list = new List<Vector3>();
            foreach (var c in road) list.Add(RoadPoint(c));
            return list;
        }

        private void OnDrawGizmosSelected()
        {
            if (floor == null) return;
            foreach (var road in new[] { westRoad, eastRoad })
            {
                Gizmos.color = new Color(0.9f, 0.7f, 0.2f, 0.9f);
                for (int i = 0; i < road.Count; i++)
                {
                    var p = RoadPoint(road[i]) + Vector3.up * 0.1f;
                    Gizmos.DrawSphere(p, 0.2f);
                    if (i > 0) Gizmos.DrawLine(RoadPoint(road[i - 1]) + Vector3.up * 0.1f, p);
                }
            }
        }

        public event Action<Customer, int> Sold;
        public event Action<Resident> ResidentSatisfied;
        public event Action<Customer> Arrived;
        public event Action<bool> OpenChanged;
        public event Action<bool> NightOpenChanged;
        public event Action<string> Notice;

        public float ClosedNightResearchBonus => closedNightResearch;

        // 그 시각(0~23시)에 깨어 있는(수면이 아닌 일정의) 직원이 있는가
        public static bool AnyAwakeAt(int hour)
        {
            var sm = StaffManager.Instance;
            if (sm == null) return false;
            foreach (var w in sm.Workers)
                if (w != null && w.Member.BlockAt(hour) != Block.Sleep) return true;
            return false;
        }

        // 지금 밤이고 영업 중인가 (깨어 있는 직원이 있음). 낮에는 false.
        public bool NightOpen
        {
            get
            {
                var tm = TimeManager.Instance;
                return tm != null && tm.IsNight && AnyAwakeAt(tm.Hour);
            }
        }

        // 지금 밤이고 휴업 중인가 (모든 직원이 자는 시각)
        public bool NightClosed
        {
            get
            {
                var tm = TimeManager.Instance;
                return tm != null && tm.IsNight && !AnyAwakeAt(tm.Hour);
            }
        }

        // 지금 손님을 받는 중인가 (가게가 준비됐고, 낮이거나 밤 영업 중)
        public bool AcceptingNow => Open && !NightClosed;

        // 연구 속도 배율: 밤에 휴업 중이면 보너스. 연구 시스템이 곱해서 쓴다.
        public float ResearchMultiplier => NightClosed ? closedNightResearch : 1f;

        // 불러오기: 주민 기록(roster 순서 그대로)과 판매 기록
        public void Restore(int sales, int revenue)
        {
            SalesCount = sales;
            Revenue = revenue;
            int n = 0;
            foreach (var r in roster) if (r.Satisfied) n++;
            SatisfiedCount = n;
            lastNightOpen = NightOpen;
        }

        private void Awake()
        {
            if (westRoad.Count == 0) westRoad.Add(new Vector2(-2, -2));
            if (eastRoad.Count == 0) eastRoad.Add(new Vector2(13, -2));
            Instance = this;
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            roster.AddRange(Resident.CreateRoster());
            root = new GameObject("Customers").transform;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            var tm = TimeManager.Instance;
            if (tm == null) return;
            tm.OnHour += OnHour;
            tm.OnNightStart += OnNightStart;
        }

        private void OnDisable()
        {
            var tm = TimeManager.Instance;
            if (tm == null) return;
            tm.OnHour -= OnHour;
            tm.OnNightStart -= OnNightStart;
        }

        private int BonusPercent => Mathf.RoundToInt((closedNightResearch - 1f) * 100f);

        private void OnHour(int hour)
        {
            if (hour == 19 && Open)
                Notice?.Invoke(AnyAwakeAt(20)
                    ? "1시간 뒤 밤이에요 · 20시에 깨어 있는 직원이 있어서 밤에도 영업해요"
                    : $"1시간 뒤 밤이에요 · 20시에 모든 직원이 자서 휴업해요 (연구 +{BonusPercent}%)");
            if (hour != 20) CheckNightChange(false);     // 20시는 OnNightStart가 알린다
        }

        private void OnNightStart() => CheckNightChange(true);

        // 밤 영업 ↔ 휴업이 바뀌면 알린다. 직원 일정이 바뀌면 다음 정시에 반영된다.
        private void CheckNightChange(bool nightStart)
        {
            bool open = NightOpen;
            var tm = TimeManager.Instance;
            bool night = tm != null && tm.IsNight;
            if (!night) { lastNightOpen = false; return; }
            if (!nightStart && open == lastNightOpen) return;
            lastNightOpen = open;
            NightOpenChanged?.Invoke(open);
            if (!Open) return;
            if (nightStart)
                Notice?.Invoke(open
                    ? "밤이 됐어요 · 깨어 있는 직원이 있어서 영업해요 · 경비병이 찾아와요"
                    : $"밤이 됐어요 · 모든 직원이 자는 시간이라 휴업해요 · 연구가 {BonusPercent}% 빨라요");
            else
                Notice?.Invoke(open
                    ? "깨어 있는 직원이 생겨서 밤 영업을 시작해요"
                    : $"모든 직원이 잠들어서 휴업해요 · 연구가 {BonusPercent}% 빨라요");
        }

        private void Update()
        {
            var tm = TimeManager.Instance;
            var pm = ProductionManager.Instance;
            if (tm == null || pm == null || tm.Speed == 0) return;

            bool open = pm.AnyBuilt(FacilityRole.Display) && pm.AnyBuilt(FacilityRole.Counter);
            if (open != Open)
            {
                Open = open;
                OpenChanged?.Invoke(open);
            }
            active.RemoveAll(c => c == null);
            if (!AcceptingNow) return;

            nextSpawn -= tm.DeltaMinutes;
            if (nextSpawn > 0f) return;
            nextSpawn = UnityEngine.Random.Range(spawnGap.x, spawnGap.y) / Yawha.Research.ResearchManager.VisitScale;
            if (active.Count >= maxInShop) return;
            TrySpawn(pm, tm.Hour);
        }

        private void TrySpawn(ProductionManager pm, int hour)
        {
            var pool = new List<Resident>();
            foreach (var r in roster)
            {
                if (r.InShop) continue;
                var info = Resident.TypeInfo(r.Type);
                bool inHours = info.from < info.to ? hour >= info.from && hour < info.to : hour >= info.from || hour < info.to;
                if (inHours) pool.Add(r);
            }
            if (pool.Count == 0) return;

            ItemDef wanted = null;
            foreach (var it in pm.Items)
                if (it != null && it.Category == ItemCategory.Potion) { wanted = it; break; }
            if (wanted == null) return;

            Station counter = null;
            foreach (var s in pm.OfRole(FacilityRole.Counter))
                if (counter == null || s.Queue.Count < counter.Queue.Count) counter = s;
            if (counter == null) return;

            var res = pool[UnityEngine.Random.Range(0, pool.Count)];
            bool west = UnityEngine.Random.value < 0.5f;
            var arrive = Road(west ? westRoad : eastRoad);
            var leave = Road(west ? eastRoad : westRoad);
            leave.Reverse();    // 가게 앞 길 → 마을 끝
            res.InShop = true;
            res.Found = true;
            res.Visits++;
            var c = Customer.Spawn(this, res, wanted, counter, arrive, leave, root);
            c.Left += OnLeft;
            active.Add(c);
            Arrived?.Invoke(c);
        }

        private void OnLeft(Customer c)
        {
            c.Resident.InShop = false;
        }

        public void OnSold(Customer c, int pay)
        {
            SalesCount++;
            Revenue += pay;
            if (Wallet.Instance != null)
            {
                int basePay = Mathf.Min(pay, c.Price);
                Wallet.Instance.Add(basePay, Ledger.Sales);
                if (pay > basePay) Wallet.Instance.Add(pay - basePay, Ledger.Bonus);
            }
            Ledger.CountSale();
            if (c.AllMet == true && !c.Resident.Satisfied)
            {
                c.Resident.Satisfied = true;
                SatisfiedCount++;
                ResidentSatisfied?.Invoke(c.Resident);
            }
            Sold?.Invoke(c, pay);
            if (ProductionManager.Instance != null) ProductionManager.Instance.OpenHerbField();
        }

        public void OnFailed(Customer c) { }
    }
}
