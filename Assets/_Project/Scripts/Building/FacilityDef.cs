namespace Yawha.Building
{
    using UnityEngine;

    public enum FacilityCategory
    {
        Structure,  // 구조: 바닥, 벽, 문, 계단
        Production, // 생산: 정제대, 조제대, 연구대, 약초 보관함, 조리대
        Sales,      // 판매: 포션 거치대, 계산대
        StaffLife,  // 직원 생활: 침대, 식탁, 의자, 오락 가구
        Decor,      // 장식
    }

    // 가구가 게임에서 하는 일. 직원 작업과 손님이 이 값을 보고 가구를 찾는다.
    public enum FacilityRole
    {
        None,       // 장식, 침대 (욕구 단계 전)
        Storage,    // 약초 보관함: 공용 창고 칸
        Workbench,  // 약초 가공대, 물약 제조대, 조리대: 주문을 받아 만든다
        Display,    // 포션 거치대: 물약 진열
        Counter,    // 가판대: 앞면에 손님, 뒷면에 직원
        Bed,        // 침대: 수면 (1명)
        Table,      // 식탁: 식사 100% 회복 (자리 수 = capacity)
        Chair,      // 의자: 자유 시간 휴식 (1명)
        Fun,        // 오락 탁자: 자유 시간 1순위 (자리 수 = capacity)
        Research,   // 연구대: 연구 작업 자리 (1명)
    }

    [CreateAssetMenu(menuName = "Yawha/Building/Facility Def", fileName = "FacilityDef")]
    public class FacilityDef : ScriptableObject
    {
        [Header("식별")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private FacilityCategory category = FacilityCategory.Production;
        [SerializeField, TextArea] private string description;

        [Tooltip("None이면 칸에 놓는 가구, Wall·Door면 칸 테두리(엣지)에 놓는다.")]
        [SerializeField] private EdgeKind edgeKind = EdgeKind.None;

        [Header("수치 (나중에 시트로 덮어쓸 수 있는 값)")]
        [SerializeField] private Vector2Int size = Vector2Int.one;
        [Tooltip("0:+Z, 1:+X, 2:-Z, 3:-X")]
        [SerializeField, Range(0, 3)] private int frontSide = 0;
        [SerializeField] private int cost;
        [SerializeField] private float buildMinutes;

        [Header("역할 (생산·판매)")]
        [SerializeField] private FacilityRole role = FacilityRole.None;
        [Tooltip("Workbench: 이 가구에서 하는 작업 종류")]
        [SerializeField] private Yawha.Staff.JobType workType = Yawha.Staff.JobType.Brew;
        [Tooltip("Workbench: 만들 수 있는 품목 (주문 창 순서)")]
        [SerializeField] private System.Collections.Generic.List<Yawha.Production.RecipeDef> recipes = new();
        [Tooltip("Storage·Display: 담을 수 있는 개수 / Bed·Table·Chair·Fun: 자리 수")]
        [SerializeField] private int capacity = 30;
        [Tooltip("Workbench: 완성품 칸 최대 개수")]
        [SerializeField] private int outputLimit = 5;

        [Header("에셋")]
        [SerializeField] private GameObject prefab;

        public string Id => id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public FacilityCategory Category => category;
        public string Description => description;
        public EdgeKind EdgeKind => edgeKind;
        public bool IsEdge => edgeKind != EdgeKind.None;
        public Vector2Int Size => size;
        public int FrontSide => frontSide;
        public int Cost => cost;
        public float BuildMinutes => buildMinutes;
        public GameObject Prefab => prefab;
        public FacilityRole Role => role;
        public Yawha.Staff.JobType WorkType => workType;
        public System.Collections.Generic.IReadOnlyList<Yawha.Production.RecipeDef> Recipes => recipes;
        public int Capacity => capacity;
        public int OutputLimit => outputLimit;

        private void OnValidate()
        {
            size = Vector2Int.Max(size, Vector2Int.one);
            cost = Mathf.Max(0, cost);
            buildMinutes = Mathf.Max(0f, buildMinutes);
            capacity = Mathf.Max(1, capacity);
            outputLimit = Mathf.Max(1, outputLimit);

            if (string.IsNullOrWhiteSpace(id))
                Debug.LogWarning($"{name}: id가 비어 있어요", this);
        }
    }
}