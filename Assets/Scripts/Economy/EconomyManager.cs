using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarnetTycoon.Economy
{
    /// <summary>Single source of truth for the local wallet, operating costs, and financial report.</summary>
    public sealed class EconomyManager : MonoBehaviour
    {
        [Serializable]
        public sealed class Transaction
        {
            public string Description;
            public long Amount;
            public int Day;
            public float GameHour;
        }

        public static EconomyManager Instance { get; private set; }
        public long Balance { get; private set; } = 5_000_000;
        public long DailyIncome { get; private set; }
        public long DailyExpenses { get; private set; }
        public int Day { get; private set; } = 1;
        public float GameHour { get; private set; } = 8f;
        public float GameMinutesPerRealSecond { get; set; } = 10f;
        public long InternetCostPerDay { get; set; } = 35_000;
        public long ElectricityCostPerDay { get; set; } = 48_000;
        public long StaffCostPerDay { get; set; }
        public IReadOnlyList<Transaction> Transactions => transactions;
        public event Action<long> BalanceChanged;

        private readonly List<Transaction> transactions = new List<Transaction>();
        private float minuteAccumulator;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            AddTransaction("Modal awal", 0);
        }

        private void Update()
        {
            minuteAccumulator += Time.deltaTime * GameMinutesPerRealSecond;
            while (minuteAccumulator >= 1f)
            {
                minuteAccumulator -= 1f;
                GameHour += 1f / 60f;
                if (GameHour >= 24f)
                {
                    GameHour -= 24f;
                    CloseBusinessDay();
                }
            }
        }

        public bool TrySpend(long amount, string reason)
        {
            if (amount < 0 || Balance < amount) return false;
            Balance -= amount;
            DailyExpenses += amount;
            AddTransaction(reason, -amount);
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public void AddIncome(long amount, string reason)
        {
            if (amount <= 0) return;
            Balance += amount;
            DailyIncome += amount;
            AddTransaction(reason, amount);
            BalanceChanged?.Invoke(Balance);
        }

        public void RecordOperatingExpense(long amount, string reason)
        {
            if (amount <= 0) return;
            long charged = Math.Min(Balance, amount);
            Balance -= charged;
            DailyExpenses += amount;
            AddTransaction(reason, -amount);
            BalanceChanged?.Invoke(Balance);
        }

        public void SetBalance(long amount, string reason)
        {
            if (amount < 0) return;
            long delta = amount - Balance;
            Balance = amount;
            AddTransaction(reason, delta);
            BalanceChanged?.Invoke(Balance);
        }

        public float GetDayProgress() => GameHour / 24f;

        private void CloseBusinessDay()
        {
            RecordOperatingExpense(ElectricityCostPerDay, "Tagihan listrik harian");
            RecordOperatingExpense(InternetCostPerDay, "Tagihan internet harian");
            RecordOperatingExpense(StaffCostPerDay, "Gaji karyawan harian");
            Day++;
            DailyIncome = 0;
            DailyExpenses = 0;
        }

        private void AddTransaction(string description, long amount)
        {
            transactions.Insert(0, new Transaction { Description = description, Amount = amount, Day = Day, GameHour = GameHour });
            if (transactions.Count > 100) transactions.RemoveAt(transactions.Count - 1);
        }

        private void OnGUI()
        {
            if (Instance != this) return;
            float scale = Mathf.Clamp(Screen.width / 1100f, 0.8f, 1.25f);
            GUI.skin.label.fontSize = Mathf.RoundToInt(15 * scale);
            float width = 300 * scale;
            GUI.Box(new Rect(Screen.width - width - 14, 14, width, 105 * scale), "KEUANGAN");
            GUI.Label(new Rect(Screen.width - width, 40 * scale, width - 24, 24), $"Hari {Day}  {Mathf.FloorToInt(GameHour):00}:{Mathf.FloorToInt((GameHour % 1) * 60):00}");
            GUI.Label(new Rect(Screen.width - width, 64 * scale, width - 24, 24), $"Hari ini: +Rp{DailyIncome:N0} / -Rp{DailyExpenses:N0}");
        }
    }
}
