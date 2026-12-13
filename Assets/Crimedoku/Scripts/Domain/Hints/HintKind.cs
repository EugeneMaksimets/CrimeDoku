namespace Crimedoku.Domain.Hints
{
    /// <summary>
    /// What the game should tell the player when they ask for a hint.
    /// </summary>
    public enum HintKind
    {
        // None is first on purpose: it is the default value.
        None,

        // A character is on a cell different from its correct cell.
        WrongPlace,

        // A character is still in the hand and can be placed on its correct cell.
        PlaceFromHand
    }
}
