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

        public static bool PointerOverUI() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
