namespace Yawha.UI
{
    using System.Collections.Generic;
    using System.Text;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Building;
    using Yawha.Production;
    using Yawha.Staff;

    // 시설 클릭 · 주문 창 (오른쪽 아래). 만들 수 있는 품목마다 수량(−/+) 또는 ∞.
    // 위에서부터 차례로 만든다. 완성품 칸이 가득 차면 만들기가 멈춘다. (UI 화면 모음 "시설 클릭 · 주문 창")
    public sealed class DockView : MonoBehaviour
    {
        private RectTransform panel;
        private Text title, now;
        private Image barFill;
        private RectTransform rows;
        private readonly List<(RecipeDef r, Text info, Text qty, Image inf)> rowViews = new();
        private Station station;
        private float timer;

        public Station Current => station;

        private void Start()
        {
            var root = HudCanvas.Find().Root;
            panel = UiKit.Panel("Dock", root, UiKit.Wood, UiKit.Edge, 2f).rectTransform
                .Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 12), new Vector2(440, 10));
            UiKit.Column(panel.gameObject, 6, 12);

            title = UiKit.Label("Title", panel, "", 22, UiKit.Light, TextAnchor.MiddleLeft, FontStyle.Bold).Size(-1, 30);
            var close = UiKit.TextButton("X", title.transform, "✕", 18, UiKit.WoodDark, UiKit.Parch, Close);
            close.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(34, 30));
            now = UiKit.Label("Now", panel, "", 14, UiKit.Parch, TextAnchor.UpperLeft).Size(-1, 40);
            now.supportRichText = true;
            UiKit.Bar("Bar", panel, UiKit.WoodDark, UiKit.Teal, out barFill).Size(-1, 8);
            rows = UiKit.Rect("Rows", panel);
            UiKit.Column(rows.gameObject, 6, 0);
            UiKit.Label("Foot", panel, "빈 곳이나 다른 시설을 누르면 닫혀요 · 위에서부터 차례로 만들어요", 12, UiKit.Muted).Size(-1, 18);
            panel.gameObject.SetActive(false);
        }

        public void Open(Station st)
        {
            station = st;
            panel.gameObject.SetActive(true);
            title.text = st.Name;
            UiKit.Clear(rows);
            rowViews.Clear();
            foreach (var r in st.Def.Recipes)
                if (r != null) AddRow(r);
            Refresh();
        }

        public void Close()
        {
            station = null;
            if (panel != null) panel.gameObject.SetActive(false);
        }

        private void AddRow(RecipeDef r)
        {
            var row = UiKit.Panel("Row_" + r.Id, rows, r.Unlocked ? UiKit.Parch : UiKit.ParchDim, UiKit.Edge, 1f).Size(-1, 70).rectTransform;
            var sw = UiKit.Panel("Icon", row, r.Output != null ? r.Output.Color : Color.gray, UiKit.Ink, 1f).rectTransform;
            sw.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(30, 30));
            var info = UiKit.Label("Info", row, "", 13, UiKit.Ink, TextAnchor.MiddleLeft);
            info.supportRichText = true;
            info.rectTransform.Fill(50, 4, 170, 4);

            if (!r.Unlocked)
            {
                info.text = $"<b><size=15>{r.DisplayName}</size></b>\n연구로 열려요";
                UiKit.Label("Lock", row, "잠김", 14, UiKit.InkSoft, TextAnchor.MiddleRight, FontStyle.Bold).rectTransform.Fill(0, 0, 14, 0);
                rowViews.Add((r, info, null, null));
                return;
            }

            var q = UiKit.Rect("Qty", row).Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(160, 34));
            Small(q, "−", 0, () => Change(r, -1));
            var qtyBox = UiKit.Panel("Box", q, Color.white, UiKit.Ink, 1f).rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(46, 32));
            var qty = UiKit.Label("Text", qtyBox, "", 16, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            qty.rectTransform.Fill();
            Small(q, "+", 86, () => Change(r, +1));
            var infB = Small(q, "∞", 122, () => ToggleInfinite(r));
            rowViews.Add((r, info, qty, (Image)infB.targetGraphic));
        }

        private static Button Small(RectTransform parent, string text, float x, System.Action onClick)
        {
            var b = UiKit.TextButton(text, parent, text, 18, UiKit.WoodLight, UiKit.Light, onClick);
            b.GetComponent<RectTransform>().Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(32, 32));
            return b;
        }

        private void Change(RecipeDef r, int d)
        {
            if (station == null) return;
            var o = station.OrderFor(r);
            int cur = o == null ? 0 : o.IsInfinite ? 0 : o.Remaining;
            station.SetOrder(r, Mathf.Max(0, cur + d));
            Refresh();
        }

        private void ToggleInfinite(RecipeDef r)
        {
            if (station == null) return;
            var o = station.OrderFor(r);
            station.SetOrder(r, o != null && o.IsInfinite ? 0 : ProductionOrder.Infinite);
            Refresh();
        }

        private void Update()
        {
            if (station == null) return;
            if (ProductionManager.Instance == null || ProductionManager.Instance.Get(station.Id) != station)
            {
                Close();
                return;
            }
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.2f;
            Refresh();
        }

        private void Refresh()
        {
            if (station == null) return;
            var pm = ProductionManager.Instance;
            string verb = Jobs.Name(station.Def.WorkType);
            var sb = new StringBuilder();
            if (station.Crafting != null) sb.Append($"<b>{station.Crafting.DisplayName}</b> {verb} 중 · {station.WorkerName}");
            else if (station.ActiveOrder == null) sb.Append("주문이 없어요 · 아래에서 수량이나 ∞를 고르세요");
            else if (station.Output.Free <= 0) sb.Append("<color=#ffcf9a>완성품 칸이 가득 차서 멈췄어요 · 운반을 기다려요</color>");
            else if (!station.Input.Has(station.ActiveOrder.Recipe.Inputs)) sb.Append("재료를 기다리는 중 (운반)");
            else sb.Append($"{verb}할 직원을 기다리는 중");
            sb.Append("\n시설 재료 칸: ");
            bool any = false;
            foreach (var kv in station.Input.Items) { sb.Append($"{kv.Key.DisplayName} {kv.Value} "); any = true; }
            if (!any) sb.Append("비어 있음 ");
            sb.Append($"· 완성품 칸: <b>{station.Output.Total}/{station.Def.OutputLimit}</b>");
            now.text = sb.ToString();
            UiKit.SetBar(barFill, station.Crafting != null ? station.Progress : 0f);

            foreach (var (r, info, qty, inf) in rowViews)
            {
                if (qty == null) continue;
                var line = new StringBuilder();
                line.Append($"<b><size=15>{r.DisplayName}</size></b>  <color=#6b4a2b>창고 {(pm != null ? pm.StorageCount(r.Output) : 0)}</color>\n재료: ");
                for (int i = 0; i < r.Inputs.Count; i++)
                {
                    var ia = r.Inputs[i];
                    if (ia.item == null) continue;
                    if (i > 0) line.Append(" · ");
                    line.Append($"{ia.item.DisplayName} {ia.count} (창고 {(pm != null ? pm.StorageCount(ia.item) : 0)} · 시설 {station.Input.Count(ia.item)})");
                }
                line.Append($"\n1개당 약 {r.Minutes:0}분 (게임 시간)");
                info.text = line.ToString();

                var o = station.OrderFor(r);
                qty.text = o == null ? "0" : o.IsInfinite ? "∞" : o.Remaining.ToString();
                inf.color = o != null && o.IsInfinite ? UiKit.Gold : UiKit.WoodLight;
            }
        }
    }
}
