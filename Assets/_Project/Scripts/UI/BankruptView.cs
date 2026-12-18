namespace Yawha.UI
{
    using UnityEngine;
    using Yawha.Core;
    using Yawha.Customers;
    using Yawha.Staff;

    // 파산 창: 잔고가 마이너스인 채로 3일이 지나면 뜬다. [처음부터]로 현재 마을을 다시 시작한다.
    public sealed class BankruptView : MonoBehaviour
    {
        private void Start()
        {
            var pay = FindFirstObjectByType<Bankruptcy>();
            if (pay != null) pay.BankruptNow += Show;
        }

        private void Show()
        {
            var root = HudCanvas.Find().Root;
            var back = UiKit.Panel("BankruptBack", root, new Color(0.05f, 0.03f, 0.02f, 0.7f));
            back.rectTransform.Fill();
            var card = UiKit.Panel("Card", back.transform, UiKit.Wood, UiKit.Gold, 3f).rectTransform
                .Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 320));
            var cm = CustomerManager.Instance;
            string stats = cm != null ? $"판매 {cm.SalesCount}병 · 매출 {cm.Revenue}G · 만족 주민 {cm.SatisfiedCount}/{cm.Roster.Count}" : "";
            var t = UiKit.Label("Text", card,
                $"<size=30><b>파산했어요</b></size>\n\n잔고가 마이너스인 채로 3일이 지났어요.\n이 마을을 처음부터 다시 시작해요.\n\n<size=14><color=#cdb78f>{stats}</color></size>",
                18, UiKit.Light, TextAnchor.UpperCenter);
            t.supportRichText = true;
            t.rectTransform.Fill(20, 24, 20, 80);
            var b = UiKit.TextButton("Restart", card, "처음부터", 20, UiKit.Gold, UiKit.Ink, Bankruptcy.Restart);
            b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(200, 48));
        }
    }
}
