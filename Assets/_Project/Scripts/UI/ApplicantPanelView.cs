namespace Yawha.UI
{
    using UnityEngine;
    using Yawha.Core;
    using Yawha.Staff;

    // 지원자 창 (UI 화면 모음 "지원자"): 입구 옆 지원자 머리 위 ! 를 누르면 열린다.
    // 지원자마다 이름, 직업·특성(마우스를 올리면 효과), 작업별 숙련도 전체. 1명만 고용하거나 [거절]로 모두 돌려보낸다.
    // 고용하거나 거절하면 창이 바로 닫힌다.
    public sealed class ApplicantPanelView : HudModal
    {
        private const float CardW = 330, CardH = 430;

        private RectTransform cardsRoot;
        private UnityEngine.UI.Text nextLabel;
        private int shownVersion = -1;
        private int version;

        protected override string Title => "지원자";
        protected override Vector2 PanelSize => new Vector2(CardW * 3 + 16 * 2 + 32, 600);
        protected override float RefreshSeconds => 1f;

        protected override void Start()
        {
            base.Start();
            var sm = StaffManager.Instance;
            if (sm != null) sm.ApplicantsChanged += OnApplicantsChanged;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            var sm = StaffManager.Instance;
            if (sm != null) sm.ApplicantsChanged -= OnApplicantsChanged;
        }

        private void OnApplicantsChanged()
        {
            version++;
            var sm = StaffManager.Instance;
            if (IsOpen && (sm == null || !sm.HasApplicants)) Show(false);
        }

        protected override void Build(RectTransform body)
        {
            nextLabel = UiKit.Label("Next", body, "", 14, UiKit.Muted, TextAnchor.MiddleRight);
            nextLabel.rectTransform.At(PanelSize.x - 32 - 360, -44, 300, 24);
            cardsRoot = UiKit.Rect("Cards", body).At(0, 0, PanelSize.x - 32, CardH);
            UiKit.TextButtonAt("Reject", body, "거절", 18, UiKit.Bad, UiKit.Light, RejectAll,
                (PanelSize.x - 32) / 2f - 90, CardH + 14, 180, 44);
            Foot.text = "한 주에 1명만 고용할 수 있어요. 한 명을 고용하면 나머지는 떠나요. 그 주가 끝날 때까지 정하지 않으면 모두 떠나요.";
        }

        protected override void Refresh()
        {
            var sm = StaffManager.Instance;
            if (sm == null) return;
            nextLabel.text = $"다음 지원자는 {sm.NextApplicantDay + 1}일차 아침";
            if (shownVersion == version) return;
            shownVersion = version;
            UiKit.Clear(cardsRoot);
            var list = sm.Applicants;
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                var card = UiKit.Panel("Card" + i, cardsRoot, UiKit.Parch, new Color32(0x8a, 0x6a, 0x42, 0xff), 2f).rectTransform
                    .At(i * (CardW + 16), 0, CardW, CardH);
                StaffCardUi.Face(card, m.Color, 14, 10, 56);
                UiKit.Label("Name", card, m.Name, 22, UiKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(78, 22, CardW - 92, 32);
                StaffCardUi.JobAndTraits(card, m, 14, 76, CardW - 28, UiKit.InkSoft, UiKit.Ink);
                UiKit.Panel("Line", card, new Color32(0xb8, 0xa2, 0x7a, 0xff)).rectTransform.At(14, 128, CardW - 28, 1);
                StaffCardUi.SkillGrid(card, m, 14, 136, CardW - 28, UiKit.InkSoft, UiKit.Ink);
                UiKit.TextButtonAt("Hire", card, "고용하기", 18, UiKit.Gold, UiKit.Ink, () => Hire(m), CardW / 2f - 90, CardH - 58, 180, 44);
            }
        }

        private void Hire(StaffMember m)
        {
            var sm = StaffManager.Instance;
            Show(false);
            if (sm != null) sm.Hire(m);
        }

        private void RejectAll()
        {
            var sm = StaffManager.Instance;
            Show(false);
            if (sm != null) sm.RejectAll();
        }

        // ! 를 눌렀을 때
        public void OpenIfAny()
        {
            var sm = StaffManager.Instance;
            if (sm == null || !sm.HasApplicants) return;
            HudWindows.Open(this);
        }
    }
}
