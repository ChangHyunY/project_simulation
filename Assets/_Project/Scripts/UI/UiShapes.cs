namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;

    // 코드로 만드는 흰색 도형 스프라이트 (색은 Image.color로 입힌다). 이름별로 한 번만 만든다.
    public static class UiShapes
    {
        private static readonly Dictionary<string, Sprite> cache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => cache.Clear();

        // 0~1 좌표(왼쪽 아래 원점) 다각형. 볼록이 아니어도 된다 (짝홀 규칙).
        public static Sprite Polygon(string name, Vector2[] pts, int res = 64)
        {
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
            var px = new Color32[res * res];
            const int ss = 3;   // 가장자리 부드럽게: 한 픽셀을 3×3으로 나눠 센다
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            var p = new Vector2((x + (sx + 0.5f) / ss) / res, (y + (sy + 0.5f) / ss) / res);
                            if (Inside(pts, p)) hit++;
                        }
                    px[y * res + x] = new Color32(255, 255, 255, (byte)(255 * hit / (ss * ss)));
                }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), 100f);
            s.name = name;
            cache[name] = s;
            return s;
        }

        public static bool Inside(IReadOnlyList<Vector2> poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                var a = poly[i];
                var b = poly[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) c = !c;
            }
            return c;
        }

        // 아래를 가리키는 V (지도에서 지금 있는 마을 표시)
        public static Sprite ChevronDown => Polygon("ChevronDown", new[]
        {
            new Vector2(0.06f, 0.94f), new Vector2(0.36f, 0.94f), new Vector2(0.5f, 0.52f),
            new Vector2(0.64f, 0.94f), new Vector2(0.94f, 0.94f), new Vector2(0.5f, 0.06f),
        });

        // 말풍선 꼬리 (아래로 뾰족)
        public static Sprite TriangleDown => Polygon("TriangleDown", new[]
        {
            new Vector2(0.05f, 0.95f), new Vector2(0.95f, 0.95f), new Vector2(0.5f, 0.05f),
        });

        // 불꽃 한 갈래
        public static Sprite Flame => Polygon("Flame", new[]
        {
            new Vector2(0.5f, 0.02f), new Vector2(0.8f, 0.12f), new Vector2(0.92f, 0.35f), new Vector2(0.85f, 0.6f),
            new Vector2(0.7f, 0.5f), new Vector2(0.66f, 0.78f), new Vector2(0.52f, 0.98f), new Vector2(0.42f, 0.7f),
            new Vector2(0.3f, 0.82f), new Vector2(0.14f, 0.55f), new Vector2(0.1f, 0.3f), new Vector2(0.22f, 0.1f),
        });

        // 도형 + 어두운 테두리 (뒤에 조금 큰 같은 도형을 깐다)
        public static Image Outlined(string name, Transform parent, Sprite sprite, Color fill, Color edge, float edgePx)
        {
            var back = UiKit.Rect(name, parent).gameObject.AddComponent<Image>();
            back.sprite = sprite;
            back.color = edge;
            back.raycastTarget = false;
            var front = UiKit.Rect("Fill", back.transform).gameObject.AddComponent<Image>();
            front.sprite = sprite;
            front.color = fill;
            front.raycastTarget = false;
            front.rectTransform.Fill(edgePx, edgePx, edgePx, edgePx);
            return back;
        }
    }
}
