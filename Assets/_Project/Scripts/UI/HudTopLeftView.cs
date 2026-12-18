namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Core;
    using Yawha.Production;
    using Yawha.Staff;

    // 왼쪽 위 (UI 화면 모음 "상시 HUD · 스케치 배치", 동그란 버튼 · 가운데 시안):
    // 산농원·마을·직원·연구·통계·지도 버튼 줄, 그 아래 소지금 + 창고(접기).
    public sealed class HudTopLeftView : MonoBehaviour
    {
        private const float StoreTile = 50f;

        private static readonly Color FieldFill = new Color32(0x2f, 0x3a, 0x22, 0xff);
        private static readonly Color FieldEdge = new Color32(0x6b, 0x8a, 0x42, 0xff);

        private Text gold, fieldLabel, storeCount;
        private RectTransform money, tiles;
        private Text arrow;
        private bool storageOpen = true;
        private bool fieldView;
        private Vector3 shopPivot;
        private readonly List<(ItemDef item, Text count, GameObject cell)> cells = new();
        private Button fieldButton;
        private readonly Dictionary<string, Button> nav = new();
        private float timer;

        private void Start()
        {
            var root = HudCanvas.Find().Root;

            fieldButton = NavButton(root, "field", "산농원", 0, ToggleField);
            fieldLabel = fieldButton.GetComponentInChildren<Text>();
            ((Image)fieldButton.targetGraphic).color = FieldFill;
            foreach (var o in fieldButton.GetComponents<Outline>()) o.effectColor = FieldEdge;
            nav["town"] = NavButton(root, "town", "마을", 1, () => HudWindows.Toggle<TownPanelView>());
            nav["staff"] = NavButton(root, "staff", "직원", 2, () => HudWindows.Toggle<StaffPanelView>());
            nav["res"] = NavButton(root, "res", "연구", 3, () => HudWindows.Toggle<ResearchPanelView>());
            nav["stats"] = NavButton(root, "stats", "통계", 4, () => HudWindows.Toggle<StatsPanelView>());
            nav["map"] = NavButton(root, "map", "지도", 5, () => HudWindows.Toggle<MapPanelView>());

            money = UiKit.Panel("Money", root, UiKit.WoodLight, UiKit.Edge, 2f).rectTransform;
            money.TL(12, 100, 412, 50);
            var coin = UiKit.Round("Coin", money, new Color32(0xf2, 0xc1, 0x4e, 0xff), UiKit.Ink, 2f).rectTransform;
            coin.At(12, 12, 26, 26);
            UiKit.Label("Cap", money, "소지금", 13, UiKit.Muted).rectTransform.At(46, 10, 60, 30);
            gold = UiKit.Label("Gold", money, "0", 22, new Color32(0xf2, 0xc1, 0x4e, 0xff), TextAnchor.MiddleRight, FontStyle.Bold);
            gold.supportRichText = true;
            gold.rectTransform.At(110, 8, 240, 34);
            var fold = UiKit.Button("Fold", money, UiKit.WoodDark, UiKit.Edge, ToggleStorage);
            fold.GetComponent<RectTransform>().At(370, 10, 30, 30);
            arrow = UiKit.Label("Arrow", fold.transform, "▲", 14, new Color32(0xf2, 0xc1, 0x4e, 0xff), TextAnchor.MiddleCenter, FontStyle.Bold);
            arrow.rectTransform.Fill();

            UiKit.Panel("Line", money, new Color32(0x5a, 0x3e, 0x25, 0xff)).rectTransform.At(12, 54, 388, 1);
            UiKit.Label("StoreCap", money, "창고", 13, UiKit.Muted).rectTransform.At(12, 60, 60, 22);
            storeCount = UiKit.Label("StoreCount", money, "", 12, new Color32(0xa8, 0x91, 0x6b, 0xff), TextAnchor.MiddleRight);
            storeCount.rectTransform.At(200, 60, 200, 22);
            tiles = UiKit.Rect("Tiles", money);
            tiles.At(12, 86, 388, StoreTile);

            var pm = ProductionManager.Instance;
            if (pm != null)
                foreach (var item in pm.Items)
                    if (item != null) cells.Add(Tile(item));
            Layout();

            var w = Wallet.Instance;
            if (w != null) w.GoldChanged += ShowGold;
            ShowGold(w != null ? w.Gold : 0);
            Refresh();
        }

        private void OnDestroy()
        {
            if (Wallet.Instance != null) Wallet.Instance.GoldChanged -= ShowGold;
        }

        private static Button NavButton(RectTransform root, string key, string label, int i, System.Action onClick)
        {
            var b = UiKit.Button(key, root, UiKit.WoodLight, UiKit.Edge, onClick);
            b.GetComponent<RectTransform>().TL(12 + i * 84, 12, 76, 76);
            var mark = UiKit.Round("Mark", b.transform, UiKit.WoodDark, UiKit.Edge, 2f).rectTransform;
            mark.At(20, 8, 36, 36);
            var t = UiKit.Label("Label", b.transform, label, 14, UiKit.Parch, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.At(0, 48, 76, 24);
            var glyph = UiKit.Label("Glyph", mark, label.Substring(0, 1), 18, UiKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            glyph.rectTransform.Fill();
            return b;
        }

        private (ItemDef, Text, GameObject) Tile(ItemDef item)
        {
            var t = UiKit.Panel(item.Id, tiles, UiKit.WoodDark, new Color32(0x5a, 0x3e, 0x25, 0xff), 1f).rectTransform;
            var sw = UiKit.Round("Icon", t, item.Color, UiKit.Ink, 1.5f).rectTransform;
            sw.At(12, 8, 26, 26);
            var name = UiKit.Label("Name", t, item.DisplayName, 9, UiKit.Muted, TextAnchor.LowerLeft);
            name.rectTransform.Fill(3, 0, 3, 1);
            var c = UiKit.Label("Count", t, "0", 13, UiKit.Light, TextAnchor.UpperRight, FontStyle.Bold);
            c.rectTransform.Fill(0, 2, 4, 0);
            return (item, c, t.gameObject);
        }

        // 7칸씩 줄을 채운다. 접으면 소지금 줄만 남는다.
        private void Layout()
        {
            int n = cells.Count;
            const int cols = 7;
            float w = (388 - (cols - 1) * 6) / cols;
            for (int i = 0; i < n; i++)
                ((RectTransform)cells[i].cell.transform).At((i % cols) * (w + 6), (i / cols) * (StoreTile + 6), w, StoreTile);
            int rows = Mathf.Max(1, (n + cols - 1) / cols);
            float h = storageOpen ? 86 + rows * (StoreTile + 6) + 6 : 50;
            money.sizeDelta = new Vector2(412, h);
            tiles.sizeDelta = new Vector2(388, rows * (StoreTile + 6));
            for (int i = 0; i < money.childCount; i++)
            {
                var c = money.GetChild(i);
                if (c.name == "Line" || c.name == "StoreCap" || c.name == "StoreCount" || c.name == "Tiles") c.gameObject.SetActive(storageOpen);
            }
            arrow.text = storageOpen ? "▲" : "▼";
        }

        private void ToggleStorage()
        {
            storageOpen = !storageOpen;
            Layout();
        }

        // 산농원은 아직 따로 된 장면이 없어서, 카메라를 약초밭으로 가는 길 끝으로 옮긴다.
        private void ToggleField()
        {
            var pm = ProductionManager.Instance;
            if (!fieldView && (pm == null || !pm.HerbFieldOpen))
            {
                ToastView.Show("산농원은 아직 열리지 않았어요 · 첫 손님을 응대하면 열려요", LogKind.Production);
                return;
            }
            var cc = FindFirstObjectByType<Yawha.Camera.CameraController>();
            var sm = StaffManager.Instance;
            if (cc == null) return;
            if (!fieldView)
            {
                shopPivot = cc.PivotPosition;
                if (sm != null) cc.FocusOn(sm.TrailEnd);
            }
            else cc.SetPivot(shopPivot);
            fieldView = !fieldView;
            fieldLabel.text = fieldView ? "가게" : "산농원";
        }

        private void ShowGold(int g) => gold.text = $"{g:N0}<size=14><color=#cdb78f> G</color></size>";

        private void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            SetNav("town", IsOpen<TownPanelView>());
            SetNav("staff", IsOpen<StaffPanelView>());
            SetNav("res", IsOpen<ResearchPanelView>());
            SetNav("stats", IsOpen<StatsPanelView>());
            SetNav("map", IsOpen<MapPanelView>());

            var pm = ProductionManager.Instance;
            if (pm == null) return;
            int total = 0;
            foreach (var (item, count, cell) in cells)
            {
                int c = pm.StorageCount(item);
                total += c;
                count.text = c.ToString();
            }
            int free = pm.StorageFree();
            storeCount.text = $"{total} / {total + free}칸";
        }

        private void SetNav(string key, bool on)
        {
            if (nav.TryGetValue(key, out var b)) ((Image)b.targetGraphic).color = on ? new Color32(0x5a, 0x3a, 0x12, 0xff) : UiKit.WoodLight;
        }

        private static bool IsOpen<T>() where T : MonoBehaviour, IHudWindow
        {
            var w = FindFirstObjectByType<T>();
            return w != null && w.IsOpen;
        }
    }
}
