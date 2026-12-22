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

        public WinResult(bool isWin, SymbolDefinition winningSymbol, int multiplier, int freeSpinsAwarded)
        {
            IsWin = isWin;
            WinningSymbol = winningSymbol;
            Multiplier = multiplier;
            FreeSpinsAwarded = freeSpinsAwarded;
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
            for (int i = 1; i < landedSymbols.Count; i++)
            {
                if (landedSymbols[i].Id != first.Id) return WinResult.NoWin;
            }

            return new WinResult(
                isWin: true,
                winningSymbol: first,
                multiplier: first.ThreeOfAKindMultiplier,
                freeSpinsAwarded: first.FreeSpinsAwarded);
        }
    }
}
