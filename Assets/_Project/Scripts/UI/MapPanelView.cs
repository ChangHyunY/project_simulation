namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Customers;

    // 좌상단 [지도] 전체 화면 창: 마을들과 길, 지금 있는 마을에 노란 V. UI 화면 모음 "지도".
    // 마을 정복·이전은 8단계에서 붙인다. 지금은 첫 마을만 열려 있고 나머지는 잠김.
    public sealed class MapPanelView : HudModal
    {
        private static readonly Color Paper = new Color32(0xe9, 0xd9, 0xb4, 0xff);
        private static readonly Color Road = new Color32(0xa8, 0x91, 0x6b, 0xff);
        private static readonly Color Pin = new Color32(0xf2, 0xc1, 0x4e, 0xff);

        // 지도 위 마을 (지도 종이 기준 0~1 좌표). 이름·위치는 예시.
        private static readonly (string name, Vector2 pos, bool open)[] Towns =
        {
            ("갈대 마을", new Vector2(0.22f, 0.62f), true),
            ("다음 마을", new Vector2(0.48f, 0.38f), false),
            ("다음 마을", new Vector2(0.74f, 0.58f), false),
            ("다음 마을", new Vector2(0.62f, 0.18f), false),
        };
        private static readonly (int a, int b)[] Roads = { (0, 1), (1, 2), (1, 3) };

        private Text status;

        protected override string Title => "지도";
        protected override bool FullScreen => true;
        protected override float RefreshSeconds => 1f;

        protected override void Build(RectTransform body)
        {
            var paper = UiKit.Panel("Paper", body, Paper, UiKit.Edge, 2f).rectTransform;
            paper.Fill(0, 0, 360, 0);
            var map = UiKit.Rect("Map", paper);
            map.Fill(20, 20, 20, 20);

            foreach (var (a, b) in Roads) Line(map, Towns[a].pos, Towns[b].pos);
            for (int i = 0; i < Towns.Length; i++)
            {
                var (name, pos, open) = Towns[i];
                var node = UiKit.Rect("Town" + i, map);
                node.anchorMin = node.anchorMax = pos;
                node.pivot = new Vector2(0.5f, 0.5f);
                node.anchoredPosition = Vector2.zero;
                node.sizeDelta = new Vector2(160, 120);
                var dot = UiKit.Round("Dot", node, open ? new Color32(0x6b, 0x8a, 0x42, 0xff) : new Color32(0x9a, 0x8a, 0x6a, 0xff), UiKit.Ink, 3f);
                dot.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(54, 54));
                UiKit.Label("Name", node, open ? name : name + "\n(잠김)", 17, UiKit.Ink, TextAnchor.UpperCenter, FontStyle.Bold)
                    .rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, 30), new Vector2(160, 44));
                if (i == 0)
                {
                    var v = UiKit.Label("Here", node, "V", 40, Pin, TextAnchor.LowerCenter, FontStyle.Bold);
                    v.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, -22), new Vector2(60, 50));
                    var sh = v.gameObject.AddComponent<Outline>();
                    sh.effectColor = UiKit.Ink;
                    sh.effectDistance = new Vector2(2, -2);
                }
            }

            var side = UiKit.Panel("Side", body, UiKit.WoodLight, UiKit.Edge, 2f).rectTransform;
            side.anchorMin = new Vector2(1, 0);
            side.anchorMax = new Vector2(1, 1);
            side.pivot = new Vector2(1, 1);
            side.offsetMin = new Vector2(-340, 0);
            side.offsetMax = Vector2.zero;
            UiKit.Label("Title", side, "갈대 마을", 22, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform
                .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(300, 32));
            status = UiKit.Label("Status", side, "", 15, UiKit.Light, TextAnchor.UpperLeft);
            status.supportRichText = true;
            status.rectTransform.Fill(16, 54, 16, 16);

            Foot.text = "<color=#f2c14e>V</color> 지금 있는 마을 · 주민을 모두 만족시키면 다음 마을로 옮길 수 있어요(마을 이전은 이후 단계) · 마을 이름·위치는 예시";
        }

        private static void Line(RectTransform map, Vector2 a, Vector2 b)
        {
            var img = UiKit.Panel("Road", map, Road);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = (a + b) / 2f;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            // 길이·각도는 지도 크기를 알아야 해서 LateUpdate 대신 RoadLine이 맞춘다
            var line = img.gameObject.AddComponent<RoadLine>();
            line.Set(map, a, b);
        }

        protected override void Refresh()
        {
            var cm = CustomerManager.Instance;
            int done = 0, total = 0;
            if (cm != null)
                foreach (var r in cm.Roster) { total++; if (r.Satisfied) done++; }
            status.text =
                $"<b>지금 있는 마을</b>\n\n주민 만족 <color=#f2c14e><b>{done}</b></color> / {total}\n\n" +
                "<color=#cdb78f>주민을 모두 만족시키면 이 마을을 정복한 것으로 보고, 다음 마을로 가게를 옮길 수 있어요.\n\n" +
                "옮기면 빈 건물에서 다시 시작해요.</color>";
        }

        // 두 점(지도 0~1 좌표)을 잇는 막대. 지도 크기가 바뀌면 다시 맞춘다.
        private sealed class RoadLine : MonoBehaviour
        {
            private RectTransform map;
            private Vector2 a, b;
            private Vector2 lastSize;

            public void Set(RectTransform m, Vector2 pa, Vector2 pb)
            {
                map = m;
                a = pa;
                b = pb;
                lastSize = Vector2.zero;
            }

            private void LateUpdate()
            {
                if (map == null) return;
                var size = map.rect.size;
                if (size == lastSize) return;
                lastSize = size;
                var d = new Vector2((b.x - a.x) * size.x, (b.y - a.y) * size.y);
                var rt = (RectTransform)transform;
                rt.sizeDelta = new Vector2(d.magnitude, 10);
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
        }
    }
}
