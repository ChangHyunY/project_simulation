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