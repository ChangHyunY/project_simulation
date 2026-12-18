namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.UI;

    // 좌상단 버튼으로 여는 가운데 창의 공통 틀: 어두운 바탕(빈 곳 클릭 닫기) + 제목 + ✕ + 본문.
    // fullScreen이면 화면 전체를 덮는다 (지도).
    public abstract class HudModal : MonoBehaviour, IHudWindow
    {
        private GameObject back;
        protected RectTransform Body { get; private set; }
        protected Text Foot { get; private set; }
        private float timer;

        protected abstract string Title { get; }
        protected virtual Vector2 PanelSize => new Vector2(1080, 680);
        protected virtual bool FullScreen => false;
        protected virtual float RefreshSeconds => 0.5f;

        public bool IsOpen => back != null && back.activeSelf;

        protected virtual void Start()
        {
            var root = HudCanvas.Find().Root;
            back = UiKit.Backdrop(GetType().Name + "Back", root, 0.55f, () => Show(false));

            var panel = UiKit.Panel("Panel", back.transform, UiKit.Wood, UiKit.Edge, 3f).rectTransform;
            if (FullScreen) panel.Fill();
            else panel.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), PanelSize);
            // 창 안을 눌러도 닫히지 않게 바탕 버튼보다 위에서 클릭을 막는다
            panel.GetComponent<Image>().raycastTarget = true;

            var head = UiKit.Rect("Head", panel);
            head.anchorMin = new Vector2(0, 1);
            head.anchorMax = new Vector2(1, 1);
            head.pivot = new Vector2(0.5f, 1);
            head.anchoredPosition = Vector2.zero;
            head.sizeDelta = new Vector2(0, 60);
            UiKit.Label("Title", head, Title, 26, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.Fill(20, 0, 80, 0);
            var close = UiKit.TextButton("X", head, "✕", 20, UiKit.WoodDark, UiKit.Parch, () => Show(false));
            close.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(40, 38));

            Body = UiKit.Rect("Body", panel);
            Body.Fill(16, 64, 16, 40);

            Foot = UiKit.Label("Foot", panel, "", 13, UiKit.Muted, TextAnchor.LowerLeft);
            Foot.supportRichText = true;
            Foot.rectTransform.Fill(18, 0, 18, 10);
            Foot.rectTransform.anchorMax = new Vector2(1, 0);
            Foot.rectTransform.offsetMax = new Vector2(-18, 34);

            Build(Body);
            HudWindows.Register(this);
            back.SetActive(false);
        }

        protected virtual void OnDestroy() => HudWindows.Unregister(this);

        public void Toggle() => HudWindows.Toggle(this);

        public void Show(bool on)
        {
            if (back == null) return;
            back.SetActive(on);
            if (on)
            {
                timer = RefreshSeconds;
                Refresh();
            }
        }

        protected virtual void Update()
        {
            if (!IsOpen) return;
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = RefreshSeconds;
            Refresh();
        }

        protected abstract void Build(RectTransform body);
        protected abstract void Refresh();
    }
}
