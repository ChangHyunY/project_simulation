namespace Yawha.Save
{
    using System.Collections.Generic;

    // 세이브 파일 한 개 (Newtonsoft JSON). 정의 데이터는 문자열 id로만 가리킨다 (기술 구성서 세이브).
    // 저장하지 않는 것: 손님, 직원이 하던 일·들고 있던 물건, 작업 예약, 만들던 중인 진행도.
    public sealed class SaveFile
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public SaveMeta meta = new();

        public long minutes;            // 06:00부터 지난 게임 분
        public int speed = 1;
        public int gold;
        public bool herbField;
        public bool subsidyUsed;
        public int negativeDays;

        public List<FacilitySave> facilities = new();
        public List<StaffSave> staff = new();
        public List<StaffSave> applicants = new();      // 이번 주 지원자 (위치 없음). 새로고침 방지로 저장한다.
        public CustomerSave customers = new();
        public ResearchSave research = new();
    }

    // 저장 창에 보여 줄 요약
    public sealed class SaveMeta
    {
        public int day;
        public int hour;
        public int minute;
        public int gold;
        public int staff;
        public int satisfied;
        public int residents;
        public string savedAt;          // 실제 저장 시각 (ISO 8601, 현지 시간)
    }

    public sealed class FacilitySave
    {
        public string def;
        public bool edge;
        public int x, z, rot;           // 칸 가구: 발자국 왼쪽 아래 칸, 회전
        public int axis;                // 벽·문: 0 V, 1 H (x, z는 엣지 번호)
        public bool built;
        public bool free;
        public float progress;          // 건설 진행 (게임 분)

        public List<ItemSave> stock = new();
        public List<ItemSave> input = new();
        public List<ItemSave> output = new();
        public List<OrderSave> orders = new();
    }

    public sealed class ItemSave
    {
        public string item;
        public int count;
    }

    public sealed class OrderSave
    {
        public string recipe;
        public int remaining;           // -1 무한
    }

    public sealed class StaffSave
    {
        public string name;
        public List<string> traits = new();
        public string color;            // RRGGBB
        public float x, z;
        public int[] jobs;              // JobType 순서
        public int[] zones;             // 실내, 실외
        public int[] schedule;          // 24칸 Block
        public float hunger, fatigue, stress, hungerOver, fatigueOver;
        public int[] skills;            // JobType 순서, 0~10
        public float[] skillXp;         // 다음 단계까지 쌓인 게임 분
        public string tool;             // 도구 칸 아이템 id (없으면 null)
    }

    public sealed class CustomerSave
    {
        public int sales;
        public int revenue;
        public bool nightOpen;
        public List<ResidentSave> residents = new();    // roster 순서
    }

    public sealed class ResidentSave
    {
        public string name;
        public bool satisfied;
        public bool found;
        public int visits;
    }

    public sealed class ResearchSave
    {
        public List<string> done = new();
        public List<string> paid = new();
        public Dictionary<string, float> progress = new();
        public string current;
    }
}
