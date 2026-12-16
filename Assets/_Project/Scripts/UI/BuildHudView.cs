namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Building;
    using Yawha.Core;

    // 건설 모드 화면: 아래쪽 가구 카드 패널과 그 위의 안내 문구 (UI 화면 모음 "건설", "건설 영역 경계")
    public sealed class BuildHudView : MonoBehaviour
    {
        [SerializeField] private BuildController controller;
        [SerializeField] private FacilityManager facilities;
        [SerializeField] private List<FacilityDef> items = new();

        private const int Columns = 8;
        private RectTransform panel;
        private RectTransform hintBox;
        private Text hint;
        private readonly List<(FacilityDef def, Button button, Image image, Text cost)> cards = new();
        private Button demolishButton;

        private void Awake()
        {
            if (controller == null) controller = FindFirstObjectByType<BuildController>();
            if (facilities == null) facilities = FindFirstObjectByType<FacilityManager>();

            var root = HudCanvas.Find().Root;

            panel = UiKit.Panel("BuildPanel", root, UiKit.WoodLight, UiKit.Edge).rectTransform
                .Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 84), Vector2.zero);
            // 카드가 많아지면 여러 줄로 (한 줄 최대 Columns개)
            var grid = panel.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(150, 96);
            grid.spacing = new Vector2(6, 6);
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.childAlignment = TextAnchor.UpperLeft;
            var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            foreach (var def in items)
                if (def != null) AddCard(def);
            AddDemolishCard();
            int count = cards.Count + 1;
            grid.constraintCount = Mathf.Min(Columns, count);
            int rows = (count + Columns - 1) / Columns;

            hintBox = UiKit.Panel("BuildHint", root, UiKit.WoodLight, UiKit.Edge).rectTransform
                .Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 84 + 16 + rows * 102 + 10), new Vector2(760, 40));
            hint = UiKit.Label("Text", hintBox, "", 17, UiKit.Parch, TextAnchor.MiddleCenter);
            hint.rectTransform.Fill(12, 0, 12, 0);

            Show(false);
        }

        private void AddCard(FacilityDef def)
        {
            var b = UiKit.Button(def.Id, panel, UiKit.Parch, UiKit.Edge, () => OnCard(def));
            var rt = b.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(150, 96);

            var name = UiKit.Label("Name", rt, def.DisplayName, 17, UiKit.Ink, TextAnchor.UpperLeft, FontStyle.Bold);
            name.rectTransform.Fill(8, 6, 6, 60);
            var size = Footprint.RotatedSize(def.Size, 0);
            string sizeText = def.IsEdge ? "칸 테두리" : $"{size.x}×{size.y}칸";
            var cost = UiKit.Label("Cost", rt, $"{def.Cost}G · {sizeText}", 14, UiKit.InkSoft, TextAnchor.UpperLeft);
            cost.rectTransform.Fill(8, 32, 6, 36);
            var desc = UiKit.Label("Desc", rt, def.Description, 13, UiKit.InkSoft, TextAnchor.UpperLeft);
            desc.rectTransform.Fill(8, 54, 6, 4);

            cards.Add((def, b, (Image)b.targetGraphic, cost));
        }

        private void AddDemolishCard()
        {
            demolishButton = UiKit.Button("Demolish", panel, UiKit.Demolish, UiKit.Edge, OnDemolish);
            var rt = demolishButton.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(150, 96);
            UiKit.Label("Name", rt, "철거", 17, UiKit.Ink, TextAnchor.UpperLeft, FontStyle.Bold).rectTransform.Fill(8, 6, 6, 60);
            UiKit.Label("Info", rt, "가구를 눌러 철거", 14, UiKit.InkSoft, TextAnchor.UpperLeft).rectTransform.Fill(8, 32, 6, 36);
            UiKit.Label("Desc", rt, "비용 전액 환불", 13, UiKit.InkSoft, TextAnchor.UpperLeft).rectTransform.Fill(8, 54, 6, 4);
        }

        private void OnCard(FacilityDef def)
        {
            if (controller == null) return;
            controller.Select(controller.Selected == def ? null : def);
        }

        private void OnDemolish()
        {
            if (controller == null) return;
            controller.SetDemolishMode(!controller.DemolishMode);
        }

        private void Show(bool on)
        {
            panel.gameObject.SetActive(on);
            hintBox.gameObject.SetActive(on);
        }

        private void Update()
        {
            if (controller == null) return;
            bool on = controller.IsActive;
            if (panel.gameObject.activeSelf != on) Show(on);
            if (!on) return;

            int gold = Wallet.Instance != null ? Wallet.Instance.Gold : int.MaxValue;
            foreach (var (def, _, image, cost) in cards)
            {
                bool selected = controller.Selected == def;
                image.color = selected ? new Color32(0xcf, 0xe9, 0xe2, 0xff) : UiKit.Parch;
                cost.color = def.Cost > gold ? UiKit.Bad : UiKit.InkSoft;
            }
            ((Image)demolishButton.targetGraphic).color = controller.DemolishMode ? UiKit.Bad : UiKit.Demolish;

            hint.text = HintText(out bool warn);
            hint.color = warn ? UiKit.Warn : UiKit.Parch;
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
                    ? $"{t.Def.DisplayName} 철거 · 클릭하면 +{t.Def.Cost}G 환불 · 우클릭 취소"
                    : "철거 · 철거할 가구를 누르세요 · 우클릭 취소";
            }
            if (c.Selected == null) return "건설할 가구를 고르세요 · B 또는 Esc로 닫기";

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
