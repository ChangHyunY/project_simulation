namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Building;

    // 화면 아래 가운데 메뉴: [건설] [직원] [연구] [저장]. 마을은 시스템이 생길 때 붙인다.
    public sealed class BottomMenuView : MonoBehaviour
    {
        [SerializeField] private BuildController build;

        private RectTransform bar;
        private StaffPanelView staffPanel;
        private ResearchPanelView researchPanel;
        private SavePanelView savePanel;
        private readonly Dictionary<string, Button> buttons = new();

        public RectTransform Bar => bar;

        private void Awake()
        {
            if (build == null) build = FindFirstObjectByType<BuildController>();

            var root = HudCanvas.Find().Root;
            bar = UiKit.Panel("BottomMenu", root, UiKit.WoodLight, UiKit.Edge).rectTransform
                .Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), Vector2.zero);
            UiKit.Row(bar.gameObject, 8, 6);

            Add("build", "건설", () => { if (build != null) build.SetActive(!build.IsActive); });
            Add("staff", "직원", () =>
            {
                if (staffPanel == null) staffPanel = FindFirstObjectByType<StaffPanelView>();
                if (staffPanel == null) return;
                if (build != null && build.IsActive) build.SetActive(false);
                staffPanel.Toggle();
            });
            Add("research", "연구", () =>
            {
                if (researchPanel == null) researchPanel = FindFirstObjectByType<ResearchPanelView>();
                if (researchPanel == null) return;
                if (build != null && build.IsActive) build.SetActive(false);
                researchPanel.Toggle();
            });
            Add("save", "저장", () =>
            {
                if (savePanel == null) savePanel = FindFirstObjectByType<SavePanelView>();
                if (savePanel == null) return;
                if (build != null && build.IsActive) build.SetActive(false);
                savePanel.Toggle();
            });
        }

        public Button Add(string key, string label, System.Action onClick)
        {
            var b = UiKit.Button(key, bar, UiKit.WoodDark, new Color32(0x5a, 0x3e, 0x25, 0xff), onClick);
            b.GetComponent<RectTransform>().sizeDelta = new Vector2(110, 52);
            var t = UiKit.Label("Label", b.transform, label, 20, UiKit.Parch, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Fill();
            buttons[key] = b;
            return b;
        }

        public void SetOn(string key, bool on)
        {
            if (!buttons.TryGetValue(key, out var b)) return;
            ((Image)b.targetGraphic).color = on ? UiKit.Gold : UiKit.WoodDark;
            b.GetComponentInChildren<Text>().color = on ? UiKit.Ink : UiKit.Parch;
        }

        private void Update()
        {
            if (build != null) SetOn("build", build.IsActive);
            SetOn("staff", staffPanel != null && staffPanel.IsOpen);
            SetOn("research", researchPanel != null && researchPanel.IsOpen);
            SetOn("save", savePanel != null && savePanel.IsOpen);
        }
    }
}
