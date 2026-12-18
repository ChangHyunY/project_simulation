namespace Yawha.Research
{
    using System.Collections.Generic;

    // 연구 트리 노드 하나. 표는 UI 화면 모음 "연구 (트리)"와 같다. 수치는 예시.
    // 연구량 = 직원이 100% 속도로 일한 게임 분. 반나절 240 · 1일 480 · 1일 12시간 720 · 2일 960 · 3일 1440.
    public sealed class ResearchNode
    {
        public ResearchNode(string id, int branch, int col, int lane, string name, string effect,
                            int work, int cost, string desc, bool implemented, params string[] pre)
        {
            Id = id; Branch = branch; Col = col; Lane = lane; Name = name; Effect = effect;
            Work = work; Cost = cost; Desc = desc; Implemented = implemented; Pre = pre;
        }

        public string Id { get; }
        public int Branch { get; }      // 0 조제 · 1 약초 · 2 시설 · 3 경영
        public int Col { get; }         // 0~5, 두 칸씩 1·2·3단계
        public int Lane { get; }        // 갈래 안 줄
        public string Name { get; }
        public string Effect { get; }
        public int Work { get; }
        public int Cost { get; }
        public string Desc { get; }
        public bool Implemented { get; }   // false면 프로토타입에서 효과가 아직 없다
        public IReadOnlyList<string> Pre { get; }
        public int Tier => Col / 2;     // 0 = 1단계

        public static readonly string[] Branches = { "조제", "약초", "시설", "경영" };
        public static readonly int[] Lanes = { 2, 2, 2, 1 };
        public static readonly string[] Tiers = { "1단계", "2단계", "3단계" };
        public static readonly string[] TierNotes = { "기본 연구", "갈대 마을 정복으로 해금", "다음 마을 정복 시 해금" };

        public static readonly List<ResearchNode> All = new()
        {
            new("c1", 0, 0, 0, "기초 조제", "회복 물약 청사진", 0, 0, "가게를 처음 열 때 배운 기본 조제법이에요.", true),
            new("c2", 0, 1, 0, "정밀 계량", "물약 품질 +5%", 480, 150, "재료를 정확히 재서 품질이 조금 올라가요.", false, "c1"),
            new("c3", 0, 2, 0, "활력 물약 II", "활력 물약 품질 단계 +1", 960, 400, "활력 물약의 상위 청사진을 얻어요.", false, "c2"),
            new("c4", 0, 3, 1, "대량 조제", "조제 시간 −15%", 960, 450, "가마솥 하나로 여러 병을 한 번에 끓여요.", true, "c3"),
            new("c5", 0, 4, 0, "고급 조제대", "물약 품질 단계 +1", 1440, 900, "다음 장비 단계의 조제대를 지을 수 있어요.", false, "c3"),
            new("c6", 0, 5, 1, "투명 물약", "새 물약 청사진", 1440, 1000, "새로운 손님이 찾는 물약이에요. 숲에서 나는 재료가 필요해요.", false, "c4", "h4"),
            new("h1", 1, 0, 0, "약초 손질법", "정제 속도 +10%", 480, 120, "직원이 약초를 더 빨리 정제해요.", true),
            new("dew", 1, 0, 1, "새 약초: 이슬풀", "약초밭에 이슬풀 밭 추가", 240, 0, "약초밭에 이슬풀 밭이 생겨 채집할 수 있는 약초가 한 종 늘어요. 처음 해 보는 연구예요.", false),
            new("h2", 1, 1, 0, "큰 바구니", "약초꾼 바구니 +2", 480, 100, "약초꾼이 한 번에 더 많이 담아요.", true, "h1"),
            new("h3", 1, 2, 1, "비옥한 흙", "밭 약초 재생 +15%", 720, 300, "밭에서 수확하는 약초가 더 빨리 다시 자라요.", false, "dew"),
            new("h4", 1, 3, 1, "숲 박사 교본", "나무 근처 획득 확률 +10%", 960, 350, "약초꾼이 나무 밑에서 약초를 더 잘 찾아요.", false, "h3"),
            new("h5", 1, 4, 0, "지하 재배실", "지하 1층 재배 효율 +", 1440, 800, "지하 재배 시설의 수확량이 늘어요.", false, "h3"),
            new("f1", 2, 0, 0, "튼튼한 진열대", "진열 칸 +4", 480, 200, "포션 거치대 한 개에 물약을 더 올려요.", true),
            new("f2", 2, 2, 0, "고급 진열대", "진열 칸 +8 · 먼지 덜 쌓임", 960, 450, "새 진열대를 지을 수 있어요.", false, "f1"),
            new("f3", 2, 2, 1, "대기 의자", "손님 인내심 +20%", 480, 150, "줄 선 손님이 앉아서 기다려요.", true, "f1"),
            new("f4", 2, 3, 0, "증류기", "정제 품질 +1", 960, 500, "정제대 옆에 증류기를 지을 수 있어요. 정밀 계량 지식이 필요해요.", false, "f2", "c2"),
            new("f5", 2, 4, 0, "2층 증축 설계", "2층 건설 비용 −20%", 1440, 1200, "건물을 위로 넓힐 준비를 해요.", false, "f2"),
            new("m1", 3, 0, 0, "홍보 전단", "손님 방문 +10%", 480, 150, "마을 게시판에 가게를 알려요.", true),
            new("m2", 3, 2, 0, "친절 교육", "응대 만족도 보너스 +", 720, 250, "응대하는 직원이 손님을 더 기분 좋게 맞아요.", false, "m1"),
            new("m3", 3, 3, 0, "야간 경비 계약", "밤 범죄 확률 −30%", 480, 300, "밤 영업 때 도둑이 덜 들어요.", false, "m2"),
            new("m4", 3, 4, 0, "단골 장부", "만족한 주민 재방문 +", 960, 700, "만족했던 손님이 더 자주 와요.", false, "m3"),
            new("m5", 3, 5, 0, "마을 교역로", "정복 마을 수익 +15%", 1440, 1100, "정복한 마을과의 거래가 늘어요.", false, "m4", "f5"),
        };

        private static Dictionary<string, ResearchNode> byId;
        public static ResearchNode Get(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, ResearchNode>();
                foreach (var n in All) byId[n.Id] = n;
            }
            return id != null && byId.TryGetValue(id, out var x) ? x : null;
        }
    }
}
