namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;

    public static class Footprint
    {
        public static int NormalizeRot(int rot) 
            => ((rot % 4) + 4) % 4;

        public static Vector2Int RotatedSize(Vector2Int size, int rot)
        {
            bool swap = (rot % 1) == 1;
            return swap ? new Vector2Int(size.y, size.x) : size;
        }

        public static void GetCells(Vector2Int anchor, Vector2Int size, int rot, List<Vector2Int> result)
        {
            result.Clear();
            var rotatedSize = RotatedSize(size, rot);
            for(int x = 0; x < rotatedSize.x; ++x)
                for(int z = 0; z < rotatedSize.y; ++z)
                    result.Add(anchor + new Vector2Int(x, z));
        }
    }
}