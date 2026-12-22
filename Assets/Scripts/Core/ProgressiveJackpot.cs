using System;

namespace SlotMachine.Core
{
    /// <summary>
    /// Progressive jackpot pool (bonus feature). Seeded at 500 credits and
    /// fed by 2% of every PAID bet; free spins do not contribute. Landing
    /// three Sevens pays the 50x line win PLUS the whole pool, then the
    /// pool reseeds. Pure logic, mirrored by slot-logic.js in the WebGL
    /// build and covered by EditMode tests.
    /// </summary>
    public class ProgressiveJackpot
    {
        public const int DefaultSeed = 500;
        public const double DefaultContributionRate = 0.02;

        private readonly int _seed;
        private readonly double _rate;
        private double _pool;

        public event Action<int> PoolChanged;

        public ProgressiveJackpot(int seed = DefaultSeed, double rate = DefaultContributionRate)
        {
            _seed = seed;
            _rate = rate;
            _pool = seed;
        }

        /// <summary>Whole credits currently in the pool (what the meter shows).</summary>
        public int DisplayPool => (int)Math.Floor(_pool);
        public int TimesWon { get; private set; }

        /// <summary>Feed the pool from a paid bet. Free spins pass 0.</summary>
        public void Contribute(int paidBet)
        {
            if (paidBet <= 0) return;
            _pool += paidBet * _rate;
            PoolChanged?.Invoke(DisplayPool);
        }

        /// <summary>Pays out the whole pool and reseeds it.</summary>
        public int Award()
        {
            int amount = DisplayPool;
            _pool = _seed;
            TimesWon++;
            PoolChanged?.Invoke(DisplayPool);
            return amount;
        }

        public void Reset()
        {
            _pool = _seed;
            TimesWon = 0;
            PoolChanged?.Invoke(DisplayPool);
        }
    }
}
