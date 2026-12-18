namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Staff;

    // 건물 분류 (UI 화면 모음 "상시 HUD · 스케치 배치"의 아래 동그란 버튼). 철거는 오른쪽 아래 버튼으로 뺐다.
    public enum BuildCategory { Basic, Potion, Food, Sell, Rest, Research, Decor }

    // 건설: 화면 아래 가운데 분류별 동그란 버튼(기본·포션·음식·판매·휴식·연구·장식).
    // 누르면 건설 모드가 켜지고 그 분류의 건물 카드가 위에 뜬다. 정보창은 닫힌다.
    // 위 가운데에는 놓기 안내·경고 문구 (UI 화면 모음 "건설", "건설 영역 경계").
    public sealed class BuildHudView : MonoBehaviour
    {
        [SerializeField] private BuildController controller;
        [SerializeField] private FacilityManager facilities;
        [SerializeField] private List<FacilityDef> items = new();

        private static readonly string[] CatNames = { "기본", "포션", "음식", "판매", "휴식", "연구", "장식" };
        private static readonly Color[] CatColors =
        {
            new Color32(0x9a, 0xa0, 0xa8, 0xff), new Color32(0xe2, 0x60, 0x4f, 0xff), new Color32(0xc9, 0x8a, 0x5a, 0xff),
            new Color32(0xe0, 0xb0, 0x4a, 0xff), new Color32(0x6a, 0x7a, 0xc0, 0xff), new Color32(0x4a, 0x8a, 0xd0, 0xff),
            new Color32(0x5f, 0x8a, 0x4a, 0xff),
        };
        private const float X0 = 650f, Step = 90f, Top = 974f;
        private const float CardW = 160f, CardH = 122f;

        private RectTransform hintBox, cardPanel, arrow;
        private Image hintBg;
        private Text hint;
        private readonly List<(BuildCategory cat, Image ring, Image fill, Text label)> catButtons = new();
        private readonly List<(FacilityDef def, Image image, Text cost)> cards = new();
        private BuildCategory? open;

        public IReadOnlyList<FacilityDef> Items => items;

        public static BuildCategory CategoryOf(FacilityDef d)
        {
            if (d == null || d.IsEdge) return BuildCategory.Basic;
            switch (d.Role)
            {
                case FacilityRole.Storage: return BuildCategory.Basic;
                case FacilityRole.Workbench: return d.WorkType == JobType.Cook ? BuildCategory.Food : BuildCategory.Potion;
                case FacilityRole.Table: return BuildCategory.Food;
                case FacilityRole.Display:
                case FacilityRole.Counter: return BuildCategory.Sell;
                case FacilityRole.Bed:
                case FacilityRole.Chair:
                case FacilityRole.Fun: return BuildCategory.Rest;
                case FacilityRole.Research: return BuildCategory.Research;
                default: return d.Category == FacilityCategory.StaffLife ? BuildCategory.Rest : BuildCategory.Decor;
            }
        }

        public static Color CategoryColor(BuildCategory c) => CatColors[(int)c];

        private void Awake()
        {
            if (controller == null) controller = FindFirstObjectByType<BuildController>();
            if (facilities == null) facilities = FindFirstObjectByType<FacilityManager>();

            var root = HudCanvas.Find().Root;

            for (int i = 0; i < CatNames.Length; i++)
            {
                var cat = (BuildCategory)i;
                var holder = UiKit.Rect("Cat_" + cat, root).BC(X0 + i * Step, Top, 80, 98);
                var ring = UiKit.Round("Ring", holder, UiKit.WoodLight, UiKit.Edge, 3f);
                ring.rectTransform.At(4, 0, 72, 72);
                var fill = ring.transform.GetChild(0).GetComponent<Image>();
                var btn = ring.gameObject.AddComponent<Button>();
                btn.targetGraphic = fill;
                btn.onClick.AddListener(() => OnCategory(cat));
                var dot = UiKit.Round("Icon", fill.transform, CatColors[i], UiKit.Ink, 2f);
                dot.rectTransform.At(19, 19, 28, 28);
                dot.raycastTarget = false;
                dot.transform.GetChild(0).GetComponent<Image>().raycastTarget = false;
                var label = UiKit.Label("Label", holder, CatNames[i], 15, UiKit.Parch, TextAnchor.MiddleCenter, FontStyle.Bold);
                label.rectTransform.At(0, 74, 80, 22);
                label.gameObject.AddComponent<Shadow>().effectColor = new Color32(0x14, 0x0b, 0x05, 0xff);
                catButtons.Add((cat, (Image)ring, fill, label));
            }

            cardPanel = UiKit.Panel("BuildCards", root, UiKit.WoodLight, UiKit.Edge, 2f).rectTransform;
            arrow = UiKit.Panel("Arrow", root, UiKit.Edge).rectTransform;
            arrow.localRotation = Quaternion.Euler(0, 0, 45);

            hintBox = UiKit.Panel("BuildHint", root, UiKit.WoodLight, UiKit.Edge).rectTransform
                .Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(760, 40));
            hintBg = hintBox.GetComponent<Image>();
            hint = UiKit.Label("Text", hintBox, "", 17, UiKit.Parch, TextAnchor.MiddleCenter);
            hint.rectTransform.Fill(12, 0, 12, 0);

            ShowCards(null);
        }

        private void OnEnable()
        {
            if (controller != null) controller.ModeChanged += OnMode;
        }

        private void OnDisable()
        {
            if (controller != null) controller.ModeChanged -= OnMode;
        }

        private void OnMode(bool on)
        {
            if (!on) ShowCards(null);
        }

        private void OnCategory(BuildCategory cat)
        {
            if (controller == null) return;
            if (open == cat)
            {
                controller.SetActive(false);
                ShowCards(null);
                return;
            }
            HudWindows.CloseAll();
            var info = FindFirstObjectByType<InfoPanelView>();
            if (info != null) info.Clear();
            if (!controller.IsActive) controller.SetActive(true);
            if (controller.DemolishMode) controller.SetDemolishMode(false);
            if (controller.Selected != null && CategoryOf(controller.Selected) != cat) controller.Select(null);
            ShowCards(cat);
        }

        private void ShowCards(BuildCategory? cat)
        {
            open = cat;
            UiKit.Clear(cardPanel);
            cards.Clear();
            if (cat == null)
            {
                cardPanel.gameObject.SetActive(false);
                arrow.gameObject.SetActive(false);
                return;
            }
            var list = new List<FacilityDef>();
            foreach (var d in items)
                if (d != null && CategoryOf(d) == cat) list.Add(d);

            int n = Mathf.Max(1, list.Count);
            float w = n * (CardW + 8) + 8;
            float cx = X0 + (int)cat * Step + 40;
            float left = Mathf.Clamp(cx - w / 2f, 20f, UiKit.RefW - 12f - w);
            cardPanel.gameObject.SetActive(true);
            cardPanel.BC(left, 812, w, CardH + 16);
            arrow.gameObject.SetActive(true);
            arrow.BC(cx - 9, 942, 18, 18);

            if (list.Count == 0)
            {
                UiKit.Label("Empty", cardPanel, "아직 이 분류의 건물이 없어요", 15, UiKit.Muted, TextAnchor.MiddleCenter).rectTransform.Fill();
                return;
            }
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                var b = UiKit.Button(def.Id, cardPanel, UiKit.Parch, UiKit.Edge, () => OnCard(def));
                var rt = b.GetComponent<RectTransform>().At(8 + i * (CardW + 8), 8, CardW, CardH);
                var ic = UiKit.Round("Icon", rt, CatColors[(int)cat.Value], UiKit.Ink, 2f);
                ic.rectTransform.At(10, 8, 30, 30);
                ic.raycastTarget = false;
                UiKit.Label("Name", rt, def.DisplayName, 16, UiKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(10, 42, CardW - 16, 22);
                var size = Footprint.RotatedSize(def.Size, 0);
                var cost = UiKit.Label("Cost", rt, $"{def.Cost}G · {(def.IsEdge ? "칸 테두리" : $"{size.x}×{size.y}")}", 13, UiKit.InkSoft);
                cost.rectTransform.At(10, 64, CardW - 16, 20);
                UiKit.Label("Desc", rt, def.Description, 11, UiKit.InkSoft, TextAnchor.UpperLeft).rectTransform.At(10, 84, CardW - 16, 34);
                cards.Add((def, (Image)b.targetGraphic, cost));
            }
        }

        private void OnCard(FacilityDef def)
        {
            if (controller == null) return;
            if (!controller.IsActive) controller.SetActive(true);
            controller.Select(controller.Selected == def ? null : def);
        }

        private void Update()
        {
            if (controller == null) return;
            bool on = controller.IsActive;
            hintBox.gameObject.SetActive(on);

            BuildCategory? selCat = controller.Selected != null ? CategoryOf(controller.Selected) : open;
            foreach (var (cat, ring, fill, label) in catButtons)
            {
                bool lit = on && (open == cat || (open == null && selCat == cat));
                fill.color = lit ? UiKit.Gold : UiKit.WoodLight;
                ring.color = lit ? new Color32(0xf6, 0xd2, 0x7a, 0xff) : UiKit.Edge;
                label.color = lit ? new Color32(0xf2, 0xc1, 0x4e, 0xff) : UiKit.Parch;
            }
            if (!on) return;

            int gold = Wallet.Instance != null ? Wallet.Instance.Gold : int.MaxValue;
            foreach (var (def, image, cost) in cards)
            {
                bool selected = controller.Selected == def;
                image.color = selected ? new Color32(0xcf, 0xe9, 0xe2, 0xff) : UiKit.Parch;
                cost.color = def.Cost > gold ? UiKit.Bad : UiKit.InkSoft;
            }

            hint.text = HintText(out bool warn);
            hint.color = warn ? UiKit.Warn : UiKit.Parch;
            hintBg.color = controller.DemolishMode ? new Color32(0x5a, 0x1f, 0x1a, 0xff) : UiKit.WoodLight;
        }

        private string EdgeHint(string name, out bool warn)
        {
            var c = controller;
            warn = false;
            if (!c.HasTarget) return $"{name} · 칸 테두리를 가리키세요 · 우클릭 취소";
            if (c.IsDragging)
            {
                warn = c.EdgeValidCount < c.EdgeLine.Count;
                string extra = warn ? $" · 빨간 {c.EdgeLine.Count - c.EdgeValidCount}칸은 건너뜀 ({ResultText(c.Result, true)})" : "";
                return $"{name} {c.EdgeValidCount}칸 · {c.EdgeValidCount * c.Selected.Cost}G · 버튼을 떼면 놓아요{extra}";
            }
            if (c.Result != PlaceResult.Ok)
            {
                warn = true;
                return ResultText(c.Result, true);
            }
            return $"{name} · 칸 테두리를 누른 채 끌면 이어서 놓아요 · 우클릭 취소";
        }

        private string ResultText(PlaceResult r, bool edge)
        {
            var c = controller;
            return r switch
            {
                PlaceResult.OutOfArea => edge ? "벽과 문은 양쪽 칸이 모두 건설 영역 안이어야 해요" : "건설 영역 밖이에요 · 금색 점선 안에만 지을 수 있어요",
                PlaceResult.Overlap => edge ? "이미 벽이나 문이 있거나 가구 한가운데예요" : "다른 가구나 벽과 겹쳐요",
                PlaceResult.FrontBlocked => "앞면(노란 화살표) 칸이 막혀 있어요 · 직원이 설 칸을 비워 두세요",
                PlaceResult.BlocksFront => "다른 가구의 앞면을 막아요",
                PlaceResult.NotEnoughGold => $"골드가 모자라요 · {c.Selected.Cost}G 필요",
                PlaceResult.BlocksPath => "입구에서 가구 앞까지 가는 길을 막아요",
                _ => r.ToString(),
            };
        }

        private string HintText(out bool warn)
        {
            warn = false;
            var c = controller;
            if (c.DemolishMode)
            {
                var t = c.DemolishTarget;
                return t != null
                    ? $"철거 모드 · {t.Def.DisplayName} 클릭하면 +{t.Def.Cost}G 환불 · 우클릭이나 Esc로 끝내요"
                    : "철거 모드 · 철거할 건물이나 벽을 누르세요 · 우클릭이나 Esc로 끝내요";
            }
            if (c.Selected == null) return "아래 분류에서 지을 건물을 고르세요 · Esc로 닫기";

            string name = c.Selected.DisplayName;
            if (c.IsEdgeMode) return EdgeHint(name, out warn);
            if (!c.HasTarget) return $"{name} · 가게 바닥을 가리키세요 · R 회전 · 우클릭 취소";

            warn = c.Result != PlaceResult.Ok;
            return c.Result == PlaceResult.Ok
                ? $"{name} · 클릭해서 놓기 · R 회전 · 우클릭 취소 · 노란 화살표가 앞면(직원이 서는 쪽)"
                : ResultText(c.Result, false);
        }
    }
}
