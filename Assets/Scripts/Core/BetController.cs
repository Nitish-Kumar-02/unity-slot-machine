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
    }
}
