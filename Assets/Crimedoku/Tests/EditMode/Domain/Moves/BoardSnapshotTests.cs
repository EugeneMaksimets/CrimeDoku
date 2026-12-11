using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Marks;
using Crimedoku.Domain.Moves;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Moves
{
    /// <summary>
    /// All tests use a 3x3 map with one room and characters 1, 2, 3
    /// (the default of LevelBuilder). BoardSnapshot does not check game rules,
    /// so the map has no objects.
    /// </summary>
    [TestFixture]
    public class BoardSnapshotTests
    {
        private static readonly GridPosition CellA = new GridPosition(0, 0);
        private static readonly GridPosition CellB = new GridPosition(1, 1);
        private static readonly GridPosition CellC = new GridPosition(2, 2);
        private static readonly GridPosition CellD = new GridPosition(0, 2);

        private LevelData _level;
        private PlacementState _placement;
        private CellMarks _marks;

        // NUnit calls it before every test, so each test starts with an empty board.
        [SetUp]
        public void SetUp()
        {
            _level = new LevelBuilder(3, 3).Build();
            _placement = new PlacementState(_level);
            _marks = new CellMarks();
        }

        // ---------- Capture ----------

        [Test]
        public void Capture_NullLevel_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => BoardSnapshot.Capture(null, _placement, _marks));
        }

        [Test]
        public void Capture_NullPlacement_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => BoardSnapshot.Capture(_level, null, _marks));
        }

        [Test]
        public void Capture_NullMarks_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => BoardSnapshot.Capture(_level, _placement, null));
        }

        [Test]
        public void Capture_ChangesAfterCapture_DoNotChangeSnapshot()
        {
            // Arrange
            _placement.Place(1, CellA);
            _marks.Mark(CellC);
            BoardSnapshot snapshot = Capture();

            // Act
            // If Capture kept links to the live collections, these changes
            // would get into the snapshot too.
            _placement.Place(2, CellB);
            _marks.Mark(CellD);
            snapshot.RestoreTo(_placement, _marks);

            // Assert
            Assert.IsTrue(_placement.IsInHand(2));
            Assert.IsFalse(_marks.IsMarked(CellD));
        }

        // ---------- RestoreTo ----------

        [Test]
        public void RestoreTo_NullPlacement_ThrowsArgumentNullException()
        {
            // Arrange
            BoardSnapshot snapshot = Capture();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => snapshot.RestoreTo(null, _marks));
        }

        [Test]
        public void RestoreTo_NullMarks_ThrowsArgumentNullException()
        {
            // Arrange
            BoardSnapshot snapshot = Capture();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => snapshot.RestoreTo(_placement, null));
        }

        [Test]
        public void RestoreTo_AfterChanges_ReturnsBoardToSnapshot()
        {
            // Arrange
            _placement.Place(1, CellA);
            _marks.Mark(CellC);
            BoardSnapshot snapshot = Capture();

            // change everything after the snapshot
            _placement.ReturnToHand(1);
            _placement.Place(2, CellB);
            _marks.Unmark(CellC);
            _marks.Mark(CellD);

            // Act
            snapshot.RestoreTo(_placement, _marks);

            // Assert
            Assert.IsTrue(_placement.TryGetPosition(1, out GridPosition position));
            Assert.AreEqual(CellA, position);
            Assert.IsTrue(_placement.IsInHand(2));
            Assert.IsTrue(_marks.IsMarked(CellC));
            Assert.IsFalse(_marks.IsMarked(CellD));
        }

        [Test]
        public void RestoreTo_EmptySnapshot_ClearsBoard()
        {
            // Arrange
            BoardSnapshot snapshot = Capture();
            _placement.Place(1, CellA);
            _placement.Place(2, CellB);
            _marks.Mark(CellC);

            // Act
            snapshot.RestoreTo(_placement, _marks);

            // Assert
            Assert.AreEqual(0, _placement.PlacedCount);
            Assert.AreEqual(0, _marks.Count);
        }

        [Test]
        public void RestoreTo_CharacterMovedToOtherCharactersCell_DoesNotThrow()
        {
            // Arrange
            _placement.Place(1, CellA);
            BoardSnapshot snapshot = Capture();

            // Character 2 now stands on the cell that character 1 had in the snapshot.
            _placement.ReturnToHand(1);
            _placement.Place(2, CellA);

            // Act
            // Without ReturnAllToHand first, Place(1, CellA) would find
            // the cell occupied and throw.
            Assert.DoesNotThrow(() => snapshot.RestoreTo(_placement, _marks));

            // Assert
            Assert.IsTrue(_placement.TryGetCharacterAt(CellA, out int id));
            Assert.AreEqual(1, id);
            Assert.IsTrue(_placement.IsInHand(2));
        }

        [Test]
        public void RestoreTo_TwoTimes_GivesSameBoard()
        {
            // Arrange
            // Undo can restore the same snapshot again: it must stay unchanged.
            _placement.Place(1, CellA);
            _marks.Mark(CellC);
            BoardSnapshot snapshot = Capture();

            // Act
            snapshot.RestoreTo(_placement, _marks);
            _placement.Place(2, CellB);
            snapshot.RestoreTo(_placement, _marks);

            // Assert
            Assert.IsTrue(snapshot.HasSameContent(Capture()));
        }

        // ---------- HasSameContent ----------

        [Test]
        public void HasSameContent_Null_ThrowsArgumentNullException()
        {
            // Arrange
            BoardSnapshot snapshot = Capture();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => snapshot.HasSameContent(null));
        }

        [Test]
        public void HasSameContent_SameBoard_ReturnsTrue()
        {
            // Arrange
            // Two different snapshot objects of one board. This test fails
            // if HasSameContent compares the sets with Equals instead of SetEquals.
            _placement.Place(1, CellA);
            _marks.Mark(CellC);
            BoardSnapshot first = Capture();
            BoardSnapshot second = Capture();

            // Act & Assert
            Assert.IsTrue(first.HasSameContent(second));
        }

        [Test]
        public void HasSameContent_BothEmpty_ReturnsTrue()
        {
            // Arrange
            BoardSnapshot first = Capture();
            BoardSnapshot second = Capture();

            // Act & Assert
            Assert.IsTrue(first.HasSameContent(second));
        }

        [Test]
        public void HasSameContent_MarksAddedInOtherOrder_ReturnsTrue()
        {
            // Arrange
            _marks.Mark(CellC);
            _marks.Mark(CellD);
            BoardSnapshot first = Capture();

            _marks.ClearAll();
            _marks.Mark(CellD);
            _marks.Mark(CellC);
            BoardSnapshot second = Capture();

            // Act & Assert
            Assert.IsTrue(first.HasSameContent(second));
        }

        [Test]
        public void HasSameContent_CharacterOnOtherCell_ReturnsFalse()
        {
            // Arrange
            _placement.Place(1, CellA);
            BoardSnapshot first = Capture();
            _placement.Place(1, CellB);
            BoardSnapshot second = Capture();

            // Act & Assert
            Assert.IsFalse(first.HasSameContent(second));
        }

        [Test]
        public void HasSameContent_OtherCharacterOnSameCell_ReturnsFalse()
        {
            // Arrange
            _placement.Place(1, CellA);
            BoardSnapshot first = Capture();
            _placement.ReturnToHand(1);
            _placement.Place(2, CellA);
            BoardSnapshot second = Capture();

            // Act & Assert
            Assert.IsFalse(first.HasSameContent(second));
        }

        [Test]
        public void HasSameContent_OneMoreCharacter_ReturnsFalseBothWays()
        {
            // Arrange
            _placement.Place(1, CellA);
            BoardSnapshot fewer = Capture();
            _placement.Place(2, CellB);
            BoardSnapshot more = Capture();

            // Act & Assert
            // fewer vs more: the loop checks only character 1 and finds it,
            // so only the Count check can return false here.
            Assert.IsFalse(fewer.HasSameContent(more));
            Assert.IsFalse(more.HasSameContent(fewer));
        }

        [Test]
        public void HasSameContent_DifferentMarks_ReturnsFalse()
        {
            // Arrange
            _marks.Mark(CellC);
            BoardSnapshot first = Capture();
            _marks.Unmark(CellC);
            _marks.Mark(CellD);
            BoardSnapshot second = Capture();

            // Act & Assert
            Assert.IsFalse(first.HasSameContent(second));
        }

        [Test]
        public void HasSameContent_OneMoreMark_ReturnsFalseBothWays()
        {
            // Arrange
            _marks.Mark(CellC);
            BoardSnapshot fewer = Capture();
            _marks.Mark(CellD);
            BoardSnapshot more = Capture();

            // Act & Assert
            Assert.IsFalse(fewer.HasSameContent(more));
            Assert.IsFalse(more.HasSameContent(fewer));
        }

        private BoardSnapshot Capture()
        {
            return BoardSnapshot.Capture(_level, _placement, _marks);
        }
    }
}
