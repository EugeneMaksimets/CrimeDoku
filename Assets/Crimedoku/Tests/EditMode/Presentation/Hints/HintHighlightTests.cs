using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Hints;
using Crimedoku.Presentation.Grid;
using Crimedoku.Presentation.Hints;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Hints
{
    /// <summary>
    /// Tests for HintHighlight: which cells glow for every kind of hint.
    /// Which hint comes for which board is tested in HintFinderTests,
    /// so here the hints are made by hand with the factory methods of Hint.
    /// </summary>
    [TestFixture]
    public class HintHighlightTests
    {
        private const int CharacterId = 2;

        [Test]
        public void GetCells_None_NothingGlows()
        {
            // Act
            IReadOnlyList<CellHighlight> cells = HintHighlight.GetCells(Hint.None());

            // Assert
            CollectionAssert.IsEmpty(cells);
        }

        [Test]
        public void GetCells_PlaceFromHand_OnlyCorrectCellIsTarget()
        {
            // Arrange
            Hint hint = Hint.PlaceFromHand(CharacterId, new GridPosition(1, 2));

            // Act
            IReadOnlyList<CellHighlight> cells = HintHighlight.GetCells(hint);

            // Assert
            Assert.AreEqual(1, cells.Count);
            AssertCell(cells[0], 1, 2, CellHighlightKind.Target);
        }

        // The target is first: it is the cell the player must tap.
        [Test]
        public void GetCells_WrongPlace_CorrectCellIsTargetThenCurrentCellIsWrong()
        {
            // Arrange
            Hint hint = Hint.WrongPlace(CharacterId, new GridPosition(0, 1), new GridPosition(2, 2));

            // Act
            IReadOnlyList<CellHighlight> cells = HintHighlight.GetCells(hint);

            // Assert
            Assert.AreEqual(2, cells.Count);
            AssertCell(cells[0], 2, 2, CellHighlightKind.Target);
            AssertCell(cells[1], 0, 1, CellHighlightKind.Wrong);
        }

        [Test]
        public void GetCells_NullHint_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => HintHighlight.GetCells(null));
            Assert.AreEqual("hint", exception.ParamName);
        }

        private static void AssertCell(CellHighlight cell, int x, int y, CellHighlightKind kind)
        {
            Assert.AreEqual(new GridPosition(x, y), cell.Cell);
            Assert.AreEqual(kind, cell.Kind);
        }
    }
}
