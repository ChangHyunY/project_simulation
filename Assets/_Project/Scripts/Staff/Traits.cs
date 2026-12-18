namespace Yawha.Staff
{
    using System.Collections.Generic;

    // 특성 표. 이름과 효과 문구는 UI 화면 모음과 같다. 수치는 밸런싱 전 예시.
    public sealed class Trait
    {
        public Trait(string name, string effect, bool good)
        {
            Name = name;
            Effect = effect;
            Good = good;
        }

        public string Name { get; }
        public string Effect { get; }
        public bool Good { get; }

        public JobType? Job { get; private set; }       // 직업 특성이면 해당 작업
        public bool IsJob => Job != null;               // 직업 (연금술사, 약초꾼 …)
        public float JobSpeed { get; private set; }     // 해당 작업 속도 +
        public float AllWork { get; private set; }      // 모든 작업 속도 +
        public float Move { get; private set; }         // 이동 속도 +
        public float HaulMove { get; private set; }     // 운반할 때 이동 속도 +
        public float Indoor { get; private set; }       // 실내 작업 효율 +
        public float Outdoor { get; private set; }      // 실외 작업 효율 +
        public float GatherTime { get; private set; }   // 채집 시간 +
        public int GatherBonus { get; private set; }    // 채집 약초 +

        public static readonly Dictionary<string, Trait> All = new();
        public static readonly List<Trait> GoodList = new();
        public static readonly List<Trait> BadList = new();
        public static readonly List<Trait> JobList = new();      // 직업 9종
        public static readonly List<Trait> PerkList = new();     // 직업이 아닌 좋은 특성

        static Trait()
        {
            Add(new Trait("연금술사", "조제 속도 +15%", true) { Job = JobType.Brew, JobSpeed = 0.15f });
            Add(new Trait("정제사", "정제 속도 +15%", true) { Job = JobType.Refine, JobSpeed = 0.15f });
            Add(new Trait("학자", "연구 속도 +15%", true) { Job = JobType.Research, JobSpeed = 0.15f });
            Add(new Trait("요리사", "조리 속도 +15%", true) { Job = JobType.Cook, JobSpeed = 0.15f });
            Add(new Trait("짐꾼", "운반할 때 이동 속도 +20%", true) { Job = JobType.Haul, HaulMove = 0.2f });
            Add(new Trait("상인", "응대 속도 +25%", true) { Job = JobType.Serve, JobSpeed = 0.25f });
            Add(new Trait("약초꾼", "채집 시간 −20%, 약초 +2", true) { Job = JobType.Gather, GatherTime = -0.2f, GatherBonus = 2 });
            Add(new Trait("농부", "재배 속도 +15%, 수확 +1", true) { Job = JobType.Grow, JobSpeed = 0.15f });
            Add(new Trait("광부", "채광 속도 +15%", true) { Job = JobType.Mine, JobSpeed = 0.15f });
            Add(new Trait("빠른 발", "이동 속도 +15%", true) { Move = 0.15f });
            Add(new Trait("야외 체질", "실외 작업 효율 +20%", true) { Outdoor = 0.2f });
            Add(new Trait("실내파", "실내 작업 효율 +20%", true) { Indoor = 0.2f });
            Add(new Trait("게으름", "모든 작업 속도 −15%", false) { AllWork = -0.15f });
            Add(new Trait("느림보", "이동 속도 −15%", false) { Move = -0.15f });
            Add(new Trait("갑갑증", "실내 작업 효율 −15%", false) { Indoor = -0.15f });
            Add(new Trait("허약 체질", "실외 작업 효율 −15%", false) { Outdoor = -0.15f });
        }

        private static void Add(Trait t)
        {
            All[t.Name] = t;
            (t.Good ? GoodList : BadList).Add(t);
            if (t.Good) (t.IsJob ? JobList : PerkList).Add(t);
        }

        public static Trait Get(string name) => All.TryGetValue(name, out var t) ? t : null;
    }
}
