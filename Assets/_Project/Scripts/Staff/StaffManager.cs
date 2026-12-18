namespace Yawha.Staff
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Production;

    // 고용 후보, 고용·해고, 직원 목록, 채집 설정.
    // 후보는 3명, 게임 시간으로 하루 3번(06·14·22시) 새로고침 (기획서 고용과 특성).
    public sealed class StaffManager : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;

        [Header("채집 (산농원)")]
        [SerializeField] private ItemDef gatherItem;
        [SerializeField] private int basketSize = 6;
        [SerializeField] private ItemDef berryItem;
        [SerializeField] private int berryCount = 3;
        [Tooltip("산농원에 머무는 게임 분")]
        [SerializeField] private float gatherMinutes = 60f;
        [Tooltip("마을 길 서쪽 끝 이정표 칸")]
        [SerializeField] private Vector2Int trailEnd = new(-2, -2);

        private readonly List<Worker> workers = new();
        private readonly List<StaffMember> candidates = new();
        private Transform root;

        public static StaffManager Instance { get; private set; }

        public IReadOnlyList<Worker> Workers => workers;
        public IReadOnlyList<StaffMember> Candidates => candidates;
        public ItemDef GatherItem => gatherItem;
        public int BasketSize => basketSize;
        public ItemDef BerryItem => berryItem;
        public int BerryCount => berryCount;
        public float GatherMinutes => gatherMinutes;
        public Vector3 TrailEnd => floor.Grid.CellToWorldCenter(trailEnd);

        public event Action Changed;            // 직원·후보 목록이 바뀌면
        public event Action<string> Notice;     // 알림 (숙련도, 고용)

        public void Notify(string text) => Notice?.Invoke(text);

        private void Awake()
        {
            Instance = this;
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            root = new GameObject("Staff").transform;
            RefreshCandidates();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (TimeManager.Instance != null) TimeManager.Instance.OnHour += OnHour;
        }

        private void OnDisable()
        {
            if (TimeManager.Instance != null) TimeManager.Instance.OnHour -= OnHour;
        }

        private void OnHour(int hour)
        {
            if (hour == 6 || hour == 14 || hour == 22) RefreshCandidates();
        }

        public void RefreshCandidates()
        {
            candidates.Clear();
            for (int i = 0; i < 3; i++) candidates.Add(StaffFactory.Roll(null, UsedNames()));
            Changed?.Invoke();
        }

        // 지금 직원·후보의 이름
        private HashSet<string> UsedNames()
        {
            var used = new HashSet<string>();
            foreach (var w in workers) used.Add(w.Member.Name);
            foreach (var c in candidates) used.Add(c.Name);
            return used;
        }

        public Worker Hire(StaffMember m)
        {
            if (!candidates.Remove(m)) return null;
            var w = Worker.Spawn(m, floor.EntranceWorld + Vector3.back, root);
            workers.Add(w);
            Changed?.Invoke();
            return w;
        }

        // 불러오기: 후보를 거치지 않고 바로 직원으로. 걸을 수 없는 자리면 입구에서 시작.
        public Worker Restore(StaffMember m, Vector3 at)
        {
            if (!GridNav.IsWalkable(at)) at = floor.EntranceWorld + Vector3.back;
            var w = Worker.Spawn(m, at, root);
            workers.Add(w);
            Changed?.Invoke();
            return w;
        }

        public void Fire(Worker w)
        {
            if (!workers.Remove(w)) return;
            w.CancelJob();
            Destroy(w.gameObject);
            Changed?.Invoke();
        }
    }
}
