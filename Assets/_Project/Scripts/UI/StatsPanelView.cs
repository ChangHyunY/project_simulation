namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Core;
    using Yawha.Customers;

    // 좌상단 [통계] 창: 최근 7일 매출 막대, 수입·지출 표, 주민 명단(얼굴). UI 화면 모음 "통계".
    // 하루 기록은 소지금 변화로 센다(들어온 돈 = 수입, 나간 돈 = 지출). 세이브에는 아직 넣지 않는다.
    public sealed class StatsPanelView : HudModal
    {
        private sealed class DayStat
        {
            public int Day, Income, Expense, Sales, SalesGold;
        }

        private const int Days = 7;
        private const float ChartH = 220;
        private static readonly Color BarFill = new Color32(0xf2, 0xc1, 0x4e, 0xff);
        private static readonly Color BarToday = new Color32(0x2a, 0x9d, 0x84, 0xff);

        private readonly List<DayStat> days = new();
        private int lastGold;
        private int trackFrom;
        private bool hooked;

        private readonly List<(Image bar, Text value, Text label)> bars = new();
        private Text table, faceTitle;
        private RectTransform faces;
        private int faceCount = -1;
        private readonly List<(Resident r, Image ring)> faceRings = new();

        protected override string Title => "통계";
        protected override Vector2 PanelSize => new Vector2(1080, 720);

        protected override void Start()
        {
            base.Start();
            trackFrom = Time.frameCount + 3;   // 불러오기 직후 SetGold는 세지 않는다
            if (Wallet.Instance != null)
            {
                lastGold = Wallet.Instance.Gold;
                Wallet.Instance.GoldChanged += OnGold;
            }
            var cm = CustomerManager.Instance;
            if (cm != null) cm.Sold += OnSold;
            hooked = true;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (!hooked) return;
            if (Wallet.Instance != null) Wallet.Instance.GoldChanged -= OnGold;
            if (CustomerManager.Instance != null) CustomerManager.Instance.Sold -= OnSold;
        }

        private DayStat Today()
        {
            int d = TimeManager.Instance != null ? TimeManager.Instance.Day : 0;
            if (days.Count == 0 || days[days.Count - 1].Day != d)
            {
                days.Add(new DayStat { Day = d });
                if (days.Count > Days) days.RemoveAt(0);
            }
            return days[days.Count - 1];
        }

        private void OnGold(int gold)
        {
            int delta = gold - lastGold;
            lastGold = gold;
            if (Time.frameCount < trackFrom || delta == 0) return;
            var t = Today();
            if (delta > 0) t.Income += delta;
            else t.Expense -= delta;
        }

        private void OnSold(Customer c, int pay)
        {
            var t = Today();
            t.Sales++;
            t.SalesGold += pay;
        }

        protected override void Build(RectTransform body)
        {
            UiKit.Label("ChartTitle", body, "최근 7일 매출", 17, UiKit.Light, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(4, 0, 400, 26);
            var chart = UiKit.Panel("Chart", body, new Color32(0xef, 0xe2, 0xc2, 0xff)).rectTransform;
            chart.At(0, 32, 620, ChartH + 60);
            for (int i = 0; i < Days; i++)
            {
                float x = 24 + i * 84;
                var bar = UiKit.Panel("Bar" + i, chart, BarFill, UiKit.Ink, 1f);
                bar.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(x, 34), new Vector2(56, 0));
                var v = UiKit.Label("Value" + i, chart, "", 13, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                v.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(x - 12, 38), new Vector2(80, 20));
                var l = UiKit.Label("Day" + i, chart, "", 13, UiKit.InkSoft, TextAnchor.MiddleCenter);
                l.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(x - 12, 8), new Vector2(80, 22));
                bars.Add((bar, v, l));
            }

            UiKit.Label("TableTitle", body, "수입·지출", 17, UiKit.Light, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(648, 0, 380, 26);
            var tbox = UiKit.Panel("Table", body, new Color32(0xef, 0xe2, 0xc2, 0xff)).rectTransform;
            tbox.At(640, 32, 408, ChartH + 60);
            table = UiKit.Label("Text", tbox, "", 15, UiKit.Ink, TextAnchor.UpperLeft);
            table.supportRichText = true;
            table.rectTransform.Fill(16, 12, 16, 12);

            faceTitle = UiKit.Label("FaceTitle", body, "", 17, UiKit.Light, TextAnchor.MiddleLeft, FontStyle.Bold);
            faceTitle.supportRichText = true;
            faceTitle.rectTransform.At(4, ChartH + 104, 1000, 26);
            faces = UiKit.Rect("Faces", body);
            faces.At(0, ChartH + 136, 1048, 200);
            var grid = faces.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(64, 82);
            grid.spacing = new Vector2(8, 6);

            Foot.text = "수입 = 들어온 돈 전체, 지출 = 나간 돈 전체(건설·연구 등) · 기록은 이 판을 시작한 뒤부터 세요(저장 안 됨)";
        }

        protected override void Refresh()
        {
            Today();
            int max = 1;
            foreach (var d in days) max = Mathf.Max(max, d.SalesGold);
            for (int i = 0; i < Days; i++)
            {
                int idx = days.Count - Days + i;
                var (bar, value, label) = bars[i];
                if (idx < 0)
                {
                    bar.rectTransform.sizeDelta = new Vector2(56, 0);
                    value.text = "";
                    label.text = "";
                    continue;
                }
                var d = days[idx];
                bool today = idx == days.Count - 1;
                float h = ChartH * d.SalesGold / max;
                bar.rectTransform.sizeDelta = new Vector2(56, h);
                bar.color = today ? BarToday : BarFill;
                value.text = d.SalesGold > 0 ? $"{d.SalesGold}G" : "0";
                value.rectTransform.anchoredPosition = new Vector2(value.rectTransform.anchoredPosition.x, 38 + h);
                label.text = today ? "오늘" : $"{d.Day + 1}일차";
            }

            var t = days[days.Count - 1];
            var y = days.Count > 1 ? days[days.Count - 2] : null;
            int wIn = 0, wOut = 0, wSales = 0;
            foreach (var d in days) { wIn += d.Income; wOut += d.Expense; wSales += d.Sales; }
            table.text =
                $"<b>오늘</b>\n  수입 <color=#3f7d4a>+{t.Income}G</color>   지출 <color=#b5432f>-{t.Expense}G</color>\n  판매 {t.Sales}건 · 매출 {t.SalesGold}G\n\n" +
                (y != null ? $"<b>어제</b>\n  수입 +{y.Income}G   지출 -{y.Expense}G\n  판매 {y.Sales}건\n\n" : "") +
                $"<b>최근 {days.Count}일 합계</b>\n  수입 +{wIn}G   지출 -{wOut}G\n  순이익 {(wIn - wOut >= 0 ? "+" : "")}{wIn - wOut}G · 판매 {wSales}건";

            var cm = CustomerManager.Instance;
            if (cm == null) return;
            if (faceCount != cm.Roster.Count)
            {
                faceCount = cm.Roster.Count;
                UiKit.Clear(faces);
                faceRings.Clear();
                foreach (var r in cm.Roster)
                {
                    var cell = UiKit.Rect(r.Name, faces);
                    var ring = UiKit.Round("Face", cell, TownPanelView.TypeColor(r.Type), UiKit.Edge, 3f);
                    ring.rectTransform.At(4, 0, 56, 56);
                    UiKit.Label("Initial", ring.transform, r.Name.Substring(0, 1), 20, UiKit.Parch, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Fill();
                    UiKit.Label("Name", cell, r.Name, 12, UiKit.Light, TextAnchor.MiddleCenter).rectTransform.At(-4, 58, 72, 22);
                    faceRings.Add((r, ring));
                }
            }
            int done = 0;
            foreach (var (r, ring) in faceRings)
            {
                if (r.Satisfied) done++;
                ring.color = r.Satisfied ? new Color32(0xf2, 0xc1, 0x4e, 0xff) : r.Found ? UiKit.Edge : new Color32(0x3a, 0x2a, 0x1a, 0xff);
            }
            faceTitle.text = $"주민 만족 <color=#f2c14e>{done}</color> / {faceRings.Count}  <size=13><color=#cdb78f>(금테 = 만족)</color></size>";
        }
    }
}
