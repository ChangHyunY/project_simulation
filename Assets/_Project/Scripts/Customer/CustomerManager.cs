namespace Yawha.Customers
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Production;

    // 손님 등장과 판매 기록. 포션 거치대와 가판대가 모두 완공되면 손님이 오기 시작한다 (기획서 초반 흐름 5).
    // 밤 영업은 연구(밤 영업 허가) 뒤에 열리므로, 지금은 낮에만 오고 밤 손님(경비병)은 오지 않는다.
    public sealed class CustomerManager : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [Tooltip("손님 사이 간격 (게임 분)")]
        [SerializeField] private Vector2 spawnGap = new(15f, 35f);
        [SerializeField] private int maxInShop = 4;
        [Tooltip("손님이 들어오고 나가는 길 끝 칸 (격자 밖이어도 됨)")]
        [SerializeField] private Vector2Int streetWest = new(-2, -2);
        [SerializeField] private Vector2Int streetEast = new(13, -2);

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
        public Vector3 StreetWest => floor.Grid.CellToWorldCenter(streetWest);
        public Vector3 StreetEast => floor.Grid.CellToWorldCenter(streetEast);

        public event Action<Customer, int> Sold;
        public event Action<Resident> ResidentSatisfied;
        public event Action<Customer> Arrived;
        public event Action<bool> OpenChanged;

        private void Awake()
        {
            Instance = this;
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            roster.AddRange(Resident.CreateRoster());
            root = new GameObject("Customers").transform;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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
            if (!open || tm.IsNight) return;

            nextSpawn -= tm.DeltaMinutes;
            if (nextSpawn > 0f) return;
            nextSpawn = UnityEngine.Random.Range(spawnGap.x, spawnGap.y);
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
                if (r.Type == ResidentType.Guard) inHours = false;   // 밤 영업 전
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
            var from = west ? StreetWest : StreetEast;
            var to = west ? StreetEast : StreetWest;
            res.InShop = true;
            res.Found = true;
            res.Visits++;
            var c = Customer.Spawn(this, res, wanted, counter, from, to, root);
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
            if (Wallet.Instance != null) Wallet.Instance.Add(pay);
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
