namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Customers;

    // 좌상단 [지도] 전체 화면 창 (UI 화면 모음 "마을 (월드 지도)").
    // 바다 위 대륙 한 장에 마을 7곳과 길. 지금 있는 마을은 금색 원 위에 노란 V가 통통 튄다.
    // 마을을 누르면 오른쪽에 그 마을 정보: 지금 마을은 주민 만족과 주민 얼굴, 잠긴 마을은 여는 조건.
    // 마을 정복·이전은 8단계에서 붙인다. 지금은 첫 마을만 열려 있다. 이름·위치·특산 약초는 예시.
    public sealed class MapPanelView : HudModal
    {
        // 지도 좌표계 = 화면 모음 SVG viewBox (-40 -30 900 500), y는 아래로
        private const float VX = -40, VY = -30, VW = 900, VH = 500;

        private sealed class Town
        {
            public string Id, Name, Sub, Herb;
            public Vector2 Pos;
            public bool Current;
            public int Residents;   // 잠긴 마을의 주민 수 (지금 마을은 명단 수)
        }

        private static readonly Town[] Towns =
        {
            new Town { Id = "reed", Name = "갈대 마을", Pos = new(250, 330), Current = true, Herb = "은빛잎 · 이슬풀", Sub = "작은 강가 마을 · 첫 마을" },
            new Town { Id = "forest", Name = "은빛 숲 마을", Pos = new(370, 220), Herb = "달빛꽃", Sub = "숲속 마을 · 지하 재배실 해금", Residents = 9 },
            new Town { Id = "port", Name = "항구 도시 벨로", Pos = new(140, 180), Herb = "바다 이끼", Sub = "바닷가 무역 도시", Residents = 12 },
            new Town { Id = "mine", Name = "광산 마을", Pos = new(520, 150), Herb = "황금버섯", Sub = "산속 광산 · 2·3층 해금", Residents = 9 },
            new Town { Id = "oasis", Name = "모래 오아시스", Pos = new(560, 350), Herb = "붉은뿌리", Sub = "사막 끝 오아시스", Residents = 8 },
            new Town { Id = "snow", Name = "설산 마을", Pos = new(430, 70), Herb = "서리꽃", Sub = "눈 덮인 고원", Residents = 7 },
            new Town { Id = "capital", Name = "왕도 에델", Pos = new(660, 240), Herb = "—", Sub = "왕국의 수도 · 마지막 마을", Residents = 15 },
        };

        private static readonly (string a, string b)[] Roads =
        {
            ("reed", "forest"), ("reed", "port"), ("forest", "mine"), ("forest", "oasis"),
            ("mine", "snow"), ("mine", "capital"), ("oasis", "capital"), ("port", "forest"),
        };

        private static readonly Color Ink = new Color32(0x2a, 0x1d, 0x14, 0xff);
        private static readonly Color RoadColor = new Color32(0x8a, 0x6a, 0x42, 0xff);
        private static readonly Color CurFill = new Color32(0xe0, 0xb0, 0x4a, 0xff);
        private static readonly Color LockFill = new Color32(0x9c, 0x88, 0x66, 0xff);
        private static readonly Color SelRing = new Color32(0xe2, 0x60, 0x4f, 0xff);
        private static Texture2D landTex;

        private RectTransform area, map, side;
        private RectTransform chevron;
        private float chevronY;
        private readonly Dictionary<string, Image> rings = new();
        private string sel = "reed";
        private string sideShown;
        private Vector2 lastArea;

        protected override string Title => "에델 왕국 지도";
        protected override bool FullScreen => true;
        protected override float RefreshSeconds => 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => landTex = null;

        protected override void Build(RectTransform body)
        {
            // 제목 옆 안내와 돌아가기 버튼 (머리 줄 안)
            var hint = UiKit.Label("Hint", body, "마을을 눌러 정보를 확인하세요", 14, UiKit.Muted);
            hint.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(230, 52), new Vector2(500, 36));
            var back = UiKit.TextButton("Return", body, "가게로 돌아가기", 16, UiKit.Teal, Color.white, () => Show(false));
            back.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-62, 56), new Vector2(170, 40));

            area = UiKit.Panel("Area", body, new Color32(0x5f, 0x8f, 0xa3, 0xff)).rectTransform;
            area.Fill(0, 0, 0, 0);
            area.gameObject.AddComponent<RectMask2D>();

            map = UiKit.Rect("Map", area);
            map.anchorMin = map.anchorMax = map.pivot = new Vector2(0.5f, 0.5f);
            map.anchoredPosition = Vector2.zero;
            map.sizeDelta = new Vector2(VW, VH);
            var land = map.gameObject.AddComponent<RawImage>();
            land.texture = LandTexture();
            land.raycastTarget = false;

            foreach (var (a, b) in Roads) DashedRoad(Find(a).Pos, Find(b).Pos);
            foreach (var t in Towns) TownNode(t);
            Compass();

            side = UiKit.Panel("Side", body, UiKit.Wood, UiKit.Edge, 2f).rectTransform;
            side.anchorMin = new Vector2(1, 0);
            side.anchorMax = new Vector2(1, 1);
            side.pivot = new Vector2(1, 1);
            side.offsetMin = new Vector2(-380, 10);
            side.offsetMax = new Vector2(-10, -10);

            Foot.text = "<color=#f2c14e>V</color> 지금 있는 마을 · 앞 마을 주민을 모두 만족시키면 길이 열려요(마을 이전은 이후 단계) · 마을 이름·위치·특산 약초는 예시";
        }

        private static Town Find(string id)
        {
            foreach (var t in Towns) if (t.Id == id) return t;
            return Towns[0];
        }

        // 지도 좌표 → map 안 위치 (pivot 가운데, y 위로)
        private static Vector2 P(Vector2 v) => new(v.x - VX - VW / 2f, -(v.y - VY - VH / 2f));

        private void DashedRoad(Vector2 a, Vector2 b)
        {
            var pa = P(a);
            var pb = P(b);
            var d = pb - pa;
            float len = d.magnitude;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (float s = 0; s < len; s += 13f)
            {
                float l = Mathf.Min(7f, len - s);
                var img = UiKit.Panel("Dash", map, RoadColor);
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = pa + d.normalized * s;
                rt.sizeDelta = new Vector2(l, 3f);
                rt.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        private void TownNode(Town t)
        {
            float r = t.Current ? 16f : 12f;
            var node = UiKit.Button("Town_" + t.Id, map, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), () => { sel = t.Id; SyncRings(); BuildSide(); });
            var rt = node.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = P(t.Pos) + new Vector2(0, -8);
            rt.sizeDelta = new Vector2(120, 64);

            var ring = UiKit.Round("Ring", rt, Ink);
            ring.raycastTarget = false;
            ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(r * 2 + 4, r * 2 + 4));
            var fill = UiKit.Round("Fill", ring.transform, t.Current ? CurFill : LockFill);
            fill.raycastTarget = false;
            fill.rectTransform.Fill(2, 2, 2, 2);
            rings[t.Id] = ring;

            if (!t.Current) Padlock(fill.rectTransform);

            var name = UiKit.Label("Name", rt, t.Name, 15, Ink, TextAnchor.UpperCenter, FontStyle.Bold);
            name.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, 8 - r - 2), new Vector2(160, 22));
            var o = name.gameObject.AddComponent<Outline>();
            o.effectColor = UiKit.Parch;
            o.effectDistance = new Vector2(1.5f, -1.5f);

            if (t.Current)
            {
                var v = UiShapes.Outlined("Here", map, UiShapes.ChevronDown, new Color32(0xf2, 0xc1, 0x4e, 0xff), Ink, 2.5f);
                chevron = v.rectTransform;
                chevron.anchorMin = chevron.anchorMax = new Vector2(0.5f, 0.5f);
                chevron.pivot = new Vector2(0.5f, 0f);
                chevronY = P(t.Pos).y + r + 8;
                chevron.anchoredPosition = new Vector2(P(t.Pos).x, chevronY);
                chevron.sizeDelta = new Vector2(30, 30);
            }
        }

        // 작은 자물쇠 (몸통 + 고리)
        private static void Padlock(RectTransform host)
        {
            var hook = UiKit.Round("Hook", host, Ink);
            hook.raycastTarget = false;
            hook.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(9, 9));
            var hole = UiKit.Round("Hole", hook.transform, LockFill);
            hole.raycastTarget = false;
            hole.rectTransform.Fill(2, 2, 2, 2);
            var body = UiKit.Panel("Body", host, Ink);
            body.raycastTarget = false;
            body.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(11, 8));
        }

        private void Compass()
        {
            var c = UiKit.Round("Compass", map, UiKit.Parch, UiKit.Edge, 2f);
            c.raycastTarget = false;
            c.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), P(new Vector2(40, 400)), new Vector2(44, 44));
            var needle = UiKit.Panel("Needle", c.transform, new Color32(0x8a, 0x2f, 0x2a, 0xff));
            needle.raycastTarget = false;
            needle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 34));
            UiKit.Label("N", c.transform, "N", 12, Ink, TextAnchor.MiddleCenter, FontStyle.Bold)
                .rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 2), new Vector2(20, 16));
        }

        private void SyncRings()
        {
            foreach (var kv in rings)
            {
                bool on = kv.Key == sel;
                kv.Value.color = on ? SelRing : Ink;
                var fill = kv.Value.transform.GetChild(0) as RectTransform;
                float w = on ? 4f : 2f;
                fill.offsetMin = new Vector2(w, w);
                fill.offsetMax = new Vector2(-w, -w);
            }
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            // 지도를 화면에 꽉 채우기 (비율 유지, 넘치는 쪽은 자름)
            var size = area.rect.size;
            if (size != lastArea && size.x > 0)
            {
                lastArea = size;
                float k = Mathf.Max(size.x / VW, size.y / VH);
                map.localScale = new Vector3(k, k, 1f);
            }
            if (chevron != null)
                chevron.anchoredPosition = new Vector2(chevron.anchoredPosition.x, chevronY + Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI / 1.2f)) * 5f);
        }

        protected override void Refresh()
        {
            SyncRings();
            BuildSide();
        }

        private void BuildSide()
        {
            var t = Find(sel);
            var cm = CustomerManager.Instance;
            var sig = new System.Text.StringBuilder(sel);
            if (t.Current && cm != null)
                foreach (var r in cm.Roster) sig.Append(ResidentFaceUi.StateOf(r)).Append(r.InShop ? 1 : 0);
            if (sig.ToString() == sideShown) return;
            sideShown = sig.ToString();

            UiKit.Clear(side);
            var list = UiKit.ScrollList("Scroll", side, 6, out _);
            list.parent.GetComponent<RectTransform>().Fill(14, 12, 14, 12);
            Line(list, $"<b>{t.Name}</b>", 22, UiKit.Gold, 32);

            if (!t.Current)
            {
                Line(list, t.Sub, 13, UiKit.Muted, 20);
                Line(list, "아직 갈 수 없어요. 앞 마을의 주민을 모두 만족시키면 길이 열려요.", 14, UiKit.Parch, 44);
                Line(list, $"특산 약초: {t.Herb}", 14, UiKit.Parch, 22);
                Line(list, $"이 마을의 주민 · 발견 0/{t.Residents}", 14, UiKit.Gold, 26);
                var grid = Grid(list, t.Residents);
                for (int i = 0; i < t.Residents; i++) UnknownFace(grid, "정복하면 만날 수 있어요");
                return;
            }

            int total = cm != null ? cm.Roster.Count : 0, done = 0, found = 0;
            if (cm != null) foreach (var r in cm.Roster) { if (r.Satisfied) done++; if (r.Found) found++; }
            Line(list, $"지금 있는 곳 · {t.Sub} · 주민 {total}명", 13, UiKit.Muted, 36);
            var row = UiKit.Rect("Sat", list);
            UiKit.Size(row, -1, 34);
            UiKit.Label("L", row, "만족한 주민", 13, UiKit.Parch).rectTransform.At(0, 0, 200, 18);
            UiKit.Label("R", row, $"{done}/{total}", 13, UiKit.Light, TextAnchor.MiddleRight, FontStyle.Bold).rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(100, 18));
            var bar = UiKit.Bar("Bar", row, UiKit.WoodDark, new Color32(0x5f, 0xbf, 0x6a, 0xff), out var fill);
            bar.rectTransform.anchorMin = new Vector2(0, 0);
            bar.rectTransform.anchorMax = new Vector2(1, 0);
            bar.rectTransform.pivot = new Vector2(0.5f, 0);
            bar.rectTransform.anchoredPosition = new Vector2(0, 4);
            bar.rectTransform.sizeDelta = new Vector2(0, 8);
            UiKit.SetBar(fill, total > 0 ? (float)done / total : 0f);

            Line(list, $"이 마을의 주민 · 발견 {found}/{total}", 14, UiKit.Gold, 26);
            if (cm != null)
            {
                var grid = Grid(list, total);
                foreach (var r in cm.Roster)
                {
                    if (!r.Found) { UnknownFace(grid, Resident.TypeInfo(r.Type).to == 6 ? "아직 가게에 온 적 없어요 · 밤에 와요" : "아직 가게에 온 적 없어요"); continue; }
                    var card = Card(grid);
                    ResidentFaceUi.Face(card, r, 52, 49, 8);
                    var info = Resident.TypeInfo(r.Type);
                    var goals = new List<string>();
                    for (int i = 1; i < r.Goals.Count; i++) goals.Add(Resident.ConditionName(r.Goals[i]));
                    var txt = UiKit.Label("Text", card, $"<b>{r.Name}</b> <size=11><color=#6b4a2b>{info.name}</color></size>\n<size=11>{info.hours.Split('·')[1].Trim()}\n좋아함: {string.Join(", ", goals)}</size>", 13, UiKit.Ink, TextAnchor.UpperCenter);
                    txt.supportRichText = true;
                    txt.rectTransform.Fill(4, 64, 4, 2);
                }
            }
            Line(list, $"특산 약초: {t.Herb}", 13, UiKit.Parch, 24);
        }

        private static void Line(RectTransform list, string text, int size, Color color, float h)
        {
            var l = UiKit.Label("Line", list, text, size, color, TextAnchor.UpperLeft);
            l.supportRichText = true;
            UiKit.Size(l, -1, h);
        }

        private static RectTransform Grid(RectTransform list, int count)
        {
            var g = UiKit.Rect("Faces", list);
            int rows = (count + 1) / 2;
            UiKit.Size(g, -1, rows * 154 + 4);
            var grid = g.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(150, 148);
            grid.spacing = new Vector2(8, 6);
            return g;
        }

        private static RectTransform Card(RectTransform grid) =>
            UiKit.Panel("Card", grid, UiKit.Parch, UiKit.Edge, 2f).rectTransform;

        private static void UnknownFace(RectTransform grid, string note)
        {
            var card = UiKit.Panel("Unknown", grid, new Color32(0xcf, 0xc2, 0xa2, 0xff), UiKit.Edge, 2f).rectTransform;
            var face = UiKit.Round("Face", card, new Color32(0x9c, 0x88, 0x66, 0xff));
            face.rectTransform.At(49, 8, 52, 52);
            UiKit.Label("Q", face.transform, "??", 17, new Color32(0xe9, 0xd9, 0xb4, 0xff), TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Fill();
            UiKit.Label("Name", card, "??", 14, new Color32(0x6b, 0x5a, 0x40, 0xff), TextAnchor.UpperCenter, FontStyle.Bold).rectTransform.Fill(4, 64, 4, 60);
            UiKit.Label("Note", card, note, 11, UiKit.InkSoft, TextAnchor.UpperCenter).rectTransform.Fill(6, 86, 6, 2);
        }

        // ── 대륙 그림 (한 번만 굽는다): 바다 물결, 양피지 땅과 테두리, 산, 숲, 사막, 강 ──
        private static Texture2D LandTexture()
        {
            if (landTex != null) return landTex;
            const int W = (int)VW, H = (int)VH;
            var coast = Coast();
            var inside = new bool[W * H];
            var xs = new List<float>();
            for (int py = 0; py < H; py++)
            {
                float y = VY + py + 0.5f;
                xs.Clear();
                for (int i = 0, j = coast.Count - 1; i < coast.Count; j = i++)
                {
                    var a = coast[i];
                    var b = coast[j];
                    if ((a.y > y) != (b.y > y)) xs.Add((b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x);
                }
                xs.Sort();
                for (int k = 0; k + 1 < xs.Count; k += 2)
                {
                    int x0 = Mathf.Max(0, Mathf.CeilToInt(xs[k] - VX - 0.5f));
                    int x1 = Mathf.Min(W - 1, Mathf.FloorToInt(xs[k + 1] - VX - 0.5f));
                    for (int px = x0; px <= x1; px++) inside[py * W + px] = true;
                }
            }

            Color32 water = new Color32(0x6f, 0x9f, 0xb2, 0xff), wave = new Color32(0x8f, 0xb8, 0xc8, 0xff);
            Color32 paper = new Color32(0xe9, 0xd9, 0xb4, 0xff), dot = new Color32(0xd6, 0xc3, 0x9c, 0xff), edge = new Color32(0x6b, 0x4a, 0x2b, 0xff);
            var px32 = new Color32[W * H];
            for (int py = 0; py < H; py++)
                for (int px = 0; px < W; px++)
                {
                    int i = py * W + px;
                    float x = VX + px, y = VY + py;
                    Color32 c;
                    if (inside[i])
                    {
                        bool border = false;
                        for (int d = 1; d <= 2 && !border; d++)
                            border = !In(inside, px - d, py, W, H) || !In(inside, px + d, py, W, H) || !In(inside, px, py - d, W, H) || !In(inside, px, py + d, W, H);
                        c = border ? edge : (Mathf.Repeat(x, 8f) < 1.4f && Mathf.Repeat(y, 8f) < 1.4f ? dot : paper);
                    }
                    else
                    {
                        float wy = Mathf.Repeat(y, 20f) - 12f + 3f * Mathf.Sin(x / 20f * Mathf.PI * 2f) * 0.6f;
                        c = Mathf.Abs(wy) < 0.8f ? wave : water;
                    }
                    px32[(H - 1 - py) * W + px] = c;   // 텍스처는 아래가 0
                }

            // 사막, 강, 숲, 산
            Blob(px32, W, H, new Vector2(625, 392), new Vector2(40, 14), new Color32(0xe8, 0xcf, 0x8a, 0xff));
            for (float t = 0; t <= 1f; t += 0.005f)
            {
                var p = Bezier(new Vector2(200, 422), new Vector2(230, 385), new Vector2(240, 355), new Vector2(250, 335), t);
                Blob(px32, W, H, p, new Vector2(3, 3), water);
            }
            foreach (var f in new[] { new Vector2(330, 255), new Vector2(395, 262), new Vector2(410, 232), new Vector2(325, 225), new Vector2(345, 195) })
            {
                Blob(px32, W, H, f, new Vector2(10, 10), new Color32(0x3a, 0x5a, 0x2a, 0xff));
                Blob(px32, W, H, f, new Vector2(8.5f, 8.5f), new Color32(0x5f, 0x8a, 0x4a, 0xff));
            }
            foreach (var m in new[] { new Vector2(430, 100), new Vector2(470, 118), new Vector2(505, 128), new Vector2(548, 122), new Vector2(395, 118) })
            {
                Tri(px32, W, H, m + new Vector2(-18, 14), m + new Vector2(18, 14), m + new Vector2(0, -14), edge, 1.5f);
                Tri(px32, W, H, m + new Vector2(-18, 14), m + new Vector2(18, 14), m + new Vector2(0, -14), new Color32(0x9c, 0x88, 0x66, 0xff), 0f);
                Tri(px32, W, H, m + new Vector2(-6, -5), m + new Vector2(6, -5), m + new Vector2(0, -14), new Color32(0xff, 0xff, 0xff, 0xff), 0f);
            }

            landTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "WorldMap" };
            landTex.SetPixels32(px32);
            landTex.Apply();
            return landTex;
        }

        private static bool In(bool[] inside, int x, int y, int w, int h) => x >= 0 && y >= 0 && x < w && y < h && inside[y * w + x];

        private static void Set(Color32[] px, int w, int h, float x, float y, Color32 c)
        {
            int ix = Mathf.FloorToInt(x - VX), iy = Mathf.FloorToInt(y - VY);
            if (ix < 0 || iy < 0 || ix >= w || iy >= h) return;
            px[(h - 1 - iy) * w + ix] = c;
        }

        private static void Blob(Color32[] px, int w, int h, Vector2 c, Vector2 r, Color32 col)
        {
            for (float y = c.y - r.y; y <= c.y + r.y; y++)
                for (float x = c.x - r.x; x <= c.x + r.x; x++)
                {
                    float dx = (x - c.x) / r.x, dy = (y - c.y) / r.y;
                    if (dx * dx + dy * dy <= 1f) Set(px, w, h, x, y, col);
                }
        }

        private static void Tri(Color32[] px, int w, int h, Vector2 a, Vector2 b, Vector2 c, Color32 col, float grow)
        {
            var mid = (a + b + c) / 3f;
            if (grow > 0f) { a += (a - mid).normalized * grow; b += (b - mid).normalized * grow; c += (c - mid).normalized * grow; }
            var poly = new[] { a, b, c };
            float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
            float y0 = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
            for (float y = Mathf.Floor(y0); y <= y1; y++)
                for (float x = Mathf.Floor(x0); x <= x1; x++)
                    if (UiShapes.Inside(poly, new Vector2(x + 0.5f, y + 0.5f))) Set(px, w, h, x, y, col);
        }

        private static Vector2 Bezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }

        // 화면 모음 지도의 해안선 경로 (M60 120 C… Z)를 점으로
        private static List<Vector2> Coast()
        {
            var segs = new[]
            {
                new[] { new Vector2(60, 120), new Vector2(80, 60), new Vector2(200, 40), new Vector2(300, 50) },
                new[] { new Vector2(300, 50), new Vector2(400, 20), new Vector2(520, 30), new Vector2(600, 70) },
                new[] { new Vector2(600, 70), new Vector2(700, 90), new Vector2(730, 170), new Vector2(720, 250) },
                new[] { new Vector2(720, 250), new Vector2(730, 330), new Vector2(680, 400), new Vector2(580, 410) },
                new[] { new Vector2(580, 410), new Vector2(470, 430), new Vector2(360, 420), new Vector2(260, 410) },
                new[] { new Vector2(260, 410), new Vector2(160, 420), new Vector2(80, 380), new Vector2(70, 300) },
                new[] { new Vector2(70, 300), new Vector2(40, 240), new Vector2(50, 170), new Vector2(60, 120) },
            };
            var pts = new List<Vector2>();
            foreach (var s in segs)
                for (int i = 0; i < 24; i++) pts.Add(Bezier(s[0], s[1], s[2], s[3], i / 24f));
            return pts;
        }
    }
}
