using System;
using System.Collections.Generic;
using Crimedoku.Domain.Hints;
using Crimedoku.Presentation.Grid;

namespace Crimedoku.Presentation.Hints
{
    /// <summary>
    /// Which cells glow for a hint. Only the meaning of every cell:
    /// the colors are in CellHighlightsView, so this class needs no Unity and is easy to test.
    /// The target cell is always first: it is the one the player must tap.
    /// </summary>
    public static class HintHighlight
    {
        // One empty list for every None, so a press of the hint makes no garbage.
        private static readonly IReadOnlyList<CellHighlight> Empty = Array.Empty<CellHighlight>();

        // Null is a bug in the code, so we throw.
        public static IReadOnlyList<CellHighlight> GetCells(Hint hint)
        {
            if (hint == null)
                throw new ArgumentNullException(nameof(hint));

            switch (hint.Kind)
            {
                // Everybody stands right: nothing glows.
                case HintKind.None:
                    return Empty;

                case HintKind.PlaceFromHand:
                    return new[]
                    {
                        new CellHighlight(hint.CorrectPosition, CellHighlightKind.Target)
                    };

                // Both cells: where to go and where the character stands wrong now.
                // CurrentPosition always has a value here, Hint.WrongPlace makes sure of it.
                case HintKind.WrongPlace:
                    return new[]
                    {
                        new CellHighlight(hint.CorrectPosition, CellHighlightKind.Target),
                        new CellHighlight(hint.CurrentPosition.Value, CellHighlightKind.Wrong)
                    };

                default:
                    throw new ArgumentOutOfRangeException(nameof(hint), hint.Kind, "Unknown hint kind.");
            }
        }
    }
}
