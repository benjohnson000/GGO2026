using System;

namespace ggo2026
{
    /// <summary>
    /// The player's coins, with no presentation. Gains and spends apply instantly; <see cref="CoinsView"/> shows them
    /// in step with playback (coins from tiles count up as they land on the icon).
    /// <para>
    /// <see cref="DebtLimit"/> (0 by default, raised by charms such as IOU) lets spending take <see cref="Amount"/> below
    /// 0, down to minus the limit. Gains pay the debt off first, since they just add to the amount.
    /// </para>
    /// </summary>
    public class CoinPurse
    {
        private int debtLimit;

        /// <summary>The coins held. Below 0 while the player is in debt.</summary>
        public int Amount { get; private set; }

        /// <summary>
        /// How far below 0 spending may take <see cref="Amount"/>. At least 0. Lowering it while in debt keeps the debt;
        /// it only stops further spending.
        /// </summary>
        public int DebtLimit
        {
            get => debtLimit;
            set => debtLimit = Math.Max(0, value);
        }

        /// <summary>True while <see cref="Amount"/> is below 0.</summary>
        public bool InDebt => Amount < 0;

        /// <summary>Raised after every change, with the old and new amounts.</summary>
        public event Action<int, int> Changed;

        public CoinPurse(int startingAmount = 0)
        {
            Amount = Math.Max(0, startingAmount);
        }

        /// <summary>Adds <paramref name="amount"/> coins. Does nothing for 0 or less.</summary>
        public void Gain(int amount)
        {
            if (amount <= 0) return;
            Set(Amount + amount);
        }

        /// <summary>True if spending <paramref name="cost"/> keeps <see cref="Amount"/> at or above minus <see cref="DebtLimit"/>.</summary>
        public bool CanAfford(int cost)
        {
            return cost <= Amount + DebtLimit;
        }

        /// <summary>
        /// Removes <paramref name="cost"/> coins if the player can afford it (<see cref="CanAfford"/>, debt included).
        /// Returns false (and changes nothing) otherwise.
        /// </summary>
        public bool TrySpend(int cost)
        {
            if (cost < 0 || !CanAfford(cost)) return false;
            if (cost > 0) Set(Amount - cost);
            return true;
        }

        private void Set(int amount)
        {
            int old = Amount;
            Amount = amount;
            Changed?.Invoke(old, amount);
        }
    }
}
