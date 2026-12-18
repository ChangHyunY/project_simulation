namespace Yawha.Staff
{
    using System.Collections.Generic;
    using UnityEngine;

    // 새 직원(시작 직원, 지원자) 뽑기. 규칙은 기획서 고용과 특성, UI 화면 모음 "시작 직원 3명 만들기" (stRoll).
    // 직업 1개 + 50% 확률로 다른 좋은 특성 1개 (좋은 특성 1~2개), 65% 확률로 나쁜 특성 1개 (0~1개),
    // 숙련도 포인트 5~10점을 작업 12종에 나눔 (직업 작업에 조금 더). 수치는 밸런싱 전 예시.
    public static class StaffFactory
    {
        public const int SkillPointsMin = 5;
        public const int SkillPointsMax = 10;

        private static readonly string[] namePool =
        {
            "엘린", "브람", "노아", "세라", "모라", "한나", "테오", "릴리", "벤", "아다", "오스카", "미라",
            "펠릭스", "니나", "토비", "유나", "레오", "소피", "막스", "로자", "루크", "이든", "카야", "토마",
        };

        private static readonly Color[] colors =
        {
            new Color32(0x4a, 0x3a, 0x8a, 0xff), new Color32(0x3a, 0x6a, 0x5a, 0xff), new Color32(0x5a, 0x7a, 0x3a, 0xff),
            new Color32(0xa0, 0x5a, 0x4a, 0xff), new Color32(0x8a, 0x5a, 0x3a, 0xff), new Color32(0x6a, 0x4a, 0x3a, 0xff),
            new Color32(0x3a, 0x4a, 0x7a, 0xff), new Color32(0x6a, 0x5a, 0x2a, 0xff),
        };

        private static T Pick<T>(IReadOnlyList<T> list) => list[Random.Range(0, list.Count)];

        // name이 null이면 usedNames와 겹치지 않는 이름을 고른다.
        public static StaffMember Roll(string name, ICollection<string> usedNames)
        {
            var traits = new List<Trait> { Pick(Trait.JobList) };
            if (Random.value < 0.5f) traits.Add(Pick(Trait.PerkList));
            if (Random.value < 0.65f) traits.Add(Pick(Trait.BadList));
            var m = new StaffMember(name ?? PickName(usedNames), traits, Pick(colors));
            m.RollSkills(Random.Range(SkillPointsMin, SkillPointsMax + 1));
            return m;
        }

        public static string PickName(ICollection<string> used)
        {
            var free = new List<string>();
            foreach (var n in namePool) if (used == null || !used.Contains(n)) free.Add(n);
            return free.Count > 0 ? Pick(free) : $"직원{(used != null ? used.Count : 0) + 1}";
        }
    }
}
