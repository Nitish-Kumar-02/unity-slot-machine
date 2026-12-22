using System.Collections.Generic;
using UnityEngine;

namespace SlotMachine.Core
{
    /// <summary>
    /// Single source of truth for every symbol in the game.
    ///
    /// Reel-strip weights (per reel, total 14 stops):
    ///   Cherry 5, BAR 4, Bell 3, Seven 2.
    /// Three-of-a-kind payouts: Cherry 5x, BAR 10x, Bell 20x (+5 free spins),
    /// Seven 50x (+5 free spins, jackpot).
    /// Theoretical return-to-player is ~80% before free spins (~86% with them),
    /// which is in the normal range for a casual slot game. See README.
    /// </summary>
    [CreateAssetMenu(menuName = "Slot Machine/Symbol Database", fileName = "SymbolDatabase")]
    public class SymbolDatabase : ScriptableObject
    {
        [SerializeField] private List<SymbolDefinition> symbols = new List<SymbolDefinition>();

        public IReadOnlyList<SymbolDefinition> Symbols => symbols;

        public SymbolDefinition Get(SymbolId id)
        {
            foreach (SymbolDefinition symbol in symbols)
            {
                if (symbol.Id == id) return symbol;
            }
            return null;
        }

        /// <summary>Total number of stops on one virtual reel strip.</summary>
        public int TotalWeight
        {
            get
            {
                int total = 0;
                foreach (SymbolDefinition symbol in symbols) total += symbol.Weight;
                return total;
            }
        }

        /// <summary>
        /// Builds the default database in code so the scene works immediately
        /// after opening the project, with no manual asset wiring. Sprites are
        /// injected by the scene bootstrap (loaded from Assets/Symbols).
        /// </summary>
        public static SymbolDatabase CreateDefault(IReadOnlyDictionary<SymbolId, Sprite> sprites)
        {
            var database = CreateInstance<SymbolDatabase>();
            database.symbols = new List<SymbolDefinition>
            {
                Make(SymbolId.Cherry, "Cherry", sprites, weight: 5, multiplier: 5,  freeSpins: 0),
                Make(SymbolId.Bar,    "BAR",    sprites, weight: 4, multiplier: 10, freeSpins: 0),
                Make(SymbolId.Bell,   "Bell",   sprites, weight: 3, multiplier: 20, freeSpins: 5),
                Make(SymbolId.Seven,  "Seven",  sprites, weight: 2, multiplier: 50, freeSpins: 5)
            };
            return database;
        }

        private static SymbolDefinition Make(SymbolId id, string name,
            IReadOnlyDictionary<SymbolId, Sprite> sprites, int weight, int multiplier, int freeSpins)
        {
            var definition = CreateInstance<SymbolDefinition>();
            Sprite sprite = sprites != null && sprites.TryGetValue(id, out Sprite found) ? found : null;
            definition.Initialise(id, name, sprite, weight, multiplier, freeSpins);
            return definition;
        }
    }
}
