namespace Crimedoku.Presentation.Placement
{
    /// <summary>
    /// Where the player has taken the dragged character. The end of a drag depends on it,
    /// and the finger of another place must not end a drag that it did not start.
    /// </summary>
    public enum DragSource
    {
        // A token on the map.
        Map,

        // A card of the hand.
        Hand
    }
}
