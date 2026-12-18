namespace Yawha.UI
{
    using System.Collections.Generic;
    using System.Text;
    using UnityEngine;
    using UnityEngine.InputSystem;
    using UnityEngine.UI;
    using Yawha.Customers;
    using Yawha.Research;

    // 좌상단 [연구] 전체 화면 창 (UI 화면 모음 "연구 (트리)"). 트리는 끌어서 옮기고 휠로 확대·축소.
    // 왼쪽: 조제·약초·시설·경영 네 갈래가 가로 줄, 1~3단계가 왼쪽→오른쪽. 오른쪽: 고른 노드의 정보와 연구 시작·중단.
    public sealed class ResearchPanelView : MonoBehaviour, IHudWindow
    {
        private const float LX = 96, CW = 206, NW = 180, NH = 66, LH = 80, Top = 36, Gap = 14;

        private static readonly Color Paper = new Color32(0xef, 0xe2, 0xc2, 0xff);
        private static readonly Color NodeFill = new Color32(0xfb, 0xf3, 0xdf, 0xff);
        private static readonly Color DoneFill = new Color32(0xe3, 0xf1, 0xdc, 0xff);
        private static readonly Color LockFill = new Color32(0xdd, 0xd0, 0xae, 0xff);
        private static readonly Color NodeEdge = new Color32(0xc9, 0xb4, 0x8a, 0xff);
        private static readonly Color DoneEdge = new Color32(0x5f, 0xa8, 0x6a, 0xff);
        private static readonly Color PathEdge = new Color32(0xb5, 0x43, 0x2f, 0xff);
        private static readonly Color LineOff = new Color32(0xa8, 0x91, 0x6b, 0xff);
        private static readonly Color LineDone = new Color32(0x3f, 0x7d, 0x4a, 0xff);
        private static readonly Color[] BranchColors =
        {
            new Color32(0x2a, 0x9d, 0x84, 0xff), new Color32(0x5f, 0x8a, 0x3e, 0xff),
            new Color32(0x8a, 0x6a, 0x3a, 0xff), new Color32(0x6a, 0x4a, 0x7a, 0xff),
        };

        private GameObject back;
        private RectTransform tree, side;
        private Text headText, headSub;
        private Image headFill, curFill;
        private ResearchNode sel;
        private float[] bandY;
        private float timer;
        private RectTransform canvasRt;
        private Vector2 pan = new Vector2(8, -6);
        private float zoom = 1f;
        private bool dragging;
        private Vector2 lastMouse;
        private Vector2 pressMouse;
        private bool dragMoved;     // 끌었으면 손을 뗄 때 노드 클릭으로 치지 않는다
        private RectTransform zoomBar;
        private Text zoomText;
        private const float ZoomMin = 0.4f, ZoomMax = 2f, BottomPad = 60f;

        public bool IsOpen => back != null && back.activeSelf;

        private void Start()
        {
            var root = HudCanvas.Find().Root;
            var bg = UiKit.Panel("ResearchBack", root, new Color(0.08f, 0.05f, 0.03f, 0.55f));
            bg.rectTransform.Fill();
            UiKit.Button("Close", bg.transform, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), () => Show(false))
                .GetComponent<RectTransform>().Fill();
            back = bg.gameObject;

            var panel = UiKit.Panel("Research", back.transform, UiKit.Wood, UiKit.Edge, 3f).rectTransform;
            panel.Fill();

            var head = UiKit.Rect("Head", panel);
            head.anchorMin = new Vector2(0, 1);
            head.anchorMax = new Vector2(1, 1);
            head.pivot = new Vector2(0.5f, 1);
            head.anchoredPosition = Vector2.zero;
            head.sizeDelta = new Vector2(0, 76);
            UiKit.Label("Title", head, "연구", 28, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold)
                .rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(100, 50));
            headText = UiKit.Label("Cur", head, "", 15, UiKit.Light);
            headText.supportRichText = true;
            headText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(140, -8), new Vector2(1000, 22));
            var bar = UiKit.Bar("Bar", head, UiKit.WoodDark, UiKit.Teal, out headFill);
            bar.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(140, -34), new Vector2(1000, 10));
            headSub = UiKit.Label("Sub", head, "", 13, UiKit.Muted);
            headSub.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(140, -48), new Vector2(1300, 22));
            var close = UiKit.TextButton("X", head, "✕", 20, UiKit.WoodDark, UiKit.Parch, () => Show(false));
            close.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(40, 38));
            var home = UiKit.TextButton("Return", head, "가게로 돌아가기", 16, UiKit.Teal, Color.white, () => Show(false));
            home.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-64, 0), new Vector2(170, 40));

            var paper = UiKit.Panel("Tree", panel, Paper).rectTransform;
            paper.Fill(0, 78, 330, 40);
            paper.gameObject.AddComponent<RectMask2D>();
            tree = paper;
            side = UiKit.Rect("Side", panel);
            side.anchorMin = new Vector2(1, 0);
            side.anchorMax = new Vector2(1, 1);
            side.pivot = new Vector2(1, 1);
            side.offsetMin = new Vector2(-316, 46);
            side.offsetMax = new Vector2(-14, -88);

            // 트리 오른쪽 아래: 확대·축소 버튼 (UI 화면 모음 "연구 (트리)" 전체 화면)
            zoomBar = UiKit.Rect("Zoom", panel);
            zoomBar.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-342, 52), new Vector2(470, 40));
            var hint = UiKit.Panel("Hint", zoomBar, new Color(0.16f, 0.11f, 0.08f, 0.85f));
            hint.rectTransform.At(0, 6, 190, 28);
            UiKit.Label("Text", hint.transform, "드래그로 이동 · 휠로 확대/축소", 12, UiKit.Parch, TextAnchor.MiddleCenter).rectTransform.Fill();
            UiKit.TextButtonAt("Out", zoomBar, "−", 20, UiKit.WoodDark, UiKit.Parch, () => ZoomAt(1f / 1.2f, null), 196, 0, 40, 40);
            zoomText = UiKit.Label("Value", zoomBar, "100%", 14, UiKit.InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
            zoomText.rectTransform.At(238, 0, 54, 40);
            UiKit.TextButtonAt("In", zoomBar, "＋", 20, UiKit.WoodDark, UiKit.Parch, () => ZoomAt(1.2f, null), 294, 0, 40, 40);
            UiKit.TextButtonAt("Fit", zoomBar, "전체 보기", 15, UiKit.WoodDark, UiKit.Parch, Fit, 340, 0, 110, 40);

            var foot = UiKit.Label("Foot", panel, "", 13, UiKit.Muted);
            foot.supportRichText = true;
            foot.rectTransform.Fill(16, 0, 16, 8);
            foot.rectTransform.anchorMax = new Vector2(1, 0);
            foot.rectTransform.offsetMax = new Vector2(-16, 34);
            foot.alignment = TextAnchor.LowerLeft;
            foot.text = "끌어서 옮기기 · 휠로 확대·축소   " + $"<color=#{UiKit.Hex(DoneFill)}>■</color> 완료   <color=#{UiKit.Hex(UiKit.Teal)}>■</color> 연구 중   " +
                        $"<color=#{UiKit.Hex(UiKit.Gold)}>■</color> 연구 가능   <color=#{UiKit.Hex(NodeEdge)}>■</color> 선행 연구 필요   " +
                        $"<color=#{UiKit.Hex(LockFill)}>■</color> 마을 정복 시 해금      한 번에 하나만 연구해요 · 직원이 연구대에서 연구해요 · 수치는 예시";

            bandY = new float[ResearchNode.Branches.Length];
            float y = Top;
            for (int i = 0; i < bandY.Length; i++) { bandY[i] = y; y += ResearchNode.Lanes[i] * LH + Gap; }

            var rm = ResearchManager.Instance;
            if (rm != null) rm.Changed += () => { if (IsOpen) Rebuild(); };
            HudWindows.Register(this);
            Show(false);
        }

        private void OnDestroy() => HudWindows.Unregister(this);

        public void Toggle() => HudWindows.Toggle(this);

        public void Show(bool on)
        {
            if (back == null) return;
            back.SetActive(on);
            if (!on) return;
            if (sel == null)
            {
                var rm = ResearchManager.Instance;
                sel = rm != null && rm.Current != null ? rm.Current : FirstAvailable(rm);
            }
            Rebuild();
        }

        private static ResearchNode FirstAvailable(ResearchManager rm)
        {
            if (rm != null)
                foreach (var n in ResearchNode.All)
                    if (rm.StateOf(n) == NodeState.Available) return n;
            return ResearchNode.All[0];
        }

        private void Update()
        {
            if (!IsOpen) return;
            PanZoom();
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.25f;
            UpdateHead();
        }

        // 트리 끌기(마우스 버튼 아무거나)·휠 확대. 트리가 화면보다 작으면 왼쪽 위에 붙고, 크면 끝이 화면 끝을 넘지 않게 묶는다.
        private void PanZoom()
        {
            var mouse = Mouse.current;
            if (mouse == null || canvasRt == null) return;
            var mp = mouse.position.ReadValue();
            var rootCanvas = tree.GetComponentInParent<Canvas>().rootCanvas;
            var cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            bool over = RectTransformUtility.RectangleContainsScreenPoint(tree, mp, cam);
            float scale = rootCanvas.scaleFactor > 0f ? rootCanvas.scaleFactor : 1f;

            bool pressed = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame;
            bool held = mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            if (over && RectTransformUtility.RectangleContainsScreenPoint(zoomBar, mp, cam)) over = false;
            if (pressed && over) { dragging = true; dragMoved = false; lastMouse = pressMouse = mp; }
            if (dragging && (mp - pressMouse).sqrMagnitude > 16f) dragMoved = true;
            if (!held) dragging = false;
            if (dragging)
            {
                pan += (mp - lastMouse) / scale;
                lastMouse = mp;
            }

            float wheel = mouse.scroll.ReadValue().y;
            if (over && Mathf.Abs(wheel) > 0.01f)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(tree, mp, cam, out var local);
                ZoomAt(wheel > 0 ? 1.15f : 1f / 1.15f, local);
            }
            ClampPan();
        }

        // local: 트리 영역 안 점 (null이면 가운데). 그 점 아래 내용이 그대로 있게 확대·축소한다.
        private void ZoomAt(float factor, Vector2? local)
        {
            if (canvasRt == null) return;
            float old = zoom;
            zoom = Mathf.Clamp(zoom * factor, ZoomMin, ZoomMax);
            var l = local ?? tree.rect.center;
            var anchor = new Vector2(l.x + tree.rect.width * tree.pivot.x, l.y - tree.rect.height * (1f - tree.pivot.y));
            pan = anchor - (anchor - pan) * (zoom / old);
            canvasRt.localScale = Vector3.one * zoom;
            ClampPan();
        }

        // 트리 전체가 한눈에 들어오게
        private void Fit()
        {
            if (canvasRt == null) return;
            float vw = tree.rect.width - 16, vh = tree.rect.height - 12 - BottomPad;
            zoom = Mathf.Clamp(Mathf.Min(vw / canvasRt.sizeDelta.x, vh / canvasRt.sizeDelta.y), ZoomMin, ZoomMax);
            pan = new Vector2(8, -6);
            canvasRt.localScale = Vector3.one * zoom;
            ClampPan();
        }

        private void ClampPan()
        {
            if (canvasRt == null) return;
            float vw = tree.rect.width, vh = tree.rect.height;
            float cw = canvasRt.sizeDelta.x * zoom + 16, ch = canvasRt.sizeDelta.y * zoom + 12;
            float minX = Mathf.Min(8, vw - cw + 8);
            float maxY = Mathf.Max(-6, ch - vh - 6 + BottomPad);    // 아래 끝은 확대 버튼 줄 위에 맞춘다
            pan.x = Mathf.Clamp(pan.x, minX, 8);
            pan.y = Mathf.Clamp(pan.y, -6, maxY);
            canvasRt.anchoredPosition = pan;
            if (zoomText != null) zoomText.text = $"{Mathf.RoundToInt(zoom * 100f)}%";
        }

        private void UpdateHead()
        {
            var rm = ResearchManager.Instance;
            var cm = CustomerManager.Instance;
            int bonus = cm != null ? Mathf.RoundToInt((cm.ClosedNightResearchBonus - 1f) * 100f) : 30;
            bool boosted = cm != null && cm.ResearchMultiplier > 1f;
            if (rm == null || rm.Current == null)
            {
                headText.text = "진행 중인 연구 없음 · 노드를 골라 연구를 시작하세요";
                UiKit.SetBar(headFill, 0f);
            }
            else
            {
                var n = rm.Current;
                float p = rm.Progress01(n);
                headText.text = $"진행 중 · <b>{ResearchNode.Branches[n.Branch]} › {n.Name}</b>   {Mathf.FloorToInt(p * 100)}%  <color=#cdb78f>(연구량 {Mathf.FloorToInt(rm.Progress(n))}/{n.Work})</color>";
                UiKit.SetBar(headFill, p);
                if (curFill != null) UiKit.SetBar(curFill, p);
            }
            headSub.text = $"담당: {Researchers()} · 밤에 가게 문을 닫으면 연구 속도 +{bonus}%{(boosted ? " (지금 적용 중)" : "")}";
        }

        private static string Researchers()
        {
            var pm = Yawha.Production.ProductionManager.Instance;
            if (pm == null) return "없음";
            var sb = new StringBuilder();
            int desks = 0;
            foreach (var st in pm.OfRole(Yawha.Building.FacilityRole.Research))
            {
                desks++;
                if (st.WorkerName == null) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(st.WorkerName);
            }
            if (desks == 0) return "연구대가 없어요 ([건설] → 연구대)";
            return sb.Length > 0 ? sb.ToString() : "지금 연구하는 직원이 없어요 (직원 창에서 연구 우선순위 확인)";
        }

        private void Rebuild()
        {
            var rm = ResearchManager.Instance;
            UiKit.Clear(tree);
            curFill = null;

            float tw = LX + 6 * CW, th = bandY[3] + ResearchNode.Lanes[3] * LH + 6;
            var canvas = UiKit.Rect("Canvas", tree).Place(new Vector2(0, 1), new Vector2(0, 1), pan, new Vector2(tw, th));
            canvasRt = canvas;
            canvas.localScale = Vector3.one * zoom;
            ClampPan();

            // 단계 머리
            for (int t = 0; t < 3; t++)
            {
                bool open = rm == null || rm.TierOpen(t);
                var h = UiKit.Panel($"Tier{t}", canvas, open ? new Color(0, 0, 0, 0) : new Color32(0xe2, 0xd3, 0xb0, 0xff));
                h.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(LX + t * 2 * CW, 0), new Vector2(2 * CW - 6, th));
                var l = UiKit.Label("Label", h.transform, $"<b>{ResearchNode.Tiers[t]}</b>  {ResearchNode.TierNotes[t]}{(t > 0 && !open ? " 🔒" : "")}", 13, UiKit.InkSoft);
                l.supportRichText = true;
                l.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -6), new Vector2(2 * CW - 20, 22));
            }
            // 갈래 이름
            for (int b = 0; b < ResearchNode.Branches.Length; b++)
            {
                var lab = UiKit.Panel($"Branch{b}", canvas, new Color32(0xf6, 0xec, 0xd2, 0xff), BranchColors[b], 2f);
                lab.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -bandY[b]), new Vector2(80, ResearchNode.Lanes[b] * LH - 10));
                UiKit.Label("Name", lab.transform, ResearchNode.Branches[b], 18, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Fill();
            }

            // 고른 노드까지 이어지는 선행 경로
            var path = new HashSet<string>();
            if (sel != null) Ancestors(sel, path);

            // 선
            foreach (var n in ResearchNode.All)
                foreach (var pid in n.Pre)
                {
                    var a = ResearchNode.Get(pid);
                    if (a == null) continue;
                    var p1 = Pos(a) + new Vector2(NW, -NH / 2);
                    var p2 = Pos(n) + new Vector2(0, -NH / 2);
                    bool hl = sel != null && (path.Contains(pid) && (path.Contains(n.Id) || n == sel));
                    var col = hl ? PathEdge : rm != null && rm.Has(pid) ? LineDone : LineOff;
                    Line(canvas, p1, p2, col, hl ? 3.5f : 2f);
                }

            // 노드
            foreach (var n in ResearchNode.All) NodeButton(canvas, n, rm, path);

            BuildSide(rm);
            UpdateHead();
        }

        private static void Ancestors(ResearchNode n, HashSet<string> into)
        {
            foreach (var p in n.Pre)
            {
                if (!into.Add(p)) continue;
                var a = ResearchNode.Get(p);
                if (a != null) Ancestors(a, into);
            }
        }

        private Vector2 Pos(ResearchNode n) => new(LX + n.Col * CW + 12, -(bandY[n.Branch] + n.Lane * LH));

        // 두 점을 잇는 꺾은선 (가로 → 세로 → 가로)
        private static void Line(RectTransform parent, Vector2 a, Vector2 b, Color c, float w)
        {
            float mx = (a.x + b.x) / 2f;
            Seg(parent, a, new Vector2(mx, a.y), c, w);
            Seg(parent, new Vector2(mx, a.y), new Vector2(mx, b.y), c, w);
            Seg(parent, new Vector2(mx, b.y), b, c, w);
        }

        private static void Seg(RectTransform parent, Vector2 a, Vector2 b, Color c, float w)
        {
            var img = UiKit.Panel("Line", parent, c);
            img.raycastTarget = false;
            var min = Vector2.Min(a, b);
            var size = new Vector2(Mathf.Abs(b.x - a.x) + w, Mathf.Abs(b.y - a.y) + w);
            img.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 0), min - new Vector2(w / 2, w / 2), size);
        }

        private void NodeButton(RectTransform parent, ResearchNode n, ResearchManager rm, HashSet<string> path)
        {
            var st = rm != null ? rm.StateOf(n) : NodeState.Available;
            Color fill = st == NodeState.Done ? DoneFill : st == NodeState.Locked ? LockFill : NodeFill;
            Color edge = n == sel ? PathEdge
                : st == NodeState.Current ? UiKit.Teal
                : st == NodeState.Done ? DoneEdge
                : st == NodeState.Available ? UiKit.Gold
                : path.Contains(n.Id) ? PathEdge : NodeEdge;
            var b = UiKit.Button(n.Id, parent, fill, edge, () => { if (dragMoved) return; sel = n; Rebuild(); });
            var rt = b.GetComponent<RectTransform>();
            rt.Place(new Vector2(0, 1), new Vector2(0, 1), Pos(n), new Vector2(NW, NH));
            foreach (var o in b.GetComponents<Outline>()) o.effectDistance *= n == sel || st == NodeState.Current ? 2f : 1f;

            var name = UiKit.Label("Name", b.transform, n.Name, 14, st == NodeState.Locked ? UiKit.InkSoft : UiKit.Ink, TextAnchor.UpperLeft, FontStyle.Bold);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.rectTransform.Fill(8, 6, 8, 0);
            var eff = UiKit.Label("Effect", b.transform, n.Effect, 12, UiKit.InkSoft, TextAnchor.UpperLeft);
            eff.rectTransform.Fill(8, 26, 8, 0);

            var badge = UiKit.Label("State", b.transform, StateName(st), 11, BadgeColor(st), TextAnchor.UpperRight, FontStyle.Bold);
            badge.rectTransform.Fill(8, 6, 6, 0);

            if (st == NodeState.Current || (rm != null && st != NodeState.Done && rm.Progress(n) > 0f))
            {
                var bar = UiKit.Bar("Bar", b.transform, new Color32(0x20, 0x16, 0x0f, 0xff), UiKit.Teal, out var f);
                bar.raycastTarget = false;
                bar.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(8, 6), new Vector2(NW - 16, 6));
                UiKit.SetBar(f, rm.Progress01(n));
                if (st == NodeState.Current) curFill = f;
            }
        }

        private static string StateName(NodeState s) => s switch
        {
            NodeState.Done => "완료",
            NodeState.Current => "연구 중",
            NodeState.Available => "연구 가능",
            NodeState.NeedsPre => "선행 필요",
            _ => "잠김",
        };

        private static Color BadgeColor(NodeState s) => s switch
        {
            NodeState.Done => DoneEdge,
            NodeState.Current => UiKit.Teal,
            NodeState.Available => new Color32(0xb0, 0x7a, 0x10, 0xff),
            _ => UiKit.InkSoft,
        };

        private void BuildSide(ResearchManager rm)
        {
            UiKit.Clear(side);
            if (sel == null || rm == null) return;
            var n = sel;
            var st = rm != null ? rm.StateOf(n) : NodeState.Available;
            if (side.GetComponent<VerticalLayoutGroup>() == null) UiKit.Column(side.gameObject, 6, 0, false);

            Add($"<color=#cdb78f>{ResearchNode.Branches[n.Branch]} · {ResearchNode.Tiers[n.Tier]}</color>", 13);
            Add($"<b>{n.Name}</b>", 22);
            Add($"<color=#{UiKit.Hex(st == NodeState.Done ? DoneEdge : st == NodeState.Current ? UiKit.Teal : UiKit.Gold)}>{StateName(st)}</color>", 14);
            Add(n.Desc, 14, UiKit.Parch);
            var p = rm != null ? rm.Progress(n) : 0f;
            Add($"<color=#cdb78f>효과</color>  {n.Effect}{(n.Implemented ? "" : "\n<color=#ffcf9a>(프로토타입에서는 아직 효과가 없어요)</color>")}", 14);
            Add($"<color=#cdb78f>연구량</color>  {(p > 0 && st != NodeState.Done ? $"{Mathf.FloorToInt(p)}/" : "")}{n.Work}  <color=#cdb78f>(직원 1명이 약 {Mathf.CeilToInt(n.Work / 60f)}시간 일함)</color>", 14);
            Add($"<color=#cdb78f>비용</color>  {(n.Cost > 0 ? $"{n.Cost}G (처음 시작할 때)" : "무료")}", 14);

            var pre = new StringBuilder("<color=#cdb78f>선행 연구</color>");
            if (n.Pre.Count == 0) pre.Append("\n  없음 (시작 연구)");
            foreach (var id in n.Pre)
            {
                var a = ResearchNode.Get(id);
                bool ok = rm != null && rm.Has(id);
                pre.Append($"\n  {(ok ? "<color=#a7e6b0>✓ " : "")}{a?.Name}{(ok ? "</color>" : "")} <color=#a8916b>{ResearchNode.Branches[a?.Branch ?? 0]}</color>");
            }
            Add(pre.ToString(), 14);
            var kids = new StringBuilder("<color=#cdb78f>이 연구가 여는 것</color>");
            int k = 0;
            foreach (var x in ResearchNode.All)
                foreach (var id in x.Pre)
                    if (id == n.Id) { kids.Append($"\n  {x.Name} <color=#a8916b>{ResearchNode.Branches[x.Branch]}</color>"); k++; }
            if (k == 0) kids.Append("\n  없음");
            Add(kids.ToString(), 14);

            switch (st)
            {
                case NodeState.Current:
                    Btn("연구 중단", UiKit.WoodDark, () => rm.Stop());
                    Add("<color=#cdb78f>중단해도 쌓은 연구량은 남고, 다시 시작할 때 비용을 또 내지 않아요.</color>", 12);
                    break;
                case NodeState.Available:
                    if (rm.Current != null)
                    {
                        Btn("연구 시작", UiKit.WoodDark, null).interactable = false;
                        Add($"<color=#cdb78f>지금 {rm.Current.Name}을(를) 연구하고 있어요. 한 번에 하나만 할 수 있어요.</color>", 12);
                    }
                    else
                    {
                        Btn(n.Cost > 0 ? $"연구 시작 · {n.Cost}G" : "연구 시작", UiKit.Teal, () =>
                        {
                            if (!rm.Begin(n, out var why)) ToastView.Show(why);
                        });
                    }
                    break;
                case NodeState.NeedsPre:
                    Add("<color=#ffcf9a>선행 연구를 모두 끝내야 해요.</color>", 13);
                    break;
                case NodeState.Locked:
                    var cm = CustomerManager.Instance;
                    Add(n.Tier == 1 && cm != null
                        ? $"<color=#ffcf9a>마을 주민을 모두 만족시키면 2단계가 열려요. (지금 {cm.SatisfiedCount}/{cm.Roster.Count})</color>"
                        : "<color=#ffcf9a>다음 마을을 정복하면 열려요.</color>", 13);
                    break;
                default:
                    Add(n.Implemented ? "<color=#a7e6b0>완료한 연구예요. 효과가 적용되고 있어요.</color>" : "<color=#a7e6b0>완료한 연구예요.</color>", 13);
                    break;
            }
        }

        private void Add(string text, int size, Color? color = null)
        {
            var t = UiKit.Label("Line", side, text, size, color ?? UiKit.Light, TextAnchor.UpperLeft);
            t.supportRichText = true;
        }

        private Button Btn(string label, Color fill, System.Action onClick)
        {
            var b = UiKit.TextButton("Btn", side, label, 16, fill, UiKit.Light, onClick);
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 40;
            return b;
        }
    }
}
