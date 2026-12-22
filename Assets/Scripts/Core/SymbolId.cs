namespace SlotMachine.Core
{
    /// <summary>
    /// The four symbols supplied with the assignment artwork.
    /// Keeping them as an enum (instead of strings) makes win evaluation
    /// type-safe and impossible to typo.
    /// </summary>
    public enum SymbolId
    {
        Cherry = 0,
        Bar = 1,
        Bell = 2,
        Seven = 3
    }
}
