namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Building;

    // 화면 오른쪽 아래: 작은 [오버레이]·[철거] 버튼과 층 전환(3층·2층·1층·지하 1).
    // UI 화면 모음 "상시 HUD · 스케치 배치". 층은 아직 1층만 있어 나머지는 잠김.
    public sealed class BottomMenuView : MonoBehaviour
    {
        [SerializeField] private BuildController build;

        private static readonly string[] OverlayNames = { "구역", "청결", "건설 영역", "아름다움", "손님 동선" };
        private static readonly string[] FloorNames = { "3층", "2층", "1층", "지하 1" };

        private Button overlayButton, demolishButton;
        private RectTransform overlayPopup;
        private BuildAreaView area;
        private readonly List<(int index, Image box, Text check)> overlayRows = new();

        private void Awake()
        {
            if (build == null) build = FindFirstObjectByType<BuildController>();
            area = FindFirstObjectByType<BuildAreaView>();

            var root = HudCanvas.Find().Root;

            overlayButton = Square(root, "Overlay", "오버레이", 0, ToggleOverlay);
            demolishButton = Square(root, "Demolish", "철거", 1, ToggleDemolish);

            for (int i = 0; i < FloorNames.Length; i++)
            {
                bool current = i == 2;
                var b = UiKit.TextButton("Floor_" + i, root, FloorNames[i], 14,
                    current ? UiKit.Gold : UiKit.WoodDark, current ? UiKit.Ink : UiKit.Muted,
                    current ? null : (System.Action)(() => ToastView.Show("층 확장은 이후 단계에서 열려요")));
                b.GetComponent<RectTransform>().BR(1844, 806 + i * 38, 64, 34);
            }

            overlayPopup = UiKit.Panel("OverlayPopup", root, UiKit.WoodLight, UiKit.Edge, 2f).rectTransform.BR(1530, 690, 300, 300);
            UiKit.Label("Title", overlayPopup, "오버레이", 18, UiKit.Parch, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(14, 8, 260, 30);
            for (int i = 0; i < OverlayNames.Length; i++)
            {
                int idx = i;
                bool ready = i == 2;
                var row = UiKit.Button("Row_" + i, overlayPopup, UiKit.Parch, UiKit.Edge, () => OnOverlayRow(idx));
                var rt = row.GetComponent<RectTransform>().At(12, 44 + i * 48, 276, 42);
                var box = UiKit.Panel("Box", rt, UiKit.Parch, UiKit.Ink, 2f);
                box.rectTransform.At(10, 10, 22, 22);
                var check = UiKit.Label("Check", box.transform, "", 16, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                check.rectTransform.Fill();
                UiKit.Label("Name", rt, OverlayNames[i], 16, UiKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(44, 0, 130, 42);
                if (!ready)
                    UiKit.Label("Soon", rt, "준비 중", 13, UiKit.InkSoft, TextAnchor.MiddleRight).rectTransform.At(170, 0, 96, 42);
                overlayRows.Add((i, box, check));
            }
            overlayPopup.gameObject.SetActive(false);
        }

        private static Button Square(RectTransform root, string name, string label, int i, System.Action onClick)
        {
            var b = UiKit.Button(name, root, UiKit.WoodDark, UiKit.Edge, onClick);
            b.GetComponent<RectTransform>().BR(1704 + i * 70, 1006, 62, 62);
            UiKit.Label("Label", b.transform, label, i == 0 ? 13 : 16, UiKit.Parch, TextAnchor.MiddleCenter, FontStyle.Bold)
                .rectTransform.Fill(2, 0, 2, 0);
            return b;
        }

        private void ToggleOverlay() => overlayPopup.gameObject.SetActive(!overlayPopup.gameObject.activeSelf);

        private void OnOverlayRow(int i)
        {
            if (i != 2)
            {
                ToastView.Show($"{OverlayNames[i]} 오버레이는 해당 기능이 생길 때 붙여요");
                return;
            }
            if (area == null) area = FindFirstObjectByType<BuildAreaView>();
            if (area != null) area.Overlay = !area.Overlay;
        }

        private void ToggleDemolish()
        {
            if (build == null) return;
            if (build.DemolishMode)
            {
                build.SetActive(false);
                return;
            }
            HudWindows.CloseAll();
            var info = FindFirstObjectByType<InfoPanelView>();
            if (info != null) info.Clear();
            if (!build.IsActive) build.SetActive(true);
            build.SetDemolishMode(true);
        }

        private void Update()
        {
            bool overlayOpen = overlayPopup.gameObject.activeSelf;
            UiKit.SetButton(overlayButton, overlayOpen, UiKit.WoodDark, UiKit.Gold, UiKit.Parch, UiKit.Ink);
            bool demolish = build != null && build.DemolishMode;
            UiKit.SetButton(demolishButton, demolish, UiKit.WoodDark, UiKit.Bad, UiKit.Parch, UiKit.Parch);

            if (!overlayOpen) return;
            foreach (var (index, box, check) in overlayRows)
            {
                bool on = index == 2 && area != null && area.Overlay;
                check.text = on ? "✓" : "";
                box.color = on ? UiKit.Gold : UiKit.Parch;
            }
        }
    }
}
