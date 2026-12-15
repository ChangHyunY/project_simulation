namespace Yawha.Building
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    [CreateAssetMenu(menuName = "Yawha/Building/Town Def")]
    public sealed class TownDef : ScriptableObject
    {
        [Serializable]
        public sealed class FloorArea
        {
            public List<RectInt> rects = new();     // 이 층에서 지을 수 있는 사각형들
        }

        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private List<FloorArea> floors = new();    // 0번 = 1층

        public string Id => id;

        // 그 층 사각형 중 하나라도 cell을 품으면
        public bool IsInBuildArea(int floor, Vector2Int cell)
        {
            if (floor < 0 || floor >= floors.Count) return false;
            foreach (var r in floors[floor].rects)
                if (r.Contains(cell))
                    return true;
            return false;
        }

        // 너비·높이 1 미만인 사각형 경고
        private void OnValidate()
        {
            for (int f = 0; f < floors.Count; ++f)
                foreach (var r in floors[f].rects)
                    if (r.width < 1 || r.height < 1)
                        Debug.LogWarning($"[{name}] {f + 1}층 사각형 {r}의 너비나 높이가 1 미만입니다.", this);
        }
    }
}