namespace Crimedoku.Domain.Placement
{
    /// <summary>
    /// The answer of PlacementService.Place.
    /// A wrong move is not an error in the code, so the service returns it instead of throwing.
    /// There is no None value: the service always returns one of these, it is never "empty".
    /// </summary>
    public enum PlaceResult
    {
        // The move is done.
        Placed,

        // The cell is outside the grid. The UI puts the character back where it was.
        OutsideGrid,

        // The cell has furniture. The UI puts the character back where it was.
        BlockedCell
    }
}
