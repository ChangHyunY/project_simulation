namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Core;
    using Yawha.Customers;

    // 좌상단 [통계] 창 (UI 화면 모음 "통계").
    // 왼쪽: 최근 7일 매출 막대와 오늘·이번 주 수입·지출 표. 오른쪽: 이 마을 주민 명단(만족 · 만남 · ??).
    // 돈 기록은 Wallet이 사유와 함께 남기는 Ledger를 쓴다 (저장하지 않음, 불러오면 새로 셈).
    public sealed class StatsPanelView : HudModal
    {
        private const float ChartW = 440, ChartH = 200, BarW = 44, BarMax = 130;
        private static readonly Color Up = new Color32(0x9f, 0xe0, 0xb0, 0xff);
        private static readonly Color Down = new Color32(0xff, 0x9a, 0x8a, 0xff);

        private readonly List<(Image bar, Text value, Text label)> bars = new();
        private RectTransform table, faces;
        private Text dayLabel, faceSummary;
        private string facesShown;

        protected override string Title => "통계";
        protected override Vector2 PanelSize => new Vector2(1060, 660);

        protected override void Build(RectTransform body)
        {
            dayLabel = UiKit.Label("Day", body, "", 13, UiKit.Muted, TextAnchor.MiddleRight);
            dayLabel.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, 50), new Vector2(300, 30));

            // 왼쪽: 최근 7일 매출
            UiKit.Label("ChartTitle", body, "최근 7일 매출", 16, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(0, 0, 300, 24);
            var chart = UiKit.Rect("Chart", body).At(0, 30, ChartW, ChartH);
            var axis = UiKit.Panel("Axis", chart, UiKit.Edge);
            axis.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(8, 34), new Vector2(ChartW - 16, 2));
            for (int i = 0; i < Ledger.Keep; i++)
            {
                float x = 14 + i * 60;
                var bar = UiKit.Panel("Bar" + i, chart, UiKit.Teal);
                bar.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(x, 36), new Vector2(BarW, 0));
                var v = UiKit.Label("Value" + i, chart, "", 12, UiKit.Parch, TextAnchor.MiddleCenter);
                v.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(x - 8, 40), new Vector2(BarW + 16, 18));
                var l = UiKit.Label("Day" + i, chart, "", 12, new Color32(0xa8, 0x91, 0x6b, 0xff), TextAnchor.MiddleCenter);
                l.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(x - 12, 10), new Vector2(BarW + 24, 20));
                bars.Add((bar, v, l));
            }
            table = UiKit.Rect("Table", body).At(0, 30 + ChartH + 10, ChartW, 300);

            // 오른쪽: 주민
            UiKit.Label("FaceTitle", body, "갈대 마을 주민", 16, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(470, 0, 200, 24);
            faceSummary = UiKit.Label("FaceSummary", body, "", 14, UiKit.Light, TextAnchor.MiddleRight);
            faceSummary.supportRichText = true;
            faceSummary.rectTransform.At(660, 0, 368, 24);
            faces = UiKit.Rect("Faces", body).At(470, 34, 558, 300);
            var grid = faces.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(56, 74);
            grid.spacing = new Vector2(8, 6);

            Foot.text = "빈 곳을 누르거나 Esc로 닫아요 · 기록은 이번 판을 시작하거나 불러온 뒤부터 세요(저장 안 됨) · 주민 얼굴을 누르면 [마을] 창이 열려요";
        }

        protected override void Refresh()
        {
            var today = Ledger.Today;
            var days = Ledger.Days;
            dayLabel.text = $"갈대 마을 · {today.Index + 1}일차";

            int max = 1;
            foreach (var d in days) max = Mathf.Max(max, d.SalesGold);
            for (int i = 0; i < Ledger.Keep; i++)
            {
                int idx = days.Count - Ledger.Keep + i;
                var (bar, value, label) = bars[i];
                if (idx < 0)
                {
                    bar.rectTransform.sizeDelta = new Vector2(BarW, 0);
                    value.text = label.text = "";
                    continue;
                }
                var d = days[idx];
                bool isToday = idx == days.Count - 1;
                float h = Mathf.Round(BarMax * d.SalesGold / max);
                bar.rectTransform.sizeDelta = new Vector2(BarW, h);
                bar.color = isToday ? UiKit.Gold : new Color32(0x4f, 0xd1, 0xb5, 0xff);
                value.text = d.SalesGold.ToString();
                value.rectTransform.anchoredPosition = new Vector2(value.rectTransform.anchoredPosition.x, 40 + h);
                label.text = isToday ? $"{d.Index + 1}일 (오늘)" : $"{d.Index + 1}일";
            }

            BuildTable(today, days);
            BuildFaces();
        }

        private void BuildTable(Ledger.Day today, IReadOnlyList<Ledger.Day> days)
        {
            UiKit.Clear(table);
            float y = 0;
            Row("항목", "오늘", "이번 주", UiKit.Muted, UiKit.Muted, ref y, true);

            // 늘 보이는 항목 + 이번 주에 생긴 다른 사유
            var incomes = new List<string>(Ledger.IncomeRows);
            var expenses = new List<string>(Ledger.ExpenseRows);
            foreach (var d in days)
            {
                foreach (var k in d.Income.Keys) if (!incomes.Contains(k)) incomes.Add(k);
                foreach (var k in d.Expense.Keys) if (!expenses.Contains(k)) expenses.Add(k);
            }
            int tIn = 0, tOut = 0, wIn = 0, wOut = 0;
            foreach (var k in incomes)
            {
                int a = today.In(k), b = 0;
                foreach (var d in days) b += d.In(k);
                tIn += a; wIn += b;
                Row(k, Money(a, false), Money(b, false), Up, Up, ref y);
            }
            foreach (var k in expenses)
            {
                int a = today.Out(k), b = 0;
                foreach (var d in days) b += d.Out(k);
                tOut += a; wOut += b;
                Row(k, Money(a, true), Money(b, true), Down, Down, ref y);
            }
            var line = UiKit.Panel("Line", table, UiKit.Edge);
            line.rectTransform.At(0, y + 2, ChartW, 1);
            y += 6;
            int t = tIn - tOut, w = wIn - wOut;
            Row("<b>합계</b>", $"<b>{Signed(t)}</b>", $"<b>{Signed(w)}</b>", t >= 0 ? Up : Down, w >= 0 ? Up : Down, ref y);
        }

        private static string Money(int v, bool expense) => v == 0 ? "0G" : (expense ? "−" : "+") + v.ToString("N0") + "G";
        private static string Signed(int v) => (v > 0 ? "+" : v < 0 ? "−" : "") + Mathf.Abs(v).ToString("N0") + "G";

        private void Row(string name, string a, string b, Color ca, Color cb, ref float y, bool header = false)
        {
            int size = header ? 13 : 14;
            var n = UiKit.Label("Name", table, name, size, header ? UiKit.Muted : UiKit.Parch);
            n.supportRichText = true;
            n.rectTransform.At(0, y, 220, 24);
            var la = UiKit.Label("Today", table, a, size, ca, TextAnchor.MiddleRight);
            la.supportRichText = true;
            la.rectTransform.At(220, y, 100, 24);
            var lb = UiKit.Label("Week", table, b, size, cb, TextAnchor.MiddleRight);
            lb.supportRichText = true;
            lb.rectTransform.At(330, y, 110, 24);
            y += 26;
        }

        private void BuildFaces()
        {
            var cm = CustomerManager.Instance;
            if (cm == null)
            {
                faceSummary.text = "";
                return;
            }
            int[] c = new int[3];
            var sig = new System.Text.StringBuilder();
            foreach (var r in cm.Roster)
            {
                c[ResidentFaceUi.StateOf(r)]++;
                sig.Append(ResidentFaceUi.StateOf(r)).Append(r.InShop ? 1 : 0);
            }
            faceSummary.text = $"<color=#cdb78f>만족</color> <b><color=#f2c14e>{c[2]}</color></b> <color=#cdb78f>/ {cm.Roster.Count} · 만남 {c[1]} · 방문 전 {c[0]}</color>";
            if (sig.ToString() == facesShown) return;
            facesShown = sig.ToString();

            UiKit.Clear(faces);
            for (int s = 2; s >= 0; s--)
                foreach (var r in cm.Roster)
                {
                    if (ResidentFaceUi.StateOf(r) != s) continue;
                    var cell = UiKit.Button(r.Name, faces, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), () => HudWindows.Toggle<TownPanelView>());
                    ResidentFaceUi.Face(cell.transform, r, 48, 4, 0);
                    UiKit.Label("Name", cell.transform, s > 0 ? r.Name : "??", 12, UiKit.Light, TextAnchor.MiddleCenter).rectTransform.At(-6, 52, 68, 20);
                }
        }
    }
}
