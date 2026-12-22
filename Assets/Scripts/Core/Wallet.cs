using System;

namespace SlotMachine.Core
{
    /// <summary>
    /// Player credit balance. All money movement goes through this class so
    /// the balance can never go negative or be edited from UI code directly.
    /// </summary>
    public class Wallet
    {
        public int Balance { get; private set; }
        public event Action<int> BalanceChanged;

        public Wallet(int startingBalance)
        {
            Balance = Math.Max(0, startingBalance);
        }

        public bool CanAfford(int amount) => amount > 0 && Balance >= amount;

        /// <summary>Places a bet. Returns false (and changes nothing) if unaffordable.</summary>
        public bool TryDebit(int amount)
        {
            if (!CanAfford(amount)) return false;
            Balance -= amount;
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public void Credit(int amount)
        {
            if (amount <= 0) return;
            Balance += amount;
            BalanceChanged?.Invoke(Balance);
        }

        public void Reset(int startingBalance)
        {
            Balance = Math.Max(0, startingBalance);
            BalanceChanged?.Invoke(Balance);
        }
    }
}
