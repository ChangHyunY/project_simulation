namespace Yawha.UI
{
    using System.Linq;
    using UnityEngine;
    using UnityEngine.UIElements;
    using Yawha.Core;

    // 시계 HUD 표시 전용. 시간 규칙은 TimeManager에 있다.
    [RequireComponent(typeof(UIDocument))]
    public class ClockHudView : MonoBehaviour
    {
        private static readonly int[] Speeds = { 0, 1, 2, 4 };

        private VisualElement hud;
        private Label dayLabel;
        private VisualElement[] cells;
        private Button[] speedButtons;
        private IVisualElementScheduledItem blink;
        private int nowIndex = -1;
        private int shownSpeed = -1;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;   // 빈 곳 클릭은 게임 화면으로
            hud = root.Q("clock-hud");
            dayLabel = root.Q<Label>("day");
            cells = root.Q("bar").Children().ToArray();

            speedButtons = new Button[Speeds.Length];
            for (int i = 0; i < Speeds.Length; i++)
            {
                int s = Speeds[i];
                speedButtons[i] = root.Q<Button>($"speed-{s}");
                speedButtons[i].clicked += () => OnSpeedClicked(s);
            }

            blink = hud.schedule.Execute(() => cells[nowIndex].ToggleInClassList("cell--dim")).Every(500);
            blink.Pause();

            SetHour(6);
            var tm = TimeManager.Instance;
            tm.OnHour += SetHour;
            tm.OnNewDay += SetDay;
        }

        private void OnDisable()
        {
            var tm = TimeManager.Instance;
            if (tm == null) return;
            tm.OnHour -= SetHour;
            tm.OnNewDay -= SetDay;
        }

        // TimeManager에 속도 변경 이벤트가 없어서, 다른 곳에서 Pause()해도 따라가도록 매 프레임 비교한다.
        private void Update()
        {
            int speed = TimeManager.Instance.Speed;
            if (speed == shownSpeed) return;
            shownSpeed = speed;

            for (int i = 0; i < Speeds.Length; i++)
                speedButtons[i].EnableInClassList("pb--on", Speeds[i] == speed);

            bool paused = speed == 0;
            hud.EnableInClassList("hud--paused", paused);
            if (paused) blink.Resume();
            else { blink.Pause(); cells[nowIndex].RemoveFromClassList("cell--dim"); }
        }

        private void OnSpeedClicked(int speed)
        {
            var tm = TimeManager.Instance;
            if (speed != 0) tm.SetSpeed(speed);
            else if (tm.Speed == 0) tm.Resume();   // 일시정지 중에 II를 다시 누르면 이전 속도로
            else tm.Pause();
        }

        private void SetDay(long dayIndex) => dayLabel.text = $"{dayIndex + 1}일차";

        private void SetHour(int hour)
        {
            if (nowIndex >= 0) cells[nowIndex].RemoveFromClassList("cell--dim");
            nowIndex = (hour - 6 + 24) % 24;   // 0번 칸 = 06시
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].EnableInClassList("cell--past", i < nowIndex);
                cells[i].EnableInClassList("cell--now", i == nowIndex);
            }
        }
    }
}
