namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Customers;
    using Yawha.Production;
    using Yawha.Staff;

    // 화면 위쪽에 잠깐 뜨는 알림 (일급 지급, 지원금, 손님 만족, 약초밭 오픈 등)
    public sealed class ToastView : MonoBehaviour
    {
        private const float Life = 5f;
        private RectTransform stack;
        private readonly List<(GameObject go, float until)> items = new();

        private static ToastView instance;

        public static void Show(string text)
        {
            if (instance != null) instance.Push(text);
            else Debug.Log($"[Toast] {text}");
        }

        private void Awake()
        {
            instance = this;
            var root = HudCanvas.Find().Root;
            stack = UiKit.Rect("Toasts", root).Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(560, 10));
            var col = UiKit.Column(stack.gameObject, 6, 0);
            col.childAlignment = TextAnchor.UpperCenter;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Start()
        {
            var pay = FindFirstObjectByType<Payroll>();
            if (pay != null) pay.Notice += Push;
            if (StaffManager.Instance != null) StaffManager.Instance.Notice += Push;
            var pm = ProductionManager.Instance;
            if (pm != null) pm.HerbFieldOpened += () => Push("약초밭(산농원)이 열렸어요! 직원 창에서 실외·채집 우선순위를 확인하세요.");
            var rm = Yawha.Research.ResearchManager.Instance;
            if (rm != null) rm.Notice += Push;
            var cm = CustomerManager.Instance;
            if (cm != null)
            {
                cm.OpenChanged += open => Push(open ? "포션 거치대와 가판대가 생겨서 손님이 오기 시작해요." : "거치대나 가판대가 없어서 손님이 오지 않아요.");
                cm.Notice += Push;
                cm.ResidentSatisfied += r => Push($"{r.Name}({r.TypeName})이(가) 만족했어요! 만족 주민 {cm.SatisfiedCount}/{cm.Roster.Count}");
            }
        }

        public void Push(string text)
        {
            var p = UiKit.Panel("Toast", stack, UiKit.WoodLight, UiKit.Gold, 1f);
            p.Size(560, 38);
            var t = UiKit.Label("Text", p.transform, text, 16, UiKit.Light, TextAnchor.MiddleCenter);
            t.rectTransform.Fill(10, 0, 10, 0);
            items.Add((p.gameObject, Time.unscaledTime + Life));
            if (items.Count > 4)
            {
                Destroy(items[0].go);
                items.RemoveAt(0);
            }
        }

        private void Update()
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime < items[i].until) continue;
                Destroy(items[i].go);
                items.RemoveAt(i);
            }
        }
    }
}
