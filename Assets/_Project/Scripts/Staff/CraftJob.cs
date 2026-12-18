namespace Yawha.Staff
{
    using System.Collections;
    using Yawha.Building;
    using Yawha.Production;

    // 정제·조제·조리: 시설의 맨 위 주문을 하나 만든다. 재료는 운반 작업이 미리 재료 칸에 넣어 둔다.
    public sealed class CraftJob : Job
    {
        private readonly Station st;
        private readonly ProductionOrder order;

        private CraftJob(JobType type, Station st, ProductionOrder order)
            : base(type, $"{order.Recipe.DisplayName} {Jobs.Name(type)}")
        {
            this.st = st;
            this.order = order;
        }

        public static Job TryCreate(ProductionManager pm, JobType type)
        {
            foreach (var st in pm.OfRole(FacilityRole.Workbench))
            {
                if (st.Def.WorkType != type || st.IsClaimed) continue;
                var o = st.ActiveOrder;
                if (o == null || st.Output.Free < o.Recipe.OutputCount) continue;
                if (!st.Input.Has(o.Recipe.Inputs)) continue;
                return new CraftJob(type, st, o);
            }
            return null;
        }

        public override IEnumerator Run(Worker w)
        {
            st.Claimant = w;
            st.WorkerName = w.Member.Name;
            try
            {
                yield return w.MoveTo(st.StaffPoint);
                if (!w.MoveOk) { JobBoard.MarkUnreachable(st.Id); yield break; }
                var r = order.Recipe;
                st.Crafting = r;
                yield return w.Work(r.Minutes, w.Member.WorkSpeed(Type.Value) * Yawha.Research.ResearchManager.CraftSpeed(Type.Value), p => st.Progress = p);

                // 그사이 주문이 바뀌었거나 재료가 빠졌으면 만들지 않는다
                if (!st.Orders.Contains(order) || order.IsDone) yield break;
                if (!st.Input.Has(r.Inputs) || st.Output.Free < r.OutputCount) yield break;
                foreach (var ia in r.Inputs) st.Input.Remove(ia.item, ia.count);
                st.Output.Add(r.Output, r.OutputCount);
                order.OnMade();
            }
            finally
            {
                st.Claimant = null;
                st.WorkerName = null;
                st.Crafting = null;
                st.Progress = 0f;
            }
        }
    }
}
