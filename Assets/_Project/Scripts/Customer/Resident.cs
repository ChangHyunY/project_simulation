namespace Yawha.Customers
{
    using System.Collections.Generic;

    public enum ResidentType { Farmer, Traveler, Guard }

    // 만족 조건 (UI 화면 모음 CONDT). 원하는 물약은 항상 들어간다.
    public enum Condition { Want, Fast, Stock, Zone, Clean }

    // 마을의 이름 있는 고정 주민. 가게에 오면 Customer가 된다.
    public sealed class Resident
    {
        public Resident(string name, ResidentType type, string desc = null, Condition goalA = Condition.Fast, Condition goalB = Condition.Stock)
        {
            Name = name;
            Type = type;
            Desc = desc ?? TypeInfo(type).desc;
            Goals = new[] { Condition.Want, goalA, goalB };
        }

        public string Name { get; }
        public ResidentType Type { get; }
        public bool Satisfied { get; set; }     // 한 번이라도 세 조건을 모두 채움
        public bool Found { get; set; }         // 가게에 온 적 있음
        public int Visits { get; set; }
        public bool InShop { get; set; }
        public string Desc { get; }

        // 주민별 만족 목표 3개: 원하는 물약(필수) + 주민마다 다른 조건 2개 (UI 화면 모음 "마을 주민")
        public IReadOnlyList<Condition> Goals { get; }

        // 지난 방문 결과: 조건마다 채웠는지. 방문 전이면 비어 있다. 저장하지 않는다.
        public Dictionary<Condition, bool> LastResult { get; } = new();
        public string LastMiss { get; set; }   // 지난 방문에서 빠진 것 한 줄 (없으면 null)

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

        // 첫 마을 갈대 마을 주민 7명 (UI 화면 모음 "마을 주민"). 이름·설명·목표는 예시.
        // 화면 모음의 수녀·대장장이는 원하는 물약(해독 물약 등)이 아직 없어서 농부·여행자로 둔다.
        public static List<Resident> CreateRoster() => new()
        {
            new Resident("한스", ResidentType.Farmer, "밭일하다 다친 상처를 치료하러 와요.", Condition.Fast, Condition.Stock),
            new Resident("마르타", ResidentType.Traveler, "약초 장터를 돌며 쓸 만한 약을 사 모아요.", Condition.Clean, Condition.Stock),
            new Resident("오토", ResidentType.Traveler, "마을을 지나가다 들러요. 꾸민 가게를 좋아해요.", Condition.Zone, Condition.Clean),
            new Resident("리나", ResidentType.Farmer, "아이가 자주 아파서 들러요.", Condition.Fast, Condition.Zone),
            new Resident("게르트", ResidentType.Guard, "밤 순찰 전에 들러요. 밤에 깨어 있는 직원이 있어야 만날 수 있어요.", Condition.Zone, Condition.Fast),
            new Resident("일자", ResidentType.Farmer, "넉넉히 사 두는 걸 좋아해요.", Condition.Stock, Condition.Clean),
            new Resident("볼프", ResidentType.Traveler, "급한 길이라 오래 기다리지 못해요.", Condition.Fast, Condition.Clean),
        };

        // 조건 짧은 이름 (마을 주민 창)
        public static string ConditionName(Condition c) => c switch
        {
            Condition.Want => "원하는 물약",
            Condition.Fast => "빠른 응대",
            Condition.Stock => "넉넉한 진열",
            Condition.Zone => "매장 구역",
            _ => "깨끗한 가게",
        };

        // 조건 설명 (ConditionText의 콜론 뒤)
        public static string ConditionHint(Condition c)
        {
            var t = ConditionText(c);
            int i = t.IndexOf(": ");
            return i >= 0 ? t.Substring(i + 2) : "(필수)";
        }
    }
}
