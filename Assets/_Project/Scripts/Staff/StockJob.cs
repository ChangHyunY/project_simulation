namespace Yawha.Staff
{
    using System.Collections;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Production;

    // 진열: 창고(또는 제조대 완성품 칸)의 물약을 포션 거치대로 옮긴다.
    public sealed class StockJob : Job
    {
        private readonly Station from;
        private readonly Inventory src;
        private readonly Station display;
        private readonly ItemDef item;
        private readonly int count;

        private StockJob(Station from, Inventory src, Station display, ItemDef item, int count)
            : base(JobType.Stock, $"{item.DisplayName} 진열")
        {
            this.from = from;
            this.src = src;
            this.display = display;
            this.item = item;
            this.count = count;
        }

        public static Job TryCreate(ProductionManager pm)
        {
            Station target = null;
            foreach (var d in pm.OfRole(FacilityRole.Display))
                if (d.StockFree > 0 && (target == null || d.StockFree > target.StockFree)) target = d;
            if (target == null) return null;

            foreach (var item in pm.Items)
            {
                if (item == null || item.Category != ItemCategory.Potion) continue;
                var s = pm.StorageWith(item);
                if (s != null)
                    return new StockJob(s, s.Stock, target, item,
                        Mathf.Min(target.StockFree, s.Stock.Available(item), Worker.CarryLimit));
                foreach (var b in pm.OfRole(FacilityRole.Workbench))
                    if (b.Output.Available(item) > 0)
                        return new StockJob(b, b.Output, target, item,
                            Mathf.Min(target.StockFree, b.Output.Available(item), Worker.CarryLimit));
            }
            return null;
        }

        public override IEnumerator Run(Worker w)
        {
            int reserved = src.Reserve(item, count);
            display.Incoming += reserved;
            bool taken = false;
            w.Hauling = true;
            try
            {
                if (reserved <= 0) yield break;
                yield return w.MoveTo(from.StaffPoint);
                if (!w.MoveOk) { JobBoard.MarkUnreachable(from.Id); yield break; }
                src.Unreserve(item, reserved);
                int got = src.Remove(item, reserved);
                taken = true;
                if (got <= 0) yield break;
                w.Take(item, got);

                yield return w.MoveTo(display.StaffPoint);
                if (!w.MoveOk) { JobBoard.MarkUnreachable(display.Id); yield break; }
                w.Put(display.Stock.Add(item, w.CarryCount));
            }
            finally
            {
                if (!taken) src.Unreserve(item, reserved);
                display.Incoming -= reserved;
            }
        }
    }
}
