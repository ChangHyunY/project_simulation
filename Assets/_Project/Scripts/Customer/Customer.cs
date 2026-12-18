namespace Yawha.Customers
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Production;

    public enum CustomerState { Entering, Queued, Served, Leaving }

    // 가게에 온 손님 한 명: 가판대 줄에 서서 기다리고, 직원이 물약을 건네면 값을 내고 떠난다.
    public sealed class Customer : MonoBehaviour
    {
        public const float FastMinutes = 28f;       // 20초 (1x 낮, 1.4분/초)
        public const float BasePatience = 90f;
        public static float PatienceMinutes => BasePatience * Yawha.Research.ResearchManager.PatienceScale;

        private GridMover mover;
        private List<Vector3> arriveRoute;     // 마을 길 경로점 (가게 앞 길까지)
        private List<Vector3> leaveRoute;      // 가게 앞 길에서 마을 끝까지
        private Renderer[] renderers;
        private Vector3 target = new(float.MaxValue, 0f, 0f);
        private Vector3 wantSlot = new(float.MaxValue, 0f, 0f);
        private Vector3 exit;                  // 나갈 때 들르는 가게 앞 길 칸
        private float sinceFront = -1f;     // 줄 맨 앞에 선 뒤 지난 게임 분 (-1이면 아직)
        private float waited;
        private CustomerManager owner;

        public Resident Resident { get; private set; }
        public ItemDef Wanted { get; private set; }
        public int Price { get; private set; }
        public Station Counter { get; private set; }
        public CustomerState State { get; private set; }
        public List<Condition> Conditions { get; } = new();
        public string StatusText { get; private set; } = "가게로 오는 중";

        public bool BeingServed { get; set; }
        public bool AtFront => State == CustomerState.Queued && Counter != null && Counter.Queue.Count > 0
                               && Counter.Queue[0] == this && Arrived;
        public bool Arrived
        {
            get
            {
                var d = transform.position - target;
                d.y = 0f;
                return !mover.Moving && d.sqrMagnitude <= 0.5f * 0.5f;
            }
        }
        public float Patience01 => Mathf.Clamp01(1f - waited / PatienceMinutes);
        public float FrontMinutes => sinceFront;

        // 판정 결과 (값을 낸 뒤)
        public bool? StockMet { get; private set; }
        public bool? FastMet { get; private set; }
        public bool? AllMet { get; private set; }

        public event Action<Customer> Left;

        // arrive: 마을 끝에서 가게 앞 길까지 경로점 (첫 점에서 나타난다). leave: 가게 앞 길에서 마을 끝까지 (첫 점이 나가는 길 칸).
        public static Customer Spawn(CustomerManager owner, Resident r, ItemDef wanted, Station counter,
                                     IReadOnlyList<Vector3> arrive, IReadOnlyList<Vector3> leave, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = $"Customer_{r.Name}";
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(0.5f, 0.8f, 0.5f);
            var at = arrive[0];
            go.transform.position = at;
            var color = r.Type == ResidentType.Farmer ? new Color32(0x8a, 0x8a, 0x3a, 0xff)
                      : r.Type == ResidentType.Guard ? new Color32(0x4a, 0x6a, 0x9a, 0xff)
                      : new Color32(0x9a, 0x4a, 0x6a, 0xff);
            go.GetComponent<Renderer>().material.color = color;

            var c = go.AddComponent<Customer>();
            c.owner = owner;
            c.Resident = r;
            c.Wanted = wanted;
            c.Price = wanted != null ? wanted.Price : 0;
            c.Counter = counter;
            c.exit = leave[0];
            c.arriveRoute = new List<Vector3>(arrive);
            c.leaveRoute = new List<Vector3>(leave);
            c.leaveRoute.RemoveAt(0);
            c.renderers = go.GetComponentsInChildren<Renderer>();
            c.Conditions.AddRange(r.Goals);

            c.mover = go.AddComponent<GridMover>();
            c.mover.speed = 2.2f;
            c.mover.height = 0.8f;
            c.mover.Warp(at);

            counter.Queue.Add(c);
            c.State = CustomerState.Queued;
            c.StatusText = "가판대로 가는 중";
            return c;
        }

        private void OnDestroy()
        {
            if (Counter != null) Counter.Queue.Remove(this);
            if (renderers != null) foreach (var r in renderers) if (r != null) Destroy(r.material);
        }

        // 가판대 앞에서부터 줄 선 자리
        private Vector3 QueueSlot(int index) => Counter.CustomerPoint + Counter.FrontDir * index;

        private void Update()
        {
            var tm = TimeManager.Instance;
            bool paused = tm == null || tm.Speed == 0;
            if (paused) return;
            float dm = tm.DeltaMinutes;

            switch (State)
            {
                case CustomerState.Queued:
                    // 가판대가 철거되면 떠난다
                    if (Counter == null || ProductionManager.Instance == null || ProductionManager.Instance.Get(Counter.Id) != Counter)
                    {
                        Leave("가판대가 없어져서 돌아가요");
                        return;
                    }
                    int idx = Counter.Queue.IndexOf(this);
                    var slot = QueueSlot(Mathf.Max(0, idx));
                    if ((slot - wantSlot).sqrMagnitude > 0.01f)
                    {
                        wantSlot = slot;
                        target = slot;
                        // 처음에는 마을 길을 따라 온 뒤 가게 안으로, 그다음부터는 줄 자리만 옮긴다
                        bool ok = arriveRoute != null ? mover.SetRoute(arriveRoute, target, null) : mover.SetDestination(target);
                        if (arriveRoute != null && !ok) mover.SetRoute(arriveRoute, arriveRoute[arriveRoute.Count - 1], null);
                        arriveRoute = null;
                    }
                    if (Arrived)
                    {
                        waited += dm;
                        if (idx == 0)
                        {
                            if (sinceFront < 0f) sinceFront = 0f;
                            sinceFront += dm;
                            StatusText = BeingServed ? "응대 받는 중" : "가판대 앞에서 기다리는 중";
                        }
                        else StatusText = $"줄 서서 기다리는 중 ({idx + 1}번째)";
                    }
                    if (waited >= PatienceMinutes && !BeingServed)
                    {
                        AllMet = false;
                        RecordVisit(false);
                        owner.OnFailed(this);
                        Leave("기다리다 지쳐 그냥 돌아가요");
                    }
                    break;

                case CustomerState.Leaving:
                    if (Arrived) Destroy(gameObject);
                    break;
            }
        }

        // 직원이 물약을 건넸다. displayCountBefore = 거치대에서 꺼내기 전 그 물약 수.
        public void CompleteSale(int displayCountBefore)
        {
            if (State != CustomerState.Queued) return;
            FastMet = sinceFront >= 0f && sinceFront <= FastMinutes;
            StockMet = displayCountBefore >= 3;
            bool all = true;
            foreach (var c in Conditions) all &= IsMet(c) == true;
            AllMet = all;
            RecordVisit(true);
            int pay = all ? Mathf.RoundToInt(Price * 1.2f) : Price;
            owner.OnSold(this, pay);
            State = CustomerState.Served;
            Leave(all ? $"만족했어요! {pay}G" : $"샀어요 · {pay}G");
        }

        // 주민의 지난 방문 결과를 남긴다 (마을 주민 창)
        private void RecordVisit(bool bought)
        {
            var r = Resident;
            r.LastResult.Clear();
            var miss = new List<string>();
            foreach (var c in Conditions)
            {
                bool ok = bought ? c == Condition.Want || IsMet(c) == true : c != Condition.Fast && IsMet(c) == true;
                r.LastResult[c] = ok;
                if (!ok) miss.Add(Resident.ConditionName(c));
            }
            r.LastMiss = !bought ? $"{Mathf.RoundToInt(waited)}분을 기다리다 그냥 돌아갔어요"
                       : miss.Count > 0 ? string.Join(", ", miss) + " ✗" : null;
        }

        // 조건 판정: true 충족, false 못 채움, null 응대할 때 판정
        public bool? IsMet(Condition c)
        {
            switch (c)
            {
                case Condition.Want:
                    if (State == CustomerState.Served) return true;
                    return ProductionManager.Instance != null && ProductionManager.Instance.DisplayCount(Wanted) > 0;
                case Condition.Fast:
                    if (FastMet.HasValue) return FastMet;
                    return sinceFront > FastMinutes ? false : (bool?)null;
                case Condition.Stock:
                    if (StockMet.HasValue) return StockMet;
                    return ProductionManager.Instance != null && ProductionManager.Instance.DisplayCount(Wanted) >= 3;
                default:
                    return true;    // 구역·청결 시스템 전이라 충족으로 친다
            }
        }

        public void Leave(string why)
        {
            if (State == CustomerState.Leaving) return;
            StatusText = why;
            if (Counter != null) Counter.Queue.Remove(this);
            State = CustomerState.Leaving;
            BeingServed = false;
            target = leaveRoute != null && leaveRoute.Count > 0 ? leaveRoute[leaveRoute.Count - 1] : exit;
            if (!mover.SetRoute(null, exit, leaveRoute)) Destroy(gameObject, 0.1f);
            Left?.Invoke(this);
        }
    }
}
