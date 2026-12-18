namespace Yawha.Staff
{
    // 작업 종류 12종. 순서는 직원 우선순위 표의 왼쪽→오른쪽 순서이고, 같은 우선순위면 왼쪽 작업을 먼저 한다.
    // 값은 FacilityDef 에셋과 세이브에 숫자로 저장되므로 새 종류는 항상 끝에 붙인다.
    public enum JobType
    {
        Build,      // 건설
        Serve,      // 응대
        Haul,       // 운반
        Stock,      // 진열
        Brew,       // 조제
        Refine,     // 정제
        Cook,       // 조리
        Research,   // 연구 (연구 단계에서)
        Clean,      // 정리 (청결 단계에서)
        Gather,     // 채집 (실외)
        Grow,       // 재배 (실외, 밭이 생기면)
        Mine,       // 채광 (실외, 채광 콘텐츠가 열리면)
    }

    public enum WorkZone { Indoor, Outdoor }

    // 직원 하루 일정 한 칸 (1시간)
    public enum Block { Work, Meal, Free, Sleep }

    // 지금 하는 일에 따라 욕구가 바뀌는 방식
    public enum NeedMode { Idle, Working, Eating, SleepBed, SleepFloor, RelaxFun, RelaxSeat, Wander }

    public static class Jobs
    {
        public const int Count = 12;
        public const int MaxSkill = 10;           // 작업별 숙련도 0~10
        public const int Off = int.MinValue;      // 우선순위 x

        private static readonly string[] names = { "건설", "응대", "운반", "진열", "조제", "정제", "조리", "연구", "정리", "채집", "재배", "채광" };

        public static string Name(JobType t) => names[(int)t];
        public static WorkZone Zone(JobType t) =>
            t == JobType.Gather || t == JobType.Grow || t == JobType.Mine ? WorkZone.Outdoor : WorkZone.Indoor;
        public static string ZoneName(WorkZone z) => z == WorkZone.Indoor ? "실내" : "실외";

        // 아직 작업을 만들어 내는 시스템이 없는 종류 (표에는 보이지만 일감이 생기지 않는다)
        public static bool Implemented(JobType t) => t != JobType.Clean && t != JobType.Grow && t != JobType.Mine;

        public static string BlockName(Block b) => b switch { Block.Work => "일과", Block.Meal => "식사", Block.Free => "자유", _ => "수면" };

        public static string PriorityText(int p) => p == Off ? "x" : p.ToString();
    }
}
