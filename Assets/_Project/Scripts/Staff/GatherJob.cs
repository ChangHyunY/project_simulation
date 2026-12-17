namespace Yawha.Staff
{
    using System.Collections;
    using Yawha.Customers;
    using Yawha.Production;

    // 채집: 마을 길 끝 이정표까지 걸어가면 산농원으로 넘어가고(화면에서 사라짐), 바구니를 채워 돌아와 보관함에 넣는다.
    public sealed class GatherJob : Job
    {
        private readonly StaffManager sm;

        private GatherJob(StaffManager sm) : base(JobType.Gather, $"산농원에서 {sm.GatherItem.DisplayName} 채집")
        {
            this.sm = sm;
        }

        public static Job TryCreate(ProductionManager pm)
        {
            var sm = StaffManager.Instance;
            if (sm == null || sm.GatherItem == null || !pm.HerbFieldOpen) return null;
            if (pm.StorageFree() <= 0) return null;
            return new GatherJob(sm);
        }

        public override IEnumerator Run(Worker w)
        {
            var pm = ProductionManager.Instance;
            var exit = sm.TrailEnd;
            w.Status = "산농원 이정표로 가는 중";
            yield return w.MoveTo(exit, 1.2f);
            if (!w.MoveOk) yield break;

            w.Hide();
            w.Status = "산농원에서 채집 중";
            try
            {
                yield return w.Wait(sm.GatherMinutes * w.Member.GatherTimeScale() / w.Member.WorkSpeed(JobType.Gather));
            }
            finally
            {
                w.Show(exit);
            }
            w.Take(sm.GatherItem, sm.BasketSize + w.Member.GatherBonus() + Yawha.Research.ResearchManager.BasketBonus);
            w.Hauling = true;

            var dst = pm.StorageWithSpace(w.transform.position);
            if (dst == null) yield break;   // EndJob이 창고 어디든 넣는다
            w.Status = "바구니를 보관함에 넣으러 가는 중";
            yield return w.MoveTo(dst.StaffPoint);
            if (!w.MoveOk) yield break;
            w.Put(dst.Stock.Add(w.CarryItem, w.CarryCount));

            // 베리 덤불에서는 베리를 꼭 얻는다 (직원 음식 재료)
            if (sm.BerryItem != null && sm.BerryCount > 0)
            {
                int left = sm.BerryCount - dst.Stock.Add(sm.BerryItem, sm.BerryCount);
                if (left > 0) pm.StoreAnywhere(sm.BerryItem, left);
            }
        }
    }
}
