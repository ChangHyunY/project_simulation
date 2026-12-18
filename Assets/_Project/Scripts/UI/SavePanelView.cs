namespace Yawha.UI
{
    using System;
    using System.Globalization;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Save;

    // 톱니 메뉴의 [저장]·[불러오기] 창 (UI 화면 모음 "저장·불러오기"): 자동 저장 칸 + 수동 3칸.
    // 덮어쓰기·불러오기·지우기는 한 번 더 눌러야 실행한다.
    public sealed class SavePanelView : MonoBehaviour, IHudWindow
    {
        private const float PW = 760, RowH = 66, ConfirmSeconds = 4f;

        private GameObject back;
        private RectTransform list;
        private Text foot;
        private string armed;           // "slot:action"
        private float armedUntil;

        public bool IsOpen => back != null && back.activeSelf;

        private void Start()
        {
            var root = HudCanvas.Find().Root;
            var bg = UiKit.Panel("SaveBack", root, new Color(0.08f, 0.05f, 0.03f, 0.55f));
            bg.rectTransform.Fill();
            UiKit.Button("Close", bg.transform, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), () => Show(false))
                .GetComponent<RectTransform>().Fill();
            back = bg.gameObject;

            float ph = 70 + SaveManager.Slots.Length * (RowH + 8) + 50;
            var panel = UiKit.Panel("Save", back.transform, UiKit.Wood, UiKit.Edge, 3f).rectTransform
                .Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PW, ph));
            UiKit.Label("Title", panel, "저장·불러오기", 26, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold)
                .rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -10), new Vector2(400, 44));
            var close = UiKit.TextButton("X", panel, "✕", 20, UiKit.WoodDark, UiKit.Parch, () => Show(false));
            close.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -12), new Vector2(40, 38));

            list = UiKit.Rect("List", panel);
            list.Fill(16, 64, 16, 48);
            UiKit.Column(list.gameObject, 8, 0, false);

            foot = UiKit.Label("Foot", panel, "", 13, UiKit.Muted);
            foot.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(18, 10), new Vector2(PW - 36, 28));

            if (SaveManager.Instance != null) SaveManager.Instance.Changed += Rebuild;
            HudWindows.Register(this);
            back.SetActive(false);
        }

        private void OnDestroy()
        {
            HudWindows.Unregister(this);
            if (SaveManager.Instance != null) SaveManager.Instance.Changed -= Rebuild;
        }

        public void Toggle() => HudWindows.Toggle(this);

        public void Show(bool on)
        {
            if (back == null) return;
            back.SetActive(on);
            armed = null;
            if (on)
            {
                back.transform.SetAsLastSibling();
                Rebuild();
            }
        }

        private void Update()
        {
            if (armed != null && Time.unscaledTime > armedUntil)
            {
                armed = null;
                Rebuild();
            }
        }

        private void Rebuild()
        {
            if (list == null || !IsOpen) return;
            UiKit.Clear(list);
            foreach (var slot in SaveManager.Slots) BuildRow(slot);
            foot.text = armed != null
                ? "한 번 더 누르면 실행해요 · 불러오면 지금 진행은 사라져요"
                : "하루 시작(06:00)마다 자동 저장 · 덮어쓰기·불러오기·지우기는 한 번 더 눌러야 실행돼요 · 빈 곳을 누르면 닫혀요";
        }

        private void BuildRow(string slot)
        {
            bool auto = slot == SaveManager.AutoSlot;
            var meta = SaveManager.Exists(slot) ? SaveManager.ReadMeta(slot) : null;
            bool broken = meta == null && SaveManager.Exists(slot);

            var row = UiKit.Panel($"Slot_{slot}", list, UiKit.WoodDark, UiKit.Edge, 1f).Size(PW - 32, RowH).rectTransform;
            UiKit.Label("Name", row, SaveManager.SlotName(slot), 18, auto ? new Color32(0x4f, 0xd1, 0xb5, 0xff) : UiKit.Light,
                    TextAnchor.MiddleLeft, FontStyle.Bold)
                .rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(110, 40));

            var info = UiKit.Label("Info", row, "", 15, UiKit.Light);
            info.supportRichText = true;
            info.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(130, 0), new Vector2(330, RowH - 8));
            if (meta != null)
                info.text = $"<b>{meta.day + 1}일차 {meta.hour:00}:{meta.minute:00}</b>  <size=13><color=#cdb78f>{meta.gold:N0}G · 직원 {meta.staff}명 · 만족 {meta.satisfied}/{meta.residents}</color></size>\n" +
                            $"<size=12><color=#a8916b>저장: {When(meta.savedAt)}{(auto ? " · 매일 06:00에 바뀌어요" : "")}</color></size>";
            else info.text = broken ? "<color=#ffcf9a>읽을 수 없는 파일이에요</color>" : "<color=#a8916b>비어 있어요</color>";

            var btns = UiKit.Rect("Buttons", row).Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(280, 44));
            var hl = UiKit.Row(btns.gameObject, 6, 0);
            hl.childAlignment = TextAnchor.MiddleRight;

            bool has = meta != null || broken;
            if (!auto) Btn(btns, slot, "save", "저장", has, UiKit.WoodLight);
            if (meta != null) Btn(btns, slot, "load", "불러오기", true, UiKit.Gold);
            if (has) Btn(btns, slot, "delete", "지우기", true, UiKit.WoodLight);
        }

        // confirm: 한 번 더 눌러야 하는 동작
        private void Btn(RectTransform parent, string slot, string action, string label, bool confirm, Color fill)
        {
            string key = slot + ":" + action;
            bool isArmed = armed == key;
            string text = isArmed ? action switch { "save" => "덮어쓰기?", "load" => "불러올까요?", _ => "지울까요?" } : label;
            var color = isArmed ? UiKit.Bad : fill;
            var ink = isArmed || fill == UiKit.Gold ? UiKit.Ink : UiKit.Parch;
            var b = UiKit.TextButton(key, parent, text, 15, color, ink, () => Press(slot, action, confirm));
            b.GetComponent<RectTransform>().sizeDelta = new Vector2(action == "load" ? 104 : 84, 40);
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = action == "load" ? 104 : 84;
            le.preferredHeight = 40;
        }

        private void Press(string slot, string action, bool confirm)
        {
            string key = slot + ":" + action;
            if (confirm && armed != key)
            {
                armed = key;
                armedUntil = Time.unscaledTime + ConfirmSeconds;
                Rebuild();
                return;
            }
            armed = null;
            var sm = SaveManager.Instance;
            switch (action)
            {
                case "save":
                    if (sm != null) sm.Save(slot);
                    break;
                case "load":
                    if (!SaveManager.Load(slot, out var err)) ToastView.Show(err);
                    break;
                case "delete":
                    if (sm != null) sm.Delete(slot);
                    break;
            }
            Rebuild();
        }

        private static string When(string iso)
        {
            if (!DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) return iso ?? "";
            var today = DateTime.Now.Date;
            string day = t.Date == today ? "오늘" : t.Date == today.AddDays(-1) ? "어제" : $"{t.Month}월 {t.Day}일";
            return $"{day} {t:HH:mm}";
        }
    }
}
