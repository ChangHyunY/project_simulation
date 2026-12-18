namespace Yawha.Core
{
    using System.Collections.Generic;
    using UnityEngine;

    // 하루 단위 돈 기록 (통계 창). Wallet이 사유와 함께 넣는다. 최근 Keep일만 남기고, 저장하지 않는다.
    public static class Ledger
    {
        public const int Keep = 7;

        // 통계 표에 늘 보이는 항목 (UI 화면 모음 "통계"). 그 밖의 사유는 이 뒤에 붙는다.
        public const string Sales = "물약 판매";
        public const string Bonus = "손님 추가 지급(120%)";
        public const string Towns = "정복한 마을 수익";
        public const string Build = "건설";
        public const string Merchant = "상인 구매";
        public const string Research = "연구";
        public const string Refund = "철거 환불";
        public const string OtherIn = "기타 수입";
        public const string OtherOut = "기타 지출";

        public static readonly string[] IncomeRows = { Sales, Bonus, Towns };
        public static readonly string[] ExpenseRows = { Build, Merchant };

        public sealed class Day
        {
            public int Index;
            public readonly Dictionary<string, int> Income = new();
            public readonly Dictionary<string, int> Expense = new();
            public int SalesCount;

            public int In(string reason) => Income.TryGetValue(reason, out var v) ? v : 0;
            public int Out(string reason) => Expense.TryGetValue(reason, out var v) ? v : 0;
            public int SalesGold => In(Sales) + In(Bonus);

            public int TotalIn
            {
                get { int s = 0; foreach (var v in Income.Values) s += v; return s; }
            }

            public int TotalOut
            {
                get { int s = 0; foreach (var v in Expense.Values) s += v; return s; }
            }
        }

        private static readonly List<Day> days = new();

        public static IReadOnlyList<Day> Days => days;
        public static event System.Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            days.Clear();
            Changed = null;
        }

        public static void Clear()
        {
            days.Clear();
            Changed?.Invoke();
        }

        public static Day Today
        {
            get
            {
                int d = TimeManager.Instance != null ? TimeManager.Instance.Day : 0;
                if (days.Count == 0 || days[days.Count - 1].Index != d)
                {
                    days.Add(new Day { Index = d });
                    while (days.Count > Keep) days.RemoveAt(0);
                }
                return days[days.Count - 1];
            }
        }

        public static void AddIncome(string reason, int amount)
        {
            if (amount <= 0) return;
            var t = Today.Income;
            t[reason] = (t.TryGetValue(reason, out var v) ? v : 0) + amount;
            Changed?.Invoke();
        }

        public static void AddExpense(string reason, int amount)
        {
            if (amount <= 0) return;
            var t = Today.Expense;
            t[reason] = (t.TryGetValue(reason, out var v) ? v : 0) + amount;
            Changed?.Invoke();
        }

        public static void CountSale() => Today.SalesCount++;
    }
}
