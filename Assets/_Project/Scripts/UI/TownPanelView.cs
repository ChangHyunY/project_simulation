namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Customers;

    // 좌상단 [마을] 창: 이 마을 주민 명단(스크롤)과 주민별 목표(만족 조건). UI 화면 모음 "마을".
    // 지금 명단은 손님 단계의 예시 주민이다. 첫 마을 주민 7명은 주민 데이터 단계에서 맞춘다.
    public sealed class TownPanelView : HudModal
    {
        private static readonly Color Row = new Color32(0xef, 0xe2, 0xc2, 0xff);
        private static readonly Color RowDone = new Color32(0xe3, 0xf1, 0xdc, 0xff);
        private static readonly Color RowUnknown = new Color32(0xdd, 0xd0, 0xae, 0xff);

        private Text summary;
        private RectTransform content;
        private readonly List<(Resident r, Image bg, Text state, Text visits)> rows = new();

        protected override string Title => "마을 · 갈대 마을";
        protected override Vector2 PanelSize => new Vector2(900, 760);

        protected override void Build(RectTransform body)
        {
            summary = UiKit.Label("Summary", body, "", 16, UiKit.Light);
            summary.supportRichText = true;
            summary.rectTransform.At(4, 0, 860, 28);
            var list = UiKit.ScrollList("List", body, 6, out _);
            list.parent.GetComponent<RectTransform>().Fill(0, 36, 0, 0);
            content = list;
            Foot.text = "주민마다 원하는 조건을 모두 한 번 채우면 만족해요 · 이 마을 주민 전원 만족이 목표예요 · 명단은 예시(첫 마을 7명은 주민 데이터 단계에서 맞춰요)";
        }

        protected override void Refresh()
        {
            var cm = CustomerManager.Instance;
            if (cm == null)
            {
                summary.text = "주민 정보가 없어요";
                return;
            }
            if (rows.Count != cm.Roster.Count) Rebuild(cm);

            int done = 0, found = 0;
            foreach (var (r, bg, state, visits) in rows)
            {
                if (r.Satisfied) done++;
                if (r.Found) found++;
                bg.color = r.Satisfied ? RowDone : r.Found ? Row : RowUnknown;
                state.text = r.Satisfied ? "<color=#3f7d4a><b>만족</b></color>"
                           : r.InShop ? "<color=#b5432f><b>가게에 있음</b></color>"
                           : r.Found ? "아직 만족 못 함" : "아직 안 와 봤어요";
                visits.text = r.Visits > 0 ? $"방문 {r.Visits}번" : "";
            }
            summary.text = $"주민 <b>{rows.Count}</b>명 · 만족 <b><color=#f2c14e>{done}</color></b>명 · 가게에 와 본 주민 {found}명";
        }

        private void Rebuild(CustomerManager cm)
        {
            UiKit.Clear(content);
            rows.Clear();
            foreach (var r in cm.Roster)
            {
                var bg = UiKit.Panel(r.Name, content, Row, UiKit.Edge, 1f);
                UiKit.Size(bg, -1, 84);
                var rt = bg.rectTransform;
                var info = Resident.TypeInfo(r.Type);
                var face = UiKit.Round("Face", rt, TypeColor(r.Type), UiKit.Ink, 2f);
                face.rectTransform.At(12, 14, 56, 56);
                UiKit.Label("Initial", face.transform, r.Name.Substring(0, 1), 22, UiKit.Parch, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Fill();
                var nm = UiKit.Label("Name", rt, $"<b>{r.Name}</b>  <size=13>{info.name} · {info.hours}</size>", 18, UiKit.Ink);
                nm.supportRichText = true;
                nm.rectTransform.At(82, 8, 520, 26);
                var goal = UiKit.Label("Goal", rt, $"목표: {Resident.ConditionText(Condition.Want)} · {Resident.ConditionText(info.a)} · {Resident.ConditionText(info.b)}", 13, UiKit.InkSoft, TextAnchor.UpperLeft);
                goal.rectTransform.At(82, 36, 600, 44);
                var state = UiKit.Label("State", rt, "", 15, UiKit.InkSoft, TextAnchor.MiddleRight);
                state.supportRichText = true;
                state.rectTransform.At(660, 10, 180, 26);
                var visits = UiKit.Label("Visits", rt, "", 13, UiKit.InkSoft, TextAnchor.MiddleRight);
                visits.rectTransform.At(660, 42, 180, 24);
                rows.Add((r, bg, state, visits));
            }
        }

        public static Color TypeColor(ResidentType t) => t switch
        {
            ResidentType.Farmer => new Color32(0x6b, 0x8a, 0x42, 0xff),
            ResidentType.Guard => new Color32(0x4a, 0x5a, 0x8a, 0xff),
            _ => new Color32(0x9a, 0x6a, 0x3a, 0xff),
        };
    }
}
