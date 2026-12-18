namespace Yawha.Staff
{
    using System.Collections.Generic;
    using System.Text;
    using UnityEngine;

    // 직원 한 명의 데이터 (고용 후보도 같은 형태). 화면의 캡슐은 Worker가 맡는다.
    public sealed partial class StaffMember
    {
        private readonly int[] jobPriority = new int[Jobs.Count];
        private readonly int[] zonePriority = new int[2];

        public StaffMember(string name, IEnumerable<Trait> traits, int wage, Color color)
        {
            Name = name;
            Traits = new List<Trait>(traits);
            Wage = wage;
            Color = color;
        }

        public string Name { get; private set; }

        // 정보창 이름 띠의 ✎
        public void Rename(string name)
        {
            if (!string.IsNullOrWhiteSpace(name)) Name = name.Trim();
        }
        public IReadOnlyList<Trait> Traits { get; }
        public int Wage { get; }                  // 일급, 하루가 끝날 때 지급
        public Color Color { get; }

        public int GetPriority(JobType t) => jobPriority[(int)t];
        public void SetPriority(JobType t, int p) => jobPriority[(int)t] = p;
        public int GetZonePriority(WorkZone z) => zonePriority[(int)z];
        public void SetZonePriority(WorkZone z, int p) => zonePriority[(int)z] = p;

        // x → -2 → … → 2 → x
        public static int Next(int p, bool up)
        {
            if (up) return p == Jobs.Off ? -2 : p >= 2 ? Jobs.Off : p + 1;
            return p == Jobs.Off ? 2 : p <= -2 ? Jobs.Off : p - 1;
        }

        public bool Does(JobType t) =>
            jobPriority[(int)t] != Jobs.Off && zonePriority[(int)Jobs.Zone(t)] != Jobs.Off;

        // 작업 속도 배율: 직군 + 모든 작업 + 실내·실외
        public float WorkSpeed(JobType t)
        {
            float k = 1f;
            bool outdoor = Jobs.Zone(t) == WorkZone.Outdoor;
            foreach (var tr in Traits)
            {
                if (tr.Job == t) k += tr.JobSpeed;
                k += tr.AllWork;
                k += outdoor ? tr.Outdoor : tr.Indoor;
            }
            return Mathf.Max(0.2f, k) * NeedWorkFactor;
        }

        public float MoveSpeed(bool hauling)
        {
            float k = 1f;
            foreach (var tr in Traits)
            {
                k += tr.Move;
                if (hauling) k += tr.HaulMove;
            }
            return Mathf.Max(0.3f, k) * NeedMoveFactor;
        }

        public float GatherTimeScale()
        {
            float k = 1f;
            foreach (var tr in Traits) k += tr.GatherTime;
            return Mathf.Max(0.3f, k);
        }

        public int GatherBonus()
        {
            int n = 0;
            foreach (var tr in Traits) n += tr.GatherBonus;
            return n;
        }

        public string TraitText(bool good)
        {
            var sb = new StringBuilder();
            foreach (var tr in Traits)
            {
                if (tr.Good != good) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(tr.Name);
            }
            return sb.ToString();
        }
    }
}
