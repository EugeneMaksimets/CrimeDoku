using System;
using Crimedoku.Domain.Grid;
using Crimedoku.LevelEditor;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for MapHighlights: which cell of the editor map has which frame.
    /// </summary>
    [TestFixture]
    public class MapHighlightsTests
    {
        [Test]
        public void Get_None_NoCellHasFrame()
        {
            Assert.AreEqual(CellHighlight.None, MapHighlights.None.Get(0, 0));
        }

        [Test]
        public void Get_PossibleCell_IsPossibleCell()
        {
            // Arrange
            MapHighlights highlights = new MapHighlights(
                new[] { new GridPosition(1, 2) },
                Array.Empty<GridPosition>());

            // Act & Assert
            Assert.AreEqual(CellHighlight.PossibleCell, highlights.Get(1, 2));
            Assert.AreEqual(CellHighlight.None, highlights.Get(2, 1));
        }

        [Test]
        public void Get_OtherSolutionCell_IsOtherSolution()
        {
            // Arrange
            MapHighlights highlights = new MapHighlights(
                Array.Empty<GridPosition>(),
                new[] { new GridPosition(0, 3) });

            // Act & Assert
            Assert.AreEqual(CellHighlight.OtherSolution, highlights.Get(0, 3));
        }

        // A second solution is a real problem of the level, so its frame is more important.
        [Test]
        public void Get_CellInBothLists_IsOtherSolution()
        {
            // Arrange
            GridPosition cell = new GridPosition(2, 2);
            MapHighlights highlights = new MapHighlights(new[] { cell }, new[] { cell });

            // Act & Assert
            Assert.AreEqual(CellHighlight.OtherSolution, highlights.Get(2, 2));
        }

        [Test]
        public void New_NullList_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new MapHighlights(null, Array.Empty<GridPosition>()));
            Assert.Throws<ArgumentNullException>(() => new MapHighlights(Array.Empty<GridPosition>(), null));
        }
    }
}
