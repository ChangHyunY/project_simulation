namespace Yawha.Production
{
    using System;
    using System.Collections.Generic;

    // 아이템 수량 묶음. 품질은 프로토타입에서 아직 쓰지 않는다.
    // 예약: 직원이 가지러 가는 동안 다른 직원이 같은 물건을 노리지 않게 "가져갈 예정" 수량을 따로 센다.
    public sealed class Inventory
    {
        private readonly Dictionary<ItemDef, int> counts = new();
        private readonly Dictionary<ItemDef, int> reserved = new();

        public Inventory(int capacity = int.MaxValue) { Capacity = capacity; }

        public int Capacity { get; set; }
        public int Total { get; private set; }
        public int Free => Math.Max(0, Capacity - Total);
        public IEnumerable<KeyValuePair<ItemDef, int>> Items => counts;

        public event Action Changed;

        public int Count(ItemDef item) => item != null && counts.TryGetValue(item, out var n) ? n : 0;
        public int Reserved(ItemDef item) => item != null && reserved.TryGetValue(item, out var n) ? n : 0;
        public int Available(ItemDef item) => Count(item) - Reserved(item);

        public int CountWhere(Func<ItemDef, bool> pred)
        {
            int n = 0;
            foreach (var kv in counts) if (pred(kv.Key)) n += kv.Value;
            return n;
        }

        // 넣은 개수를 돌려준다 (용량을 넘으면 덜 들어간다).
        public int Add(ItemDef item, int amount)
        {
            if (item == null || amount <= 0) return 0;
            int n = Math.Min(amount, Free);
            if (n <= 0) return 0;
            counts[item] = Count(item) + n;
            Total += n;
            Changed?.Invoke();
            return n;
        }

        public int Remove(ItemDef item, int amount)
        {
            int have = Count(item);
            int n = Math.Min(amount, have);
            if (n <= 0) return 0;
            if (have - n == 0) counts.Remove(item);
            else counts[item] = have - n;
            Total -= n;
            // 예약이 실제 수량보다 많아지지 않게
            if (Reserved(item) > Count(item)) reserved[item] = Count(item);
            Changed?.Invoke();
            return n;
        }

        public bool Has(IReadOnlyList<ItemAmount> list, int times = 1)
        {
            foreach (var a in list)
                if (Count(a.item) < a.count * times) return false;
            return true;
        }

        public int Reserve(ItemDef item, int amount)
        {
            int n = Math.Min(amount, Available(item));
            if (n <= 0) return 0;
            reserved[item] = Reserved(item) + n;
            return n;
        }

        public void Unreserve(ItemDef item, int amount)
        {
            int r = Reserved(item) - amount;
            if (r <= 0) reserved.Remove(item);
            else reserved[item] = r;
        }
    }
}
