namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// What a glowing cell means. Only the meaning: CellHighlightsView decides the color,
    /// so the logic that picks the cells does not need Unity.
    /// A new kind of highlight (for example a broken clue) is a new value here
    /// and a new color in CellHighlightsView.
    /// </summary>
    public enum CellHighlightKind
    {
        // The character must go here.
        Target,

        // The character stands here, but it is not its place.
        Wrong
    }
}
