using System;
using System.Collections.Generic;

namespace SlotMachine.Core
{
    /// <summary>Cycles through the allowed bet sizes (10 / 25 / 50 / 100 credits).</summary>
    public class BetController
    {
        private readonly IReadOnlyList<int> _betSteps;
        private int _index;

        public int CurrentBet => _betSteps[_index];
        public int MaxBetValue => _betSteps[_betSteps.Count - 1];
        public bool IsMin => _index == 0;
        public bool IsMax => _index == _betSteps.Count - 1;
        public event Action<int> BetChanged;

        public BetController(IReadOnlyList<int> betSteps = null)
        {
            _betSteps = betSteps ?? new List<int> { 10, 25, 50, 100 };
            _index = 0;
        }

        public void Increase()
        {
            _index = Math.Min(_index + 1, _betSteps.Count - 1);
            BetChanged?.Invoke(CurrentBet);
        }

        public void Decrease()
        {
            _index = Math.Max(_index - 1, 0);
            BetChanged?.Invoke(CurrentBet);
        }

        /// <summary>Jump straight to the largest bet step.</summary>
        public void MaxBet()
        {
            _index = _betSteps.Count - 1;
            BetChanged?.Invoke(CurrentBet);
        }

        /// <summary>
        /// Insufficient-balance recovery: select the largest step the
        /// wallet can afford. Returns false if even the minimum bet is
        /// unaffordable (the UI then offers a balance reset/top-up).
        /// </summary>
        public bool SelectAffordableBet(int balance)
        {
            int best = -1;
            for (int i = 0; i < _betSteps.Count; i++)
                if (_betSteps[i] <= balance) best = i;
            if (best < 0) return false;
            _index = best;
            BetChanged?.Invoke(CurrentBet);
            return true;
        }
    }
}
