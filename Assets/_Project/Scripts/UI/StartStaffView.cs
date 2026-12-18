namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Core;
    using Yawha.Save;
    using Yawha.Staff;

    // 새 게임 · 시작 직원 3명 만들기 (UI 화면 모음 "새 게임 · 시작 직원 3명 만들기" E 시안 · 직원 카드 뽑기).
    // 마음에 드는 카드는 잠그고, 나머지는 한꺼번에 다시 뽑는다 (횟수 제한 없음). 이름은 눌러서 바꾼다.
    // 열려 있는 동안 게임 시간은 멈춘다. 불러오기 중이거나 이미 직원이 있으면 뜨지 않는다.
    public sealed class StartStaffView : MonoBehaviour
    {
        private const float CardW = 330, CardH = 470;

        private readonly StaffMember[] cards = new StaffMember[3];
        private readonly bool[] locked = new bool[3];
        private readonly RectTransform[] cardRoots = new RectTransform[3];
        private int rolls;
        private GameObject back;
        private Text rollLabel;

        public bool IsOpen => back != null && back.activeSelf;

        private void Start()
        {
            var sm = StaffManager.Instance;
            if (sm == null || SaveManager.Loading || sm.Workers.Count > 0) return;

            var used = new HashSet<string>();
            for (int i = 0; i < 3; i++)
            {
                cards[i] = StaffFactory.Roll(null, used);
                used.Add(cards[i].Name);
            }
            Build();
            if (TimeManager.Instance != null) TimeManager.Instance.SetSpeed(0);
        }

        private void Build()
        {
            var root = HudCanvas.Find().Root;
            back = UiKit.Panel("StartStaffBack", root, new Color(0.04f, 0.024f, 0.012f, 0.8f)).gameObject;
            ((RectTransform)back.transform).Fill();
            back.GetComponent<Image>().raycastTarget = true;     // 뒤의 게임 화면 클릭을 막는다
            back.transform.SetAsLastSibling();

            float panelW = CardW * 3 + 16 * 2 + 40;
            var panel = UiKit.Panel("Panel", back.transform, UiKit.Wood, UiKit.Edge, 3f).rectTransform
                .Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(panelW, 720));

            UiKit.Label("Title", panel, "직원 카드 뽑기", 26, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(20, 16, 600, 34);
            UiKit.Label("Sub", panel, "함께 시작할 직원 3명이에요. 마음에 드는 카드는 [잠금]으로 잠그고, 나머지는 한꺼번에 다시 뽑아요. 직업과 특성에 마우스를 올리면 자세히 나와요.",
                14, UiKit.Muted, TextAnchor.UpperLeft).rectTransform.At(20, 52, panelW - 40, 40);

            for (int i = 0; i < 3; i++)
            {
                cardRoots[i] = UiKit.Rect("Card" + i, panel).At(20 + i * (CardW + 16), 96, CardW, CardH);
                BuildCard(i);
            }

            var roll = UiKit.TextButtonAt("Roll", panel, "", 18, UiKit.WoodLight, UiKit.Light, RollUnlocked,
                panelW / 2f - 200, 96 + CardH + 18, 400, 46);
            rollLabel = roll.GetComponentInChildren<Text>();
            rollLabel.supportRichText = true;
            UpdateRollLabel();

            UiKit.Label("Note", panel,
                $"숙련도 포인트는 직원마다 {StaffFactory.SkillPointsMin}~{StaffFactory.SkillPointsMax}점을 작업 {Jobs.Count}종에 나눠 받아요(작업당 최대 {Jobs.MaxSkill}). 초록 칸은 직업 작업이에요. 다시 뽑기는 횟수 제한이 없어요.",
                13, UiKit.Muted, TextAnchor.MiddleCenter).rectTransform.At(20, 96 + CardH + 70, panelW - 40, 22);

            UiKit.TextButtonAt("Go", panel, "이 셋으로 출발", 20, UiKit.Gold, UiKit.Ink, Go,
                panelW - 20 - 220, 720 - 20 - 50, 220, 50);
        }

        private void BuildCard(int i)
        {
            var host = cardRoots[i];
            UiKit.Clear(host);
            var m = cards[i];
            bool lk = locked[i];

            var card = UiKit.Panel("Paper", host, UiKit.Parch, lk ? UiKit.Teal : new Color32(0x8a, 0x6a, 0x42, 0xff), 3f).rectTransform;
            card.Fill();

            var lockBtn = UiKit.TextButtonAt("Lock", card, lk ? "잠금" : "열림", 13, lk ? UiKit.Teal : UiKit.Light, lk ? UiKit.Light : UiKit.Ink,
                () => { locked[i] = !locked[i]; BuildCard(i); }, CardW - 66, 8, 58, 30);
            lockBtn.gameObject.AddComponent<HoverTip>().Text = lk ? "잠금 풀기" : "잠그면 다시 뽑아도 이 카드는 그대로예요";

            StaffCardUi.Face(card, m.Color, CardW / 2f - 40, 10, 80);
            NameField(card, m, CardW / 2f - 90, 94, 180, 32);

            UiKit.Panel("Line", card, new Color32(0xb8, 0xa2, 0x7a, 0xff)).rectTransform.At(14, 134, CardW - 28, 1);
            StaffCardUi.JobAndTraits(card, m, 14, 142, CardW - 28, UiKit.InkSoft, UiKit.Ink);
            UiKit.Panel("Line2", card, new Color32(0xb8, 0xa2, 0x7a, 0xff)).rectTransform.At(14, 196, CardW - 28, 1);
            StaffCardUi.SkillGrid(card, m, 14, 204, CardW - 28, UiKit.InkSoft, UiKit.Ink);
        }

        // 이름은 눌러서 바꾼다 (밑줄 입력칸)
        private static void NameField(RectTransform parent, StaffMember m, float x, float y, float w, float h)
        {
            var bg = UiKit.Panel("Name", parent, new Color(0, 0, 0, 0)).rectTransform.At(x, y, w, h);
            UiKit.Panel("Underline", bg, new Color32(0xb8, 0xa2, 0x7a, 0xff)).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(w, 2));
            var text = UiKit.Label("Text", bg, m.Name, 20, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.Fill(4, 0, 4, 0);
            text.supportRichText = false;
            var field = bg.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.targetGraphic = bg.GetComponent<Image>();
            field.characterLimit = 10;
            field.text = m.Name;
            field.onEndEdit.AddListener(v =>
            {
                m.Rename(v);
                field.text = m.Name;
            });
        }

        private void RollUnlocked()
        {
            var used = new HashSet<string>();
            for (int i = 0; i < 3; i++) if (locked[i]) used.Add(cards[i].Name);
            bool any = false;
            for (int i = 0; i < 3; i++)
            {
                if (locked[i]) continue;
                cards[i] = StaffFactory.Roll(null, used);
                used.Add(cards[i].Name);
                BuildCard(i);
                any = true;
            }
            if (!any) return;
            rolls++;
            UpdateRollLabel();
        }

        private void UpdateRollLabel()
        {
            rollLabel.text = $"잠그지 않은 카드 다시 뽑기 <size=13><color=#cdb78f>({rolls}번)</color></size>";
        }

        private void Go()
        {
            var sm = StaffManager.Instance;
            if (sm == null) return;
            sm.StartWith(cards);
            Destroy(back);
            back = null;
            if (TimeManager.Instance != null) TimeManager.Instance.SetSpeed(1);
            ToastView.Show($"{cards[0].Name}, {cards[1].Name}, {cards[2].Name}와(과) 함께 가게를 열어요", LogKind.Staff);
        }
    }
}
