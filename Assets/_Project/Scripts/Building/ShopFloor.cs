namespace Yawha.Building
{
    using UnityEngine;

    public sealed class ShopFloor : MonoBehaviour
    {
        [SerializeField] private int width = 12;
        [SerializeField] private int depth = 9;
        [SerializeField] private float cellSize = 1f;

        private FloorGrid grid;
        public FloorGrid Grid
        {
            get
            {
                if (grid == null || grid.Origin != transform.position)
                    grid = new FloorGrid(width, depth, transform.position, cellSize);
                return grid;
            }
        }

        private void OnValidate() => grid = null;
    }
}