namespace Yawha.Building
{
    using UnityEngine;

    public class GridDebugView : MonoBehaviour
    {
        [SerializeField] private int width = 12;
        [SerializeField] private int depth = 9;
        [SerializeField] private float cellSize = 1f;

        private FloorGrid grid;

        private FloorGrid Build() => new FloorGrid(width, depth, transform.position, cellSize);

        private void OnValidate() => grid = Build();

        private void Awake() => grid = Build();

        private void OnDrawGizmos()
        {
            if(grid == null || grid.Origin != transform.position)
                grid = Build();

            var lift = Vector3.up * 0.01f;
            for (int z = 0; z <= grid.Depth; ++z)
            {
                var start = grid.Origin + lift + grid.CellSize * z * Vector3.forward;
                var to = start + grid.CellSize * width * Vector3.right;
                Gizmos.DrawLine(start, to);
            }

            for(int x = 0; x <= grid.Width; ++ x)
            {
                var start = grid.Origin + lift + grid.CellSize * x * Vector3.right;
                var to = start + depth * grid.CellSize * Vector3.forward;
                Gizmos.DrawLine(start, to);
            }
        }
    }
}