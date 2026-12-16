namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Core;

    // 상단 바의 골드 칸
    public sealed class GoldView : MonoBehaviour
    {
        private Text amount;

        private void Awake()
        {
            var root = HudCanvas.Find().Root;
            var chip = UiKit.Panel("Gold", root, UiKit.WoodLight, UiKit.Edge).rectTransform
                .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(170, 48));
            amount = UiKit.Label("Amount", chip, "0", 24, UiKit.Light, TextAnchor.MiddleRight, FontStyle.Bold);
            amount.rectTransform.Fill(12, 0, 46, 0);
            var unit = UiKit.Label("Unit", chip, "G", 18, UiKit.Muted, TextAnchor.MiddleRight);
            unit.rectTransform.Fill(0, 0, 14, 0);
        }

        private void OnEnable()
        {
            if (Wallet.Instance == null) return;
            Wallet.Instance.GoldChanged += Show;
            Show(Wallet.Instance.Gold);
        }

        private void OnDisable()
        {
            if (Wallet.Instance == null) return;
            Wallet.Instance.GoldChanged -= Show;
        }

        private void Show(int gold) => amount.text = gold.ToString("N0");
    }
}
