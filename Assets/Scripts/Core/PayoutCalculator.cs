namespace SlotMachine.Core
{
    /// <summary>Converts a win multiplier into credits for a given bet.</summary>
    public static class PayoutCalculator
    {
        public static int CalculatePayout(int totalBet, WinResult result)
        {
            return CalculatePayout(totalBet, result, jackpotPool: 0);
        }

        /// <summary>
        /// Line payout, plus the progressive pool on a jackpot
        /// (three Sevens). The pool amount is read before it is awarded
        /// and reseeded by <see cref="ProgressiveJackpot.Award"/>.
        /// </summary>
        public static int CalculatePayout(int totalBet, WinResult result, int jackpotPool)
        {
            if (!result.IsWin || totalBet <= 0) return 0;
            int payout = totalBet * result.Multiplier;
            if (result.IsJackpot && jackpotPool > 0) payout += jackpotPool;
            return payout;
        }
    }
}
