namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Customers;
    using Yawha.Production;
    using Yawha.Staff;

    public enum LogKind { All, Money, Customer, Staff, Production }

    // 오른쪽 위 로그 (UI 화면 모음 "상시 HUD · 스케치 배치").
    // 예전에는 시계 아래에 잠깐 뜨는 알림(토스트)이었고, 이름과 Show(text)는 다른 코드와 씬 연결 때문에 그대로 둔다.
    // 최근 기록 4줄이 위에서부터 쌓이고, 누르면 로그 창(분류 탭: 전체·돈·손님·직원·생산)이 열린다.
    public sealed class ToastView : MonoBehaviour, IHudWindow
    {
        private const int Keep = 200;
        private const float Flash = 3f;

        private static readonly Color Dot = new Color32(0xcd, 0xb7, 0x8f, 0xff);
        private static readonly Color[] KindColors =
        {
            Dot, new Color32(0xf2, 0xc1, 0x4e, 0xff), new Color32(0xf2, 0xc1, 0x4e, 0xff),
            new Color32(0xe0, 0x90, 0x4a, 0xff), new Color32(0x4f, 0xd1, 0xb5, 0xff),
        };
        private static readonly string[] KindNames = { "전체", "돈", "손님", "직원", "생산" };

        private struct Entry
        {
            public string time, text;
            public LogKind kind;
            public float at;
        }

        private static ToastView instance;
        private readonly List<Entry> entries = new();

        private Image stripBg;
        private readonly Text[] lines = new Text[4];
        private GameObject panel;
        private RectTransform list;
        private readonly Dictionary<LogKind, Button> tabs = new();
        private LogKind filter = LogKind.All;
        private bool dirty;

        public bool IsOpen => panel != null && panel.activeSelf;

        public static void Show(string text) => Show(text, LogKind.All);

        public static void Show(string text, LogKind kind)
        {
            if (instance != null) instance.Push(text, kind);
            else Debug.Log($"[Log] {text}");
        }

        private void Awake()
        {
            instance = this;
            var root = HudCanvas.Find().Root;

            // 오른쪽 위 4줄
            var strip = UiKit.Button("Log", root, UiKit.WoodLight, UiKit.Edge, () => HudWindows.Toggle(this));
            strip.GetComponent<RectTransform>().TR(1408, 12, 500, 132);
            stripBg = (Image)strip.targetGraphic;
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = UiKit.Label("Line" + i, strip.transform, "", 15, UiKit.Parch);
                lines[i].supportRichText = true;
                lines[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                lines[i].rectTransform.At(12, 9 + i * 28, 452, 27);
            }
            UiKit.Panel("Track", strip.transform, UiKit.WoodDark).rectTransform.At(482, 9, 8, 114);
            UiKit.Panel("Thumb", strip.transform, new Color32(0x8a, 0x6a, 0x42, 0xff)).rectTransform.At(482, 9, 8, 46);

            // 로그 창
            panel = UiKit.Panel("LogPanel", root, UiKit.WoodLight, UiKit.Edge, 2f).gameObject;
            var prt = (RectTransform)panel.transform;
            prt.TL(700, 152, 690, 760);
            UiKit.Label("Title", prt, "로그", 26, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(18, 14, 90, 40);
            float x = 110;
            foreach (LogKind k in System.Enum.GetValues(typeof(LogKind)))
            {
                var kk = k;
                var b = UiKit.TextButtonAt("Tab" + k, prt, KindNames[(int)k], 15, UiKit.WoodDark, UiKit.Parch, () => { filter = kk; dirty = true; }, x, 18, 70, 32);
                tabs[k] = b;
                x += 76;
            }
            UiKit.TextButtonAt("X", prt, "✕", 18, UiKit.WoodDark, UiKit.Parch, () => Show(false), 632, 14, 40, 40);
            var area = UiKit.Rect("Area", prt);
            area.Fill(18, 66, 18, 44);
            list = UiKit.ScrollList("List", area, 6, out _);
            ((RectTransform)list.parent).Fill();
            UiKit.Label("Foot", prt, "최근 기록이 위에 와요 · 로그를 한 번 더 누르거나 ✕로 닫아요", 13, UiKit.Muted).rectTransform.At(18, 724, 650, 26);
            panel.SetActive(false);
            HudWindows.Register(this);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            HudWindows.Unregister(this);
        }

        private void Start()
        {
            var pay = FindFirstObjectByType<Bankruptcy>();
            if (pay != null) pay.Notice += t => Push(t, LogKind.Money);
            if (StaffManager.Instance != null) StaffManager.Instance.Notice += t => Push(t, LogKind.Staff);
            var pm = ProductionManager.Instance;
            if (pm != null) pm.HerbFieldOpened += () => Push("약초밭(산농원)이 열렸어요! 직원 창에서 실외·채집 우선순위를 확인하세요.", LogKind.Production);
            var rm = Yawha.Research.ResearchManager.Instance;
            if (rm != null) rm.Notice += t => Push(t, LogKind.Production);
            var cm = CustomerManager.Instance;
            if (cm != null)
            {
                cm.OpenChanged += open => Push(open ? "포션 거치대와 가판대가 생겨서 손님이 오기 시작해요." : "거치대나 가판대가 없어서 손님이 오지 않아요.", LogKind.Customer);
                cm.Notice += t => Push(t, LogKind.Customer);
                cm.ResidentSatisfied += r => Push($"{r.Name}({r.TypeName})이(가) 만족했어요! 만족 주민 {cm.SatisfiedCount}/{cm.Roster.Count}", LogKind.Customer);
                cm.Sold += (c, pay2) => Push($"{(c.Wanted != null ? c.Wanted.DisplayName : "물약")} 판매 +{pay2}G", LogKind.Money);
            }
            var fm = FindFirstObjectByType<FacilityManager>();
            if (fm != null) fm.Built += f => { if (!f.Fixed && !f.Def.IsEdge) Push($"{f.Def.DisplayName} 완공", LogKind.Production); };
        }

        public void Push(string text) => Push(text, LogKind.All);

        public void Push(string text, LogKind kind)
        {
            var tm = TimeManager.Instance;
            string time = tm != null ? $"{tm.Day + 1}일차 {tm.Hour:00}:{tm.Minute:00}" : "";
            entries.Insert(0, new Entry { time = time, text = text, kind = kind, at = Time.unscaledTime });
            if (entries.Count > Keep) entries.RemoveAt(entries.Count - 1);
            dirty = true;
        }

        public void Show(bool on)
        {
            if (panel == null) return;
            panel.SetActive(on);
            dirty = true;
        }

        private void Update()
        {
            bool fresh = entries.Count > 0 && Time.unscaledTime - entries[0].at < Flash;
            stripBg.color = fresh ? new Color32(0x4a, 0x36, 0x1c, 0xff) : UiKit.WoodLight;
            if (!dirty) return;
            dirty = false;
            for (int i = 0; i < lines.Length; i++)
            {
                if (i >= entries.Count) { lines[i].text = ""; continue; }
                var e = entries[i];
                string clock = e.time.Length > 0 ? e.time.Substring(e.time.IndexOf(' ') + 1) : "";
                lines[i].text = $"<color=#a8916b>{clock}</color>  <color=#{UiKit.Hex(KindColors[(int)e.kind])}>●</color>  {e.text}";
            }
            if (!IsOpen) return;
            foreach (var kv in tabs) UiKit.SetButton(kv.Value, kv.Key == filter, UiKit.WoodDark, UiKit.Gold, UiKit.Parch, UiKit.Ink);
            UiKit.Clear(list);
            int shown = 0;
            foreach (var e in entries)
            {
                if (filter != LogKind.All && e.kind != filter) continue;
                var row = UiKit.Panel("Row", list, UiKit.WoodDark).Size(-1, 40);
                var t = UiKit.Label("T", row.transform, $"<color=#a8916b>{e.time}</color>   <color=#{UiKit.Hex(KindColors[(int)e.kind])}>●</color>   {e.text}", 16, UiKit.Parch);
                t.supportRichText = true;
                t.rectTransform.Fill(12, 0, 12, 0);
                if (++shown >= 80) break;
            }
            if (shown == 0) UiKit.Label("Empty", list, "아직 기록이 없어요", 16, UiKit.Muted).Size(-1, 40);
        }
    }
}
