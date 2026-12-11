using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Marks;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Marks
{
    /// <summary>
    /// Most tests use this 3x3 map (one room, y = 0 at the bottom):
    ///     y=2   .  .  S
    ///     y=1   .  T  .
    ///     y=0   .  .  .
    ///          x=0 1  2
    /// T = a table (Blocked), S = a sofa (a character can stand on it).
    /// Characters 1, 2, 3 (the default of LevelBuilder).
    /// </summary>
    [TestFixture]
    public class MarkServiceTests
    {
        private static readonly GridPosition FreeCell = new GridPosition(0, 0);
        private static readonly GridPosition TableCell = new GridPosition(1, 1);
        private static readonly GridPosition SofaCell = new GridPosition(2, 2);

        // ---------- Constructor ----------
        [Test]
        public void Constructor_NullLevel_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new MarkService(null, new PlacementState(level), new CellMarks()));
        }

        [Test]
        public void Constructor_NullPlacementState_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new MarkService(level, null, new CellMarks()));
        }

        [Test]
        public void Constructor_NullCellMarks_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new MarkService(level, new PlacementState(level), null));
        }

        // ---------- Toggle: put and remove ----------
        [Test]
        public void Toggle_FreeCell_ReturnsMarkedAndMarks()
        {
            // Arrange
            MarkService service = CreateService(out _, out CellMarks marks);

            // Act
            MarkResult result = service.Toggle(FreeCell);

            // Assert
            Assert.AreEqual(MarkResult.Marked, result);
            Assert.IsTrue(marks.IsMarked(FreeCell));
        }

        [Test]
        public void Toggle_SameCellTwice_ReturnsUnmarkedAndRemoves()
        {
            // Arrange
            MarkService service = CreateService(out _, out CellMarks marks);
            service.Toggle(FreeCell);

            // Act
            MarkResult result = service.Toggle(FreeCell);

            // Assert
            Assert.AreEqual(MarkResult.Unmarked, result);
            Assert.IsFalse(marks.IsMarked(FreeCell));
        }

        [Test]
        public void Toggle_SofaCell_ReturnsMarked()
        {
            // Arrange
            // A sofa is an object, but a character can stand on it, so it is not Blocked.
            // Checks that the service uses IsBlocked, not "is there any object".
            MarkService service = CreateService(out _, out CellMarks marks);

            // Act
            MarkResult result = service.Toggle(SofaCell);

            // Assert
            Assert.AreEqual(MarkResult.Marked, result);
            Assert.IsTrue(marks.IsMarked(SofaCell));
        }

        // ---------- Toggle: wrong taps change nothing ----------
        [Test]
        public void Toggle_OutsideGrid_ReturnsOutsideGridAndChangesNothing()
        {
            // Arrange
            MarkService service = CreateService(out _, out CellMarks marks);

            // Act
            MarkResult result = service.Toggle(new GridPosition(5, 0));

            // Assert
            Assert.AreEqual(MarkResult.OutsideGrid, result);
            Assert.AreEqual(0, marks.Count);
        }

        [Test]
        public void Toggle_TableCell_ReturnsBlockedCellAndChangesNothing()
        {
            // Arrange
            MarkService service = CreateService(out _, out CellMarks marks);

            // Act
            MarkResult result = service.Toggle(TableCell);

            // Assert
            Assert.AreEqual(MarkResult.BlockedCell, result);
            Assert.AreEqual(0, marks.Count);
        }

        [Test]
        public void Toggle_CellWithCharacter_ReturnsOccupiedCellAndChangesNothing()
        {
            // Arrange
            MarkService service = CreateService(out PlacementState placement, out CellMarks marks);
            placement.Place(1, FreeCell);

            // Act
            MarkResult result = service.Toggle(FreeCell);

            // Assert
            Assert.AreEqual(MarkResult.OccupiedCell, result);
            Assert.AreEqual(0, marks.Count);
        }

        [Test]
        public void Toggle_WrongTap_OtherMarksStay()
        {
            // Arrange
            MarkService service = CreateService(out _, out CellMarks marks);
            service.Toggle(FreeCell);

            // Act
            service.Toggle(TableCell);

            // Assert
            Assert.IsTrue(marks.IsMarked(FreeCell));
            Assert.AreEqual(1, marks.Count);
        }

        // ---------- A mark and a character on the same cell ----------
        // Decisions from the design quiz (Architecture, 2026-12-11):
        // placing a character does not change marks, and a mark can always be removed.

        [Test]
        public void PlaceCharacterOnMark_MarkStaysUnderCharacter()
        {
            // Arrange
            MarkService service = CreateService(out PlacementState placement, out CellMarks marks);
            service.Toggle(FreeCell);

            // Act
            placement.Place(1, FreeCell);

            // Assert
            Assert.IsTrue(marks.IsMarked(FreeCell));
        }

        [Test]
        public void Toggle_MarkUnderCharacter_ReturnsUnmarked()
        {
            // Arrange
            // If "already marked" were checked after "a character is here",
            // this mark could never be removed.
            MarkService service = CreateService(out PlacementState placement, out CellMarks marks);
            service.Toggle(FreeCell);
            placement.Place(1, FreeCell);

            // Act
            MarkResult result = service.Toggle(FreeCell);

            // Assert
            Assert.AreEqual(MarkResult.Unmarked, result);
            Assert.IsFalse(marks.IsMarked(FreeCell));
        }

        [Test]
        public void CharacterLeavesMarkedCell_MarkIsStillThere()
        {
            // Arrange
            MarkService service = CreateService(out PlacementState placement, out CellMarks marks);
            service.Toggle(FreeCell);
            placement.Place(1, FreeCell);

            // Act
            placement.ReturnToHand(1);

            // Assert
            Assert.IsTrue(marks.IsMarked(FreeCell));
        }

        // ---------- SetMarked (drag) ----------
        [Test]
        public void SetMarked_NullPositions_ThrowsArgumentNullException()
        {
            // Arrange
            MarkService service = CreateService(out _, out _);

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => service.SetMarked(null, true));
        }

        [Test]
        public void SetMarked_RowOfFreeCells_MarksAllInFingerOrder()
        {
            // Arrange
            // The finger goes from right to left: the list keeps this order, it is not sorted.
            MarkService service = CreateService(out _, out CellMarks marks);
            GridPosition[] path = { Cell(2, 0), Cell(1, 0), Cell(0, 0) };

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(path, true);

            // Assert
            CollectionAssert.AreEqual(path, changed);
            Assert.AreEqual(3, marks.Count);
        }

        [Test]
        public void SetMarked_PathOverTable_SkipsTable()
        {
            // Arrange
            MarkService service = CreateService(out _, out CellMarks marks);
            GridPosition[] path = { Cell(1, 0), TableCell, Cell(1, 2) };

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(path, true);

            // Assert
            CollectionAssert.AreEqual(new[] { Cell(1, 0), Cell(1, 2) }, changed);
            Assert.IsFalse(marks.IsMarked(TableCell));
        }

        [Test]
        public void SetMarked_PathOverCharacter_SkipsCharacter()
        {
            // Arrange
            MarkService service = CreateService(out PlacementState placement, out CellMarks marks);
            placement.Place(1, Cell(0, 0));
            GridPosition[] path = { Cell(0, 0), Cell(1, 0), Cell(2, 0) };

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(path, true);

            // Assert
            CollectionAssert.AreEqual(new[] { Cell(1, 0), Cell(2, 0) }, changed);
            Assert.IsFalse(marks.IsMarked(Cell(0, 0)));
        }

        [Test]
        public void SetMarked_PathOverSofa_MarksSofa()
        {
            // Arrange
            // A character can stand on a sofa, so it is not Blocked.
            MarkService service = CreateService(out _, out CellMarks marks);
            GridPosition[] path = { Cell(1, 2), SofaCell };

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(path, true);

            // Assert
            CollectionAssert.AreEqual(path, changed);
            Assert.IsTrue(marks.IsMarked(SofaCell));
        }

        [Test]
        public void SetMarked_PathGoesOutsideGrid_SkipsOutsideCells()
        {
            // Arrange
            // The finger can leave the grid at the end of the line.
            MarkService service = CreateService(out _, out CellMarks marks);
            GridPosition[] path = { Cell(2, 0), Cell(3, 0), Cell(4, 0) };

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(path, true);

            // Assert
            CollectionAssert.AreEqual(new[] { Cell(2, 0) }, changed);
            Assert.AreEqual(1, marks.Count);
            Assert.IsFalse(marks.IsMarked(Cell(3, 0)));
        }

        [Test]
        public void SetMarked_CellAlreadyMarked_NotInChangedList()
        {
            // Arrange
            // Undo must not remove this mark: it was there before the drag.
            MarkService service = CreateService(out _, out CellMarks marks);
            marks.Mark(Cell(1, 0));
            GridPosition[] path = { Cell(0, 0), Cell(1, 0), Cell(2, 0) };

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(path, true);

            // Assert
            CollectionAssert.AreEqual(new[] { Cell(0, 0), Cell(2, 0) }, changed);
            Assert.AreEqual(3, marks.Count);
        }

        [Test]
        public void SetMarked_SameCellTwice_InChangedListOnce()
        {
            // Arrange
            // The finger goes back over a cell it already passed.
            MarkService service = CreateService(out _, out _);
            GridPosition[] path = { Cell(0, 0), Cell(1, 0), Cell(0, 0) };

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(path, true);

            // Assert
            CollectionAssert.AreEqual(new[] { Cell(0, 0), Cell(1, 0) }, changed);
        }

        [Test]
        public void SetMarked_EmptyPath_ChangesNothing()
        {
            // Arrange
            MarkService service = CreateService(out _, out CellMarks marks);
            marks.Mark(Cell(0, 0));

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(new GridPosition[0], false);

            // Assert
            Assert.AreEqual(0, changed.Count);
            Assert.IsTrue(marks.IsMarked(Cell(0, 0)));
        }

        // ---------- SetMarked: removing ----------
        [Test]
        public void SetMarked_RemoveRow_RemovesOnlyMarkedCells()
        {
            // Arrange
            // y = 0  X . X   (X = a mark before the drag)
            MarkService service = CreateService(out _, out CellMarks marks);
            marks.Mark(Cell(0, 0));
            marks.Mark(Cell(2, 0));
            marks.Mark(Cell(0, 2));
            GridPosition[] path = { Cell(0, 0), Cell(1, 0), Cell(2, 0) };

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(path, false);

            // Assert
            // (1, 0) had no mark, so it did not change. The mark out of the path stays.
            CollectionAssert.AreEqual(new[] { Cell(0, 0), Cell(2, 0) }, changed);
            Assert.AreEqual(1, marks.Count);
            Assert.IsTrue(marks.IsMarked(Cell(0, 2)));
        }

        [Test]
        public void SetMarked_RemoveMarkUnderCharacter_Removes()
        {
            // Arrange
            // A mark can always be removed, also by a drag.
            MarkService service = CreateService(out PlacementState placement, out CellMarks marks);
            marks.Mark(Cell(0, 0));
            placement.Place(1, Cell(0, 0));

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(new[] { Cell(0, 0) }, false);

            // Assert
            CollectionAssert.AreEqual(new[] { Cell(0, 0) }, changed);
            Assert.IsFalse(marks.IsMarked(Cell(0, 0)));
        }

        [Test]
        public void SetMarked_RemovePathOutsideGrid_NoErrorNothingChanged()
        {
            // Arrange
            MarkService service = CreateService(out _, out CellMarks marks);
            marks.Mark(Cell(2, 0));
            GridPosition[] path = { Cell(3, 0), Cell(-1, 0) };

            // Act
            IReadOnlyList<GridPosition> changed = service.SetMarked(path, false);

            // Assert
            Assert.AreEqual(0, changed.Count);
            Assert.AreEqual(1, marks.Count);
        }

        // ---------- Helpers ----------
        // Short name for the long "new GridPosition(x, y)" in paths.
        private static GridPosition Cell(int x, int y)
        {
            return new GridPosition(x, y);
        }

        // The map from the class comment.
        private static LevelData CreateLevel()
        {
            return new LevelBuilder(3, 3)
                .WithBlockedCell(1, (TableCell.X, TableCell.Y))
                .WithObject(1, TestObjectTypes.Sofa, (SofaCell.X, SofaCell.Y))
                .WithBackgroundRoom(1)
                .Build();
        }

        // A service with an empty placement (everybody in the hand) and no marks.
        // The states are given out, so a test can change and check them directly.
        private static MarkService CreateService(out PlacementState placement, out CellMarks marks)
        {
            LevelData level = CreateLevel();
            placement = new PlacementState(level);
            marks = new CellMarks();
            return new MarkService(level, placement, marks);
        }
    }
}
