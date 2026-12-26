namespace Crimedoku.Domain.Marks
{
    /// <summary>
    /// The answer of MarkService.Toggle.
    /// A wrong tap is not an error in the code, so the service returns it instead of throwing.
    /// Like PlaceResult, there is no None value: the service always returns one of these.
    /// </summary>
    public enum MarkResult
    {
        // A mark is put on the cell. The UI draws it.
        Marked,

        // The mark was there and is removed. The UI removes it.
        Unmarked,

        // The cell is outside the grid. Nothing changes.
        OutsideGrid,

        // A character stands on the cell. Nothing changes.
        OccupiedCell
    }
}
