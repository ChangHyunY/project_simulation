namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;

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

        private void OnModeChanged(bool on)
        {
            if (on) Rebuild();
            meshRenderer.enabled = on;
        }

        private void Rebuild()
        {
            verts.Clear();
            tris.Clear();

            if (floor == null)
            {
                mesh.Clear();
                return;
            }
            var grid = floor.Grid;
            float half = grid.CellSize * 0.5f;

            for (int z = 0; z < grid.Depth; ++z)
            {
                for (int x = 0; x < grid.Width; ++x)
                {
                    var c = new Vector2Int(x, z);
                    if (floor.IsBuildable(c)) continue;

                    var center = grid.CellToWorldCenter(c) + Vector3.up * height;
                    int start = verts.Count;

                    verts.Add(transform.InverseTransformPoint(center + new Vector3(-half, 0, -half)));
                    verts.Add(transform.InverseTransformPoint(center + new Vector3(-half, 0, half)));
                    verts.Add(transform.InverseTransformPoint(center + new Vector3(half, 0, half)));
                    verts.Add(transform.InverseTransformPoint(center + new Vector3(half, 0, -half)));

                    tris.Add(start);
                    tris.Add(start + 1);
                    tris.Add(start + 2);
                    tris.Add(start);
                    tris.Add(start + 2);
                    tris.Add(start + 3);
                }
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }
    }
}