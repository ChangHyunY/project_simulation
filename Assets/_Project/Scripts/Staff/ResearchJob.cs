namespace Yawha.Staff
{
    using System.Collections;
    using Yawha.Building;
    using Yawha.Customers;
    using Yawha.Production;
    using Yawha.Research;

    // 연구: 연구대 앞에서 한 번에 연구량 30만큼 일하고 끝낸다 (다른 일로 넘어갈 수 있게).
    // 속도 = 직원 연구 속도(학자 +15%, 욕구 효율) × 밤 휴업 보너스.
    public sealed class ResearchJob : Job
    {
        private const float Chunk = 30f;
        private readonly Station desk;
        private readonly ResearchManager rm;
        private readonly ResearchNode node;

        private ResearchJob(Station desk, ResearchManager rm)
            : base(JobType.Research, $"연구 · {rm.Current.Name}")
        {
            this.desk = desk;
            this.rm = rm;
            node = rm.Current;
        }

        public static Job TryCreate(ProductionManager pm)
        {
            var rm = ResearchManager.Instance;
            if (rm == null || rm.Current == null) return null;
            foreach (var st in pm.OfRole(FacilityRole.Research))
                if (!st.IsClaimed) return new ResearchJob(st, rm);
            return null;
        }

        public override IEnumerator Run(Worker w)
        {
            desk.Claimant = w;
            desk.WorkerName = w.Member.Name;
            try
            {
                yield return w.MoveTo(desk.StaffPoint);
                if (!w.MoveOk) { JobBoard.MarkUnreachable(desk.Id); yield break; }

                float last = 0f;
                var cm = CustomerManager.Instance;
                float speed = w.Member.WorkSpeed(JobType.Research) * (cm != null ? cm.ResearchMultiplier : 1f);
                yield return w.Work(Chunk, speed, p =>
                {
                    if (rm.Current != node) return;     // 중단·완료되면 더 쌓지 않는다
                    float now = p * Chunk;
                    rm.AddWork(now - last);
                    last = now;
                    desk.Progress = rm.Progress01(node);
                });
            }
            finally
            {
                desk.Claimant = null;
                desk.WorkerName = null;
                desk.Progress = 0f;
            }
        }
    }
}
