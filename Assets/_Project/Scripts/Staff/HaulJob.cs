namespace Yawha.Staff
{
    using System.Collections;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Production;

    // 운반: (1) 창고 → 시설 재료 칸, (2) 시설 완성품 칸 → 창고.
    public sealed class HaulJob : Job
    {
        private readonly Station from;      // Storage 또는 Workbench(완성품)
        private readonly Station to;        // Workbench(재료) 또는 Storage
        private readonly ItemDef item;
        private readonly int count;
        private readonly bool toBench;

        private HaulJob(Station from, Station to, ItemDef item, int count, bool toBench)
            : base(JobType.Haul, toBench ? $"재료 운반 ({item.DisplayName} → {to.Name})" : $"완성품 운반 ({from.Name} → 창고)")
        {
            this.from = from;
            this.to = to;
            this.item = item;
            this.count = count;
            this.toBench = toBench;
        }

        // 한 번에 재료를 두 번 만들 만큼까지 채운다.
        private const int CraftsBuffered = 2;

        public static Job TryCreate(ProductionManager pm, Worker w)
        {
            // 재료 넣기: 주문이 걸린 시설부터
            foreach (var st in pm.OfRole(FacilityRole.Workbench))
            {
                var order = st.ActiveOrder;
                if (order == null) continue;
                foreach (var ia in order.Recipe.Inputs)
                {
                    if (ia.item == null) continue;
                    int want = ia.count * CraftsBuffered - st.Input.Count(ia.item) - st.InputIncomingOf(ia.item);
                    if (want <= 0) continue;
                    var src = pm.StorageWith(ia.item);
                    if (src == null) continue;
                    int n = Mathf.Min(want, src.Stock.Available(ia.item), Worker.CarryLimit);
                    return new HaulJob(src, st, ia.item, n, true);
                }
            }
            // 완성품 빼기: 가득 찬 시설부터
            Station full = null;
            ItemDef outItem = null;
            foreach (var st in pm.OfRole(FacilityRole.Workbench))
            {
                foreach (var kv in st.Output.Items)
                {
                    if (st.Output.Available(kv.Key) <= 0) continue;
                    if (full == null || st.Output.Total > full.Output.Total) { full = st; outItem = kv.Key; }
                    break;
                }
            }
            if (full == null) return null;
            var dst = pm.StorageWithSpace(full.StaffPoint);
            if (dst == null) return null;
            int c = Mathf.Min(full.Output.Available(outItem), Worker.CarryLimit, dst.Stock.Free);
            return c > 0 ? new HaulJob(full, dst, outItem, c, false) : null;
        }

        public override IEnumerator Run(Worker w)
        {
            var src = toBench ? from.Stock : from.Output;
            int reserved = src.Reserve(item, count);
            if (toBench) to.AddInputIncoming(item, reserved);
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

                yield return w.MoveTo(to.StaffPoint);
                if (!w.MoveOk) { JobBoard.MarkUnreachable(to.Id); yield break; }
                int put = toBench ? to.Input.Add(item, w.CarryCount) : to.Stock.Add(item, w.CarryCount);
                w.Put(put);
            }
            finally
            {
                if (!taken) src.Unreserve(item, reserved);
                if (toBench) to.AddInputIncoming(item, -reserved);
            }
        }
    }
}
