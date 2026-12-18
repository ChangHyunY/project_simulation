namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Customers;

    // 주민 얼굴 동그라미 (마을 주민·통계·지도 창 공용). UI 화면 모음 "주민 명단 띠"의 표시 규칙:
    // 만족 = 금테 + ✓, 만났지만 아직 = 흐린 얼굴, 방문 전 = ??, 밤 손님 방문 전 = 달, 지금 가게 안 = 청록 점.
    public static class ResidentFaceUi
    {
        public static readonly Color Satisfied = new Color32(0x2a, 0x9d, 0x84, 0xff);
        public static readonly Color Met = new Color32(0xa8, 0x91, 0x6b, 0xff);
        public static readonly Color Unknown = new Color32(0x6b, 0x5a, 0x42, 0xff);
        private static readonly Color Ring = new Color32(0xe0, 0xb0, 0x4a, 0xff);
        private static readonly Color Skin = new Color32(0xf0, 0xc9, 0xa0, 0xff);

        public static Color TypeColor(ResidentType t) => t switch
        {
            ResidentType.Farmer => new Color32(0x8a, 0x8a, 0x3a, 0xff),
            ResidentType.Guard => new Color32(0x4a, 0x6a, 0x9a, 0xff),
            _ => new Color32(0x9a, 0x4a, 0x6a, 0xff),
        };

        // 0 방문 전 · 1 만남 · 2 만족
        public static int StateOf(Resident r) => r.Satisfied ? 2 : r.Found ? 1 : 0;

        public static string StateName(Resident r) => StateOf(r) switch
        {
            2 => "만족",
            1 => "만났지만 아직 만족 안 함",
            _ => "아직 방문 전",
        };

        public static Color StateColor(Resident r) => StateOf(r) switch
        {
            2 => Satisfied,
            1 => Met,
            _ => Unknown,
        };

        // parent 안 (x, y)에 지름 size 얼굴을 만든다. 돌려준 RectTransform이 얼굴 전체.
        public static RectTransform Face(Transform parent, Resident r, float size, float x, float y)
        {
            int s = StateOf(r);
            var root = UiKit.Rect("Face_" + r.Name, parent).At(x, y, size, size);

            var ring = UiKit.Round("Ring", root, s == 2 ? Ring : new Color32(0x1a, 0x12, 0x0c, 0xff));
            ring.rectTransform.Fill();
            var bg = UiKit.Round("Bg", ring.transform, s == 0 ? new Color32(0x9c, 0x88, 0x66, 0xff) : new Color32(0xe9, 0xd9, 0xb4, 0xff));
            float rw = Mathf.Max(2f, size * 0.05f);
            bg.rectTransform.Fill(rw, rw, rw, rw);

            if (s == 0)
            {
                var q = UiKit.Label("Unknown", bg.transform, "??", Mathf.RoundToInt(size * 0.34f), new Color32(0xe9, 0xd9, 0xb4, 0xff), TextAnchor.MiddleCenter, FontStyle.Bold);
                q.rectTransform.Fill();
            }
            else
            {
                // 몸통(유형 색) + 얼굴(살색) + 이름 첫 글자
                var body = UiKit.Round("Body", bg.transform, TypeColor(r.Type));
                body.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(size * 0.8f, size * 0.62f));
                var head = UiKit.Round("Head", bg.transform, Skin, new Color32(0x2a, 0x1d, 0x14, 0xff), Mathf.Max(1f, size * 0.03f));
                head.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, size * 0.06f), new Vector2(size * 0.44f, size * 0.44f));
                var init = UiKit.Label("Initial", head.transform, r.Name.Substring(0, 1), Mathf.RoundToInt(size * 0.22f), new Color32(0x2a, 0x1d, 0x14, 0xff), TextAnchor.MiddleCenter, FontStyle.Bold);
                init.rectTransform.Fill();
                if (s == 1)
                {
                    // 아직 만족 안 함: 흐리게
                    var dim = UiKit.Round("Dim", bg.transform, new Color(0.1f, 0.08f, 0.06f, 0.45f));
                    dim.rectTransform.Fill();
                    dim.raycastTarget = false;
                }
            }

            if (s == 2) Badge(root, "✓", Satisfied, size, new Vector2(1, 0));
            if (r.InShop)
            {
                var dot = UiKit.Round("InShop", root, new Color32(0x4f, 0xd1, 0xb5, 0xff), new Color32(0x14, 0x0b, 0x05, 0xff), 2f);
                float d = Mathf.Max(10f, size * 0.24f);
                dot.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(-2, 2), new Vector2(d, d));
            }
            if (s == 0 && r.Type == ResidentType.Guard)
            {
                var moon = UiKit.Label("Night", root, "☾", Mathf.RoundToInt(Mathf.Max(12f, size * 0.28f)), new Color32(0xc8, 0xd4, 0xff, 0xff), TextAnchor.MiddleCenter, FontStyle.Bold);
                moon.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(4, 6), new Vector2(size * 0.4f, size * 0.4f));
            }
            foreach (var g in root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            return root;
        }

        private static void Badge(RectTransform root, string text, Color fill, float size, Vector2 corner)
        {
            float d = Mathf.Max(14f, size * 0.3f);
            var b = UiKit.Round("Badge", root, fill, new Color32(0x14, 0x0b, 0x05, 0xff), 1.5f);
            b.rectTransform.Place(corner, corner, new Vector2(corner.x > 0 ? 3 : -3, corner.y > 0 ? 3 : -3), new Vector2(d, d));
            UiKit.Label("Mark", b.transform, text, Mathf.RoundToInt(d * 0.62f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Fill();
        }
    }
}
