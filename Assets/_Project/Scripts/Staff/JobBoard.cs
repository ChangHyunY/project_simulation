namespace Yawha.Staff
{
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Production;

    // 쉬는 직원에게 일을 하나 골라 준다.
    // 순서: 실내·실외 중 높은 장소 → 높은 작업 우선순위 → 표의 왼쪽 작업 (UI 화면 모음 직원 창 설명).
    public static class JobBoard
    {
        // 다른 직원이 이미 맡은 건설 예정 가구
        public static readonly HashSet<int> BuildClaims = new();
        // 길이 없어 못 간 대상: 잠시 건너뛴다 (실제 시간)
        private static readonly Dictionary<int, float> unreachable = new();

        private static readonly List<JobType> order = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            BuildClaims.Clear();
            unreachable.Clear();
        }

        public static void MarkUnreachable(int id) => unreachable[id] = Time.time + 5f;
        private static bool IsUnreachable(int id) => unreachable.TryGetValue(id, out var t) && Time.time < t;

        // 일정과 욕구로 지금 할 일을 고른다. 일과 시간이면 작업, 아니면 식사·자유·수면.
        public static Job Choose(Worker w, out string idleStatus)
        {
            idleStatus = "할 일이 없어요";
            var m = w.Member;
            var pm = ProductionManager.Instance;
            var tm = Core.TimeManager.Instance;
            if (tm == null) return null;

            if (m.FatigueLimit) return new SleepJob(forced: true);
            if (m.HungerLimit)
            {
                var eat = EatJob.TryCreate(pm);
                if (eat != null) return eat;
            }

            switch (m.BlockAt(tm.Hour))
            {
                case Block.Meal:
                    if (m.Hunger < 15f) { idleStatus = "식사 시간 · 배고프지 않아요"; return null; }
                    var eat = EatJob.TryCreate(pm);
                    if (eat == null) idleStatus = "식사 시간 · 창고에 음식이 없어요";
                    return eat;
                case Block.Free:
                    return new RelaxJob();
                case Block.Sleep:
                    return new SleepJob(forced: false);
                default:
                    return Find(w);
            }
        }

        public static Job Find(Worker w)
        {
            var pm = ProductionManager.Instance;
            if (pm == null) return null;
            var m = w.Member;

            order.Clear();
            for (int i = 0; i < Jobs.Count; i++)
            {
                var t = (JobType)i;
                if (Jobs.Implemented(t) && m.Does(t)) order.Add(t);
            }
            order.Sort((a, b) =>
            {
                int za = m.GetZonePriority(Jobs.Zone(a)), zb = m.GetZonePriority(Jobs.Zone(b));
                if (za != zb) return zb.CompareTo(za);
                int pa = m.GetPriority(a), pb = m.GetPriority(b);
                if (pa != pb) return pb.CompareTo(pa);
                return ((int)a).CompareTo((int)b);
            });

            foreach (var t in order)
            {
                var job = Create(t, w, pm);
                if (job != null) return job;
            }
            return null;
        }

        private static Job Create(JobType t, Worker w, ProductionManager pm)
        {
            switch (t)
            {
                case JobType.Build: return FindBuild(w, pm);
                case JobType.Serve: return ServeJob.TryCreate(pm);
                case JobType.Haul: return HaulJob.TryCreate(pm, w);
                case JobType.Stock: return StockJob.TryCreate(pm);
                case JobType.Brew:
                case JobType.Refine:
                case JobType.Cook: return CraftJob.TryCreate(pm, t);
                case JobType.Gather: return GatherJob.TryCreate(pm);
                case JobType.Research: return ResearchJob.TryCreate(pm);
                default: return null;
            }
        }

        private static Job FindBuild(Worker w, ProductionManager pm)
        {
            var fm = pm.Facilities;
            if (fm == null || !fm.StaffBuild) return null;
            PlacedFacility best = null;
            float bd = float.MaxValue;
            foreach (var f in fm.All)
            {
                if (f.IsBuilt || BuildClaims.Contains(f.Id) || IsUnreachable(f.Id)) continue;
                float d = (BuildJob.StandPoint(fm, f) - w.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = f; }
            }
            return best != null ? new BuildJob(fm, best) : null;
        }
    }
}
