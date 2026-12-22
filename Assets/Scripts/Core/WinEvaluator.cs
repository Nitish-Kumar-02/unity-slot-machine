using System.Collections.Generic;

namespace SlotMachine.Core
{
    /// <summary>Immutable result of evaluating one finished spin.</summary>
    public readonly struct WinResult
    {
        public bool IsWin { get; }
        public SymbolDefinition WinningSymbol { get; }
        public int Multiplier { get; }
        public int FreeSpinsAwarded { get; }
        public bool IsJackpot => IsWin && WinningSymbol != null && WinningSymbol.Id == SymbolId.Seven;
        /// <summary>First two reels match: third reel gets anticipation.</summary>
        public bool HasAnticipation { get; }
        /// <summary>First two match but third misses. Never pays.</summary>
        public bool IsNearMiss => HasAnticipation && !IsWin;

        public WinResult(bool isWin, SymbolDefinition winningSymbol, int multiplier,
            int freeSpinsAwarded, bool hasAnticipation = false)
        {
            IsWin = isWin;
            WinningSymbol = winningSymbol;
            Multiplier = multiplier;
            FreeSpinsAwarded = freeSpinsAwarded;
            HasAnticipation = hasAnticipation;
        }

        public static WinResult NoWin => new WinResult(false, null, 0, 0);
    }

    /// <summary>
    /// Core winning rule from the assignment brief:
    /// the player wins when ALL slots show the SAME symbol.
    /// Pure logic with no Unity dependencies, so it is unit-testable.
    /// </summary>
    public class WinEvaluator
    {
        public WinResult Evaluate(IReadOnlyList<SymbolDefinition> landedSymbols)
        {
            if (landedSymbols == null || landedSymbols.Count == 0) return WinResult.NoWin;

            SymbolDefinition first = landedSymbols[0];
            bool anticipation = landedSymbols.Count >= 2 && landedSymbols[1].Id == first.Id;
            for (int i = 1; i < landedSymbols.Count; i++)
            {
                if (landedSymbols[i].Id != first.Id)
                    return new WinResult(false, null, 0, 0, anticipation);
            }

            return new WinResult(
                isWin: true,
                winningSymbol: first,
                multiplier: first.ThreeOfAKindMultiplier,
                freeSpinsAwarded: first.FreeSpinsAwarded,
                hasAnticipation: anticipation);
        }
    }
}
