namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Customers;
    using Yawha.Staff;

    // 상단 바 칸들: 일급 합계, 만족 주민, 판매·매출 (UI 화면 모음 "상단 바")
    public sealed class TopStatsView : MonoBehaviour
    {
        private Text wages, satisfied, sales;
        private float timer;

        private void Start()
        {
            var root = HudCanvas.Find().Root;
            // 골드 칸 아래로 세로로 쌓는다 (가운데 위는 시계 HUD 자리)
            wages = Chip(root, "Wages", -66);
            satisfied = Chip(root, "Satisfied", -110);
            sales = Chip(root, "Sales", -154);
        }

        private static Text Chip(RectTransform root, string name, float y)
        {
            var chip = UiKit.Panel(name, root, UiKit.WoodLight, UiKit.Edge).rectTransform
                .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, y), new Vector2(240, 38));
            var t = UiKit.Label("Text", chip, "", 16, UiKit.Light, TextAnchor.MiddleLeft);
            t.supportRichText = true;
            t.rectTransform.Fill(8, 0, 8, 0);
            return t;
        }

        private void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.25f;
            var sm = StaffManager.Instance;
            var cm = CustomerManager.Instance;
            wages.text = $"<size=12><color=#cdb78f>일급 합계</color></size> <b>{(sm != null ? sm.TotalWage : 0)}G</b>";
            int pop = cm != null ? cm.Roster.Count : 0;
            satisfied.text = $"<size=12><color=#cdb78f>만족 주민</color></size> <b>{(cm != null ? cm.SatisfiedCount : 0)}</b><size=12> / {pop}</size>";
            sales.text = $"<size=12><color=#cdb78f>판매</color></size> <b>{(cm != null ? cm.SalesCount : 0)}</b>  <size=12><color=#cdb78f>매출</color></size> <b>{(cm != null ? cm.Revenue : 0)}G</b>";
        }
    }
}
