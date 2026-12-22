using UnityEngine;

namespace SlotMachine.Core
{
    /// <summary>
    /// Designer-facing definition of one symbol: artwork, how often it
    /// appears on a reel strip (weight) and what three-of-a-kind pays.
    /// Create instances via Assets > Create > Slot Machine > Symbol Definition,
    /// or let <see cref="SymbolDatabase.CreateDefault"/> build them in code.
    /// </summary>
    [CreateAssetMenu(menuName = "Slot Machine/Symbol Definition", fileName = "SymbolDefinition")]
    public class SymbolDefinition : ScriptableObject
    {
        [SerializeField] private SymbolId id;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite sprite;

        [Tooltip("Relative frequency on each reel strip. Higher = appears more often.")]
        [SerializeField] private int weight = 1;

        [Tooltip("Payout multiplier (x total bet) for three of this symbol.")]
        [SerializeField] private int threeOfAKindMultiplier = 5;

        [Tooltip("Free spins awarded by three of this symbol (0 = none).")]
        [SerializeField] private int freeSpinsAwarded;

        public SymbolId Id => id;
        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public int Weight => Mathf.Max(1, weight);
        public int ThreeOfAKindMultiplier => threeOfAKindMultiplier;
        public int FreeSpinsAwarded => freeSpinsAwarded;

        /// <summary>Runtime initialisation used by the code-built default database.</summary>
        public void Initialise(SymbolId symbolId, string name, Sprite artwork,
            int stripWeight, int multiplier, int freeSpins)
        {
            id = symbolId;
            displayName = name;
            sprite = artwork;
            weight = stripWeight;
            threeOfAKindMultiplier = multiplier;
            freeSpinsAwarded = freeSpins;
        }
    }
}
