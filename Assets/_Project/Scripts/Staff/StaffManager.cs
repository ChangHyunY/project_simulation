namespace Yawha.Staff
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Production;

    // 직원 목록, 시작 직원, 주간 지원자, 고용·해고, 채집 설정 (기획서 고용과 특성).
    // 새 게임: 플레이어가 시작 직원 3명을 직접 만든다 (StartStaffView → StartWith).
    // 그 뒤 한 주(게임 7일)에 한 번, 아침 06:00에 지원자 3명이 입구 옆에 선다. 1명만 고용하거나 모두 거절,
    // 그 주가 끝날 때까지 정하지 않으면 다음 지원자가 올 때 모두 떠난다. 지원자는 새로고침할 수 없다.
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

        [Header("지원자")]
        [Tooltip("지원자가 오는 간격 (게임 일)")]
        [SerializeField] private int applicantDays = 7;
        [Tooltip("지원자 무리가 서는 자리: 입구 칸 중심에서 떨어진 거리 (m)")]
        [SerializeField] private Vector3 applicantOffset = new(2f, 0f, -0.6f);

        private readonly List<Worker> workers = new();
        private readonly List<StaffMember> applicants = new();
        private Transform root;

        public static StaffManager Instance { get; private set; }

        public IReadOnlyList<Worker> Workers => workers;
        public IReadOnlyList<StaffMember> Applicants => applicants;
        public bool HasApplicants => applicants.Count > 0;
        public int ApplicantDays => Mathf.Max(1, applicantDays);
        // 다음 지원자가 오는 날 (0부터 센 일차)
        public int NextApplicantDay
        {
            get
            {
                int day = TimeManager.Instance != null ? TimeManager.Instance.Day : 0;
                return (day / ApplicantDays + 1) * ApplicantDays;
            }
        }
        // 지원자 무리 가운데 자리
        public Vector3 ApplicantSpot => floor.EntranceWorld + applicantOffset;
        public ItemDef GatherItem => gatherItem;
        public int BasketSize => basketSize;
        public ItemDef BerryItem => berryItem;
        public int BerryCount => berryCount;
        public float GatherMinutes => gatherMinutes;
        public Vector3 TrailEnd => floor.Grid.CellToWorldCenter(trailEnd);

        public event Action Changed;            // 직원 목록이 바뀌면
        public event Action ApplicantsChanged;  // 지원자가 오거나 떠나면
        public event Action<string> Notice;     // 알림 (숙련도, 고용)

        public void Notify(string text) => Notice?.Invoke(text);

        private void Awake()
        {
            Instance = this;
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            root = new GameObject("Staff").transform;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (TimeManager.Instance != null) TimeManager.Instance.OnNewDay += OnNewDay;
        }

        private void OnDisable()
        {
            if (TimeManager.Instance != null) TimeManager.Instance.OnNewDay -= OnNewDay;
        }

        private void OnNewDay(long day)
        {
            if (day > 0 && day % ApplicantDays == 0) ArriveApplicants();
        }

        // 새 지원자 3명. 지난주 지원자가 남아 있으면 떠난다.
        public void ArriveApplicants()
        {
            applicants.Clear();
            for (int i = 0; i < 3; i++) applicants.Add(StaffFactory.Roll(null, UsedNames()));
            ApplicantsChanged?.Invoke();
            Notify("가게 입구 옆에 지원자 3명이 왔어요 · 머리 위 ! 를 눌러 한 명을 고르세요");
        }

        // 지금 직원·지원자의 이름
        public HashSet<string> UsedNames()
        {
            var used = new HashSet<string>();
            foreach (var w in workers) used.Add(w.Member.Name);
            foreach (var c in applicants) used.Add(c.Name);
            return used;
        }

        // 새 게임: 플레이어가 만든 시작 직원으로 출발
        public void StartWith(IReadOnlyList<StaffMember> members)
        {
            for (int i = 0; i < members.Count; i++)
            {
                var at = floor.EntranceWorld + Vector3.back + Vector3.right * ((i - (members.Count - 1) / 2f) * 0.8f);
                if (!GridNav.IsWalkable(at)) at = floor.EntranceWorld + Vector3.back;
                workers.Add(Worker.Spawn(members[i], at, root));
            }
            Changed?.Invoke();
        }

        // 지원자 1명 고용 → 나머지는 떠난다 (한 주에 1명)
        public Worker Hire(StaffMember m)
        {
            int i = applicants.IndexOf(m);
            if (i < 0) return null;
            var at = ApplicantSpot + Vector3.right * ((i - 1) * 0.8f);
            if (!GridNav.IsWalkable(at)) at = floor.EntranceWorld + Vector3.back;
            applicants.Clear();
            var w = Worker.Spawn(m, at, root);
            workers.Add(w);
            ApplicantsChanged?.Invoke();
            Changed?.Invoke();
            Notify($"{m.Name}을(를) 고용했어요 · 나머지 지원자는 떠났어요");
            return w;
        }

        // [거절]: 지원자 모두 돌려보낸다
        public void RejectAll()
        {
            if (applicants.Count == 0) return;
            applicants.Clear();
            ApplicantsChanged?.Invoke();
            Notify("지원자를 모두 돌려보냈어요");
        }

        // 불러오기: 저장된 지원자
        public void RestoreApplicants(IEnumerable<StaffMember> list)
        {
            applicants.Clear();
            applicants.AddRange(list);
            ApplicantsChanged?.Invoke();
        }

        // 불러오기: 바로 직원으로. 걸을 수 없는 자리면 입구에서 시작.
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
