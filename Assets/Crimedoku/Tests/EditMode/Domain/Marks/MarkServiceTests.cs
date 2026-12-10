using System;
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

        // ---------- Helpers ----------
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
