namespace Yawha.UI
{
    using System;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.UI;

    // 코드로 uGUI를 만드는 도우미. 색은 UI 화면 모음의 다크우드 팔레트를 따른다.
    public static class UiKit
    {
        public static readonly Color Wood = new Color32(0x2a, 0x1d, 0x14, 0xff);
        public static readonly Color WoodLight = new Color32(0x3b, 0x2a, 0x1d, 0xff);
        public static readonly Color WoodDark = new Color32(0x20, 0x16, 0x0f, 0xff);
        public static readonly Color Edge = new Color32(0x6b, 0x4a, 0x2b, 0xff);
        public static readonly Color Parch = new Color32(0xf3, 0xe6, 0xc8, 0xff);
        public static readonly Color ParchDim = new Color32(0xcf, 0xc2, 0xa2, 0xff);
        public static readonly Color Ink = new Color32(0x2a, 0x1d, 0x14, 0xff);
        public static readonly Color InkSoft = new Color32(0x6b, 0x4a, 0x2b, 0xff);
        public static readonly Color Gold = new Color32(0xe0, 0xb0, 0x4a, 0xff);
        public static readonly Color Teal = new Color32(0x2a, 0x9d, 0x84, 0xff);
        public static readonly Color Bad = new Color32(0xe2, 0x60, 0x4f, 0xff);
        public static readonly Color Warn = new Color32(0xff, 0xcf, 0x9a, 0xff);
        public static readonly Color Light = new Color32(0xff, 0xf3, 0xd6, 0xff);
        public static readonly Color Muted = new Color32(0xcd, 0xb7, 0x8f, 0xff);
        public static readonly Color Demolish = new Color32(0xe9, 0xc2, 0xb6, 0xff);

        private static Font font;
        public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        // 테두리 있는 판. 테두리는 Outline으로 그린다.
        public static Image Panel(string name, Transform parent, Color fill, Color? border = null, float borderWidth = 2f)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = fill;
            if (border is Color b)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = b;
                o.effectDistance = new Vector2(borderWidth, -borderWidth);
                var o2 = rt.gameObject.AddComponent<Outline>();
                o2.effectColor = b;
                o2.effectDistance = new Vector2(-borderWidth, borderWidth);
            }
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color,
                                 TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button Button(string name, Transform parent, Color fill, Color border, Action onClick)
        {
            var img = Panel(name, parent, fill, border, 1f);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            c.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            c.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.6f);
            c.colorMultiplier = 1f;
            b.colors = c;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        // 앵커와 위치를 한 번에
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Fill(this RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static HorizontalLayoutGroup Row(GameObject go, float spacing, int pad)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(pad, pad, pad, pad);
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = false;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            var fit = go.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return h;
        }

        public static VerticalLayoutGroup Column(GameObject go, float spacing, int pad, bool fit = true)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            if (fit)
            {
                var f = go.AddComponent<ContentSizeFitter>();
                f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            return v;
        }

        // 레이아웃 그룹 안에서 쓸 크기 (-1이면 그 축은 맡긴다)
        public static T Size<T>(this T c, float width, float height) where T : Component
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
            if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
            if (c.TryGetComponent<RectTransform>(out var rt)) rt.sizeDelta = new Vector2(width >= 0 ? width : rt.sizeDelta.x, height >= 0 ? height : rt.sizeDelta.y);
            return c;
        }

        // 글자가 든 버튼
        public static Button TextButton(string name, Transform parent, string label, int size, Color fill, Color textColor, Action onClick)
        {
            var b = Button(name, parent, fill, new Color32(0x1a, 0x12, 0x0c, 0xff), onClick);
            var t = Label("Label", b.transform, label, size, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Fill(2, 0, 2, 0);
            return b;
        }

        // 가로 막대 (진행도, 인내심)
        public static Image Bar(string name, Transform parent, Color back, Color fill, out Image fillImage)
        {
            var bg = Panel(name, parent, back);
            var f = Panel("Fill", bg.transform, fill);
            f.rectTransform.anchorMin = Vector2.zero;
            f.rectTransform.anchorMax = new Vector2(0f, 1f);
            f.rectTransform.offsetMin = Vector2.zero;
            f.rectTransform.offsetMax = Vector2.zero;
            fillImage = f;
            return bg;
        }

        public static void SetBar(Image fill, float t)
        {
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i).gameObject;
                c.SetActive(false);
                UnityEngine.Object.Destroy(c);
            }
        }


        // ── 1920×1080 시안 좌표(왼쪽 위 기준 x, y, 폭, 높이)를 앵커별로 옮기는 도우미 ──
        public const float RefW = 1920f, RefH = 1080f;

        public static RectTransform TL(this RectTransform rt, float x, float y, float w, float h) =>
            rt.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

        public static RectTransform TR(this RectTransform rt, float x, float y, float w, float h) =>
            rt.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(x + w - RefW, -y), new Vector2(w, h));

        public static RectTransform BL(this RectTransform rt, float x, float y, float w, float h) =>
            rt.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(x, RefH - y - h), new Vector2(w, h));

        public static RectTransform BR(this RectTransform rt, float x, float y, float w, float h) =>
            rt.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(x + w - RefW, RefH - y - h), new Vector2(w, h));

        // 아래 가운데 기준 (화면 폭이 달라도 가운데에 붙는다)
        public static RectTransform BC(this RectTransform rt, float x, float y, float w, float h) =>
            rt.Place(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(x - RefW / 2f, RefH - y - h), new Vector2(w, h));

        // 부모 안에서 왼쪽 위 기준 배치
        public static RectTransform At(this RectTransform rt, float x, float y, float w, float h) => rt.TL(x, y, w, h);

        private static Sprite circle;

        // 동그란 버튼용 원 스프라이트 (코드로 한 번 만든다)
        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "UiCircle" };
                var px = new Color32[n * n];
                float r = n / 2f;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x + 0.5f - r, dy = y + 0.5f - r;
                        float a = Mathf.Clamp01(r - 1f - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
                circle.name = "UiCircle";
                return circle;
            }
        }

        public static Image Round(string name, Transform parent, Color fill, Color? ring = null, float ringWidth = 3f)
        {
            Image outer = null;
            Transform host = parent;
            if (ring is Color rc)
            {
                outer = Rect(name, parent).gameObject.AddComponent<Image>();
                outer.sprite = Circle;
                outer.color = rc;
                host = outer.transform;
            }
            var img = Rect(ring.HasValue ? "Fill" : name, host).gameObject.AddComponent<Image>();
            img.sprite = Circle;
            img.color = fill;
            if (outer != null) img.rectTransform.Fill(ringWidth, ringWidth, ringWidth, ringWidth);
            return outer != null ? outer : img;
        }

        // 글자 버튼을 시안 좌표로 바로 놓기
        public static Button TextButtonAt(string name, Transform parent, string label, int size, Color fill, Color textColor,
                                          Action onClick, float x, float y, float w, float h)
        {
            var b = TextButton(name, parent, label, size, fill, textColor, onClick);
            b.GetComponent<RectTransform>().At(x, y, w, h);
            return b;
        }

        public static void SetButton(Button b, bool on, Color offFill, Color onFill, Color offText, Color onText)
        {
            if (b == null) return;
            ((Image)b.targetGraphic).color = on ? onFill : offFill;
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.color = on ? onText : offText;
        }

        // 화면 전체를 덮는 어두운 바탕 + 빈 곳 클릭 닫기
        public static GameObject Backdrop(string name, Transform parent, float alpha, Action onClick)
        {
            var bg = Panel(name, parent, new Color(0.04f, 0.024f, 0.012f, alpha));
            bg.rectTransform.Fill();
            if (onClick != null)
                Button("Close", bg.transform, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), onClick)
                    .GetComponent<RectTransform>().Fill();
            return bg.gameObject;
        }

        // 세로로 스크롤되는 목록. 돌려준 Content 아래에 줄을 넣는다 (줄마다 Size(-1, 높이)).
        public static RectTransform ScrollList(string name, Transform parent, float spacing, out ScrollRect scroll)
        {
            var view = Panel(name, parent, new Color(0, 0, 0, 0)).rectTransform;
            view.gameObject.AddComponent<RectMask2D>();
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            var content = Rect("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            Column(content.gameObject, spacing, 0);
            scroll.viewport = view;
            scroll.content = content;
            return content;
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        public static bool PointerOverUI() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
