namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;

    public enum FacilityState
    {
        Planned,    // 건설 예정: 비용은 냈고, 아직 쓸 수 없음
        Built,      // 완공
    }

    // 바닥에 놓인 가구 하나의 상태. 화면 표시는 FacilityView가 맡는다.
    public sealed class PlacedFacility
    {
        public PlacedFacility(int id, FacilityDef def, Vector2Int anchor, int rot,
                              IReadOnlyList<Vector2Int> cells, IReadOnlyList<Vector2Int> frontCells)
        {
            Id = id;
            Def = def;
            Anchor = anchor;
            Rot = Footprint.NormalizeRot(rot);
            Cells = new List<Vector2Int>(cells);
            FrontCells = new List<Vector2Int>(frontCells);
        }

        // 벽·문: 엣지 하나에 놓인다. 칸은 차지하지 않는다.
        public PlacedFacility(int id, FacilityDef def, EdgeId edge)
        {
            Id = id;
            Def = def;
            Edge = edge;
            IsEdge = true;
            Cells = System.Array.Empty<Vector2Int>();
            FrontCells = System.Array.Empty<Vector2Int>();
        }

        public bool IsEdge { get; }
        public EdgeId Edge { get; }

        public int Id { get; }
        public FacilityDef Def { get; }
        public Vector2Int Anchor { get; }
        public int Rot { get; }
        public IReadOnlyList<Vector2Int> Cells { get; }
        public IReadOnlyList<Vector2Int> FrontCells { get; }

        public FacilityState State { get; internal set; } = FacilityState.Planned;
        public bool IsBuilt => State == FacilityState.Built;

        // 건설 진행 (게임 분)
        internal int TimerId { get; set; }
        internal long StartMinute { get; set; }
        internal long TotalMinutes { get; set; }
        public float BuildProgress { get; internal set; }    // 직원 건설: 지은 게임 분
        public bool Free { get; internal set; }              // 시작 때 받은 가구 (철거해도 환불 없음)
        public bool Fixed { get; internal set; }             // 가게 외벽: 철거 불가

        public FacilityView View { get; internal set; }
    }
}
