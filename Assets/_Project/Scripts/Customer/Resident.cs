namespace Yawha.Customers
{
    using System.Collections.Generic;

    public enum ResidentType { Farmer, Traveler, Guard }

    // 만족 조건 (UI 화면 모음 CONDT). 원하는 물약은 항상 들어간다.
    public enum Condition { Want, Fast, Stock, Zone, Clean }

    // 마을의 이름 있는 고정 주민. 가게에 오면 Customer가 된다.
    public sealed class Resident
    {
        public Resident(string name, ResidentType type)
        {
            Name = name;
            Type = type;
        }

        public string Name { get; }
        public ResidentType Type { get; }
        public bool Satisfied { get; set; }     // 한 번이라도 세 조건을 모두 채움
        public bool Found { get; set; }         // 가게에 온 적 있음
        public int Visits { get; set; }
        public bool InShop { get; set; }

        public string TypeName => TypeInfo(Type).name;

        public static (string name, string hours, string desc, int from, int to, Condition a, Condition b) TypeInfo(ResidentType t)
        {
            switch (t)
            {
                case ResidentType.Farmer:
                    return ("농부", "낮 손님 · 06:00–20:00", "밭일하다 다친 상처를 치료하러 와요. 기다리는 걸 싫어해요.", 6, 20, Condition.Fast, Condition.Stock);
                case ResidentType.Guard:
                    return ("경비병", "밤 손님 · 20:00–06:00", "밤 순찰 전에 들러요. 밤 영업을 하면 만날 수 있어요.", 20, 6, Condition.Zone, Condition.Fast);
                default:
                    return ("여행자", "낮밤 손님 · 언제든", "마을을 지나가다 들러요. 깔끔하게 꾸민 가게를 좋아해요.", 0, 24, Condition.Zone, Condition.Clean);
            }
        }

        public static string ConditionText(Condition c)
        {
            switch (c)
            {
                case Condition.Want: return "원하는 물약";
                case Condition.Fast: return "빠른 응대: 가판대 앞에서 20초 안에";
                case Condition.Stock: return "넉넉한 진열: 거치대에 3병 이상";
                case Condition.Zone: return "매장 구역: 가판대가 매장 구역 안에";
                default: return "깨끗한 가게: 바닥 먼지 3개 미만";
            }
        }

        // 첫 마을 갈대 마을 주민 30명 (이름과 부류 비율은 예시)
        private static readonly string[] names =
        {
            "한스", "마르타", "오토", "리나", "게르트", "일자", "볼프", "안나", "칼", "미아", "요한", "베라",
            "프리츠", "그레타", "루돌프", "엘자", "디터", "힐다", "에른스트", "로테", "쿠르트", "잉게", "파울", "클라라",
            "헤르만", "도라", "빌리", "에마", "알브레히트", "카타",
        };

        public static List<Resident> CreateRoster()
        {
            var list = new List<Resident>();
            for (int i = 0; i < names.Length; i++)
            {
                var t = i % 3 == 2 ? ResidentType.Guard : i % 3 == 1 ? ResidentType.Traveler : ResidentType.Farmer;
                list.Add(new Resident(names[i], t));
            }
            return list;
        }
    }
}
