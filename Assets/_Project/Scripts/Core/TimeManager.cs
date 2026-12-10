namespace Yawha.Core
{
    using System;
    using UnityEngine;

    [DefaultExecutionOrder(-100)]
    public class TimeManager : Singleton<TimeManager>
    {
        private const float OneDayLen = 900f;
        // 하루 15분(900초), 낮 10분(600초), 밤 5분(300초)
        private const float DayLen = 600f, NightLen = 300f;
        private const int DayStart = 6 * 60, DayMinutes = 14 * 60, NightMinutes = 10 * 60, MinutesPerDay = 24 * 60, Minutes = 60;

        private double totalRealSeconds;     // 게임 시작부터 흐른 실제 초(배속 반영).
        private long lastAbsMin = -1;

        private int beforeSpeed = 1;
        public int Speed { get; private set; } = 1;   // 0, 1, 2, 4

        public event Action<int> OnMinute;
        public event Action<int> OnHour;
        public event Action<long> OnNewDay;
        public event Action OnDayStart;
        public event Action OnNightStart;


        private void Update()
        {
            double dt = Math.Min(Time.unscaledDeltaTime, 0.1);
            totalRealSeconds += dt * Speed;
            long day = (long)(totalRealSeconds / OneDayLen);
            double t = totalRealSeconds - day * OneDayLen;
            double offset = t < DayLen ? t / DayLen * DayMinutes : DayMinutes + (t - DayLen) / NightLen * NightMinutes;  // 0~1440
            long absMin = day * MinutesPerDay + (long)offset;
            while (lastAbsMin < absMin)
            {
                lastAbsMin++;
                int off = (int)(lastAbsMin % MinutesPerDay);
                int clock = (DayStart + off) % MinutesPerDay;
                OnMinute?.Invoke(clock);
                if (clock % Minutes == 0) OnHour?.Invoke(clock / Minutes);
                if (off == 0)
                {
                    OnNewDay?.Invoke(lastAbsMin / MinutesPerDay);
                    OnDayStart?.Invoke();
                }
                if (off == DayMinutes) OnNightStart?.Invoke();
            }
        }

        public void SetSpeed(int s)
        {
            if (s is 0 or 1 or 2 or 4) Speed = s;
        }

        public void Pause()
        {
            if (Speed == 0) return;
            beforeSpeed = Speed;
            SetSpeed(0);
        }

        public void Resume() => SetSpeed(beforeSpeed);
    }
}