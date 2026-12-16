namespace Yawha.UI
{
    using System.Collections.Generic;
    using System.Text;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Customers;
    using Yawha.Staff;

    // 오른쪽 정보 창: 손님 클릭 · 손님 정보 / 직원 클릭 · 직원 정보 (UI 화면 모음)
    public sealed class InfoPanelView : MonoBehaviour
    {
        private RectTransform panel;
        private Text text, text2, schedLabel;
        private RectTransform needsBox, schedBox;
        private readonly Image[] needFill = new Image[3];
        private readonly Text[] needValue = new Text[3];
        private readonly Image[] schedCells = new Image[24];
        private static readonly string[] needNames = { "배고픔", "피곤", "스트레스" };
        private static readonly Color[] needColors =
        {
            new Color32(0xe0, 0x90, 0x4a, 0xff), new Color32(0x7a, 0x8a, 0xd0, 0xff), new Color32(0xd0, 0x50, 0x3f, 0xff),
        };
        private Image patience;
        private RectTransform patienceBar;
        private Customer customer;
        private Worker worker;
        private float timer;

        private void Start()
        {
            var root = HudCanvas.Find().Root;
            panel = UiKit.Panel("Info", root, UiKit.Wood, UiKit.Edge, 2f).rectTransform
                .Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -80), new Vector2(360, 10));
            UiKit.Column(panel.gameObject, 6, 14);
            text = UiKit.Label("Text", panel, "", 15, UiKit.Parch, TextAnchor.UpperLeft);
            text.supportRichText = true;

            needsBox = UiKit.Rect("Needs", panel);
            UiKit.Column(needsBox.gameObject, 4, 0);
            for (int i = 0; i < 3; i++)
            {
                var row = UiKit.Rect(needNames[i], needsBox).Size(-1, 18);
                UiKit.Label("N", row, needNames[i], 13, UiKit.Parch).rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(66, 18));
                var bar = UiKit.Bar("Bar", row, UiKit.WoodDark, needColors[i], out needFill[i]).rectTransform;
                bar.anchorMin = new Vector2(0, 0.5f);
                bar.anchorMax = new Vector2(1, 0.5f);
                bar.offsetMin = new Vector2(70, -4);
                bar.offsetMax = new Vector2(-36, 4);
                needValue[i] = UiKit.Label("V", row, "0", 13, UiKit.Light, TextAnchor.MiddleRight, FontStyle.Bold);
                needValue[i].rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(34, 18));
            }

            schedLabel = UiKit.Label("SchedLabel", panel, "", 14, UiKit.Parch);
            schedLabel.supportRichText = true;
            schedBox = UiKit.Rect("Sched", panel).Size(-1, 14);
            for (int h = 0; h < 24; h++)
            {
                var c = UiKit.Panel("H" + h, schedBox, Color.gray);
                c.rectTransform.anchorMin = new Vector2(h / 24f, 0f);
                c.rectTransform.anchorMax = new Vector2((h + 1) / 24f, 1f);
                c.rectTransform.offsetMin = new Vector2(0.5f, 0f);
                c.rectTransform.offsetMax = new Vector2(-0.5f, 0f);
                schedCells[h] = c;
            }

            text2 = UiKit.Label("Text2", panel, "", 15, UiKit.Parch, TextAnchor.UpperLeft);
            text2.supportRichText = true;
            patienceBar = UiKit.Bar("Patience", panel, UiKit.WoodDark, new Color32(0x5f, 0xbf, 0x6a, 0xff), out patience).Size(-1, 8).rectTransform;
            var close = UiKit.TextButton("X", panel, "✕", 16, UiKit.WoodDark, UiKit.Parch, Close);
            var le = close.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            close.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -8), new Vector2(30, 28));
            panel.gameObject.SetActive(false);
        }

        public void Show(Customer c)
        {
            customer = c;
            worker = null;
            panel.gameObject.SetActive(true);
            Refresh();
        }

        public void Show(Worker w)
        {
            worker = w;
            customer = null;
            panel.gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            customer = null;
            worker = null;
            if (panel != null) panel.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!panel.gameObject.activeSelf) return;
            if (customer == null && worker == null) { Close(); return; }
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.2f;
            Refresh();
        }

        private void Refresh()
        {
            if (customer != null) ShowCustomer(customer);
            else if (worker != null) ShowWorker(worker);
        }

        private void ShowCustomer(Customer c)
        {
            var r = c.Resident;
            var info = Resident.TypeInfo(r.Type);
            var sb = new StringBuilder();
            sb.Append($"<size=21><b><color=#fff3d6>{r.Name} · {info.name}</color></b></size>\n");
            sb.Append($"<size=12><color=#cdb78f>갈대 마을 주민 · {info.hours}{(r.Satisfied ? " · 만족한 주민" : "")}</color></size>\n");
            sb.Append($"<size=13>{info.desc}</size>\n\n");
            sb.Append("<b><color=#e0b04a>원하는 것</color></b>\n");
            if (c.Wanted != null)
                sb.Append($"{c.Wanted.DisplayName} 1병 · {c.Price}G · 만족 시 {Mathf.RoundToInt(c.Price * 1.2f)}G\n\n");
            sb.Append("<b><color=#e0b04a>만족 조건 (3개 모두 채우면 만족)</color></b>\n");
            foreach (var cond in c.Conditions)
            {
                var met = c.IsMet(cond);
                string mark = met == true ? "<color=#5fbf6a>✓</color>" : met == false ? "<color=#e2604f>✗</color>" : "<color=#e0b04a>…</color>";
                string extra = cond == Condition.Want && c.Wanted != null ? $": {c.Wanted.DisplayName} (필수)" : "";
                string note = cond == Condition.Zone || cond == Condition.Clean ? " <size=11><color=#a8916b>(구역·청결 전 · 충족 처리)</color></size>" : "";
                sb.Append($"{mark} {Resident.ConditionText(cond)}{extra}{note}\n");
            }
            sb.Append("\n<b><color=#e0b04a>상태</color></b>\n");
            sb.Append(c.StatusText);
            if (c.FrontMinutes >= 0f && c.State == CustomerState.Queued) sb.Append($" · {c.FrontMinutes:0}분");
            sb.Append("\n인내심");
            sb.Append("\n<size=11><color=#a8916b>✓ 지금 충족 · ✗ 못 채움 · … 응대할 때 판정</color></size>");
            text.text = sb.ToString();
            SetWorkerParts(false);
            patienceBar.gameObject.SetActive(true);
            UiKit.SetBar(patience, c.Patience01);
        }

        private static readonly List<JobType> order = new();

        private void SetWorkerParts(bool on)
        {
            needsBox.gameObject.SetActive(on);
            schedLabel.gameObject.SetActive(on);
            schedBox.gameObject.SetActive(on);
            text2.gameObject.SetActive(on);
        }

        private void ShowWorker(Worker w)
        {
            var m = w.Member;
            var sb = new StringBuilder();
            sb.Append($"<size=21><b><color=#fff3d6>{m.Name}</color></b></size>\n");
            sb.Append($"<size=12><color=#cdb78f>직원 · 일급 {m.DailyWage}G · 실내 {Jobs.PriorityText(m.GetZonePriority(WorkZone.Indoor))} / 실외 {Jobs.PriorityText(m.GetZonePriority(WorkZone.Outdoor))}</color></size>\n\n");
            sb.Append("<b><color=#e0b04a>특성</color></b>\n");
            foreach (var t in m.Traits)
                sb.Append(t.Good ? "<color=#5fbf6a>＋</color> " : "<color=#e2604f>－</color> ").Append($"<b>{t.Name}</b> <size=12>{t.Effect}</size>\n");
            text.text = sb.ToString().TrimEnd();
            SetWorkerParts(true);
            float[] nv = { m.Hunger, m.Fatigue, m.Stress };
            for (int i = 0; i < 3; i++)
            {
                UiKit.SetBar(needFill[i], nv[i] / StaffMember.Max);
                needFill[i].color = nv[i] >= StaffMember.Max && i < 2 ? UiKit.Bad : needColors[i];
                needValue[i].text = Mathf.RoundToInt(nv[i]).ToString();
            }
            var tm = Core.TimeManager.Instance;
            int hour = tm != null ? tm.Hour : 0;
            schedLabel.text = $"<b><color=#e0b04a>일정</color></b> <size=12><color=#cdb78f>지금 {hour:00}시 · {Jobs.BlockName(m.BlockAt(hour))} · 일급 {m.DailyWage}G</color></size>";
            for (int h = 0; h < 24; h++)
                schedCells[h].color = h == hour ? UiKit.Light : StaffPanelView.BlockColors[(int)m.BlockAt(h)];

            sb.Clear();
            if (m.HungerLimit) sb.Append("<color=#ffb3a8>배고픔 한계를 넘었어요 · 먹으러 가요</color>\n");
            else if (m.Hunger >= StaffMember.Max) sb.Append($"<color=#ffb3a8>배고픔 한계 · {StaffMember.LimitMinutes - m.HungerOver:0}분 더 버텨요</color>\n");
            if (m.FatigueLimit) sb.Append("<color=#ffb3a8>피곤 한계를 넘었어요 · 그 자리에서 잠들어요</color>\n");
            else if (m.Fatigue >= StaffMember.Max) sb.Append($"<color=#ffb3a8>피곤 한계 · {StaffMember.LimitMinutes - m.FatigueOver:0}분 더 버텨요</color>\n");
            if (m.Complained) sb.Append("<color=#ffb3a8>스트레스로 불만 중 · 자유 시간을 늘려 주세요</color>\n");
            sb.Append("<b><color=#e0b04a>작업 순서 (최대 5개)</color></b>\n");
            order.Clear();
            for (int i = 0; i < Jobs.Count; i++)
            {
                var t = (JobType)i;
                if (m.Does(t) && Jobs.Implemented(t)) order.Add(t);
            }
            order.Sort((a, b) =>
            {
                int za = m.GetZonePriority(Jobs.Zone(a)), zb = m.GetZonePriority(Jobs.Zone(b));
                if (za != zb) return zb.CompareTo(za);
                int pa = m.GetPriority(a), pb = m.GetPriority(b);
                return pa != pb ? pb.CompareTo(pa) : ((int)a).CompareTo((int)b);
            });
            sb.Append($"<color=#4fd1b5>지금:</color> {w.Status}\n");
            for (int i = 0; i < order.Count && i < 5; i++)
            {
                var t = order[i];
                sb.Append($"{i + 1}. {Jobs.Name(t)} <size=11><color=#a8916b>{Jobs.ZoneName(Jobs.Zone(t))} {Jobs.PriorityText(m.GetZonePriority(Jobs.Zone(t)))} · {Jobs.Name(t)} {Jobs.PriorityText(m.GetPriority(t))}</color></size>\n");
            }
            if (w.CarryItem != null) sb.Append($"\n들고 있는 것: {w.CarryItem.DisplayName} {w.CarryCount}");
            sb.Append("\n<size=11><color=#a8916b>일과 시간에만 작업해요. 순서는 장소 우선순위 → 작업 우선순위 → 표의 왼쪽 작업 순이에요.</color></size>");
            text2.text = sb.ToString();
            patienceBar.gameObject.SetActive(false);
        }
    }
}
