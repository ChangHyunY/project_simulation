namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.UI;
    using Yawha.Core;

    // 시계 HUD 표시 전용. 시간 규칙은 TimeManager에 있다.
    public class ClockHudView : MonoBehaviour
    {
        private static readonly int[] Speeds = { 0, 1, 2, 4 };
        private const int NightFrom = 14;   // 0번 칸 = 06시, 14번 칸 = 20시

        private static readonly Color Day = new Color32(0xC9, 0x9A, 0x3A, 0xFF);
        private static readonly Color Night = new Color32(0x3A, 0x42, 0x90, 0xFF);
        private static readonly Color DayPast = new Color32(0x7A, 0x5A, 0x24, 0xFF);
        private static readonly Color NightPast = new Color32(0x26, 0x2B, 0x5A, 0xFF);
        private static readonly Color Now = new Color32(0xFF, 0xF3, 0xD6, 0xFF);
        private static readonly Color Ink = new Color32(0xF3, 0xE6, 0xC8, 0xFF);
        private static readonly Color InkOn = new Color32(0x2A, 0x1D, 0x14, 0xFF);

        [SerializeField] private Text dayLabel;
        [SerializeField] private Image[] cells;            // 24칸
        [SerializeField] private Button[] speedButtons;    // II, 1x, 2x, 4x 순서
        [SerializeField] private Sprite buttonSprite, buttonHoverSprite, buttonOnSprite;

        private int nowIndex;
        private int shownSpeed = -1;

        private void Awake()
        {
            for (int i = 0; i < Speeds.Length; i++)
            {
                int s = Speeds[i];
                speedButtons[i].onClick.AddListener(() => OnSpeedClicked(s));
            }
            SetHour(6);
        }

        private void OnEnable()
        {
            TimeManager.Instance.OnHour += SetHour;
            TimeManager.Instance.OnNewDay += SetDay;
        }

        private void OnDisable()
        {
            if (TimeManager.Instance == null) return;
            TimeManager.Instance.OnHour -= SetHour;
            TimeManager.Instance.OnNewDay -= SetDay;
        }

        private void Update()
        {
            int speed = TimeManager.Instance.Speed;
            if (speed != shownSpeed) ShowSpeed(speed);

            // 일시정지 중에는 지금 칸이 0.5초마다 깜빡인다.
            if (speed == 0)
            {
                var c = Now;
                c.a = Time.unscaledTime % 1f < 0.5f ? 1f : 0.35f;
                cells[nowIndex].color = c;
            }
        }

        private void OnSpeedClicked(int speed)
        {
            var tm = TimeManager.Instance;
            if (speed != 0) tm.SetSpeed(speed);
            else if (tm.Speed == 0) tm.Resume();   // 일시정지 중에 II를 다시 누르면 이전 속도로
            else tm.Pause();
        }

        // TimeManager에 속도 변경 이벤트가 없어서, 다른 곳에서 Pause()해도 따라가도록 Update에서 비교한다.
        private void ShowSpeed(int speed)
        {
            shownSpeed = speed;
            cells[nowIndex].color = Now;

            for (int i = 0; i < Speeds.Length; i++)
            {
                bool on = Speeds[i] == speed;
                var b = speedButtons[i];
                b.image.sprite = on ? buttonOnSprite : buttonSprite;
                var st = b.spriteState;
                st.highlightedSprite = st.pressedSprite = on ? buttonOnSprite : buttonHoverSprite;
                b.spriteState = st;

                // 눌린 버튼은 내용이 3px 내려가고 글자가 어두워진다.
                var face = (RectTransform)b.transform.GetChild(0);
                face.anchoredPosition = new Vector2(0f, on ? -3f : 0f);
                foreach (var g in face.GetComponentsInChildren<Graphic>()) g.color = on ? InkOn : Ink;
            }
        }

        private void SetDay(long dayIndex) => dayLabel.text = $"{dayIndex + 1}일차";

        private void SetHour(int hour)
        {
            nowIndex = (hour - 6 + 24) % 24;
            for (int i = 0; i < cells.Length; i++)
            {
                bool night = i >= NightFrom;
                cells[i].color = i == nowIndex ? Now : i < nowIndex ? (night ? NightPast : DayPast) : (night ? Night : Day);
                cells[i].rectTransform.sizeDelta = new Vector2(0f, i == nowIndex ? 30f : 24f);
            }
        }
    }
}
