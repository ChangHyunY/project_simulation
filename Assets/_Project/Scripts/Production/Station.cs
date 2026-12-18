namespace Yawha.Production
{
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;

    // 완공된 생산·판매 가구 하나의 런타임 상태: 보관 칸, 재료 칸, 완성품 칸, 주문, 작업자.
    public sealed class Station
    {
        private readonly List<Vector3> frontPoints = new();
        private readonly List<Vector3> backPoints = new();

        public Station(PlacedFacility facility, FloorGrid grid)
        {
            Facility = facility;
            var def = facility.Def;
            Stock = new Inventory(def.Role == FacilityRole.Storage ? def.Capacity
                : def.Role == FacilityRole.Display ? Yawha.Research.ResearchManager.DisplayCapacity(def) : 0);
            Input = new Inventory();
            Output = new Inventory(def.OutputLimit);

            foreach (var c in facility.FrontCells) frontPoints.Add(grid.CellToWorldCenter(c));
            int back = Footprint.FrontSideAt(facility.Rot, def.FrontSide + 2);
            var tmp = new List<Vector2Int>();
            Footprint.GetFrontCells(facility.Anchor, def.Size, facility.Rot, back, tmp);
            foreach (var c in tmp) backPoints.Add(grid.CellToWorldCenter(c));
            if (frontPoints.Count == 0) frontPoints.Add(facility.View != null ? facility.View.transform.position : Vector3.zero);
            if (backPoints.Count == 0) backPoints.AddRange(frontPoints);

            var d = Footprint.FrontDir(Footprint.FrontSideAt(facility.Rot, def.FrontSide));
            FrontDir = new Vector3(d.x, 0f, d.y);
        }

        public PlacedFacility Facility { get; }
        public FacilityDef Def => Facility.Def;
        public FacilityRole Role => Facility.Def.Role;
        public int Id => Facility.Id;
        public string Name => Facility.Def.DisplayName;

        public Inventory Stock { get; }     // Storage, Display
        public Inventory Input { get; }     // Workbench 재료 칸
        public Inventory Output { get; }    // Workbench 완성품 칸
        public List<ProductionOrder> Orders { get; } = new();

        // 직원이 서는 곳 (앞면). 가판대는 뒷면에 직원, 앞면에 손님.
        public Vector3 StaffPoint => Role == FacilityRole.Counter ? backPoints[0] : frontPoints[0];
        public Vector3 CustomerPoint => frontPoints[0];
        public Vector3 FrontDir { get; }

        // 작업 중인 직원 (조제·정제는 한 명, 가판대 응대도 한 명)
        public object Claimant { get; set; }
        public bool IsClaimed => Claimant != null;

        // 침대·식탁·의자·오락 탁자를 쓰는 직원들
        public readonly List<object> Users = new();
        public int SeatsFree => Mathf.Max(0, Def.Capacity - Users.Count);

        // 지금 만드는 중인 레시피와 진행도 (0~1)
        public RecipeDef Crafting { get; set; }
        public float Progress { get; set; }
        public string WorkerName { get; set; }

        // 진열하러 오는 중인 물약 수 (거치대가 넘치지 않게)
        public int Incoming { get; set; }
        public int StockFree => Mathf.Max(0, Stock.Free - Incoming);

        // 재료를 나르러 오는 중인 수량
        public readonly Dictionary<ItemDef, int> InputIncoming = new();

        // 가판대 줄
        public readonly List<Yawha.Customers.Customer> Queue = new();

        // 정보창 [중지]: 주문은 그대로 두고 만들기만 멈춘다 (저장하지 않음)
        public bool Paused { get; set; }

        public ProductionOrder ActiveOrder
        {
            get
            {
                Orders.RemoveAll(o => o.IsDone);
                if (Paused) return null;
                foreach (var o in Orders)
                    if (o.Recipe != null && o.Recipe.Unlocked) return o;
                return null;
            }
        }

        public ProductionOrder OrderFor(RecipeDef r)
        {
            foreach (var o in Orders) if (o.Recipe == r) return o;
            return null;
        }

        // 주문 창의 −/+/∞: 수량 0이면 주문을 지운다.
        public void SetOrder(RecipeDef r, int amount)
        {
            var o = OrderFor(r);
            if (amount == 0)
            {
                if (o != null) Orders.Remove(o);
                return;
            }
            if (o == null) Orders.Add(new ProductionOrder(r, amount));
            else o.Remaining = amount;
        }

        public int InputIncomingOf(ItemDef item) => InputIncoming.TryGetValue(item, out var n) ? n : 0;

        public void AddInputIncoming(ItemDef item, int n)
        {
            int v = InputIncomingOf(item) + n;
            if (v <= 0) InputIncoming.Remove(item);
            else InputIncoming[item] = v;
        }
    }
}
