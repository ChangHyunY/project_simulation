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
            bool swap = (rot & 1) == 1;
            return swap ? new Vector2Int(size.y, size.x) : size;
        }

        public static void GetCells(Vector2Int anchor, Vector2Int size, int rot, List<Vector2Int> result)
        {
            result.Clear();
            var rotatedSize = RotatedSize(size, rot);
            for (int x = 0; x < rotatedSize.x; ++x)
                for (int z = 0; z < rotatedSize.y; ++z)
                    result.Add(anchor + new Vector2Int(x, z));
        }

        public static Vector2Int FrontDir(int rot)
        {
            return NormalizeRot(rot) switch
            {
                0 => Vector2Int.up,
                1 => Vector2Int.right,
                2 => Vector2Int.down,
                _ => Vector2Int.left,
            };
        }

        public static void GetFrontCells(Vector2Int anchor, Vector2Int size, int rot, int side, List<Vector2Int> result)
        {
            result.Clear();
            rot = NormalizeRot(rot);
            var s = RotatedSize(size, rot);

            switch (NormalizeRot(side))
            {
                case 0: for (int x = 0; x < s.x; ++x) result.Add(new Vector2Int(anchor.x + x, anchor.y + s.y)); break; // 위 줄
                case 1: for (int z = 0; z < s.y; ++z) result.Add(new Vector2Int(anchor.x + s.x, anchor.y + z)); break; // 오른쪽 줄
                case 2: for (int x = 0; x < s.x; ++x) result.Add(new Vector2Int(anchor.x + x, anchor.y - 1)); break; // 아래 줄
                case 3: for (int z = 0; z < s.y; ++z) result.Add(new Vector2Int(anchor.x - 1, anchor.y + z)); break; // 왼쪽 줄
            }
        }

        public static int FrontSideAt(int rot, int frontSide) => NormalizeRot(rot + frontSide);
    }
}