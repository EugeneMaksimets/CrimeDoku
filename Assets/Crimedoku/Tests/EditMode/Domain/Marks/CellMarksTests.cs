using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Marks;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Marks
{
    [TestFixture]
    public class CellMarksTests
    {
        // ---------- New ----------
        [Test]
        public void New_HasNoMarks()
        {
            // Act
            CellMarks marks = new CellMarks();

            // Assert
            Assert.AreEqual(0, marks.Count);
            Assert.IsFalse(marks.IsMarked(new GridPosition(0, 0)));
            Assert.AreEqual(0, marks.GetMarkedPositions().Count);
        }

        // ---------- Mark ----------
        [Test]
        public void Mark_FreeCell_ReturnsTrueAndMarks()
        {
            // Arrange
            CellMarks marks = new CellMarks();
            GridPosition position = new GridPosition(1, 2);

            // Act
            bool changed = marks.Mark(position);

            // Assert
            Assert.IsTrue(changed);
            Assert.IsTrue(marks.IsMarked(position));
            Assert.AreEqual(1, marks.Count);
        }

        [Test]
        public void Mark_SameCellTwice_SecondReturnsFalse()
        {
            // Arrange
            CellMarks marks = new CellMarks();
            GridPosition position = new GridPosition(1, 2);
            marks.Mark(position);

            // Act
            bool changed = marks.Mark(position);

            // Assert
            Assert.IsFalse(changed);
            Assert.IsTrue(marks.IsMarked(position));
            Assert.AreEqual(1, marks.Count);
        }

        [Test]
        public void Mark_OneCell_OtherCellsStayUnmarked()
        {
            // Arrange
            CellMarks marks = new CellMarks();

            // Act
            marks.Mark(new GridPosition(1, 2));

            // Assert
            Assert.IsFalse(marks.IsMarked(new GridPosition(2, 1)));
        }

        // This test keeps the design: CellMarks only stores marks.
        // The grid border, tables and characters are checked by MarkService.
        [Test]
        public void Mark_AnyPosition_DoesNotCheckGrid()
        {
            // Arrange
            CellMarks marks = new CellMarks();
            GridPosition farAway = new GridPosition(-1, 50);

            // Act
            bool changed = marks.Mark(farAway);

            // Assert
            Assert.IsTrue(changed);
            Assert.IsTrue(marks.IsMarked(farAway));
        }

        // ---------- Unmark ----------
        [Test]
        public void Unmark_MarkedCell_ReturnsTrueAndRemoves()
        {
            // Arrange
            CellMarks marks = new CellMarks();
            GridPosition position = new GridPosition(1, 2);
            marks.Mark(position);

            // Act
            bool changed = marks.Unmark(position);

            // Assert
            Assert.IsTrue(changed);
            Assert.IsFalse(marks.IsMarked(position));
            Assert.AreEqual(0, marks.Count);
        }

        [Test]
        public void Unmark_EmptyCell_ReturnsFalse()
        {
            // Arrange
            CellMarks marks = new CellMarks();

            // Act
            bool changed = marks.Unmark(new GridPosition(1, 2));

            // Assert
            Assert.IsFalse(changed);
            Assert.AreEqual(0, marks.Count);
        }

        [Test]
        public void Unmark_OneCell_OtherMarksStay()
        {
            // Arrange
            CellMarks marks = new CellMarks();
            marks.Mark(new GridPosition(0, 0));
            marks.Mark(new GridPosition(1, 1));

            // Act
            marks.Unmark(new GridPosition(0, 0));

            // Assert
            Assert.IsTrue(marks.IsMarked(new GridPosition(1, 1)));
            Assert.AreEqual(1, marks.Count);
        }

        // ---------- GetMarkedPositions ----------
        [Test]
        public void GetMarkedPositions_ReturnsSortedByRowThenColumn()
        {
            // Arrange
            // Marked in a "wrong" order on purpose: without sorting the test would fail.
            // y = 1  1 . 2
            // y = 0  . 0 .
            // (numbers show the expected order)
            CellMarks marks = new CellMarks();
            marks.Mark(new GridPosition(2, 1));
            marks.Mark(new GridPosition(0, 1));
            marks.Mark(new GridPosition(1, 0));

            // Act
            IReadOnlyList<GridPosition> positions = marks.GetMarkedPositions();

            // Assert
            CollectionAssert.AreEqual(
                new[] { new GridPosition(1, 0), new GridPosition(0, 1), new GridPosition(2, 1) },
                positions);
        }

        [Test]
        public void GetMarkedPositions_ChangeResult_MarksDoNotChange()
        {
            // Arrange
            // The method returns a List under the IReadOnlyList type, so a cast works.
            // That is why it must be a copy: changing it must not change the marks.
            CellMarks marks = new CellMarks();
            marks.Mark(new GridPosition(0, 0));
            List<GridPosition> positions = (List<GridPosition>)marks.GetMarkedPositions();

            // Act
            positions.Add(new GridPosition(5, 5));
            positions.Remove(new GridPosition(0, 0));

            // Assert
            Assert.IsFalse(marks.IsMarked(new GridPosition(5, 5)));
            Assert.IsTrue(marks.IsMarked(new GridPosition(0, 0)));
            Assert.AreEqual(1, marks.Count);
        }

        // ---------- ClearAll ----------
        [Test]
        public void ClearAll_RemovesAllMarks()
        {
            // Arrange
            CellMarks marks = new CellMarks();
            marks.Mark(new GridPosition(0, 0));
            marks.Mark(new GridPosition(1, 1));
            marks.Mark(new GridPosition(2, 2));

            // Act
            marks.ClearAll();

            // Assert
            Assert.AreEqual(0, marks.Count);
            Assert.IsFalse(marks.IsMarked(new GridPosition(1, 1)));
            Assert.AreEqual(0, marks.GetMarkedPositions().Count);
        }

        [Test]
        public void ClearAll_ThenMark_WorksAgain()
        {
            // Arrange
            CellMarks marks = new CellMarks();
            marks.Mark(new GridPosition(0, 0));
            marks.ClearAll();

            // Act
            bool changed = marks.Mark(new GridPosition(0, 0));

            // Assert
            Assert.IsTrue(changed);
            Assert.AreEqual(1, marks.Count);
        }
    }
}
