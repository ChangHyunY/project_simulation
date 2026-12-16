using System;
using System.Collections.Generic;
using UnityEngine;
using Yawha.Building;

public class BuildingTest : MonoBehaviour
{
    [SerializeField] private FacilityDef store; // 1×1
    [SerializeField] private FacilityDef brew;  // 2×1
    [SerializeField] private FacilityDef bed;   // 1×2

    private void Start()
    {
        FloorGrid grid = new FloorGrid(12, 9, Vector3.zero, 2);
        var cellToWorldCenter = grid.CellToWorldCenter(Vector2Int.zero);
        Debug.Log($"[0, 0] → {cellToWorldCenter}");
        var tryWorldToCell = grid.TryWorldToCell(cellToWorldCenter, out var cell);
        Debug.Log($"[{tryWorldToCell}] {cellToWorldCenter} → {cell}");
        var cellToWorldCenter2 = grid.CellToWorldCenter(new Vector2Int(11, 8));
        Debug.Log($"[11, 8] → {cellToWorldCenter2}");
        var tryWorldToCell2 = grid.TryWorldToCell(cellToWorldCenter2, out var cell2);
        Debug.Log($"[{tryWorldToCell2}] {cellToWorldCenter2} → {cell2}");

        var outside = new Vector3(-0.01f, 0f, 1f);        // origin.x(0)보다 살짝 왼쪽
        var tryOutside = grid.TryWorldToCell(outside, out var cell3);
        Debug.Log($"[{tryOutside}] {outside} → {cell3}"); // [False] (-0.01, 0.00, 1.00) → (-1, 0)

        Debug.Log($"((4,2), (3,2)) {grid.EdgeBetween(new Vector2Int(4, 2), new Vector2Int(3, 2))}");
        Debug.Log($"((3,2), (4,2)) {grid.EdgeBetween(new Vector2Int(3, 2), new Vector2Int(4, 2))}");
        Debug.Log($"((3,2), (3,3)) {grid.EdgeBetween(new Vector2Int(3, 2), new Vector2Int(3, 3))}");
        Debug.Log($"((5,2), (5,3)) {grid.EdgeBetween(new Vector2Int(5, 2), new Vector2Int(5, 3))}");
        Debug.Log($"{grid.CellsOf(new EdgeId(EdgeAxis.V, 4, 2))}");
        try
        {
            Debug.Log($"((3,2), (5,2)) {grid.EdgeBetween(new Vector2Int(3, 2), new Vector2Int(5, 2))}");
        }
        catch (ArgumentException)
        {
            Debug.Log($"예외 OK");
        }
        try
        {
            Debug.Log($"((3,2), (3,2)) {grid.EdgeBetween(new Vector2Int(3, 2), new Vector2Int(3, 2))}");
        }
        catch (ArgumentException)
        {
            Debug.Log($"예외 OK");
        }
        Debug.Log($"{grid.IsValidEdge(new EdgeId(EdgeAxis.V, 0, 0))}");
        Debug.Log($"{grid.IsValidEdge(new EdgeId(EdgeAxis.V, 12, 0))}");
        Debug.Log($"{grid.IsValidEdge(new EdgeId(EdgeAxis.V, 13, 0))}");
        Debug.Log($"(V,12,9) {grid.IsValidEdge(new EdgeId(EdgeAxis.V, 12, 9))}");
        Debug.Log($"{grid.IsValidEdge(new EdgeId(EdgeAxis.H, 0, 9))}");
        Debug.Log($"{grid.IsValidEdge(new EdgeId(EdgeAxis.H, 12, 0))}");

        Debug.Log($"(V,4,2) {grid.EdgeToWorldCenter(new EdgeId(EdgeAxis.V, 4, 2))}");
        Debug.Log($"(H,3,3) {grid.EdgeToWorldCenter(new EdgeId(EdgeAxis.H, 3, 3))}");   // (7,0,6)

        var edge1 = new EdgeId(EdgeAxis.V, 4, 2);
        var edge2 = new EdgeId(EdgeAxis.V, 4, 2);
        Debug.Log($"{edge1 == edge2}");
        Debug.Log($"{edge1.Equals("hello")}");

        var a = new Vector2Int(3, 2); var b = new Vector2Int(4, 2);
        var (c1, c2) = grid.CellsOf(grid.EdgeBetween(a, b));
        Debug.Log($"왕복 {(c1 == a && c2 == b) || (c1 == b && c2 == a)}");

        var b2 = new Vector2Int(3, 3);
        var (d1, d2) = grid.CellsOf(grid.EdgeBetween(a, b2));
        Debug.Log($"위아래 왕복 {(d1 == a && d2 == b2) || (d1 == b2 && d2 == a)}"); // True

        TestFootprint();
    }

    private void TestFootprint()
    {
        var anchor = new Vector2Int(3, 2);
        var cells = new List<Vector2Int>();

        // 회전 정규화
        Check("Normalize -1", Footprint.NormalizeRot(-1) == 3);
        Check("Normalize 4", Footprint.NormalizeRot(4) == 0);
        Check("Normalize 7", Footprint.NormalizeRot(7) == 3);

        // 회전한 크기
        Check("brew rot0 size", Footprint.RotatedSize(brew.Size, 0) == new Vector2Int(2, 1));
        Check("brew rot1 size", Footprint.RotatedSize(brew.Size, 1) == new Vector2Int(1, 2));

        // 점유 셀
        Footprint.GetCells(anchor, brew.Size, 0, cells);
        CheckCells("brew rot0", cells, new Vector2Int(3, 2), new Vector2Int(4, 2));

        Footprint.GetCells(anchor, brew.Size, 1, cells);
        CheckCells("brew rot1", cells, new Vector2Int(3, 2), new Vector2Int(3, 3));

        Footprint.GetCells(anchor, brew.Size, 2, cells);
        CheckCells("brew rot2", cells, new Vector2Int(3, 2), new Vector2Int(4, 2));

        Footprint.GetCells(anchor, bed.Size, 1, cells);
        CheckCells("bed rot1", cells, new Vector2Int(3, 2), new Vector2Int(4, 2));

        Footprint.GetCells(anchor, store.Size, 3, cells);
        CheckCells("store rot3", cells, new Vector2Int(3, 2));

        // 같은 리스트로 연달아 불러도 섞이지 않는지 (Clear 확인)
        Footprint.GetCells(anchor, brew.Size, 0, cells);
        Footprint.GetCells(anchor, store.Size, 0, cells);
        CheckCells("reuse list", cells, new Vector2Int(3, 2));

        Check("FrontDir 1", Footprint.FrontDir(1) == new Vector2Int(1, 0));
        Check("FrontDir -1", Footprint.FrontDir(-1) == new Vector2Int(-1, 0));
        Check("FrontDir 4", Footprint.FrontDir(4) == Vector2Int.up);
        Check("FrontDir 5", Footprint.FrontDir(5) == Vector2Int.right);

        // 앞면 변 = NormalizeRot(rot + frontSide)
        Check("FrontSideAt (0,0)", Footprint.FrontSideAt(0, 0) == 0);
        Check("FrontSideAt (0,1)", Footprint.FrontSideAt(0, 1) == 1);
        Check("FrontSideAt (3,1)", Footprint.FrontSideAt(3, 1) == 0);
        Check("FrontSideAt (-1,0)", Footprint.FrontSideAt(-1, 0) == 3);

        // 제조대 (frontSide 0): 기존 2-3 결과와 같아야 함
        int bs = brew.FrontSide;
        Footprint.GetFrontCells(anchor, brew.Size, 0, Footprint.FrontSideAt(0, bs), cells);
        CheckCells("brew front r0", cells, new Vector2Int(3, 3), new Vector2Int(4, 3));
        Footprint.GetFrontCells(anchor, brew.Size, 1, Footprint.FrontSideAt(1, bs), cells);
        CheckCells("brew front r1", cells, new Vector2Int(4, 2), new Vector2Int(4, 3));
        Footprint.GetFrontCells(anchor, brew.Size, 2, Footprint.FrontSideAt(2, bs), cells);
        CheckCells("brew front r2", cells, new Vector2Int(3, 1), new Vector2Int(4, 1));
        Footprint.GetFrontCells(anchor, brew.Size, 3, Footprint.FrontSideAt(3, bs), cells);
        CheckCells("brew front r3", cells, new Vector2Int(2, 2), new Vector2Int(2, 3));

        // 뒷면 = 같은 rot에서 앞면 변 + 2
        Footprint.GetFrontCells(anchor, brew.Size, 0, Footprint.FrontSideAt(0, bs) + 2, cells);
        CheckCells("brew back r0", cells, new Vector2Int(3, 1), new Vector2Int(4, 1));
        Footprint.GetFrontCells(anchor, brew.Size, 3, Footprint.FrontSideAt(3, bs) + 2, cells);
        CheckCells("brew back r3", cells, new Vector2Int(4, 2), new Vector2Int(4, 3));

        // 침대 1×2, 옆면이 앞 (frontSide 1 = rot 0에서 +X). 에셋 값과 상관없이 계산만 확인
        const int bedSide = 1;
        Footprint.GetFrontCells(anchor, bed.Size, 0, Footprint.FrontSideAt(0, bedSide), cells);
        CheckCells("bed(side1) front r0", cells, new Vector2Int(4, 2), new Vector2Int(4, 3));   // 오른쪽 긴 변
        Footprint.GetFrontCells(anchor, bed.Size, 1, Footprint.FrontSideAt(1, bedSide), cells);
        CheckCells("bed(side1) front r1", cells, new Vector2Int(3, 1), new Vector2Int(4, 1));   // 아래 긴 변
        Footprint.GetFrontCells(anchor, bed.Size, 2, Footprint.FrontSideAt(2, bedSide), cells);
        CheckCells("bed(side1) front r2", cells, new Vector2Int(2, 2), new Vector2Int(2, 3));   // 왼쪽 긴 변
        Footprint.GetFrontCells(anchor, bed.Size, 3, Footprint.FrontSideAt(3, bedSide), cells);
        CheckCells("bed(side1) front r3", cells, new Vector2Int(3, 3), new Vector2Int(4, 3));   // 위 긴 변

        // 침대 에셋은 긴 옆면(1 또는 3)이 앞이어야 함
        Check($"bed asset frontSide 옆면 ({bed.FrontSide})", bed.FrontSide == 1 || bed.FrontSide == 3);
    }

    private static void Check(string label, bool ok)
    {
        if (ok) Debug.Log($"OK   {label}");
        else Debug.LogError($"FAIL {label}");
    }

    private static void CheckCells(string label, List<Vector2Int> actual, params Vector2Int[] expected)
    {
        bool ok = actual.Count == expected.Length;
        foreach (var c in expected)
            if (!actual.Contains(c)) ok = false;

        var got = string.Join(", ", actual);
        if (ok) Debug.Log($"OK   {label}: {got}");
        else Debug.LogError($"FAIL {label}: {got}  (기대 {string.Join(", ", expected)})");
    }
}
