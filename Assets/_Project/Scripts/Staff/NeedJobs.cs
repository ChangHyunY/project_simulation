namespace Yawha.Staff
{
    using System.Collections;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Production;

    // 수면: 침대가 있으면 침대에서, 없으면 그 자리에서 자고 2시간 더 잔다.
    // forced = 피곤이 한계를 1시간 넘김 → 하던 일을 멈추고 그 자리에서 잔다 (피곤이 거의 풀릴 때까지).
    public sealed class SleepJob : Job
    {
        private const float FloorExtraMinutes = 120f;
        private readonly bool forced;

        public SleepJob(bool forced) : base(forced ? "너무 피곤해서 그 자리에서 잠듦" : "자는 중", NeedMode.SleepFloor)
        {
            this.forced = forced;
        }

        public override IEnumerator Run(Worker w)
        {
            var pm = ProductionManager.Instance;
            Station bed = null;
            if (!forced && pm != null)
                foreach (var b in pm.OfRole(FacilityRole.Bed))
                    if (b.SeatsFree > 0) { bed = b; break; }
            try
            {
                if (bed != null)
                {
                    bed.Users.Add(w);
                    w.Status = "침대로 가는 중";
                    Mode = NeedMode.Idle;
                    yield return w.MoveTo(bed.StaffPoint, 0.9f);
                    if (!w.MoveOk) { bed.Users.Remove(w); bed = null; }
                }
                Mode = bed != null ? NeedMode.SleepBed : NeedMode.SleepFloor;
                w.Status = bed != null ? "침대에서 자는 중" : forced ? "너무 피곤해서 그 자리에서 잠듦" : "침대가 없어 바닥에서 자는 중";
                w.SetSleeping(true);

                float extra = bed == null && !forced ? FloorExtraMinutes : 0f;
                var m = w.Member;
                while (true)
                {
                    yield return null;
                    var tm = TimeManager.Instance;
                    if (forced)
                    {
                        if (m.Fatigue <= 5f) break;
                        continue;
                    }
                    if (m.BlockAt(tm.Hour) == Block.Sleep) continue;
                    if (extra <= 0f) break;
                    extra -= tm.DeltaMinutes;
                }
            }
            finally
            {
                w.SetSleeping(false);
                if (bed != null) bed.Users.Remove(w);
            }
        }
    }

    // 식사: 창고의 음식을 하나 가져와 식탁에서 먹는다. 식탁이 없으면 든 자리에서 먹고 80%만 회복.
    public sealed class EatJob : Job
    {
        private const float EatMinutes = 20f;
        private readonly Station storage;
        private readonly ItemDef food;

        private EatJob(Station storage, ItemDef food) : base($"{food.DisplayName} 먹으러 가는 중", NeedMode.Idle)
        {
            this.storage = storage;
            this.food = food;
        }

        public static Job TryCreate(ProductionManager pm)
        {
            if (pm == null) return null;
            foreach (var item in pm.Items)
            {
                if (item == null || item.Category != ItemCategory.Food) continue;
                var s = pm.StorageWith(item);
                if (s != null) return new EatJob(s, item);
            }
            return null;
        }

        public static bool FoodAvailable(ProductionManager pm)
        {
            if (pm == null) return false;
            foreach (var item in pm.Items)
                if (item != null && item.Category == ItemCategory.Food && pm.StorageAvailable(item) > 0) return true;
            return false;
        }

        public override IEnumerator Run(Worker w)
        {
            var pm = ProductionManager.Instance;
            int reserved = storage.Stock.Reserve(food, 1);
            bool taken = false;
            Station table = null;
            try
            {
                if (reserved <= 0) yield break;
                yield return w.MoveTo(storage.StaffPoint);
                if (!w.MoveOk) yield break;
                storage.Stock.Unreserve(food, reserved);
                taken = true;
                if (storage.Stock.Remove(food, 1) <= 0) yield break;
                w.Take(food, 1);

                foreach (var t in pm.OfRole(FacilityRole.Table))
                    if (t.SeatsFree > 0) { table = t; break; }
                if (table != null)
                {
                    table.Users.Add(w);
                    w.Status = "식탁으로 가는 중";
                    yield return w.MoveTo(table.StaffPoint, 0.9f);
                    if (!w.MoveOk) { table.Users.Remove(w); table = null; }
                }
                Mode = NeedMode.Eating;
                w.Status = table != null ? $"식탁에서 {food.DisplayName} 먹는 중" : $"선 채로 {food.DisplayName} 먹는 중 (80%)";
                yield return w.Wait(EatMinutes);
                w.Put(1);
                w.Member.Hunger = Mathf.Max(0f, w.Member.Hunger - food.Nutrition * (table != null ? 1f : 0.8f));
            }
            finally
            {
                if (!taken && reserved > 0) storage.Stock.Unreserve(food, reserved);
                if (table != null) table.Users.Remove(w);
            }
        }
    }

    // 자유 시간: 오락 탁자 1순위, 없으면 의자나 침대에서 쉬고, 그것도 없으면 가게 안을 돌아다닌다.
    public sealed class RelaxJob : Job
    {
        private const float SessionMinutes = 60f;

        public RelaxJob() : base("자유 시간", NeedMode.Idle) { }

        public override IEnumerator Run(Worker w)
        {
            var pm = ProductionManager.Instance;
            Station seat = Find(pm, FacilityRole.Fun) ?? Find(pm, FacilityRole.Chair) ?? Find(pm, FacilityRole.Bed);
            try
            {
                if (seat != null)
                {
                    seat.Users.Add(w);
                    w.Status = $"{seat.Name}(으)로 가는 중";
                    yield return w.MoveTo(seat.StaffPoint, 0.9f);
                    if (!w.MoveOk) { seat.Users.Remove(w); seat = null; }
                }
                if (seat != null)
                {
                    bool fun = seat.Role == FacilityRole.Fun;
                    Mode = fun ? NeedMode.RelaxFun : NeedMode.RelaxSeat;
                    w.Status = fun ? $"{seat.Name}에서 노는 중" : $"{seat.Name}에서 쉬는 중";
                    yield return WaitWhileFree(w, SessionMinutes);
                    yield break;
                }

                // 돌아다니기
                var floor = pm != null ? pm.Facilities.Floor : null;
                Mode = NeedMode.Wander;
                w.Status = "가게 안을 돌아다니는 중";
                if (floor != null && TryRandomCell(floor, out var p))
                    yield return w.MoveTo(p, 1f);
                yield return WaitWhileFree(w, 10f);
            }
            finally
            {
                if (seat != null) seat.Users.Remove(w);
            }
        }

        private static Station Find(ProductionManager pm, FacilityRole role)
        {
            if (pm == null) return null;
            foreach (var s in pm.OfRole(role))
                if (s.SeatsFree > 0) return s;
            return null;
        }

        private static IEnumerator WaitWhileFree(Worker w, float minutes)
        {
            float t = 0f;
            while (t < minutes)
            {
                var tm = TimeManager.Instance;
                if (w.Member.BlockAt(tm.Hour) != Block.Free) yield break;
                t += tm.DeltaMinutes;
                yield return null;
            }
        }

        private static bool TryRandomCell(ShopFloor floor, out Vector3 p)
        {
            var grid = floor.Grid;
            for (int i = 0; i < 12; i++)
            {
                var c = new Vector2Int(Random.Range(0, grid.Width), Random.Range(0, grid.Depth));
                if (!floor.IsBuildable(c) || floor.IsOccupied(c)) continue;
                p = grid.CellToWorldCenter(c);
                return true;
            }
            p = default;
            return false;
        }
    }
}
