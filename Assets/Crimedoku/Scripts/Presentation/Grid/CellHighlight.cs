using Crimedoku.Domain.Grid;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// One cell to make glow and what the glow means.
    /// A readonly struct like GridPosition: a small value that nobody changes.
    /// </summary>
    public readonly struct CellHighlight
    {
        public GridPosition Cell { get; }
        public CellHighlightKind Kind { get; }

        public CellHighlight(GridPosition cell, CellHighlightKind kind)
        {
            Cell = cell;
            Kind = kind;
        }
    }
}
