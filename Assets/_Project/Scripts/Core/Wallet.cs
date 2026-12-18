namespace Yawha.Core
{
    using System;
    using UnityEngine;

    // 소지금. 들고 나는 돈은 사유와 함께 Ledger(하루 기록)에 남는다.
    public sealed class Wallet : Singleton<Wallet>
    {
        [SerializeField] private int startGold = 100;

        public int Gold { get; private set; }
        public event Action<int> GoldChanged;      // 나중에 HUD가 구독

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;
            Gold = startGold;
        }

        public bool CanAfford(int amount) => amount >= 0 && amount <= Gold;

        public bool TrySpend(int amount, string reason = Ledger.OtherOut)
        {
            if (amount < 0)
            {
                Debug.LogError($"지출 금액 {amount}는 음수일 수 없습니다.", this);
                return false;
            }
            if (amount > Gold) return false;
            Gold -= amount;
            Ledger.AddExpense(reason, amount);
            GoldChanged?.Invoke(Gold);
            return true;
        }

        // 일급처럼 잔고가 모자라도 빠지는 지출 (마이너스 가능)
        public void Charge(int amount, string reason = Ledger.OtherOut)
        {
            if (amount < 0)
            {
                Debug.LogError($"지출 금액 {amount}는 음수일 수 없습니다.", this);
                return;
            }
            Gold -= amount;
            Ledger.AddExpense(reason, amount);
            GoldChanged?.Invoke(Gold);
        }

        // 파산 후 처음부터
        public void ResetGold()
        {
            Gold = startGold;
            Ledger.Clear();
            GoldChanged?.Invoke(Gold);
        }

        // 불러오기
        public void SetGold(int gold)
        {
            Gold = gold;
            Ledger.Clear();     // 불러온 판은 기록을 새로 센다
            GoldChanged?.Invoke(Gold);
        }

        public void Add(int amount, string reason = Ledger.OtherIn)
        {
            if (amount < 0)
            {
                Debug.LogError($"{amount}는 음수일 수 없습니다.", this);
                return;
            }
            Gold += amount;
            Ledger.AddIncome(reason, amount);
            GoldChanged?.Invoke(Gold);
        }
    }
}