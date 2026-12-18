namespace Yawha.Research
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Customers;
    using Yawha.Production;

    public enum NodeState { Done, Current, Available, NeedsPre, Locked }

    // 연구 진행. 한 번에 하나만 연구한다. 비용은 시작할 때 내고, 중단해도 쌓은 연구량은 남는다.
    // 연구량은 직원이 연구대에서 연구 작업을 하며 쌓는다 (ResearchJob).
    public sealed class ResearchManager : MonoBehaviour
    {
        private readonly HashSet<string> done = new();
        private readonly Dictionary<string, float> progress = new();
        private readonly HashSet<string> paid = new();

        public static ResearchManager Instance { get; private set; }

        public ResearchNode Current { get; private set; }
        public float CurrentProgress => Current != null ? Progress(Current) : 0f;

        public event Action Changed;
        public event Action<ResearchNode> Completed;
        public event Action<string> Notice;

        private void Awake()
        {
            Instance = this;
            foreach (var n in ResearchNode.All)
                if (n.Work <= 0 && n.Cost <= 0 && n.Pre.Count == 0 && n.Id == "c1") done.Add(n.Id);   // 기본으로 아는 것
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool Has(string id) => done.Contains(id);
        public static bool Done(string id) => Instance != null && Instance.Has(id);

        public float Progress(ResearchNode n) => progress.TryGetValue(n.Id, out var p) ? p : 0f;
        public float Progress01(ResearchNode n) => n.Work <= 0 ? 1f : Mathf.Clamp01(Progress(n) / n.Work);

        // 2단계는 이 마을 주민을 모두 만족시키면(정복) 열린다. 3단계는 다음 마을에서.
        public bool TierOpen(int tier)
        {
            if (tier <= 0) return true;
            if (tier >= 2) return false;
            var cm = CustomerManager.Instance;
            return cm != null && cm.Roster.Count > 0 && cm.SatisfiedCount >= cm.Roster.Count;
        }

        public NodeState StateOf(ResearchNode n)
        {
            if (done.Contains(n.Id)) return NodeState.Done;
            if (Current == n) return NodeState.Current;
            if (!TierOpen(n.Tier)) return NodeState.Locked;
            foreach (var p in n.Pre) if (!done.Contains(p)) return NodeState.NeedsPre;
            return NodeState.Available;
        }

        // 시작: 다른 연구 중이면 안 된다. 처음 시작할 때만 비용을 낸다.
        public bool Begin(ResearchNode n, out string why)
        {
            why = null;
            if (Current != null) { why = $"지금 {Current.Name}을(를) 연구하고 있어요. 한 번에 하나만 할 수 있어요."; return false; }
            if (StateOf(n) != NodeState.Available) { why = "아직 연구할 수 없어요."; return false; }
            if (!paid.Contains(n.Id) && n.Cost > 0)
            {
                var wallet = Wallet.Instance;
                if (wallet != null && !wallet.TrySpend(n.Cost, Ledger.Research)) { why = $"골드가 모자라요 ({n.Cost}G 필요)."; return false; }
            }
            paid.Add(n.Id);
            Current = n;
            Changed?.Invoke();
            if (!AnyDesk()) Notice?.Invoke($"{n.Name} 연구를 시작했어요 · 연구대를 지어야 직원이 연구해요");
            return true;
        }

        public void Stop()
        {
            if (Current == null) return;
            Current = null;
            Changed?.Invoke();
        }

        // 직원이 한 연구량을 더한다. 다 차면 완료.
        public void AddWork(float amount)
        {
            if (Current == null || amount <= 0f) return;
            var n = Current;
            progress[n.Id] = Progress(n) + amount;
            if (Progress(n) < n.Work) return;
            done.Add(n.Id);
            Current = null;
            Apply(n);
            Completed?.Invoke(n);
            Notice?.Invoke($"연구 완료: {n.Name} · {n.Effect}{(n.Implemented ? "" : " (프로토타입에서는 효과 없음)")}");
            Changed?.Invoke();
        }

        private static bool AnyDesk()
        {
            var pm = ProductionManager.Instance;
            if (pm == null) return false;
            foreach (var _ in pm.OfRole(FacilityRole.Research)) return true;
            return false;
        }

        // ── 저장 ──
        public IEnumerable<string> DoneIds => done;
        public IEnumerable<string> PaidIds => paid;
        public IReadOnlyDictionary<string, float> ProgressMap => progress;

        // 불러오기: 시설보다 먼저 부른다 (거치대 칸 수가 연구에 따라 달라서).
        public void Restore(IEnumerable<string> doneIds, IEnumerable<string> paidIds, IDictionary<string, float> prog, string current)
        {
            done.Clear(); paid.Clear(); progress.Clear();
            if (doneIds != null) foreach (var id in doneIds) done.Add(id);
            if (paidIds != null) foreach (var id in paidIds) paid.Add(id);
            if (prog != null) foreach (var kv in prog) progress[kv.Key] = kv.Value;
            Current = null;
            if (!string.IsNullOrEmpty(current))
                foreach (var n in ResearchNode.All) if (n.Id == current) Current = n;
            foreach (var n in ResearchNode.All) if (done.Contains(n.Id)) Apply(n);
            Changed?.Invoke();
        }

        // 바로 적용해야 하는 효과 (나머지는 쓰는 곳에서 Has로 확인한다)
        private static void Apply(ResearchNode n)
        {
            if (n.Id == "f1")
            {
                var pm = ProductionManager.Instance;
                if (pm == null) return;
                foreach (var st in pm.OfRole(FacilityRole.Display)) st.Stock.Capacity = DisplayCapacity(st.Def);
            }
        }

        // ── 효과 ──
        public static int DisplayCapacity(FacilityDef def) => def.Capacity + (Done("f1") ? 4 : 0);

        public static float CraftSpeed(Yawha.Staff.JobType t)
        {
            float k = 1f;
            if (t == Yawha.Staff.JobType.Refine && Done("h1")) k *= 1.1f;
            if (t == Yawha.Staff.JobType.Brew && Done("c4")) k /= 0.85f;
            return k;
        }

        public static int BasketBonus => Done("h2") ? 2 : 0;
        public static float PatienceScale => Done("f3") ? 1.2f : 1f;
        public static float VisitScale => Done("m1") ? 1.1f : 1f;
    }
}
