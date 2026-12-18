namespace Yawha.Staff
{
    using System;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using Yawha.Core;

    // 하루가 끝날 때(06:00) 일급을 내고, 돈이 모자라면 지원금(최초 1회) → 직원 퇴사 → 3일 마이너스면 파산 (기획서 경제).
    // 지원금 액수와 대출은 밸런싱 전이라 임시 값 / 미구현.
    public sealed class Payroll : MonoBehaviour
    {
        [SerializeField] private int subsidy = 500;
        [SerializeField] private int bankruptDays = 3;

        private bool subsidyUsed;

        public int NegativeDays { get; private set; }
        public int LastWages { get; private set; }
        public bool Bankrupt { get; private set; }

        public bool SubsidyUsed => subsidyUsed;

        // 불러오기
        public void Restore(bool usedSubsidy, int negativeDays)
        {
            subsidyUsed = usedSubsidy;
            NegativeDays = negativeDays;
        }

        public event Action<string> Notice;
        public event Action BankruptNow;

        private void OnEnable()
        {
            if (TimeManager.Instance != null) TimeManager.Instance.OnNewDay += OnNewDay;
        }

        private void OnDisable()
        {
            if (TimeManager.Instance != null) TimeManager.Instance.OnNewDay -= OnNewDay;
        }

        private void OnNewDay(long day)
        {
            if (day <= 0 || Bankrupt) return;      // 게임 시작 06:00은 건너뛴다
            var wallet = Wallet.Instance;
            var sm = StaffManager.Instance;
            if (wallet == null || sm == null) return;

            int wages = sm.TotalWage;
            LastWages = wages;
            if (wages > 0)
            {
                wallet.Charge(wages);
                Notice?.Invoke($"{day}일차 끝 · 일급 {wages}G 지급");
            }

            if (wallet.Gold < 0)
            {
                if (!subsidyUsed)
                {
                    subsidyUsed = true;
                    wallet.Add(subsidy);
                    Notice?.Invoke($"돈이 모자라 지원금 {subsidy}G를 받았어요 (한 번만)");
                }
                else if (sm.Workers.Count > 0)
                {
                    var w = sm.Workers[UnityEngine.Random.Range(0, sm.Workers.Count)];
                    Notice?.Invoke($"일급이 밀려서 {w.Member.Name}이(가) 떠났어요");
                    sm.Fire(w);
                }
            }

            NegativeDays = wallet.Gold < 0 ? NegativeDays + 1 : 0;
            if (NegativeDays > 0 && NegativeDays < bankruptDays)
                Notice?.Invoke($"잔고가 마이너스예요 · {bankruptDays - NegativeDays}일 안에 메우지 못하면 파산");
            if (NegativeDays >= bankruptDays)
            {
                Bankrupt = true;
                if (TimeManager.Instance != null) TimeManager.Instance.SetSpeed(0);
                BankruptNow?.Invoke();
            }
        }

        // 파산하면 현재 마을만 처음부터 다시 시작 (정복한 마을은 아직 없음)
        public static void Restart()
        {
            if (Wallet.Instance != null) Wallet.Instance.ResetGold();
            if (TimeManager.Instance != null) TimeManager.Instance.ResetClock();
            JobBoard.BuildClaims.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
