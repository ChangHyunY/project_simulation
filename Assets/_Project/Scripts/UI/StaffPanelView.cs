namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Staff;

    // 좌상단 [직원] 창: 우선순위 / 일정 / 고용 탭 (UI 화면 모음 "직원 · 우선순위 / 고용")
    // 일정 탭은 욕구 단계에서 연다.
    public sealed class StaffPanelView : MonoBehaviour, IHudWindow
    {
        private enum Tab { Priority, Schedule, Hire }

        private static readonly Color Cell = new Color32(0xf3, 0xe6, 0xc8, 0xff);
        private static readonly Color ZoneCell = new Color32(0xe9, 0xd9, 0xb4, 0xff);

        private GameObject back;
        private RectTransform body;
        private Text footer;
        private readonly Dictionary<Tab, Button> tabs = new();
        private Tab tab = Tab.Priority;
        private readonly List<(Worker w, Text status)> statusTexts = new();
        private float timer;

        public bool IsOpen => back != null && back.activeSelf;

        private void Start()
        {
            var root = HudCanvas.Find().Root;
            var bg = UiKit.Panel("StaffBack", root, new Color(0.08f, 0.05f, 0.03f, 0.55f));
            bg.rectTransform.Fill();
            UiKit.Button("Close", bg.transform, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), () => Show(false))
                .GetComponent<RectTransform>().Fill();
            back = bg.gameObject;

            var panel = UiKit.Panel("Staff", back.transform, UiKit.Wood, UiKit.Edge, 3f).rectTransform
                .Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1080, 640));

            var head = UiKit.Rect("Head", panel).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1080, 56));
            UiKit.Label("Title", head, "직원", 26, UiKit.Light, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.Fill(20, 0, 0, 0);
            float x = 140;
            foreach (var (t, label) in new[] { (Tab.Priority, "우선순위"), (Tab.Schedule, "일정"), (Tab.Hire, "고용") })
            {
                var b = UiKit.TextButton(label, head, label, 17, UiKit.WoodDark, UiKit.Parch, () => SetTab(t));
                b.GetComponent<RectTransform>().Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(110, 38));
                tabs[t] = b;
                x += 118;
            }
            var close = UiKit.TextButton("X", head, "✕", 20, UiKit.WoodDark, UiKit.Parch, () => Show(false));
            close.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(40, 38));

            body = UiKit.Rect("Body", panel);
            body.Fill(14, 60, 14, 52);

            footer = UiKit.Label("Footer", panel, "", 14, UiKit.Muted);
            footer.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 8), new Vector2(1040, 40));

            var sm = StaffManager.Instance;
            if (sm != null) sm.Changed += () => { if (IsOpen) Rebuild(); };
            HudWindows.Register(this);
            Show(false);
        }

        private void OnDestroy() => HudWindows.Unregister(this);

        public void Toggle() => HudWindows.Toggle(this);

        public void Show(bool on)
        {
            if (back == null) return;
            back.SetActive(on);
            if (on) Rebuild();
        }

        private void SetTab(Tab t)
        {
            tab = t;
            Rebuild();
        }

        private void Update()
        {
            if (!IsOpen) return;
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.3f;
            foreach (var (w, t) in statusTexts)
                if (w != null && t != null) t.text = StatusLine(w);
        }

        private static string StatusLine(Worker w) => $"지금: {w.Status}";

        private void Rebuild()
        {
            foreach (var kv in tabs)
            {
                bool on = kv.Key == tab;
                ((Image)kv.Value.targetGraphic).color = on ? UiKit.Gold : UiKit.WoodDark;
                kv.Value.GetComponentInChildren<Text>().color = on ? UiKit.Ink : UiKit.Parch;
            }
            UiKit.Clear(body);
            statusTexts.Clear();
            switch (tab)
            {
                case Tab.Priority:
                    BuildPriority();
                    footer.text = "먼저 실내·실외 중 높은 장소의 일, 그 안에서 높은 숫자의 작업, 같으면 왼쪽 작업부터 해요. x는 하지 않음 (실외 x = 실내 일만). 칸을 누르면 올라가고 우클릭하면 내려가요.\n연구는 연구대가 있고 연구를 시작해 두어야 일감이 생겨요. 정리는 청결 단계, 재배·채광은 밭·광산이 생기면 일감이 생겨요.";
                    break;
                case Tab.Schedule:
                    BuildSchedule();
                    footer.text = "일정은 직원마다 24칸이에요. 일과 시간에만 우선순위 작업을 하고, 식사·자유·수면 시간에는 욕구를 채워요. 칸을 누르면 일과 → 식사 → 자유 → 수면 순으로, 우클릭은 반대로 바뀌어요.";
                    break;
                default:
                    BuildHire();
                    footer.text = "직군은 좋은 특성으로 붙어요(연금술사=조제, 정제사=정제, 학자=연구, 요리사=조리, 짐꾼=운반, 약초꾼=채집, 상인=응대). 모든 직원이 모든 일을 할 수 있어요. 후보는 06·14·22시에 바뀌어요.";
                    break;
            }
        }

        // ---- 우선순위 표 ----

        private const float NameW = 250, ColW = 56, RowH = 66;

        private void BuildPriority()
        {
            var sm = StaffManager.Instance;
            var table = UiKit.Rect("Table", body);
            table.Fill();
            var col = UiKit.Column(table.gameObject, 4, 0, fit: false);
            col.childControlHeight = false;
            col.childForceExpandWidth = false;
            col.childControlWidth = false;

            // 머리줄
            var head = UiKit.Rect("Head", table);
            head.sizeDelta = new Vector2(NameW + ColW * 12 + 80, 40);
            float x = 0;
            HeadCell(head, "직원", ref x, NameW, "");
            HeadCell(head, "실내", ref x, ColW, "장소");
            HeadCell(head, "실외", ref x, ColW, "장소");
            for (int i = 0; i < Jobs.Count; i++)
            {
                var t = (JobType)i;
                HeadCell(head, Jobs.Name(t), ref x, ColW, Jobs.ZoneName(Jobs.Zone(t)) + (Jobs.Implemented(t) ? "" : " ·준비중"));
            }

            if (sm == null || sm.Workers.Count == 0)
            {
                var none = UiKit.Label("None", table, "아직 직원이 없어요. 고용 탭에서 후보를 고르세요.", 18, UiKit.Parch, TextAnchor.MiddleLeft);
                none.rectTransform.sizeDelta = new Vector2(900, 60);
                return;
            }
            foreach (var w in sm.Workers) Row(table, w);
        }

        private static void HeadCell(RectTransform head, string text, ref float x, float w, string sub)
        {
            var t = UiKit.Label(text, head, sub.Length > 0 ? $"<b>{text}</b>\n<size=11><color=#cdb78f>{sub}</color></size>" : $"<b>{text}</b>",
                15, UiKit.Light, TextAnchor.MiddleCenter);
            t.supportRichText = true;
            t.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(w, 40));
            x += w;
        }

        private void Row(RectTransform table, Worker w)
        {
            var m = w.Member;
            var row = UiKit.Panel("Row_" + m.Name, table, UiKit.WoodLight).rectTransform;
            row.sizeDelta = new Vector2(NameW + ColW * 12 + 80, RowH);

            var name = UiKit.Label("Name", row, $"<b>{m.Name}</b>", 17, UiKit.Light, TextAnchor.UpperLeft);
            name.supportRichText = true;
            name.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -4), new Vector2(NameW - 10, 22));
            var status = UiKit.Label("Status", row, StatusLine(w), 12, UiKit.Muted, TextAnchor.UpperLeft);
            status.horizontalOverflow = HorizontalWrapMode.Overflow;
            status.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -26), new Vector2(NameW - 10, 16));
            statusTexts.Add((w, status));
            var traits = UiKit.Label("Traits", row, TraitLine(m), 12, UiKit.Parch, TextAnchor.UpperLeft);
            traits.supportRichText = true;
            traits.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -44), new Vector2(NameW - 10, 18));

            float x = NameW;
            ZoneButton(row, m, WorkZone.Indoor, x); x += ColW;
            ZoneButton(row, m, WorkZone.Outdoor, x); x += ColW;
            for (int i = 0; i < Jobs.Count; i++)
            {
                JobButton(row, m, (JobType)i, x);
                x += ColW;
            }
            var fire = UiKit.TextButton("Fire", row, "해고", 14, UiKit.Bad, UiKit.Light, () => StaffManager.Instance.Fire(w));
            fire.GetComponent<RectTransform>().Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 10, 0), new Vector2(60, 34));
        }

        private static string TraitLine(StaffMember m)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var t in m.Traits)
                sb.Append(t.Good ? "<color=#9fdc8a>" : "<color=#ffb3a8>").Append(t.Name).Append("</color>  ");
            return sb.ToString();
        }

        private static void ZoneButton(RectTransform row, StaffMember m, WorkZone z, float x)
        {
            var b = PriorityCellButton(row, x, ZoneCell, Jobs.PriorityText(m.GetZonePriority(z)), out var label);
            b.OnClick = up =>
            {
                m.SetZonePriority(z, StaffMember.Next(m.GetZonePriority(z), up));
                label.text = Jobs.PriorityText(m.GetZonePriority(z));
            };
        }

        private static void JobButton(RectTransform row, StaffMember m, JobType t, float x)
        {
            var b = PriorityCellButton(row, x, Jobs.Implemented(t) ? Cell : UiKit.ParchDim, Jobs.PriorityText(m.GetPriority(t)), out var label);
            b.OnClick = up =>
            {
                m.SetPriority(t, StaffMember.Next(m.GetPriority(t), up));
                label.text = Jobs.PriorityText(m.GetPriority(t));
            };
        }

        private static ClickRelay PriorityCellButton(RectTransform row, float x, Color fill, string text, out Text label)
        {
            var img = UiKit.Panel("P", row, fill, UiKit.Ink, 1f);
            img.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 4, 0), new Vector2(ColW - 8, 38));
            label = UiKit.Label("T", img.transform, text, 17, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.Fill();
            return img.gameObject.AddComponent<ClickRelay>();
        }

        // ---- 일정 ----

        public static readonly Color[] BlockColors =
        {
            new Color32(0xa0, 0x7c, 0x50, 0xff), new Color32(0xe0, 0xb0, 0x4a, 0xff),
            new Color32(0x5f, 0xbf, 0x6a, 0xff), new Color32(0x4a, 0x5a, 0x9a, 0xff),
        };
        private static readonly Color[] blockText =
        {
            Color.white, new Color32(0x2a, 0x1d, 0x14, 0xff), new Color32(0x16, 0x30, 0x1a, 0xff), Color.white,
        };

        private static readonly string[] rules =
        {
            "<b><color=#e0b04a>수면</color></b>  침대가 있으면 침대에서 자요. 없으면 그 자리에서 바로 잠들고, 대신 2시간 더 자요.",
            "<b><color=#e0b04a>식사</color></b>  창고에 음식이 있어야 먹을 수 있어요. 식탁이 없으면 음식을 든 자리에서 먹고, 기본값의 80%만 회복해요.",
            "<b><color=#e0b04a>자유</color></b>  오락 가구가 1순위예요. 없으면 의자나 침대에서 쉬거나 돌아다녀요. 이 시간 동안 스트레스가 줄어요.",
            "<b><color=#e0b04a>한계</color></b>  배고픔이나 피곤이 최대여도 1시간은 더 버텨요. 그 뒤 피곤하면 그 자리에서 잠들고, 배고프면 식사하러 가요. 스트레스가 쌓이면 실수가 늘고 물약 품질이 떨어지지만, 직원이 떠나지는 않아요.",
        };

        private void BuildSchedule()
        {
            var sm = StaffManager.Instance;
            int now = Core.TimeManager.Instance != null ? Core.TimeManager.Instance.Hour : -1;
            const float nameW = 170, cellW = 34, rowH = 40;

            var head = UiKit.Rect("Head", body).Place(new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(nameW + cellW * 24, 26));
            UiKit.Label("직원", head, "<b>직원</b>", 14, UiKit.Light, TextAnchor.MiddleLeft).rectTransform
                .Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(nameW, 26));
            for (int h = 0; h < 24; h++)
            {
                var pos = new Vector2(nameW + cellW * h, 0);
                if (h == now)
                    UiKit.Panel("Now", head, UiKit.Gold).rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), pos, new Vector2(cellW, 24));
                var t = UiKit.Label("H" + h, head, h.ToString(), 13, h == now ? UiKit.Ink : UiKit.Light, TextAnchor.MiddleCenter, FontStyle.Bold);
                t.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), pos, new Vector2(cellW, 24));
            }

            float y = -30;
            if (sm != null)
                foreach (var w in sm.Workers)
                {
                    var m = w.Member;
                    var row = UiKit.Panel("Row_" + m.Name, body, UiKit.WoodLight).rectTransform
                        .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(nameW + cellW * 24, rowH));
                    y -= rowH + 4;
                    var nm = UiKit.Label("Name", row, $"<b>{m.Name}</b>  <size=11><color=#cdb78f>일과 {m.WorkHours}시간</color></size>", 15, UiKit.Light);
                    nm.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(nameW - 6, rowH));
                    for (int h = 0; h < 24; h++)
                    {
                        int hour = h;
                        var b = m.BlockAt(h);
                        var cell = UiKit.Panel("C" + h, row, BlockColors[(int)b], UiKit.Ink, 1f);
                        cell.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(nameW + cellW * h + 1, 0), new Vector2(cellW - 2, rowH - 8));
                        var lb = UiKit.Label("T", cell.transform, Jobs.BlockName(b).Substring(0, 1), 12, blockText[(int)b], TextAnchor.MiddleCenter, FontStyle.Bold);
                        lb.rectTransform.Fill();
                        cell.gameObject.AddComponent<ClickRelay>().OnClick = fwd =>
                        {
                            m.CycleBlock(hour, fwd);
                            var nb = m.BlockAt(hour);
                            cell.color = BlockColors[(int)nb];
                            lb.text = Jobs.BlockName(nb).Substring(0, 1);
                            lb.color = blockText[(int)nb];
                            nm.text = $"<b>{m.Name}</b>  <size=11><color=#cdb78f>일과 {m.WorkHours}시간</color></size>";
                        };
                    }
                }
            if (sm == null || sm.Workers.Count == 0)
            {
                UiKit.Label("None", body, "아직 직원이 없어요.", 18, UiKit.Parch).rectTransform
                    .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, y), new Vector2(600, 40));
                y -= 44;
            }

            var legend = new System.Text.StringBuilder();
            for (int i = 0; i < 4; i++)
                legend.Append($"<color=#{UiKit.Hex(BlockColors[i])}>■</color> {Jobs.BlockName((Block)i)}   ");
            legend.Append('\n');
            foreach (var r in rules) legend.Append(r).Append('\n');
            var lt = UiKit.Label("Rules", body, legend.ToString(), 14, UiKit.Parch, TextAnchor.UpperLeft);
            lt.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, y - 8), new Vector2(1030, 200));
        }

        // ---- 고용 ----

        private void BuildHire()
        {
            var sm = StaffManager.Instance;
            if (sm == null) return;
            var row = UiKit.Rect("Cands", body);
            row.Fill();
            float x = 0;
            foreach (var c in sm.Candidates)
            {
                var card = UiKit.Panel("Cand_" + c.Name, row, UiKit.Parch, UiKit.Edge).rectTransform
                    .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -10), new Vector2(330, 330));
                x += 346;
                UiKit.Label("Name", card, c.Name, 24, UiKit.Ink, TextAnchor.UpperLeft, FontStyle.Bold)
                    .rectTransform.Fill(16, 12, 16, 280);
                var sb = new System.Text.StringBuilder();
                foreach (var t in c.Traits)
                    sb.Append(t.Good ? "<color=#3f7d4a>＋ " : "<color=#b5432f>－ ").Append("<b>").Append(t.Name).Append("</b></color> · ")
                      .Append(t.Effect).Append('\n');
                var traits = UiKit.Label("Traits", card, sb.ToString(), 15, UiKit.Ink, TextAnchor.UpperLeft);
                traits.supportRichText = true;
                traits.rectTransform.Fill(16, 56, 16, 110);
                UiKit.Label("Skill", card, $"숙련도 합계 {c.TotalSkill}점", 15, UiKit.InkSoft, TextAnchor.MiddleLeft)
                    .rectTransform.Fill(16, 230, 16, 66);
                var hire = UiKit.TextButton("Hire", card, "고용하기", 18, UiKit.Gold, UiKit.Ink, () =>
                {
                    sm.Hire(c);
                    ToastView.Show($"{c.Name}을(를) 고용했어요");
                });
                hire.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(200, 44));
            }
            if (sm.Candidates.Count == 0)
                UiKit.Label("None", row, "지금은 후보가 없어요. 06·14·22시에 새 후보가 와요.", 18, UiKit.Parch, TextAnchor.MiddleCenter).rectTransform.Fill();
        }
    }
}
