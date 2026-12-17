namespace Yawha.Core
{
    using System;
    using UnityEngine;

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

        public bool TrySpend(int amount)
        {
            if (amount < 0)
            {
                Debug.LogError($"지출 금액 {amount}는 음수일 수 없습니다.", this);
                return false;
            }
            if (amount > Gold) return false;
            Gold -= amount;
            GoldChanged?.Invoke(Gold);
            return true;
        }

        // 일급처럼 잔고가 모자라도 빠지는 지출 (마이너스 가능)
        public void Charge(int amount)
        {
            if (amount < 0)
            {
                Debug.LogError($"지출 금액 {amount}는 음수일 수 없습니다.", this);
                return;
            }
            Gold -= amount;
            GoldChanged?.Invoke(Gold);
        }

        // 파산 후 처음부터
        public void ResetGold()
        {
            Gold = startGold;
            GoldChanged?.Invoke(Gold);
        }

        // 불러오기
        public void SetGold(int gold)
        {
            Gold = gold;
            GoldChanged?.Invoke(Gold);
        }

        public void Add(int amount)
        {
            if (amount < 0)
            {
                Debug.LogError($"{amount}는 음수일 수 없습니다.", this);
                return;
            }
            Gold += amount;
            GoldChanged?.Invoke(Gold);
        }
    }
}