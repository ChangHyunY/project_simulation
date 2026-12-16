namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Production;

    // 왼쪽 아래 창고 칸: 보관함 공용 재고 + 마지막 칸은 거치대에 진열된 물약 수 (UI 화면 모음 "창고")
    public sealed class StorageStripView : MonoBehaviour
    {
        private RectTransform panel;
        private RectTransform tiles;
        private readonly List<(ItemDef item, Text count)> cells = new();
        private Text displayCount;
        private float timer;

        private void Start()
        {
            var root = HudCanvas.Find().Root;
            panel = UiKit.Panel("Storage", root, UiKit.WoodLight, UiKit.Edge).rectTransform
                .Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 12), new Vector2(10, 10));
            var col = UiKit.Column(panel.gameObject, 4, 8);
            col.childControlWidth = false;
            var fit = panel.GetComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            UiKit.Label("Title", panel, "<b>창고</b> <size=12><color=#cdb78f>보관함 공용 · 진열대 재고 별도</color></size>", 16, UiKit.Light)
                .Size(330, 22).supportRichText = true;

            tiles = UiKit.Rect("Tiles", panel);
            var row = UiKit.Row(tiles.gameObject, 6, 0);
            row.childAlignment = TextAnchor.MiddleLeft;

            var pm = ProductionManager.Instance;
            if (pm != null)
                foreach (var item in pm.Items)
                    if (item != null) cells.Add((item, Tile(item.DisplayName, item.Color)));
            displayCount = Tile("거치대", new Color32(0xc9, 0x8a, 0x5a, 0xff));
            Refresh();
        }

        private Text Tile(string name, Color color)
        {
            var t = UiKit.Panel(name, tiles, UiKit.Parch, UiKit.Edge, 1f).rectTransform;
            t.sizeDelta = new Vector2(70, 64);
            var sw = UiKit.Panel("Swatch", t, color, UiKit.Ink, 1f).rectTransform;
            sw.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-14, -6), new Vector2(24, 24));
            var count = UiKit.Label("Count", t, "0", 18, UiKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            count.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(4, -6), new Vector2(34, 24));
            var label = UiKit.Label("Name", t, name, 11, UiKit.InkSoft, TextAnchor.MiddleCenter);
            label.rectTransform.Fill(2, 34, 2, 2);
            return count;
        }

        private void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            var pm = ProductionManager.Instance;
            if (pm == null) return;
            foreach (var (item, count) in cells) count.text = pm.StorageCount(item).ToString();
            if (displayCount != null) displayCount.text = pm.DisplayCount().ToString();
        }
    }
}
