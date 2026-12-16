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

        public JobType Type { get; }
        public string Label { get; protected set; }

        public abstract IEnumerator Run(Worker w);
    }
}
