namespace Yawha.Building
{
    using UnityEngine;

    public sealed class ShopFloor : MonoBehaviour
    {
        [SerializeField] private int width = 12;
        [SerializeField] private int depth = 9;
        [SerializeField] private float cellSize = 1f;

        [SerializeField] private TownDef town;
        [SerializeField] private int floorIndex = 0;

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

        public bool IsBuildable(Vector2Int cell)
        {
            if(!Grid.InBounds(cell)) return false;
            return town == null || town.IsInBuildArea(floorIndex, cell);
        }
    }
}