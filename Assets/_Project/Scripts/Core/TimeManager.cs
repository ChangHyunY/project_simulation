namespace Yawha.Core
{
    using System;
    using System.Collections.Generic;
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

        // 게임 시작부터 지난 게임 분 (06:00 = 0). 타이머와 진행도 계산의 기준.
        public long TotalMinutes => Math.Max(0, lastAbsMin);
        public int Day => (int)(TotalMinutes / MinutesPerDay);
        public int ClockMinutes => (DayStart + (int)(TotalMinutes % MinutesPerDay)) % MinutesPerDay;   // 0~1439, 자정 = 0
        public int Hour => ClockMinutes / Minutes;
        public int Minute => ClockMinutes % Minutes;
        public bool IsNight => TotalMinutes % MinutesPerDay >= DayMinutes;

        // 게임 시간 타이머: minutes 분 뒤에 한 번 부른다. 일시정지하면 같이 멈춘다.
        private readonly struct Timer
        {
            public Timer(int id, long due, Action callback) { Id = id; Due = due; Callback = callback; }
            public int Id { get; }
            public long Due { get; }
            public Action Callback { get; }
        }

        private readonly List<Timer> timers = new();
        private readonly List<Timer> firing = new();
        private int nextTimerId = 1;


        // 이번 프레임에 흐른 게임 분(소수). 직원 작업 진행, 이동 속도 같은 연속 값에 쓴다.
        public float DeltaMinutes { get; private set; }
        // 실제 1초에 흐르는 게임 분 (배속 반영, 일시정지면 0). 낮 1.4, 밤 2.0 (1x)
        public float MinutesPerSecond => Speed * (IsNight ? NightMinutes / NightLen : DayMinutes / DayLen);
        private double exactMinutes;

        // 파산 후 처음부터: 시계와 타이머를 게임 시작 상태로
        public void ResetClock()
        {
            totalRealSeconds = 0;
            exactMinutes = 0;
            lastAbsMin = -1;
            timers.Clear();
            DeltaMinutes = 0f;
            Speed = 1;
            beforeSpeed = 1;
        }

        private void Update()
        {
            double dt = Math.Min(Time.unscaledDeltaTime, 0.1);
            totalRealSeconds += dt * Speed;
            long day = (long)(totalRealSeconds / OneDayLen);
            double t = totalRealSeconds - day * OneDayLen;
            double offset = t < DayLen ? t / DayLen * DayMinutes : DayMinutes + (t - DayLen) / NightLen * NightMinutes;  // 0~1440
            double exact = day * MinutesPerDay + offset;
            DeltaMinutes = (float)(exact - exactMinutes);
            exactMinutes = exact;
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
                FireTimers(lastAbsMin);
            }
        }

        public int Schedule(float minutes, Action callback)
        {
            if (callback == null) return 0;
            long due = TotalMinutes + Math.Max(1, (long)Math.Ceiling(minutes));
            int id = nextTimerId++;
            timers.Add(new Timer(id, due, callback));
            return id;
        }

        public bool Cancel(int id)
        {
            for (int i = 0; i < timers.Count; i++)
            {
                if (timers[i].Id != id) continue;
                timers.RemoveAt(i);
                return true;
            }
            return false;
        }

        // 남은 게임 분. 없는 타이머면 -1.
        public long RemainingMinutes(int id)
        {
            foreach (var t in timers)
                if (t.Id == id) return Math.Max(0, t.Due - TotalMinutes);
            return -1;
        }

        private void FireTimers(long now)
        {
            if (timers.Count == 0) return;
            firing.Clear();
            for (int i = timers.Count - 1; i >= 0; i--)
            {
                if (timers[i].Due > now) continue;
                firing.Add(timers[i]);
                timers.RemoveAt(i);
            }
            // 등록 순서대로 부른다 (뒤에서 지웠으니 거꾸로).
            for (int i = firing.Count - 1; i >= 0; i--)
                firing[i].Callback();
        }

        // 불러오기: 06:00부터 지난 게임 분으로 시계를 옮긴다. 이벤트는 다시 부르지 않는다.
        public void Restore(long minutes, int speed)
        {
            minutes = Math.Max(0, minutes);
            long day = minutes / MinutesPerDay;
            int off = (int)(minutes % MinutesPerDay);
            double t = off < DayMinutes ? off / (double)DayMinutes * DayLen : DayLen + (off - DayMinutes) / (double)NightMinutes * NightLen;
            totalRealSeconds = day * OneDayLen + t;
            exactMinutes = minutes;
            lastAbsMin = minutes;
            timers.Clear();
            DeltaMinutes = 0f;
            beforeSpeed = 1;
            Speed = 1;
            SetSpeed(speed);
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