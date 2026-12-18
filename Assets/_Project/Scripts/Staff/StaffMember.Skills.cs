namespace Yawha.Staff
{
    using UnityEngine;
    using Yawha.Production;

    // 작업별 숙련도(0~10)와 인벤토리(도구 1칸). 가방 1칸은 Worker가 들고 다니는 물건(CarryItem)이다.
    // 기획서 근무와 성장: 맡은 작업을 할수록 그 작업의 숙련도가 오르고, 그 작업만 빨라진다.
    // 수치(필요 시간, 속도 보너스)는 밸런싱 전 예시.
    public sealed partial class StaffMember
    {
        public const float SkillSpeedPerLevel = 0.05f;      // 숙련도 1당 그 작업 속도 +5%
        public const float MinutesPerLevel = 120f;          // 다음 단계까지 (현재 단계 + 1) × 120 게임 분

        private readonly int[] skill = new int[Jobs.Count];
        private readonly float[] skillXp = new float[Jobs.Count];

        public int GetSkill(JobType t) => skill[(int)t];
        public void SetSkill(JobType t, int v) => skill[(int)t] = Mathf.Clamp(v, 0, Jobs.MaxSkill);
        public float GetSkillXp(JobType t) => skillXp[(int)t];

        public int TotalSkill
        {
            get
            {
                int n = 0;
                foreach (var v in skill) n += v;
                return n;
            }
        }

        public float SkillSpeed(JobType t) => skill[(int)t] * SkillSpeedPerLevel;

        // 다음 단계까지 진행도 0~1 (최대면 1)
        public float SkillProgress(JobType t)
        {
            int lv = skill[(int)t];
            return lv >= Jobs.MaxSkill ? 1f : Mathf.Clamp01(skillXp[(int)t] / NeedMinutes(lv));
        }

        private static float NeedMinutes(int level) => (level + 1) * MinutesPerLevel;

        // 작업하는 동안 Worker가 게임 분을 넣는다. 단계가 오르면 true.
        public bool AddSkillXp(JobType t, float minutes)
        {
            int i = (int)t;
            if (skill[i] >= Jobs.MaxSkill) return false;
            skillXp[i] += minutes;
            bool up = false;
            while (skill[i] < Jobs.MaxSkill && skillXp[i] >= NeedMinutes(skill[i]))
            {
                skillXp[i] -= NeedMinutes(skill[i]);
                skill[i]++;
                up = true;
            }
            if (skill[i] >= Jobs.MaxSkill) skillXp[i] = 0f;
            return up;
        }

        // 불러오기
        public void RestoreSkills(int[] levels, float[] xp)
        {
            for (int i = 0; i < Jobs.Count; i++)
            {
                skill[i] = levels != null && i < levels.Length ? Mathf.Clamp(levels[i], 0, Jobs.MaxSkill) : 0;
                skillXp[i] = xp != null && i < xp.Length ? Mathf.Max(0f, xp[i]) : 0f;
            }
        }

        // 숙련도 포인트를 작업 12종에 무작위로 나눈다 (작업당 최대 10). 직업 작업에 조금 더 몰린다 (UI 화면 모음 stSk: 35%).
        public void RollSkills(int points)
        {
            for (int i = 0; i < Jobs.Count; i++) { skill[i] = 0; skillXp[i] = 0f; }
            var main = JobTrait?.Job;
            for (int k = 0; k < points; k++)
            {
                if (main is JobType m && skill[(int)m] < Jobs.MaxSkill && Random.value < 0.35f)
                {
                    skill[(int)m]++;
                    continue;
                }
                int free = 0;
                for (int i = 0; i < Jobs.Count; i++) if (skill[i] < Jobs.MaxSkill) free++;
                if (free == 0) return;
                int pick = Random.Range(0, free);
                for (int i = 0; i < Jobs.Count; i++)
                {
                    if (skill[i] >= Jobs.MaxSkill) continue;
                    if (pick-- == 0) { skill[i]++; break; }
                }
            }
        }

        // ---- 인벤토리 ----

        // 도구 1칸. 아직 도구 아이템이 없어서 비어 있다.
        public ItemDef Tool { get; set; }
    }
}
