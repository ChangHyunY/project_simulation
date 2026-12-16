namespace Yawha.Staff
{
    using System.Collections;
    using Yawha.Building;
    using Yawha.Customers;
    using Yawha.Production;

    // 응대: 가판대 뒷면에 서서, 맨 앞 손님의 요청을 듣고 거치대에서 물약을 꺼내 건넨 뒤 계산한다.
    // 거치대에 원하는 물약이 없으면 자리를 비운다 (손님은 인내심이 다할 때까지 기다린다).
    public sealed class ServeJob : Job
    {
        private const float ListenMinutes = 2f;
        private const float PayMinutes = 2f;
        private const float StayIdleMinutes = 10f;     // 손님이 없을 때 가판대에서 더 기다리는 시간

        private readonly Station counter;

        private ServeJob(Station counter) : base(JobType.Serve, "가판대에서 손님 응대")
        {
            this.counter = counter;
        }

        public static Job TryCreate(ProductionManager pm)
        {
            foreach (var st in pm.OfRole(FacilityRole.Counter))
            {
                if (st.IsClaimed || st.Queue.Count == 0) continue;
                var head = st.Queue[0];
                if (head == null || head.State != CustomerState.Queued) continue;
                if (FindDisplay(pm, head.Wanted) == null) continue;
                return new ServeJob(st);
            }
            return null;
        }

        private static Station FindDisplay(ProductionManager pm, Production.ItemDef item)
        {
            Station best = null;
            foreach (var d in pm.OfRole(FacilityRole.Display))
                if (d.Stock.Available(item) > 0 && (best == null || d.Stock.Available(item) > best.Stock.Available(item))) best = d;
            return best;
        }

        public override IEnumerator Run(Worker w)
        {
            var pm = ProductionManager.Instance;
            counter.Claimant = w;
            counter.WorkerName = w.Member.Name;
            Customer cust = null;
            Station display = null;
            bool reserved = false;
            try
            {
                yield return w.MoveTo(counter.StaffPoint);
                if (!w.MoveOk) { JobBoard.MarkUnreachable(counter.Id); yield break; }

                float idle = 0f;
                while (pm.Get(counter.Id) == counter)
                {
                    cust = counter.Queue.Count > 0 ? counter.Queue[0] : null;
                    if (cust == null || !cust.AtFront)
                    {
                        w.Status = "가판대에서 손님을 기다리는 중";
                        if (cust == null) idle += Core.TimeManager.Instance.DeltaMinutes;
                        if (idle >= StayIdleMinutes) yield break;
                        yield return null;
                        continue;
                    }
                    idle = 0f;

                    display = FindDisplay(pm, cust.Wanted);
                    if (display == null) yield break;

                    cust.BeingServed = true;
                    w.Status = $"{cust.Resident.Name}의 요청을 듣는 중";
                    yield return w.Work(ListenMinutes, w.Member.WorkSpeed(JobType.Serve));

                    display = FindDisplay(pm, cust.Wanted);
                    if (display == null || cust == null || cust.State != CustomerState.Queued)
                    {
                        if (cust != null) cust.BeingServed = false;
                        yield break;
                    }
                    reserved = display.Stock.Reserve(cust.Wanted, 1) > 0;
                    if (!reserved) { cust.BeingServed = false; yield break; }

                    w.Status = $"거치대에서 {cust.Wanted.DisplayName}을 꺼내는 중";
                    yield return w.MoveTo(display.StaffPoint);
                    if (!w.MoveOk) { JobBoard.MarkUnreachable(display.Id); yield break; }
                    display.Stock.Unreserve(cust.Wanted, 1);
                    reserved = false;
                    int before = display.Stock.Count(cust.Wanted);
                    if (display.Stock.Remove(cust.Wanted, 1) <= 0) { cust.BeingServed = false; yield break; }
                    w.Take(cust.Wanted, 1);

                    yield return w.MoveTo(counter.StaffPoint);
                    if (cust == null || cust.State != CustomerState.Queued) yield break;    // 그사이 떠남 → 물약은 창고로
                    w.Status = $"{cust.Resident.Name}에게 건네고 계산하는 중";
                    yield return w.Work(PayMinutes, w.Member.WorkSpeed(JobType.Serve));
                    if (cust == null || cust.State != CustomerState.Queued) yield break;
                    w.Put(1);
                    cust.CompleteSale(before);
                    cust = null;
                }
            }
            finally
            {
                if (reserved && display != null && cust != null) display.Stock.Unreserve(cust.Wanted, 1);
                if (cust != null) cust.BeingServed = false;
                counter.Claimant = null;
                counter.WorkerName = null;
            }
        }
    }
}
