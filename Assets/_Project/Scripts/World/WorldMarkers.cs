namespace Yawha.World
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.UI;

    public enum MarkerKind { Wagon, Merchant, Thief, Fire, Drunk }

    // 월드 위 표시 (UI 화면 모음 "상시 HUD · 스케치 배치"의 월드 상황: 위기 마차·상인·도둑·불·취객).
    // 머리 위 말풍선(아이콘) + 발밑 이름표를 화면 캔버스에 그리고, 대상의 월드 위치를 매 프레임 따라간다.
    // HUD 창보다 아래 캔버스(정렬 5)라 창이 열리면 가려진다.
    public sealed class WorldMarkers : MonoBehaviour
    {
        public sealed class Marker
        {
            internal RectTransform bubble, label, flames;
            internal Transform target;
            internal Vector3 head, foot;
            internal float phase;
            public MarkerKind Kind { get; internal set; }
            public bool Alive => bubble != null || flames != null;
        }

        private static WorldMarkers instance;
        private readonly List<Marker> markers = new();
        private RectTransform root;
        private Camera cam;

        private static readonly Color Ink = new Color32(0x1a, 0x12, 0x0c, 0xff);

        public static WorldMarkers Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<WorldMarkers>();
                    if (instance == null) instance = new GameObject("WorldMarkers").AddComponent<WorldMarkers>();
                }
                return instance;
            }
        }

        private void Awake()
        {
            instance = this;
            var canvas = UiKit.CreateCanvas("WorldMarkerCanvas", 5);
            canvas.transform.SetParent(transform, false);
            root = (RectTransform)canvas.transform;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // head: 말풍선 꼭지가 닿을 월드 점(대상 기준), foot: 이름표 위치
        public Marker Add(MarkerKind kind, Transform target, Vector3 head, Vector3 foot, string label, Action onClick)
        {
            var m = new Marker { Kind = kind, target = target, head = head, foot = foot, phase = UnityEngine.Random.value * 6f };
            if (kind == MarkerKind.Fire) m.flames = Flames(onClick);
            else m.bubble = Bubble(kind, onClick);
            var l = UiKit.Label("Label_" + kind, root, label, 15, UiKit.Parch, TextAnchor.MiddleCenter, FontStyle.Bold);
            var o = l.gameObject.AddComponent<Outline>();
            o.effectColor = new Color32(0x14, 0x0b, 0x05, 0xff);
            o.effectDistance = new Vector2(2, -2);
            l.rectTransform.anchorMin = l.rectTransform.anchorMax = Vector2.zero;
            l.rectTransform.pivot = new Vector2(0.5f, 1f);
            l.rectTransform.sizeDelta = new Vector2(200, 22);
            m.label = l.rectTransform;
            markers.Add(m);
            Place(m);
            return m;
        }

        public void Remove(Marker m)
        {
            if (m == null) return;
            if (m.bubble != null) Destroy(m.bubble.gameObject);
            if (m.flames != null) Destroy(m.flames.gameObject);
            if (m.label != null) Destroy(m.label.gameObject);
            m.bubble = m.flames = m.label = null;
            markers.Remove(m);
        }

        private void LateUpdate()
        {
            for (int i = markers.Count - 1; i >= 0; i--)
            {
                var m = markers[i];
                if (m.target == null) { Remove(m); continue; }
                Place(m);
            }
        }

        private void Place(Marker m)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || root == null) return;
            var canvas = root.GetComponent<Canvas>();
            float k = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            var basePos = m.target.position;
            var h = cam.WorldToScreenPoint(basePos + m.head);
            var f = cam.WorldToScreenPoint(basePos + m.foot);
            bool visible = h.z > 0f;
            float t = Time.unscaledTime + m.phase;

            var top = m.bubble != null ? m.bubble : m.flames;
            if (top != null)
            {
                top.gameObject.SetActive(visible);
                float bob = m.Kind == MarkerKind.Fire ? 0f : Mathf.Abs(Mathf.Sin(t * Mathf.PI / 1.2f)) * 5f;
                top.anchoredPosition = new Vector2(h.x, h.y) / k + new Vector2(0, bob);
                if (m.Kind == MarkerKind.Fire)
                {
                    // 불꽃 깜빡임
                    for (int i = 0; i < top.childCount; i++)
                    {
                        var c = (RectTransform)top.GetChild(i);
                        if (!c.name.StartsWith("Flame")) continue;
                        float s = 1f + 0.08f * Mathf.Sin(t * (9f + i * 2.3f));
                        c.localScale = new Vector3(1f / s, s, 1f);
                        var img = c.GetComponent<Image>();
                        var col = img.color;
                        col.a = 0.8f + 0.2f * Mathf.Sin(t * (6f + i * 1.7f));
                        img.color = col;
                    }
                }
            }
            if (m.label != null)
            {
                m.label.gameObject.SetActive(visible);
                m.label.anchoredPosition = new Vector2(f.x, f.y) / k;
            }
        }

        // 말풍선: 동그라미 + 아래 꼬리, 안에 종류별 아이콘. 누르면 onClick.
        private RectTransform Bubble(MarkerKind kind, Action onClick)
        {
            Color fill = kind switch
            {
                MarkerKind.Wagon => new Color32(0xe2, 0x60, 0x4f, 0xff),
                MarkerKind.Merchant => new Color32(0xf2, 0xc1, 0x4e, 0xff),
                MarkerKind.Thief => new Color32(0x3a, 0x3a, 0x48, 0xff),
                _ => new Color32(0x9a, 0x6a, 0xc0, 0xff),
            };
            var b = UiKit.Button("Bubble_" + kind, root, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), onClick);
            foreach (var o in b.GetComponents<Outline>()) Destroy(o);
            var rt = b.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(56, 70);

            var tail = UiShapes.Outlined("Tail", rt, UiShapes.TriangleDown, fill, Ink, 3f);
            tail.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(20, 18));
            var ring = UiKit.Round("Ring", rt, Ink);
            ring.raycastTarget = false;
            ring.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(56, 56));
            var disc = UiKit.Round("Disc", ring.transform, fill);
            disc.raycastTarget = false;
            disc.rectTransform.Fill(3, 3, 3, 3);
            Icon(kind, disc.rectTransform);
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) if (g.gameObject != rt.gameObject) g.raycastTarget = false;
            return rt;
        }

        private static void Icon(MarkerKind kind, RectTransform host)
        {
            var parch = new Color32(0xf3, 0xe6, 0xc8, 0xff);
            switch (kind)
            {
                case MarkerKind.Wagon:
                    // 지원 요청 표지: 흰 집 + 붉은 !
                    var house = UiKit.Panel("House", host, new Color32(0xff, 0xf3, 0xd6, 0xff), Ink, 1.5f);
                    house.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(22, 20));
                    UiKit.Label("Mark", house.transform, "!", 16, new Color32(0xb5, 0x43, 0x2f, 0xff), TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Fill();
                    break;
                case MarkerKind.Merchant:
                    var coin = UiKit.Round("Coin", host, new Color32(0xe0, 0xb0, 0x4a, 0xff), Ink, 2f);
                    coin.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28, 28));
                    UiKit.Label("G", coin.transform, "G", 15, new Color32(0x5a, 0x3a, 0x12, 0xff), TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Fill();
                    break;
                case MarkerKind.Thief:
                    // 검은 복면 + 두 눈
                    var mask = UiKit.Panel("Mask", host, Ink, parch, 1f);
                    mask.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 13));
                    foreach (var x in new[] { -6f, 6f })
                    {
                        var eye = UiKit.Round("Eye", mask.transform, parch);
                        eye.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(5, 5));
                    }
                    break;
                default:
                    // 초록 술병
                    var neck = UiKit.Panel("Neck", host, new Color32(0x6a, 0xa0, 0x4a, 0xff), Ink, 1f);
                    neck.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 9), new Vector2(7, 9));
                    var bottle = UiKit.Panel("Bottle", host, new Color32(0x6a, 0xa0, 0x4a, 0xff), Ink, 1.5f);
                    bottle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(16, 20));
                    break;
            }
        }

        // 불: 말풍선 대신 불꽃 세 갈래. 누르면 불을 끈다.
        private RectTransform Flames(Action onClick)
        {
            var b = UiKit.Button("Fire", root, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), onClick);
            foreach (var o in b.GetComponents<Outline>()) Destroy(o);
            var rt = b.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(90, 70);
            var cols = new Color[] { new Color32(0xe2, 0x60, 0x4f, 0xff), new Color32(0xf2, 0xc1, 0x4e, 0xff), new Color32(0xe2, 0x60, 0x4f, 0xff) };
            var xs = new[] { -24f, 0f, 24f };
            var hs = new[] { 46f, 62f, 42f };
            for (int i = 0; i < 3; i++)
            {
                var f = UiShapes.Outlined("Flame" + i, rt, UiShapes.Flame, cols[i], new Color32(0x7a, 0x2a, 0x10, 0xff), 2f);
                f.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(xs[i], 0), new Vector2(34, hs[i]));
            }
            return rt;
        }
    }
}
