namespace Yawha.UI
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Building;
    using Yawha.Customers;
    using Yawha.Production;
    using Yawha.Staff;

    // 왼쪽 아래 정보창 (UI 화면 모음 "상시 HUD · 스케치 배치").
    // 직원·손님·건물·벽을 고를 때만 뜨고(바닥은 선택 안 됨), 빈 곳을 누르면 숨는다.
    // 위 탭은 대상마다 다르다: 직원 = 숙련도·상태·인벤토리 / 제작대 = 개요·제작·작업 / 그 밖 = 정보.
    // 창 아래 126px는 이름 띠(이름, 작은 모습, 지금 하는 일). 건물·벽이면 창 오른쪽에 이동·복제·중지 버튼.
    public sealed class InfoPanelView : MonoBehaviour
    {
        private const float W = 420, H = 526, BodyH = 362;

        private static readonly Color Gold2 = new Color32(0xf2, 0xc1, 0x4e, 0xff);
        private static readonly Color Line = new Color32(0x5a, 0x3e, 0x25, 0xff);
        private static readonly Color Dim = new Color32(0xa8, 0x91, 0x6b, 0xff);
        private static readonly Color SelFill = new Color32(0x5a, 0x3a, 0x12, 0xff);
        private static readonly string[] NeedNames = { "배고픔", "피곤", "스트레스" };
        private static readonly Color[] NeedColors =
        {
            new Color32(0xe0, 0x90, 0x4a, 0xff), new Color32(0x7a, 0x8a, 0xd0, 0xff), new Color32(0xd0, 0x50, 0x3f, 0xff),
        };
        // 작업 12종 (기획서 2026-12-18). 재배·채광은 직원 데이터 단계에서 JobType에 들어간다.
        private static readonly string[] Skills = { "건설", "응대", "운반", "진열", "조제", "정제", "조리", "연구", "정리", "채집", "재배", "채광" };

        private enum Kind { None, Staff, Customer, Bench, Facility, Wall }

        private RectTransform tabRow, panel, body, foot, actions;
        private Kind kind;
        private Worker worker;
        private Customer customer;
        private PlacedFacility facility;
        private Station station;
        private string tab;
        private RecipeDef recipe;
        private readonly List<Action> refreshers = new();
        private float timer;
        private InputField renameField;

        public bool HasSelection => kind != Kind.None;
        public Worker SelectedWorker => worker;

        private void Start()
        {
            var root = HudCanvas.Find().Root;
            tabRow = UiKit.Rect("InfoTabs", root).TL(12, 498, W, 44);
            panel = UiKit.Panel("Info", root, UiKit.WoodLight, UiKit.Edge, 2f).rectTransform.TL(12, 542, W, H);
            body = UiKit.Rect("Body", panel).At(16, 14, W - 32, BodyH);
            foot = UiKit.Rect("Foot", panel).At(16, H - 138, W - 32, 126);
            actions = UiKit.Rect("Actions", root).TL(W + 20, 1080 - 12 - 3 * 50, 76, 3 * 50);
            Clear();
        }

        // ---- 선택 ----

        public void Select(Worker w)
        {
            if (w == null) { Clear(); return; }
            Set(Kind.Staff, "skill");
            worker = w;
            Rebuild();
        }

        public void Select(Customer c)
        {
            if (c == null) { Clear(); return; }
            Set(Kind.Customer, "info");
            customer = c;
            Rebuild();
        }

        public void Select(PlacedFacility f)
        {
            if (f == null) { Clear(); return; }
            var pm = ProductionManager.Instance;
            var st = pm != null ? pm.Get(f.Id) : null;
            bool bench = st != null && st.Role == FacilityRole.Workbench;
            Set(f.IsEdge ? Kind.Wall : bench ? Kind.Bench : Kind.Facility, bench ? "craft" : "info");
            facility = f;
            station = st;
            recipe = null;
            Rebuild();
        }

        // 예전 이름 (다른 코드 호환)
        public void Show(Worker w) => Select(w);
        public void Show(Customer c) => Select(c);
        public void Close() => Clear();

        public void Clear()
        {
            Set(Kind.None, null);
            if (panel == null) return;
            panel.gameObject.SetActive(false);
            tabRow.gameObject.SetActive(false);
            actions.gameObject.SetActive(false);
        }

        private void Set(Kind k, string firstTab)
        {
            bool same = k == kind && k != Kind.None;
            kind = k;
            worker = null;
            customer = null;
            facility = null;
            station = null;
            if (!same || tab == null) tab = firstTab;
        }

        public bool IsSelected(Worker w) => kind == Kind.Staff && worker == w;
        public bool IsSelected(PlacedFacility f) => facility != null && facility == f;

        // ---- 그리기 ----

        private (string key, string label)[] Tabs() => kind switch
        {
            Kind.Staff => new[] { ("skill", "숙련도"), ("stat", "상태"), ("inv", "인벤토리") },
            Kind.Bench => new[] { ("info", "개요"), ("craft", "제작"), ("work", "작업") },
            _ => new[] { ("info", "정보") },
        };

        private void Rebuild()
        {
            if (panel == null) return;
            refreshers.Clear();
            renameField = null;
            UiKit.Clear(tabRow);
            UiKit.Clear(body);
            UiKit.Clear(foot);
            UiKit.Clear(actions);
            panel.gameObject.SetActive(true);
            tabRow.gameObject.SetActive(true);

            var tabs = Tabs();
            bool found = false;
            foreach (var t in tabs) found |= t.key == tab;
            if (!found) tab = tabs[0].key;
            for (int i = 0; i < tabs.Length; i++)
            {
                var key = tabs[i].key;
                bool on = key == tab;
                var b = UiKit.TextButtonAt(key, tabRow, tabs[i].label, 17, on ? UiKit.WoodLight : UiKit.WoodDark, on ? Gold2 : UiKit.Muted,
                    () => { tab = key; Rebuild(); }, i * 140, 0, 136, on ? 46 : 44);
            }

            switch (kind)
            {
                case Kind.Staff: StaffBody(); StaffFoot(); break;
                case Kind.Customer: CustomerBody(); CustomerFoot(); break;
                case Kind.Bench: BenchBody(); FacilityFoot(); break;
                default: FacilityBody(); FacilityFoot(); break;
            }
            BuildActions();
            Refresh();
        }

        private void Update()
        {
            if (kind == Kind.None) return;
            if (!Alive()) { Clear(); return; }
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.2f;
            Refresh();
        }

        private bool Alive()
        {
            switch (kind)
            {
                case Kind.Staff: return worker != null;
                case Kind.Customer: return customer != null;
                default:
                    var fm = FindFacilities();
                    return facility != null && fm != null && fm.Exists(facility);
            }
        }

        private FacilityManager facilities;
        private FacilityManager FindFacilities() => facilities != null ? facilities : facilities = FindFirstObjectByType<FacilityManager>();

        private void Refresh()
        {
            foreach (var r in refreshers) r();
        }

        // ---- 작은 도우미 ----

        private Text Label(RectTransform parent, string text, int size, Color color, float x, float y, float w, float h,
                           TextAnchor align = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
        {
            var t = UiKit.Label("T", parent, text, size, color, align, style);
            t.supportRichText = true;
            t.rectTransform.At(x, y, w, h);
            return t;
        }

        private Image Bar(RectTransform parent, Color fill, float x, float y, float w, float h, out Image fillImg)
        {
            var b = UiKit.Bar("Bar", parent, UiKit.WoodDark, fill, out fillImg);
            b.rectTransform.At(x, y, w, h);
            return b;
        }

        private static string Head(string s) => $"<b><color=#e0b04a>{s}</color></b>";

        // ---- 직원 ----

        private void StaffBody()
        {
            var m = worker.Member;
            if (tab == "skill")
            {
                var sb = new StringBuilder(Head("특성") + "\n");
                foreach (var t in m.Traits)
                    sb.Append(t.Good ? "<color=#5fbf6a>＋</color> " : "<color=#e2604f>－</color> ").Append($"<b>{t.Name}</b> <size=12><color=#cdb78f>{t.Effect}</color></size>\n");
                Label(body, sb.ToString(), 15, UiKit.Parch, 0, 0, W - 32, 110);
                Label(body, Head("작업 숙련도") + " <size=12><color=#cdb78f>0~10</color></size>", 14, UiKit.Parch, 0, 114, 300, 22);
                for (int i = 0; i < Skills.Length; i++)
                {
                    float x = (i % 2) * 196, y = 140 + (i / 2) * 26;
                    int v = SampleSkill(m, i);
                    Label(body, Skills[i], 14, UiKit.Parch, x, y, 46, 22, TextAnchor.MiddleLeft);
                    for (int c = 0; c < 10; c++)
                        UiKit.Panel("C", body, c < v ? UiKit.Gold : UiKit.WoodDark, Line, 1f).rectTransform.At(x + 50 + c * 11, y + 5, 9, 12);
                    Label(body, v.ToString(), 14, Gold2, x + 162, y, 24, 22, TextAnchor.MiddleLeft, FontStyle.Bold);
                }
                Label(body, "숙련도는 예시 값이에요 · 직원 데이터 단계에서 실제 값으로 바꿔요", 11, Dim, 0, 300, W - 32, 20);
            }
            else if (tab == "stat")
            {
                Label(body, Head("욕구"), 14, UiKit.Parch, 0, 0, 200, 22);
                var vals = new Text[3];
                var fills = new Image[3];
                for (int i = 0; i < 3; i++)
                {
                    float y = 28 + i * 30;
                    Label(body, NeedNames[i], 15, UiKit.Parch, 0, y, 76, 22, TextAnchor.MiddleLeft);
                    Bar(body, NeedColors[i], 86, y + 4, 240, 14, out fills[i]);
                    vals[i] = Label(body, "", 15, UiKit.Light, 334, y, 50, 22, TextAnchor.MiddleRight, FontStyle.Bold);
                }
                var schedHead = Label(body, "", 14, UiKit.Parch, 0, 124, W - 32, 22);
                var cells = new Image[24];
                float cw = (W - 32) / 24f;
                for (int h = 0; h < 24; h++)
                    cells[h] = UiKit.Panel("H" + h, body, Color.gray).rectTransform.At(h * cw + 1, 152, cw - 2, 18).GetComponent<Image>();
                Label(body, "0시", 11, Dim, 0, 172, 40, 16);
                Label(body, "6", 11, Dim, cw * 6 - 4, 172, 20, 16);
                Label(body, "12", 11, Dim, cw * 12 - 6, 172, 20, 16);
                Label(body, "18", 11, Dim, cw * 18 - 6, 172, 20, 16);
                var note = Label(body, "", 14, UiKit.Muted, 0, 200, W - 32, 150);
                refreshers.Add(() =>
                {
                    var mm = worker.Member;
                    float[] nv = { mm.Hunger, mm.Fatigue, mm.Stress };
                    for (int i = 0; i < 3; i++)
                    {
                        UiKit.SetBar(fills[i], nv[i] / StaffMember.Max);
                        fills[i].color = nv[i] >= StaffMember.Max && i < 2 ? UiKit.Bad : NeedColors[i];
                        vals[i].text = Mathf.RoundToInt(nv[i]).ToString();
                    }
                    int hour = Core.TimeManager.Instance != null ? Core.TimeManager.Instance.Hour : 0;
                    schedHead.text = $"{Head("일정")} <size=12><color=#cdb78f>지금 {hour:00}시 · {Jobs.BlockName(mm.BlockAt(hour))}</color></size>";
                    for (int h = 0; h < 24; h++) cells[h].color = h == hour ? UiKit.Light : StaffPanelView.BlockColors[(int)mm.BlockAt(h)];
                    var sb = new StringBuilder();
                    if (mm.HungerLimit) sb.Append("<color=#ffb3a8>배고픔 한계를 넘었어요 · 먹으러 가요</color>\n");
                    else if (mm.Hunger >= StaffMember.Max) sb.Append($"<color=#ffb3a8>배고픔 한계 · {StaffMember.LimitMinutes - mm.HungerOver:0}분 더 버텨요</color>\n");
                    if (mm.FatigueLimit) sb.Append("<color=#ffb3a8>피곤 한계를 넘었어요 · 그 자리에서 잠들어요</color>\n");
                    else if (mm.Fatigue >= StaffMember.Max) sb.Append($"<color=#ffb3a8>피곤 한계 · {StaffMember.LimitMinutes - mm.FatigueOver:0}분 더 버텨요</color>\n");
                    if (mm.Complained) sb.Append("<color=#ffb3a8>스트레스로 불만 중 · 자유 시간을 늘려 주세요</color>\n");
                    sb.Append($"실내 {Jobs.PriorityText(mm.GetZonePriority(WorkZone.Indoor))} / 실외 {Jobs.PriorityText(mm.GetZonePriority(WorkZone.Outdoor))} · 일정과 우선순위는 [직원] 창에서 바꿔요");
                    note.text = sb.ToString();
                });
            }
            else
            {
                Slot(body, "도구", null, "비어 있음", 0, 70);
                var fig = UiKit.Rect("Figure", body).At(130, 20, 128, 300);
                Figure(fig, worker.Member.Color, 1f);
                var bagIcon = Slot(body, "가방", null, "", 278, 70);
                var bagName = Label(body, "", 13, UiKit.Light, 270, 200, 120, 40, TextAnchor.UpperCenter);
                Label(body, "도구 칸은 직원 데이터 단계에서 채워요 · 가방은 지금 들고 있는 물건", 11, Dim, 0, 320, W - 32, 20);
                var icon = bagIcon.transform.GetChild(0).GetComponent<Image>();
                var cnt = bagIcon.transform.GetChild(1).GetComponent<Text>();
                refreshers.Add(() =>
                {
                    var it = worker.CarryItem;
                    bool has = it != null && worker.CarryCount > 0;
                    icon.enabled = has;
                    if (has) icon.color = it.Color;
                    cnt.text = has ? worker.CarryCount.ToString() : "";
                    bagName.text = has ? it.DisplayName : "<color=#a8916b>비어 있음</color>";
                });
            }
        }

        // 숙련도 예시 값: 이름으로 고정된 무작위 + 직군 작업 +3 (직원 데이터 단계에서 실제 값으로 바뀜)
        private static int SampleSkill(StaffMember m, int i)
        {
            int h = 17;
            foreach (char c in m.Name) h = h * 31 + c;
            h = Mathf.Abs(h * 7 + i * 131);
            int v = h % 4;
            foreach (var t in m.Traits)
                if (t.Job is JobType j && (int)j == i) v += 4;
            return Mathf.Clamp(v, 0, 10);
        }

        private Image Slot(RectTransform parent, string label, ItemDef item, string name, float x, float y)
        {
            Label(parent, label, 13, UiKit.Gold, x, y - 22, 96, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            var box = UiKit.Panel(label, parent, UiKit.WoodDark, new Color32(0x8a, 0x6a, 0x42, 0xff), 2f);
            box.rectTransform.At(x, y, 96, 96);
            var ic = UiKit.Round("Icon", box.transform, item != null ? item.Color : Color.clear, UiKit.Ink, 2f);
            ic.rectTransform.At(22, 22, 52, 52);
            ic.enabled = item != null;
            var c = UiKit.Label("Count", box.transform, "", 15, UiKit.Light, TextAnchor.LowerRight, FontStyle.Bold);
            c.rectTransform.Fill(0, 0, 6, 2);
            if (!string.IsNullOrEmpty(name)) Label(parent, $"<color=#a8916b>{name}</color>", 13, UiKit.Light, x - 12, y + 102, 120, 22, TextAnchor.UpperCenter);
            return box;
        }

        // 아주 단순한 캐릭터 모습 (몸통 + 머리)
        private static void Figure(RectTransform r, Color color, float scale)
        {
            float w = r.sizeDelta.x, h = r.sizeDelta.y;
            var bodyImg = UiKit.Panel("Body", r, color, UiKit.Ink, 1.5f);
            bodyImg.rectTransform.At(w * 0.2f, h * 0.36f, w * 0.6f, h * 0.56f);
            var head = UiKit.Round("Head", r, new Color32(0xf0, 0xc9, 0xa0, 0xff), UiKit.Ink, 2f * scale);
            float hs = w * 0.42f;
            head.rectTransform.At((w - hs) / 2f, h * 0.36f - hs * 0.95f, hs, hs);
        }

        private void StaffFoot()
        {
            NameBar(worker.Member.Name, true);
            var left = UiKit.Rect("Left", foot).At(0, 42, 76, 84);
            var fig = UiKit.Rect("Fig", left).At(25, 0, 26, 46);
            Figure(fig, worker.Member.Color, 0.5f);
            var needs = new Image[3];
            for (int i = 0; i < 3; i++) Bar(left, NeedColors[i], 8, 52 + i * 9, 60, 6, out needs[i]);
            var blk = Label(foot, "", 15, UiKit.Parch, 88, 44, 120, 22);
            var mini = new Image[24];
            for (int h = 0; h < 24; h++) mini[h] = UiKit.Panel("M" + h, foot, Color.gray).rectTransform.At(388 - 24 * 7 + h * 7, 48, 6, 12).GetComponent<Image>();
            var status = Label(foot, "", 14, UiKit.Parch, 88, 70, 300, 50);
            refreshers.Add(() =>
            {
                var m = worker.Member;
                float[] nv = { m.Hunger, m.Fatigue, m.Stress };
                for (int i = 0; i < 3; i++) UiKit.SetBar(needs[i], nv[i] / StaffMember.Max);
                int hour = Core.TimeManager.Instance != null ? Core.TimeManager.Instance.Hour : 0;
                blk.text = $"<color=#cdb78f>⚙</color> {Jobs.BlockName(m.BlockAt(hour))}";
                for (int h = 0; h < 24; h++) mini[h].color = h == hour ? UiKit.Light : StaffPanelView.BlockColors[(int)m.BlockAt(h)];
                status.text = worker.Status;
            });
        }

        // ---- 손님 ----

        private void CustomerBody()
        {
            var text = Label(body, "", 14, UiKit.Parch, 0, 0, W - 32, BodyH - 24);
            Bar(body, new Color32(0x5f, 0xbf, 0x6a, 0xff), 60, BodyH - 16, W - 92, 8, out var patience);
            Label(body, "인내심", 13, UiKit.Muted, 0, BodyH - 22, 56, 20, TextAnchor.MiddleLeft);
            refreshers.Add(() =>
            {
                var c = customer;
                var r = c.Resident;
                var info = Resident.TypeInfo(r.Type);
                var sb = new StringBuilder();
                sb.Append($"<size=12><color=#cdb78f>갈대 마을 주민 · {info.hours}{(r.Satisfied ? " · 만족한 주민" : "")}</color></size>\n");
                sb.Append($"<size=13>{info.desc}</size>\n\n");
                sb.Append(Head("원하는 것")).Append('\n');
                if (c.Wanted != null) sb.Append($"{c.Wanted.DisplayName} 1병 · {c.Price}G · 만족 시 {Mathf.RoundToInt(c.Price * 1.2f)}G\n\n");
                sb.Append(Head("만족 조건 (3개 모두 채우면 만족)")).Append('\n');
                foreach (var cond in c.Conditions)
                {
                    var met = c.IsMet(cond);
                    string mark = met == true ? "<color=#5fbf6a>✓</color>" : met == false ? "<color=#e2604f>✗</color>" : "<color=#e0b04a>…</color>";
                    string extra = cond == Condition.Want && c.Wanted != null ? $": {c.Wanted.DisplayName} (필수)" : "";
                    sb.Append($"{mark} {Resident.ConditionText(cond)}{extra}\n");
                }
                sb.Append("<size=11><color=#a8916b>✓ 지금 충족 · ✗ 못 채움 · … 응대할 때 판정</color></size>");
                text.text = sb.ToString();
                UiKit.SetBar(patience, c.Patience01);
            });
        }

        private void CustomerFoot()
        {
            var r = customer.Resident;
            NameBar($"{r.Name} · {r.TypeName}", false);
            var fig = UiKit.Rect("Fig", foot).At(25, 44, 26, 46);
            Figure(fig, new Color32(0x9a, 0x4a, 0x6a, 0xff), 0.5f);
            var status = Label(foot, "", 14, UiKit.Parch, 88, 44, 300, 70);
            refreshers.Add(() =>
            {
                var c = customer;
                string s = c.StatusText;
                if (c.FrontMinutes >= 0f && c.State == CustomerState.Queued) s += $" · {c.FrontMinutes:0}분";
                status.text = $"{s}\n<size=12><color=#a8916b>방문 {c.Resident.Visits}번째</color></size>";
            });
        }

        // ---- 제작대 ----

        private void BenchBody()
        {
            var st = station;
            if (tab == "info")
            {
                Label(body, string.IsNullOrEmpty(st.Def.Description) ? st.Name : st.Def.Description, 15, UiKit.Parch, 0, 0, W - 32, 60);
                Label(body, Head("재료 칸"), 14, UiKit.Parch, 0, 70, 180, 22);
                Label(body, Head("완성품 칸"), 14, UiKit.Parch, 196, 70, 180, 22);
                var inBox = UiKit.Panel("In", body, UiKit.WoodDark, Line, 2f).rectTransform.At(0, 96, 186, 110);
                var outBox = UiKit.Panel("Out", body, UiKit.WoodDark, Line, 2f).rectTransform.At(196, 96, 192, 110);
                var inText = Label(inBox, "", 14, UiKit.Parch, 10, 8, 166, 96);
                var outText = Label(outBox, "", 14, UiKit.Parch, 10, 8, 172, 96);
                Label(body, "<b><color=#e2604f>요구 사항</color></b>", 14, UiKit.Parch, 0, 216, 200, 22);
                var reqBox = UiKit.Panel("Req", body, UiKit.WoodDark, new Color32(0x8a, 0x2f, 0x2a, 0xff), 2f).rectTransform.At(0, 242, W - 32, 110);
                var req = Label(reqBox, "", 14, UiKit.Parch, 10, 8, W - 52, 96);
                refreshers.Add(() =>
                {
                    var sb = new StringBuilder();
                    foreach (var kv in station.Input.Items) sb.Append($"{kv.Key.DisplayName} {kv.Value}\n");
                    inText.text = sb.Length > 0 ? sb.ToString() : "<color=#a8916b>비어 있음</color>";
                    sb.Clear();
                    foreach (var kv in station.Output.Items) sb.Append($"{kv.Key.DisplayName} {kv.Value}\n");
                    sb.Append($"<color=#cdb78f>{station.Output.Total} / {station.Def.OutputLimit}칸</color>");
                    outText.text = sb.ToString();
                    req.text = Requirements(station);
                });
            }
            else if (tab == "craft") CraftTab(st);
            else
            {
                var now = Label(body, "", 15, UiKit.Parch, 0, 0, W - 32, 44);
                Bar(body, UiKit.Teal, 0, 48, W - 32, 10, out var prog);
                Label(body, $"{Head("이 일을 할 수 있는 직원")} <size=12><color=#cdb78f>작업: {Jobs.Name(st.Def.WorkType)} · 실내</color></size>", 14, UiKit.Parch, 0, 72, W - 32, 22);
                var list = UiKit.Rect("List", body).At(0, 100, W - 32, BodyH - 100);
                var rows = new List<(Worker w, Text t)>();
                var sm = StaffManager.Instance;
                if (sm != null)
                    for (int i = 0; i < sm.Workers.Count && i < 7; i++)
                    {
                        var row = UiKit.Panel("Row", list, UiKit.WoodDark).rectTransform.At(0, i * 36, W - 32, 32);
                        var t = Label(row, "", 14, UiKit.Parch, 10, 0, W - 52, 32, TextAnchor.MiddleLeft);
                        rows.Add((sm.Workers[i], t));
                    }
                refreshers.Add(() =>
                {
                    now.text = station.Crafting != null
                        ? $"{station.WorkerName} · {station.Crafting.DisplayName} {Jobs.Name(station.Def.WorkType)} 중 <b>{station.Progress * 100f:0}%</b>"
                        : $"<color=#cdb78f>{Requirements(station).Split('\n')[0]}</color>";
                    UiKit.SetBar(prog, station.Crafting != null ? station.Progress : 0f);
                    var wt = station.Def.WorkType;
                    foreach (var (w, t) in rows)
                    {
                        if (w == null) { t.text = ""; continue; }
                        var m = w.Member;
                        bool does = m.Does(wt);
                        string st2 = station.WorkerName == m.Name && station.Crafting != null ? "<color=#4fd1b5>지금 작업 중</color>"
                            : does ? $"<color=#a8916b>{w.Status}</color>" : "<color=#a8916b>이 작업을 하지 않아요 (x)</color>";
                        t.text = $"<b>{m.Name}</b>  <color=#cdb78f>우선순위 {Jobs.PriorityText(m.GetPriority(wt))}</color>   {st2}";
                    }
                });
            }
        }

        private static string Requirements(Station st)
        {
            var sb = new StringBuilder();
            if (st.Paused) sb.Append("<color=#ffcf9a>중지됨 · 오른쪽 [중지]를 다시 누르면 이어서 만들어요</color>\n");
            var o = st.ActiveOrder;
            if (!st.Paused && o == null) sb.Append("주문이 없어요 · [제작] 탭에서 주문하세요\n");
            else if (o != null && !st.Input.Has(o.Recipe.Inputs)) sb.Append("재료를 기다리는 중 (운반)\n");
            if (st.Output.Free <= 0) sb.Append("<color=#ffcf9a>완성품 칸이 가득 차서 멈췄어요 · 운반을 기다려요</color>\n");
            var sm = StaffManager.Instance;
            bool anyone = false;
            if (sm != null) foreach (var w in sm.Workers) anyone |= w != null && w.Member.Does(st.Def.WorkType);
            if (!anyone) sb.Append($"<color=#ffcf9a>{Jobs.Name(st.Def.WorkType)}을(를) 하는 직원이 없어요 · [직원]에서 우선순위를 올리세요</color>\n");
            return sb.Length > 0 ? sb.ToString().TrimEnd() : "없음 · 바로 만들 수 있어요";
        }

        // 제작 탭 시안 A: 위 3칸 품목 격자 → 고른 품목 설명 → 재료 → 생산품 → +1 +5 연속 조건… → 주문
        private void CraftTab(Station st)
        {
            var list = st.Def.Recipes;
            if (recipe == null)
                foreach (var r in list)
                    if (r != null && r.Unlocked) { recipe = r; break; }
            int n = 0;
            const float cw = 124, ch = 58;
            foreach (var r in list)
            {
                if (r == null) continue;
                var rr = r;
                bool sel = r == recipe;
                var b = UiKit.Button("R", body, sel ? SelFill : UiKit.WoodDark, sel ? UiKit.Gold : Line, () => { recipe = rr; Rebuild(); });
                b.GetComponent<RectTransform>().At((n % 3) * (cw + 8), (n / 3) * (ch + 6), cw, ch);
                b.interactable = true;
                var ic = UiKit.Round("I", b.transform, r.Output != null ? r.Output.Color : Color.gray, UiKit.Ink, 1.5f);
                ic.rectTransform.At(cw / 2 - 12, 5, 24, 24);
                Label((RectTransform)b.transform, $"{(sel ? "<color=#f2c14e>" : "")}{r.DisplayName}{(sel ? "</color>" : "")}{(r.Unlocked ? "" : " <size=10><color=#a8916b>잠김</color></size>")}",
                    12, UiKit.Light, 2, 32, cw - 4, 22, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (!r.Unlocked) ((Image)b.targetGraphic).color = new Color(0.15f, 0.1f, 0.06f, 0.6f);
                n++;
            }
            float y = Mathf.Max(1, (n + 2) / 3) * (ch + 6) + 4;
            if (recipe == null)
            {
                Label(body, "만들 수 있는 품목이 없어요 · 연구로 열려요", 15, UiKit.Muted, 0, y, W - 32, 30);
                return;
            }
            var rec = recipe;
            Label(body, rec.DisplayName, 18, Gold2, 0, y, 200, 26, TextAnchor.MiddleLeft, FontStyle.Bold);
            Label(body, $"<size=12><color=#cdb78f>필요 숙련도 {Jobs.Name(st.Def.WorkType)} 1 (예시) · 1개에 약 {rec.Minutes:0}분</color></size>", 12, UiKit.Parch, 200, y + 4, 188, 22, TextAnchor.MiddleRight);
            y += 30;
            var flow = Label(body, "", 14, UiKit.Parch, 0, y, W - 32, 44);
            y += 50;
            if (!rec.Unlocked)
            {
                Label(body, "연구로 열려요", 15, UiKit.Muted, 0, y, W - 32, 30);
                return;
            }
            string[] labels = { "+1", "+5", "연속", "조건…" };
            var btns = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                btns[i] = UiKit.TextButtonAt(labels[i], body, labels[i], 15, UiKit.WoodDark, UiKit.Parch, () => Order(k), 18 + i * 90, y, 82, 34);
            }
            btns[3].interactable = false;
            y += 44;
            var orderBox = UiKit.Panel("Order", body, UiKit.WoodDark).rectTransform.At(0, y, W - 32, BodyH - y);
            var orders = Label(orderBox, "", 13, UiKit.Parch, 10, 4, W - 100, BodyH - y - 8);
            UiKit.TextButtonAt("Cancel", orderBox, "취소", 13, new Color32(0x5a, 0x1f, 0x1a, 0xff), UiKit.Parch, () => { st.SetOrder(rec, 0); Refresh(); }, W - 32 - 58, 6, 50, 26);
            refreshers.Add(() =>
            {
                var pm = ProductionManager.Instance;
                var sb = new StringBuilder("재료  ");
                for (int i = 0; i < rec.Inputs.Count; i++)
                {
                    var ia = rec.Inputs[i];
                    if (ia.item == null) continue;
                    if (i > 0) sb.Append(" + ");
                    sb.Append($"<b>{ia.item.DisplayName} {ia.count}</b> <size=12><color=#a8916b>(창고 {(pm != null ? pm.StorageCount(ia.item) : 0)})</color></size>");
                }
                sb.Append($"\n<color=#e0b04a>→</color> 생산품  <b>{rec.DisplayName} {rec.OutputCount}</b> <size=12><color=#a8916b>(창고 {(pm != null && rec.Output != null ? pm.StorageCount(rec.Output) : 0)})</color></size>");
                flow.text = sb.ToString();
                var o = st.OrderFor(rec);
                UiKit.SetButton(btns[2], o != null && o.IsInfinite, UiKit.WoodDark, UiKit.Gold, UiKit.Parch, UiKit.Ink);
                sb.Clear();
                sb.Append("<b><color=#e0b04a>주문</color></b>  ");
                if (st.Orders.Count == 0) sb.Append("<color=#a8916b>없음</color>");
                foreach (var od in st.Orders)
                    sb.Append($"{od.Recipe.DisplayName} · {(od.IsInfinite ? "연속" : od.Remaining + "개 남음")}   ");
                if (st.Paused) sb.Append("\n<color=#ffcf9a>중지됨</color>");
                orders.text = sb.ToString();
            });
        }

        private void Order(int k)
        {
            var st = station;
            var rec = recipe;
            if (st == null || rec == null) return;
            var o = st.OrderFor(rec);
            int cur = o == null || o.IsInfinite ? 0 : o.Remaining;
            if (k == 0) st.SetOrder(rec, cur + 1);
            else if (k == 1) st.SetOrder(rec, cur + 5);
            else if (k == 2) st.SetOrder(rec, o != null && o.IsInfinite ? 0 : ProductionOrder.Infinite);
            Refresh();
        }

        // ---- 그 밖의 가구·벽 ----

        private void FacilityBody()
        {
            var f = facility;
            var d = f.Def;
            var text = Label(body, "", 15, UiKit.Parch, 0, 0, W - 32, BodyH);
            refreshers.Add(() =>
            {
                var sb = new StringBuilder();
                if (!string.IsNullOrEmpty(d.Description)) sb.Append(d.Description).Append("\n\n");
                var size = Footprint.RotatedSize(d.Size, f.Rot);
                sb.Append($"<color=#cdb78f>크기</color>  {(f.IsEdge ? "칸 테두리" : $"{size.x}×{size.y}칸")}\n");
                sb.Append($"<color=#cdb78f>상태</color>  {StateText(f)}\n");
                if (f.Fixed) sb.Append("<color=#cdb78f>철거</color>  가게 외벽은 철거할 수 없어요\n");
                else sb.Append($"<color=#cdb78f>철거 시 환불</color>  {(f.Free ? 0 : d.Cost)}G\n");
                var st = station ?? (ProductionManager.Instance != null ? ProductionManager.Instance.Get(f.Id) : null);
                if (st != null)
                {
                    switch (st.Role)
                    {
                        case FacilityRole.Storage:
                            sb.Append($"\n{Head("보관 중")}  <size=12><color=#cdb78f>{st.Stock.Total} / {d.Capacity}칸</color></size>\n");
                            foreach (var kv in st.Stock.Items) sb.Append($"{kv.Key.DisplayName} {kv.Value}   ");
                            break;
                        case FacilityRole.Display:
                            sb.Append($"\n{Head("진열 중")}  {st.Stock.Total} / {d.Capacity}병");
                            break;
                        case FacilityRole.Counter:
                            sb.Append($"\n{Head("줄 선 손님")}  {st.Queue.Count}명");
                            break;
                        case FacilityRole.Research:
                            sb.Append($"\n연구는 왼쪽 위 [연구]에서 골라요");
                            break;
                        case FacilityRole.Bed:
                        case FacilityRole.Table:
                        case FacilityRole.Chair:
                        case FacilityRole.Fun:
                            sb.Append($"\n{Head("사용 중")}  {st.Users.Count} / {d.Capacity}명");
                            break;
                    }
                }
                text.text = sb.ToString();
            });
        }

        private string StateText(PlacedFacility f)
        {
            if (f.IsBuilt) return "완공";
            var fm = FindFacilities();
            float total = Mathf.Max(1f, f.Def.BuildMinutes);
            float p = fm != null ? fm.ProgressMinutes(f) : f.BuildProgress;
            return f.State == FacilityState.Planned && p <= 0f ? "건설 예정 · 직원을 기다려요" : $"짓는 중 {Mathf.Clamp01(p / total) * 100f:0}%";
        }

        private void FacilityFoot()
        {
            var f = facility;
            NameBar(f.Def.DisplayName, false);
            var box = UiKit.Panel("Box", foot, FacilityColor(f.Def), UiKit.Ink, 1.5f).rectTransform.At(8, 50, 60, 44);
            var t = Label(foot, "", 14, UiKit.Parch, 88, 44, 300, 76);
            refreshers.Add(() =>
            {
                var sb = new StringBuilder();
                sb.Append(f.IsEdge ? (f.Def.EdgeKind == EdgeKind.Door ? "문 · 칸 테두리" : "벽 · 칸 테두리") : CategoryName(f.Def));
                sb.Append($"\n<size=13><color=#a8916b>{StateText(f)}</color></size>");
                if (station != null && station.Crafting != null)
                    sb.Append($"\n<size=13>{station.Crafting.DisplayName} · {station.WorkerName} {station.Progress * 100f:0}%</size>");
                else if (station != null)
                    sb.Append($"\n<size=13><color=#a8916b>완성품 {station.Output.Total} / {station.Def.OutputLimit}</color></size>");
                t.text = sb.ToString();
            });
        }

        public static string CategoryName(FacilityDef d) => BuildHudView.CategoryOf(d) switch
        {
            BuildCategory.Basic => "기본 가구",
            BuildCategory.Potion => "포션 제작대",
            BuildCategory.Food => "음식",
            BuildCategory.Sell => "판매 가구",
            BuildCategory.Rest => "휴식 가구",
            BuildCategory.Research => "연구 가구",
            _ => "장식 가구",
        };

        public static Color FacilityColor(FacilityDef d) => BuildHudView.CategoryColor(BuildHudView.CategoryOf(d));

        // 이름 띠: 이름 + ◎(카메라 이동/따라가기) + ✎(직원 이름 바꾸기) + ✕
        private void NameBar(string name, bool staff)
        {
            UiKit.Panel("Line", foot, UiKit.Edge).rectTransform.At(0, 0, W - 32, 2);
            var bar = UiKit.Panel("NameBar", foot, UiKit.Gold).rectTransform.At(0, 8, W - 32, 30);
            var label = Label(bar, name, 17, UiKit.Ink, 10, 0, 240, 30, TextAnchor.MiddleLeft, FontStyle.Bold);
            float x = W - 32 - 34;
            UiKit.TextButtonAt("X", bar, "✕", 15, UiKit.Wood, new Color32(0xff, 0x6a, 0x5a, 0xff), Clear, x, 2, 30, 26);
            x -= 34;
            if (staff)
            {
                UiKit.TextButtonAt("Rename", bar, "✎", 15, UiKit.Wood, UiKit.Parch, () => StartRename(bar, label), x, 2, 30, 26);
                x -= 34;
            }
            var focus = UiKit.TextButtonAt("Focus", bar, "◎", 15, UiKit.Wood, UiKit.Parch, Focus, x, 2, 30, 26);
            if (staff)
            {
                var ft = focus.GetComponentInChildren<Text>();
                refreshers.Add(() =>
                {
                    var cc = FindFirstObjectByType<Yawha.Camera.CameraController>();
                    ft.color = cc != null && worker != null && cc.IsFollowing(worker.transform) ? UiKit.Gold : UiKit.Parch;
                });
            }
        }

        private void Focus()
        {
            var cc = FindFirstObjectByType<Yawha.Camera.CameraController>();
            if (cc == null) return;
            if (kind == Kind.Staff && worker != null)
            {
                if (cc.IsFollowing(worker.transform)) cc.Follow(null);
                else cc.Follow(worker.transform);
            }
            else if (kind == Kind.Customer && customer != null) cc.FocusOn(customer.transform.position);
            else if (facility != null && facility.View != null) cc.FocusOn(facility.View.transform.position);
        }

        private void StartRename(RectTransform bar, Text label)
        {
            if (renameField != null || worker == null) return;
            var box = UiKit.Panel("Rename", bar, UiKit.Parch, UiKit.Ink, 1f).rectTransform.At(6, 2, 240, 26);
            var t = UiKit.Label("Text", box, "", 16, UiKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.raycastTarget = true;
            t.supportRichText = false;
            t.rectTransform.Fill(6, 0, 6, 0);
            renameField = box.gameObject.AddComponent<InputField>();
            renameField.textComponent = t;
            renameField.characterLimit = 12;
            renameField.text = worker.Member.Name;
            label.enabled = false;
            var w = worker;
            renameField.onEndEdit.AddListener(v =>
            {
                if (w != null) w.Member.Rename(v);
                Rebuild();
            });
            renameField.ActivateInputField();
        }

        // ---- 건물·벽 옆 세로 버튼: 이동 · 복제 · 중지 ----

        private void BuildActions()
        {
            bool show = kind == Kind.Bench || kind == Kind.Facility || kind == Kind.Wall;
            actions.gameObject.SetActive(show);
            if (!show) return;
            var f = facility;
            float y = 100;
            var move = UiKit.TextButtonAt("Move", actions, "이동", 15, UiKit.WoodDark, UiKit.Parch, null, 0, y, 76, 44);
            move.interactable = false;  // 옮기기는 건설 단계에서 (지금은 철거 후 다시 놓기)
            y -= 50;
            UiKit.TextButtonAt("Copy", actions, "복제", 15, UiKit.WoodDark, UiKit.Parch, () =>
            {
                var b = FindFirstObjectByType<BuildController>();
                if (b == null) return;
                var def = f.Def;
                Clear();
                b.SetActive(true);
                b.Select(def);
            }, 0, y, 76, 44);
            y -= 50;
            if (kind == Kind.Bench)
            {
                var stop = UiKit.TextButtonAt("Stop", actions, "중지", 15, UiKit.WoodDark, UiKit.Parch, () => { station.Paused = !station.Paused; Refresh(); }, 0, y, 76, 44);
                refreshers.Add(() =>
                {
                    if (station == null) return;
                    UiKit.SetButton(stop, station.Paused, UiKit.WoodDark, new Color32(0x8a, 0x2a, 0x20, 0xff), UiKit.Parch, UiKit.Light);
                    stop.GetComponentInChildren<Text>().text = station.Paused ? "재개" : "중지";
                });
            }
        }
    }
}
