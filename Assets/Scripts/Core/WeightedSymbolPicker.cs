namespace SlotMachine.Core
{
    /// <summary>
    /// Picks one symbol from the weighted virtual reel strip.
    /// Example strip (14 stops): Cherry x5, BAR x4, Bell x3, Seven x2, so
    /// P(Seven) = 2/14 on every reel, independently.
    /// </summary>
    public class WeightedSymbolPicker
    {
        private readonly SymbolDatabase _database;
        private readonly IRngService _rng;

        public WeightedSymbolPicker(SymbolDatabase database, IRngService rng)
        {
            _database = database;
            _rng = rng;
        }

        public SymbolDefinition Pick()
        {
            int roll = _rng.NextInt(_database.TotalWeight);
            foreach (SymbolDefinition symbol in _database.Symbols)
            {
                if (roll < symbol.Weight) return symbol;
                roll -= symbol.Weight;
            }
            // Unreachable while weights are positive; kept as a safe fallback.
            return _database.Symbols[_database.Symbols.Count - 1];
        }
    }
}
