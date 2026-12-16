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

        public FacilityView View { get; internal set; }
    }
}
