namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;

    // 건설 모드(또는 오버레이 "건설 영역")에서 보이는 건설 영역 표시
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BuildAreaView : MonoBehaviour
    {
        [SerializeField] private BuildController controller;
        [SerializeField] private ShopFloor floor;
        [SerializeField] private float height = 0.01f;   // 바닥에 묻히지 않게

        private Mesh mesh;
        private MeshRenderer meshRenderer;

        private readonly List<Vector3> verts = new();
        private readonly List<int> tris = new();

        #region Edge
        [SerializeField] private float lineWidth = 0.06f;
        [SerializeField] private float dashLength = 0.3f;
        [SerializeField] private float gapLength = 0.2f;

        private readonly List<int> lineTris = new();
        private static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        #endregion

        private void Awake()
        {
            mesh = new Mesh { name = "BuildAreaView" };
            GetComponent<MeshFilter>().sharedMesh = mesh;

            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.enabled = false;
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.ModeChanged += OnModeChanged;
        }

        private void OnDisable()
        {
            if (controller == null) return;
            controller.ModeChanged -= OnModeChanged;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        private bool overlay;

        // 오른쪽 아래 [오버레이] → "건설 영역"을 켜면 건설 모드 밖에서도 보인다
        public bool Overlay
        {
            get => overlay;
            set
            {
                overlay = value;
                Refresh();
            }
        }

        private void OnModeChanged(bool on) => Refresh();

        private void Refresh()
        {
            bool on = overlay || (controller != null && controller.IsActive);
            if (on) Rebuild();
            meshRenderer.enabled = on;
        }

        private void Rebuild()
        {
            verts.Clear();
            tris.Clear();
            lineTris.Clear();

            if (floor == null)
            {
                mesh.Clear();
                return;
            }
            var grid = floor.Grid;
            float half = grid.CellSize * 0.5f;

            // 영역 밖 칸
            for (int z = 0; z < grid.Depth; ++z)
            {
                for (int x = 0; x < grid.Width; ++x)
                {
                    var c = new Vector2Int(x, z);
                    if (floor.IsBuildable(c)) continue;

                    var center = grid.CellToWorldCenter(c);
                    AddRect(center.x - half, center.x + half, center.z - half, center.z + half,
                            center.y + height, tris);
                }
            }

            // 경계 점선
            AddBoundaryEdges(grid);

            mesh.Clear();
            mesh.subMeshCount = 2;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);      // 어두운 칸
            mesh.SetTriangles(lineTris, 1);  // 금색 선
            mesh.RecalculateBounds();
        }

        // 지을 수 있는 칸에서 네 방향을 보고, 이웃이 지을 수 없으면 둘 사이 엣지가 경계
        // 지을 수 있는 쪽에서만 보므로 같은 엣지를 두 번 그리지 않음
        private void AddBoundaryEdges(FloorGrid grid)
        {
            for (int z = 0; z < grid.Depth; ++z)
            {
                for (int x = 0; x < grid.Width; ++x)
                {
                    var c = new Vector2Int(x, z);
                    if (!floor.IsBuildable(c)) continue;

                    foreach (var d in Dirs)
                    {
                        var n = c + d;
                        if (!floor.IsBuildable(n))
                            AddDashes(grid, grid.EdgeBetween(c, n));
                    }
                }
            }
        }

        // 엣지 하나를 점선 사각형 여러 개로
        private void AddDashes(FloorGrid grid, EdgeId e)
        {
            var p = grid.EdgeToWorldCenter(e);
            float y = p.y + height * 2f;             // 어두운 칸보다 살짝 위
            float L = grid.CellSize;
            float w = lineWidth * 0.5f;
            float step = Mathf.Max(0.01f, dashLength + gapLength);

            for (float t = -L * 0.5f; t < L * 0.5f; t += step)
            {
                float t0 = t;
                float t1 = Mathf.Min(t + dashLength, L * 0.5f);
                if (t1 <= t0) continue;

                if (e.Axis == EdgeAxis.V)   // V 엣지는 z 방향으로 뻗음
                    AddRect(p.x - w, p.x + w, p.z + t0, p.z + t1, y, lineTris);
                else                        // H 엣지는 x 방향으로 뻗음
                    AddRect(p.x + t0, p.x + t1, p.z - w, p.z + w, y, lineTris);
            }
        }

        // 월드 기준 사각형 하나. 위에서 볼 때 시계 방향(0 왼아래, 1 왼위, 2 오위, 3 오아래)
        private void AddRect(float minX, float maxX, float minZ, float maxZ, float y, List<int> target)
        {
            int start = verts.Count;
            verts.Add(transform.InverseTransformPoint(new Vector3(minX, y, minZ)));
            verts.Add(transform.InverseTransformPoint(new Vector3(minX, y, maxZ)));
            verts.Add(transform.InverseTransformPoint(new Vector3(maxX, y, maxZ)));
            verts.Add(transform.InverseTransformPoint(new Vector3(maxX, y, minZ)));

            target.Add(start);
            target.Add(start + 1);
            target.Add(start + 2);
            target.Add(start);
            target.Add(start + 2);
            target.Add(start + 3);
        }
    }
}
