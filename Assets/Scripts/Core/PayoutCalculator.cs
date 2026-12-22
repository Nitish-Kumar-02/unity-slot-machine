namespace SlotMachine.Core
{
    /// <summary>Converts a win multiplier into credits for a given bet.</summary>
    public static class PayoutCalculator
    {
        public static int CalculatePayout(int totalBet, WinResult result)
        {
            if (!result.IsWin || totalBet <= 0) return 0;
            return totalBet * result.Multiplier;
        }
    }
}
