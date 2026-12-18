namespace Yawha.Customers
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Production;

    // 손님 등장과 판매 기록. 포션 거치대와 가판대가 모두 완공되면 손님이 오기 시작한다 (기획서 초반 흐름 5).
    // 밤(20:00–06:00)에는 영업·휴업을 고른다 (기획서 "밤 선택"). 영업이면 밤 손님(경비병)과 낮밤 손님이 오고,
    // 휴업이면 손님이 오지 않는 대신 연구 속도 보너스(ResearchMultiplier)를 준다.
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
        [Tooltip("켜면 밤에도 가게를 연다. 기본은 휴업.")]
        [SerializeField] private bool nightOpen;
        [Tooltip("밤에 휴업하면 연구 속도에 곱하는 값")]
        [SerializeField] private float closedNightResearch = 1.3f;

        private readonly List<Resident> roster = new();
        private readonly List<Customer> active = new();
        private float nextSpawn = 5f;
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

        // 밤 영업 선택. 낮에 바꿔 두면 다음 밤부터, 밤에 바꾸면 바로 적용된다.
        public bool NightOpen => nightOpen;
        public float ClosedNightResearchBonus => closedNightResearch;

        // 지금 손님을 받는 중인가 (가게가 준비됐고, 낮이거나 밤 영업 중)
        public bool AcceptingNow
        {
            get
            {
                var tm = TimeManager.Instance;
                return Open && (tm == null || !tm.IsNight || nightOpen);
            }
        }

        // 연구 속도 배율: 밤에 휴업 중이면 보너스. 연구 시스템이 곱해서 쓴다.
        public float ResearchMultiplier
        {
            get
            {
                var tm = TimeManager.Instance;
                return tm != null && tm.IsNight && !nightOpen ? closedNightResearch : 1f;
            }
        }

        public void SetNightOpen(bool on)
        {
            if (nightOpen == on) return;
            nightOpen = on;
            NightOpenChanged?.Invoke(on);
        }

        public void ToggleNightOpen() => SetNightOpen(!nightOpen);

        // 불러오기: 주민 기록(roster 순서 그대로)과 판매 기록
        public void Restore(int sales, int revenue, bool night)
        {
            SalesCount = sales;
            Revenue = revenue;
            int n = 0;
            foreach (var r in roster) if (r.Satisfied) n++;
            SatisfiedCount = n;
            SetNightOpen(night);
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

        private void OnHour(int hour)
        {
            if (hour == 19 && Open)
                Notice?.Invoke($"1시간 뒤 밤이에요 · 지금은 {(nightOpen ? "영업" : "휴업")}이에요 (왼쪽 위 칩으로 바꿀 수 있어요)");
        }

        private void OnNightStart()
        {
            if (!Open) return;
            int bonus = Mathf.RoundToInt((closedNightResearch - 1f) * 100f);
            Notice?.Invoke(nightOpen
                ? "밤이 됐어요 · 영업 중이라 경비병이 찾아와요"
                : $"밤이 됐어요 · 휴업이라 손님은 오지 않고 연구가 {bonus}% 빨라요");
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
