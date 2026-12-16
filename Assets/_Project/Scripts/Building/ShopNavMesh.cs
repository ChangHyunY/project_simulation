namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.AI;

    // 1층 NavMesh. 화면의 메시 대신 그리드 데이터로 굽는다:
    // 바닥 상자 하나 + 놓인 가구 칸(건설 예정 포함) + 완공된 벽을 "못 걷는 곳"으로 덮는다.
    // 건설 예정 벽은 완공 전까지 지나갈 수 있다(기술 구성서).
    public sealed class ShopNavMesh : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [SerializeField] private FacilityManager facilities;
        [Tooltip("그리드 바깥으로 더 걸을 수 있게 늘릴 칸 수 (가게 앞 길)")]
        [SerializeField] private int margin = 3;
        [SerializeField] private float wallThickness = 0.2f;

        private NavMeshData data;
        private NavMeshDataInstance instance;
        private readonly List<NavMeshBuildSource> sources = new();
        private AsyncOperation pending;
        private bool dirty;

        public bool IsBaking => pending != null && !pending.isDone;

        private void Awake()
        {
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            if (facilities == null) facilities = FindFirstObjectByType<FacilityManager>();
        }

        private void OnEnable()
        {
            data = new NavMeshData(0);
            instance = NavMesh.AddNavMeshData(data);
            if (facilities != null)
            {
                facilities.Planned += OnChanged;
                facilities.Built += OnChanged;
                facilities.Removed += OnChanged;
            }
            Bake(sync: true);
        }

        private void OnDisable()
        {
            if (facilities != null)
            {
                facilities.Planned -= OnChanged;
                facilities.Built -= OnChanged;
                facilities.Removed -= OnChanged;
            }
            instance.Remove();
            data = null;
        }

        private void OnChanged(PlacedFacility _) => dirty = true;

        private void Update()
        {
            // 굽는 중에 또 바뀌면 끝난 뒤 한 번 더 굽는다.
            if (dirty && !IsBaking)
            {
                dirty = false;
                Bake(sync: false);
            }
        }

        private void Bake(bool sync)
        {
            if (floor == null) return;
            CollectSources();
            var settings = NavMesh.GetSettingsByID(0);
            var grid = floor.Grid;
            var size = new Vector3(grid.Width + margin * 2, 4f, grid.Depth + margin * 2) * grid.CellSize;
            var center = grid.Origin + new Vector3(grid.Width * 0.5f, 0f, grid.Depth * 0.5f) * grid.CellSize;
            var bounds = new Bounds(center, size + Vector3.one);

            if (sync) NavMeshBuilder.UpdateNavMeshData(data, settings, sources, bounds);
            else pending = NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, sources, bounds);
        }

        private void CollectSources()
        {
            sources.Clear();
            var grid = floor.Grid;
            float cs = grid.CellSize;

            // 걷는 바닥
            var floorSize = new Vector3((grid.Width + margin * 2) * cs, 0.1f, (grid.Depth + margin * 2) * cs);
            var floorCenter = grid.Origin + new Vector3(grid.Width * 0.5f * cs, -0.05f, grid.Depth * 0.5f * cs);
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = floorSize,
                transform = Matrix4x4.Translate(floorCenter),
                area = 0,
            });

            if (facilities == null) return;
            foreach (var f in facilities.All)
            {
                if (f.IsEdge)
                {
                    if (!f.IsBuilt || f.Def.EdgeKind != EdgeKind.Wall) continue;
                    var p = grid.EdgeToWorldCenter(f.Edge);
                    var s = f.Edge.Axis == EdgeAxis.V
                        ? new Vector3(wallThickness, 3f, cs)
                        : new Vector3(cs, 3f, wallThickness);
                    AddBlocker(p + Vector3.up * 1.5f, s);
                }
                else
                {
                    foreach (var c in f.Cells)
                        AddBlocker(grid.CellToWorldCenter(c) + Vector3.up * 1.5f, new Vector3(cs, 3f, cs));
                }
            }
        }

        private void AddBlocker(Vector3 center, Vector3 size)
        {
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                size = size,
                transform = Matrix4x4.Translate(center),
                area = 1,   // Not Walkable
            });
        }
    }
}
