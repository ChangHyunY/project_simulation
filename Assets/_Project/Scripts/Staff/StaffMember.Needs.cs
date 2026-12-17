namespace Yawha.Staff
{
    using UnityEngine;

    // 욕구(배고픔·피곤·스트레스, 0~100)와 하루 일정 24칸. 수치는 밸런싱 전 예시 (기획서: 5단계 이후 플레이테스트로 정함).
    public sealed partial class StaffMember
    {
        public const float Max = 100f;
        public const float LimitMinutes = 60f;          // 최대치에서 1시간은 버틴다
        public const float StressQuitMinutes = 24 * 60f; // 불만 뒤 하루 안에 풀지 않으면 퇴사
        public const int DefaultWorkHours = 10;

        private readonly Block[] schedule = DefaultSchedule();

        public float Hunger { get; set; } = 20f;
        public float Fatigue { get; set; } = 10f;
        public float Stress { get; set; } = 10f;
        public float HungerOver { get; private set; }     // 최대치로 지낸 게임 분
        public float FatigueOver { get; private set; }
        public float StressMaxed { get; private set; }
        public bool Complained { get; set; }

        // 불러오기
        public void RestoreNeeds(float hunger, float fatigue, float stress, float hungerOver, float fatigueOver, float stressMaxed, bool complained)
        {
            Hunger = hunger;
            Fatigue = fatigue;
            Stress = stress;
            HungerOver = hungerOver;
            FatigueOver = fatigueOver;
            StressMaxed = stressMaxed;
            Complained = complained;
        }

        public static Block[] DefaultSchedule()
        {
            var s = new Block[24];
            for (int h = 0; h < 24; h++)
                s[h] = h >= 22 || h < 6 ? Block.Sleep : h == 6 || h == 12 || h == 18 ? Block.Meal : h >= 19 ? Block.Free : Block.Work;
            return s;
        }

        public Block BlockAt(int hour) => schedule[((hour % 24) + 24) % 24];
        public void SetBlock(int hour, Block b) => schedule[hour] = b;

        public void CycleBlock(int hour, bool forward)
        {
            int k = (int)schedule[hour];
            schedule[hour] = (Block)((k + (forward ? 1 : 3)) % 4);
        }

        public int WorkHours
        {
            get
            {
                int n = 0;
                foreach (var b in schedule) if (b == Block.Work) n++;
                return n;
            }
        }

        // 월급은 일과 시간에 비례하는 시급: 기본 일정(일과 10시간) 기준 일급
        public int DailyWage => Mathf.RoundToInt(Wage * WorkHours / (float)DefaultWorkHours);

        public bool HungerLimit => HungerOver >= LimitMinutes;
        public bool FatigueLimit => FatigueOver >= LimitMinutes;

        // 시간당 변화량
        public void TickNeeds(NeedMode mode, float minutes)
        {
            float h = minutes / 60f;
            float hun = mode == NeedMode.SleepBed || mode == NeedMode.SleepFloor ? 3f : 6f;
            float fat = mode switch
            {
                NeedMode.SleepBed => -14f,
                NeedMode.SleepFloor => -10f,
                NeedMode.Working => 6.5f,
                _ => 5f,
            };
            float str = mode switch
            {
                NeedMode.Working => 4f,
                NeedMode.RelaxFun => -20f,
                NeedMode.RelaxSeat => -10f,
                NeedMode.Wander => -6f,
                NeedMode.SleepBed or NeedMode.SleepFloor => -2f,
                NeedMode.Eating => -2f,
                _ => 1f,
            };
            Hunger = Mathf.Clamp(Hunger + hun * h, 0f, Max);
            Fatigue = Mathf.Clamp(Fatigue + fat * h, 0f, Max);
            Stress = Mathf.Clamp(Stress + str * h, 0f, Max);

            HungerOver = Hunger >= Max ? HungerOver + minutes : 0f;
            FatigueOver = Fatigue >= Max ? FatigueOver + minutes : 0f;
            if (Stress >= Max) StressMaxed += minutes;
            else if (Stress < 80f) { StressMaxed = 0f; Complained = false; }
        }

        // 욕구 효과 (UI 화면 모음 NEFF)
        public float NeedWorkFactor => (Fatigue >= 80f ? 0.85f : 1f) * (Stress >= 80f ? 0.9f : 1f);
        public float NeedMoveFactor => Hunger >= Max ? 0.8f : 1f;
    }
}
