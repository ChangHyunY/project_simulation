namespace Yawha.Building
{
    using System.Collections.Generic;
    using UnityEngine;

    // 가게 외벽. 기획서: "새 마을로 이전하면 빈 건물에서 다시 건설한다" → 건물 껍데기는 처음부터 있다.
    // 마을(TownDef) 건설 영역의 둘레를 따라 벽을 두르고, 입구 칸과 맞닿은 테두리에 문을 단다.
    // 외벽은 무료·즉시 완공·철거 불가(Fixed)다.
    public sealed class ShopShell : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [SerializeField] private FacilityManager facilities;
        [SerializeField] private FacilityDef wallDef;
        [SerializeField] private FacilityDef doorDef;

        [Tooltip("끄면 외벽 모델을 숨긴다. 마을 모델의 가게 껍데기가 벽을 그릴 때 쓴다. 길 막기는 그대로 한다.")]
        [SerializeField] private bool showWalls = true;

        // 이 컴포넌트가 둔 외벽 (엣지 → 번호)
        private readonly Dictionary<EdgeId, int> shell = new();

        public bool ShowWalls => showWalls;

        private void Awake()
        {
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            if (facilities == null) facilities = FindFirstObjectByType<FacilityManager>();
        }

        private void Start()
        {
            if (wallDef == null || doorDef == null)
                Debug.LogError("[ShopShell] Wall Def·Door Def가 비어 있어 외벽을 만들지 못해요. 직원·손님이 가게 벽을 지나다녀요. " +
                               "Data/Facilities의 Wall·Door를 넣어 주세요.", this);
            Refresh();
        }

        // 건설 영역이 바뀌면(층 확장, 마을 이전) 다시 부른다.
        // 안쪽이 된 외벽은 걷어 내고, 새 둘레에 벽을 둔다.
        public void Refresh()
        {
            if (floor == null || facilities == null || wallDef == null) return;

            var want = new Dictionary<EdgeId, FacilityDef>();
            CollectBoundary(want);

            // 더 이상 둘레가 아니거나 종류가 바뀐 외벽 걷기
            var remove = new List<EdgeId>();
            foreach (var kv in shell)
            {
                var f = facilities.Get(kv.Value);
                if (f == null || !want.TryGetValue(kv.Key, out var def) || def != f.Def) remove.Add(kv.Key);
            }
            foreach (var e in remove)
            {
                facilities.RemoveFixed(shell[e]);
                shell.Remove(e);
            }

            foreach (var kv in want)
            {
                if (shell.ContainsKey(kv.Key)) continue;
                if (floor.IsEdgeOccupied(kv.Key))
                {
                    Debug.LogWarning($"외벽 자리 {kv.Key}에 이미 다른 것이 있어요.", this);
                    continue;
                }
                var f = facilities.PlaceEdgeFixed(kv.Value, kv.Key);
                if (f == null) continue;
                shell[kv.Key] = f.Id;
                if (!showWalls && f.View != null) f.View.SetVisible(false);
            }
        }

        public void SetShowWalls(bool on)
        {
            showWalls = on;
            foreach (var id in shell.Values)
            {
                var f = facilities.Get(id);
                if (f != null && f.View != null) f.View.SetVisible(on);
            }
        }

        // 지을 수 있는 칸과 지을 수 없는 칸 사이 테두리 = 외벽. 입구 칸과 맞닿은 곳만 문.
        private void CollectBoundary(Dictionary<EdgeId, FacilityDef> into)
        {
            var grid = floor.Grid;
            var dirs = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            bool doorPlaced = false;
            for (int z = 0; z < grid.Depth; z++)
                for (int x = 0; x < grid.Width; x++)
                {
                    var c = new Vector2Int(x, z);
                    if (!floor.IsBuildable(c)) continue;
                    foreach (var d in dirs)
                    {
                        var n = c + d;
                        if (floor.IsBuildable(n)) continue;
                        var e = grid.EdgeBetween(c, n);
                        if (!grid.IsValidEdge(e)) continue;
                        bool door = doorDef != null && n == floor.Entrance && !doorPlaced;
                        if (door) doorPlaced = true;
                        into[e] = door ? doorDef : wallDef;
                    }
                }
            if (doorDef != null && !doorPlaced)
                Debug.LogWarning($"입구 {floor.Entrance}가 건설 영역과 맞닿지 않아 문을 달지 못했어요.", this);
        }

        private void OnValidate()
        {
            if (Application.isPlaying && floor != null && facilities != null) SetShowWalls(showWalls);
        }
    }
}
