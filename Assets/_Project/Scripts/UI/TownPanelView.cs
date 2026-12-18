namespace Yawha.UI
{
    using System.Collections.Generic;
    using System.Text;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Customers;

    // 좌상단 [마을] 창: 이 마을 주민 전원을 세로 스크롤 카드로 (UI 화면 모음 "마을 주민").
    // 카드 = 얼굴 · 이름·유형·오는 시간·설명·상태·방문 수 · 만족 목표 3개(✓ ✗ ?)와 지난 방문에서 빠진 것.
    // 만족 → 만남 → 방문 전 순서. 방문 전 주민은 이름·목표가 ??이고 오는 시간만 보인다.
    public sealed class TownPanelView : HudModal
    {
        private const float CardH = 136;
        private static readonly Color CardDone = new Color32(0x33, 0x40, 0x2a, 0xff);
        private static readonly Color CardDoneEdge = new Color32(0x6b, 0x8a, 0x42, 0xff);
        private static readonly Color CardEdge = new Color32(0x5a, 0x3e, 0x25, 0xff);

        private Text summary;
        private RectTransform content;
        private ScrollRect scroll;
        private string shown;

        protected override string Title => "갈대 마을 주민";
        protected override Vector2 PanelSize => new Vector2(900, 760);

        protected override void Build(RectTransform body)
        {
            summary = UiKit.Label("Summary", body, "", 16, UiKit.Light, TextAnchor.MiddleRight);
            summary.supportRichText = true;
            summary.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, 50), new Vector2(520, 36));
            var list = UiKit.ScrollList("List", body, 10, out scroll);
            list.parent.GetComponent<RectTransform>().Fill(0, 0, 0, 0);
            content = list;
            Foot.text = "위아래로 스크롤해요 · 빈 곳을 누르거나 Esc로 닫아요 · 이름·조건은 예시예요";
        }

        // 표시 대상이 바뀔 때만 다시 그린다 (스크롤 위치 유지)
        private static string Signature(CustomerManager cm)
        {
            var sb = new StringBuilder();
            foreach (var r in cm.Roster)
            {
                sb.Append(r.Name).Append(ResidentFaceUi.StateOf(r)).Append(r.InShop ? 1 : 0).Append(r.Visits).Append(r.LastMiss).Append('|');
                foreach (var kv in r.LastResult) sb.Append((int)kv.Key).Append(kv.Value ? 1 : 0);
            }
            return sb.ToString();
        }

        protected override void Refresh()
        {
            var cm = CustomerManager.Instance;
            if (cm == null)
            {
                summary.text = "주민 정보가 없어요";
                return;
            }
            int[] c = new int[3];
            foreach (var r in cm.Roster) c[ResidentFaceUi.StateOf(r)]++;
            summary.text = $"<size=13><color=#cdb78f>만족</color></size> <b><size=20><color=#f2c14e>{c[2]}</color></size></b> " +
                           $"<size=13><color=#cdb78f>/ {cm.Roster.Count} · 만남 {c[1]} · 방문 전 {c[0]}</color></size>";

            var sig = Signature(cm);
            if (sig == shown) return;
            shown = sig;
            UiKit.Clear(content);
            var sorted = new List<Resident>(cm.Roster);
            StableSortByState(sorted, cm.Roster);
            foreach (var r in sorted) Card(r);
        }

        private static void StableSortByState(List<Resident> list, IReadOnlyList<Resident> order)
        {
            list.Clear();
            for (int s = 2; s >= 0; s--)
                foreach (var r in order)
                    if (ResidentFaceUi.StateOf(r) == s) list.Add(r);
        }

        private void Card(Resident r)
        {
            int s = ResidentFaceUi.StateOf(r);
            var bg = UiKit.Panel(r.Name, content, s == 2 ? CardDone : UiKit.Wood, s == 2 ? CardDoneEdge : CardEdge, 1f);
            UiKit.Size(bg, -1, CardH);
            var rt = bg.rectTransform;
            var info = Resident.TypeInfo(r.Type);

            ResidentFaceUi.Face(rt, r, 64, 14, 14);

            // 가운데: 이름·유형, 오는 시간, 설명, 상태 배지
            var name = UiKit.Label("Name", rt, $"<b><size=19>{(s > 0 ? r.Name : "??")}</size></b>  <color=#cdb78f>{info.name}</color>", 14, UiKit.Light);
            name.supportRichText = true;
            name.rectTransform.At(92, 10, 330, 28);
            UiKit.Label("Hours", rt, info.hours, 13, UiKit.Muted).rectTransform.At(92, 38, 330, 20);
            var desc = UiKit.Label("Desc", rt, s > 0 ? r.Desc : "아직 가게에 온 적 없어요.", 13, new Color32(0xe9, 0xd9, 0xb4, 0xff), TextAnchor.UpperLeft);
            desc.rectTransform.At(92, 60, 330, 38);
            var badge = UiKit.Panel("State", rt, ResidentFaceUi.StateColor(r));
            badge.rectTransform.At(92, 102, s == 1 ? 190 : 84, 22);
            UiKit.Label("Text", badge.transform, ResidentFaceUi.StateName(r), 12, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Fill();
            string extra = (r.Visits > 0 ? $"방문 {r.Visits}번" : "") + (r.InShop ? (r.Visits > 0 ? " · " : "") + "<color=#4fd1b5>지금 가게에 있어요</color>" : "");
            var visits = UiKit.Label("Visits", rt, extra, 12, UiKit.Muted);
            visits.supportRichText = true;
            visits.rectTransform.At(s == 1 ? 290 : 186, 102, 220, 22);

            // 오른쪽: 만족 목표
            const float gx = 440;
            var head = UiKit.Label("GoalHead", rt, s == 2 ? "다음 방문 목표 (모두 맞추면 120% 지급)" : "만족 목표", 13, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            head.rectTransform.At(gx, 10, 400, 20);
            float y = 34;
            foreach (var g in r.Goals)
            {
                string mark = s == 0 || !r.LastResult.TryGetValue(g, out var ok) ? "<color=#8a7a5a>?</color>"
                            : ok ? "<color=#5fbf6a>✓</color>" : "<color=#e2604f>✗</color>";
                string label = s == 0 ? (g == Condition.Want ? "??  <size=12><color=#a8916b>원하는 물약</color></size>" : "??")
                             : $"{Resident.ConditionName(g)}  <size=12><color=#a8916b>{Resident.ConditionHint(g)}</color></size>";
                var line = UiKit.Label("Goal", rt, $"<b>{mark}</b>   <color=#fff3d6>{label}</color>", 14, UiKit.Light);
                line.supportRichText = true;
                line.rectTransform.At(gx, y, 420, 22);
                y += 24;
            }
            string note = s == 0 ? "<color=#a8916b>처음 방문하면 목표가 보여요</color>"
                        : r.LastMiss != null ? $"<color=#ff9a8a>지난 방문: {r.LastMiss}</color>"
                        : r.LastResult.Count == 0 ? "<color=#a8916b>첫 방문 결과를 기다리는 중</color>" : "";
            var n = UiKit.Label("Note", rt, note, 12, UiKit.Muted);
            n.supportRichText = true;
            n.rectTransform.At(gx, y + 2, 420, 22);
        }
    }
}
