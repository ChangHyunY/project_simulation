namespace Yawha.Staff
{
    using System.Collections;

    // 직원이 맡는 일 하나. Run의 finally에서 예약을 푼다 (중간에 취소돼도 풀리게).
    public abstract class Job
    {
        protected Job(JobType type, string label)
        {
            Type = type;
            Label = label;
        }

        // 욕구 행동(식사·수면·휴식)은 작업 종류가 없다
        protected Job(string label, NeedMode mode)
        {
            Label = label;
            Mode = mode;
        }

        public JobType? Type { get; }
        public bool IsWork => Type != null;
        public NeedMode Mode { get; protected set; } = NeedMode.Working;
        public string Label { get; protected set; }

        public abstract IEnumerator Run(Worker w);
    }
}
