using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Moves;
using Crimedoku.Presentation.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using Crimedoku.Tests.Presentation.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Placement
{
    /// <summary>
    /// Tests for MarkDrag: a drag of the finger that puts or removes marks.
    /// The controller and the hand are real, so these tests also check that
    /// the whole drag is one move for Undo and makes one BoardChanged.
    /// The level is 3 x 3: characters 1, 2 and 3, a table in (2, 2).
    ///     y=2   .  .  T
    ///     y=1   .  .  .
    ///     y=0   .  .  .
    ///          x=0 1  2
    /// </summary>
    [TestFixture]
    public class MarkDragTests
    {
        private static readonly GridPosition TableCell = new GridPosition(2, 2);

        private LevelData _level;
        private PlayerMoves _moves;
        private TestHand _testHand;
        private PlacementController _controller;
        private MarkDrag _markDrag;
        private List<IReadOnlyList<GridPosition>> _changes;
        private int _boardChangedCount;

        [SetUp]
        public void SetUp()
        {
            _level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithBlockedCell(1, (TableCell.X, TableCell.Y))
                .WithCharacters(
                    new CharacterData(1, "name.lady", "bio", CharacterRole.Victim, "lady"),
                    new CharacterData(2, "name.butler", "bio", CharacterRole.Suspect, "butler"),
                    new CharacterData(3, "name.maid", "bio", CharacterRole.Suspect, "maid"))
                .Build();

            _moves = new PlayerMoves(_level);
            _testHand = new TestHand(_level, _moves.Placement);
            _controller = new PlacementController(_moves, _testHand.View);
            _markDrag = new MarkDrag(_level, _moves, _controller);

            _changes = new List<IReadOnlyList<GridPosition>>();
            _markDrag.MarksChanged += changed => _changes.Add(changed);

            _boardChangedCount = 0;
            _controller.BoardChanged += () => _boardChangedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            _testHand.Dispose();
        }

        // ---------- TryStart ----------

        // The first mark is put at once, under the finger.
        [Test]
        public void TryStart_EmptyCell_MarksItAtOnce()
        {
            // Act
            bool isStarted = _markDrag.TryStart(Cell(0, 0));

            // Assert
            Assert.IsTrue(isStarted);
            Assert.IsTrue(_markDrag.IsDragging);
            Assert.IsTrue(_moves.Marks.IsMarked(Cell(0, 0)));
            AssertChanges(new[] { Cell(0, 0) });
            Assert.AreEqual(0, _boardChangedCount, "BoardChanged must come only at the end.");
        }

        [Test]
        public void TryStart_MarkedCell_RemovesItAtOnce()
        {
            // Arrange
            _moves.ToggleMark(Cell(0, 0));

            // Act
            _markDrag.TryStart(Cell(0, 0));

            // Assert
            Assert.IsFalse(_moves.Marks.IsMarked(Cell(0, 0)));
            AssertChanges(new[] { Cell(0, 0) });
        }

        // A swipe over the empty edge of the screen is not a drag of marks.
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void TryStart_OutsideGrid_ReturnsFalseAndOpensNoGroup(int x, int y)
        {
            // Act
            bool isStarted = _markDrag.TryStart(Cell(x, y));

            // Assert
            Assert.IsFalse(isStarted);
            Assert.IsFalse(_markDrag.IsDragging);
            Assert.IsFalse(_moves.IsInMoveGroup, "Nobody would close this group.");
        }

        // Furniture gets marks like the floor, so a drag can start from a table.
        [Test]
        public void TryStart_OnTable_MarksTableAndDragGoesOn()
        {
            // Act
            bool isStarted = _markDrag.TryStart(TableCell);
            _markDrag.MoveTo(Cell(0, 2));

            // Assert
            Assert.IsTrue(isStarted);
            Assert.IsTrue(_moves.Marks.IsMarked(TableCell));
            AssertChanges(new[] { TableCell }, new[] { Cell(1, 2), Cell(0, 2) });
        }

        [Test]
        public void TryStart_AlreadyDragging_ReturnsFalseAndFirstDragGoesOn()
        {
            // Arrange
            _markDrag.TryStart(Cell(0, 0));

            // Act
            bool isStarted = _markDrag.TryStart(Cell(0, 2));

            // Assert
            Assert.IsFalse(isStarted);
            Assert.IsFalse(_moves.Marks.IsMarked(Cell(0, 2)));

            _markDrag.MoveTo(Cell(1, 0));
            Assert.IsTrue(_moves.Marks.IsMarked(Cell(1, 0)), "The first drag stopped.");
        }

        // ---------- MoveTo ----------

        // The finger jumped over (1, 0): the line fills the hole, in the order of the finger.
        [Test]
        public void MoveTo_JumpOverCell_MarksCellsBetweenInOrder()
        {
            // Arrange
            _markDrag.TryStart(Cell(0, 0));

            // Act
            _markDrag.MoveTo(Cell(2, 0));

            // Assert
            AssertChanges(new[] { Cell(0, 0) }, new[] { Cell(1, 0), Cell(2, 0) });
        }

        [Test]
        public void MoveTo_SameCell_NoEvent()
        {
            // Arrange
            _markDrag.TryStart(Cell(0, 0));

            // Act
            _markDrag.MoveTo(Cell(0, 0));

            // Assert
            Assert.AreEqual(1, _changes.Count, "Only the start must send an event.");
        }

        [Test]
        public void MoveTo_OverCharacterAndTable_SkipsCharacterMarksTable()
        {
            // Arrange
            _moves.Place(3, Cell(2, 1));
            _markDrag.TryStart(Cell(2, 0));

            // Act
            _markDrag.MoveTo(Cell(2, 2));

            // Assert
            Assert.IsFalse(_moves.Marks.IsMarked(Cell(2, 1)), "A mark on the character.");
            Assert.IsTrue(_moves.Marks.IsMarked(TableCell), "No mark on the table.");
            AssertChanges(new[] { Cell(2, 0) }, new[] { TableCell });
        }

        // The mode comes from the first cell: a marked cell on the way stays marked.
        [Test]
        public void MoveTo_PutModeOverMarkedCell_MarkStays()
        {
            // Arrange
            _moves.ToggleMark(Cell(1, 0));
            _markDrag.TryStart(Cell(0, 0));

            // Act
            _markDrag.MoveTo(Cell(2, 0));

            // Assert
            Assert.IsTrue(_moves.Marks.IsMarked(Cell(1, 0)));
            AssertChanges(new[] { Cell(0, 0) }, new[] { Cell(2, 0) });
        }

        // A mark can always be removed, also the one hidden under a character.
        [Test]
        public void MoveTo_EraseMode_RemovesMarksAlsoUnderCharacter()
        {
            // Arrange
            _moves.SetMarked(new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0) }, true);
            _moves.Place(3, Cell(1, 0));
            _markDrag.TryStart(Cell(0, 0));

            // Act
            _markDrag.MoveTo(Cell(2, 0));

            // Assert
            Assert.AreEqual(0, _moves.Marks.Count);
        }

        // The finger left the house and came back: the cells in the house are marked.
        [Test]
        public void MoveTo_OutsideAndBack_MarksCellsInside()
        {
            // Arrange
            _markDrag.TryStart(Cell(0, 0));

            // Act
            _markDrag.MoveTo(Cell(-1, 0));
            _markDrag.MoveTo(Cell(1, 0));

            // Assert
            Assert.IsTrue(_markDrag.IsDragging);
            AssertChanges(new[] { Cell(0, 0) }, new[] { Cell(1, 0) });
        }

        // The finger can send a move after the end of the drag.
        [Test]
        public void MoveTo_NoDrag_DoesNothing()
        {
            // Act
            _markDrag.MoveTo(Cell(1, 1));

            // Assert
            Assert.AreEqual(0, _moves.Marks.Count);
            CollectionAssert.IsEmpty(_changes);
        }

        // ---------- Finish ----------

        [Test]
        public void Finish_AfterMarks_OneEventAndOneUndoTakesBackWholeDrag()
        {
            // Arrange
            _markDrag.TryStart(Cell(0, 0));
            _markDrag.MoveTo(Cell(0, 2));
            _markDrag.MoveTo(Cell(1, 2));

            // Act
            _markDrag.Finish();

            // Assert
            Assert.IsFalse(_markDrag.IsDragging);
            Assert.AreEqual(1, _boardChangedCount);
            Assert.AreEqual(4, _moves.Marks.Count);

            _controller.Undo();
            Assert.AreEqual(0, _moves.Marks.Count);
            Assert.IsFalse(_moves.CanUndo, "The drag made more than one step.");
        }

        // Who listens to BoardChanged asks "is the finger busy?": the drag must be over then.
        [Test]
        public void Finish_EventComesAfterDragEnded()
        {
            // Arrange
            bool isDraggingInEvent = true;
            _controller.BoardChanged += () => isDraggingInEvent = _markDrag.IsDragging;
            _markDrag.TryStart(Cell(0, 0));

            // Act
            _markDrag.Finish();

            // Assert
            Assert.IsFalse(isDraggingInEvent);
        }

        // In the game a drag from a token takes the character, but MarkDrag itself
        // only skips the cell: so here nothing changes at all.
        [Test]
        public void Finish_NothingChanged_NoEventAndNoHistory()
        {
            // Arrange
            _moves.Place(3, Cell(0, 2));
            _markDrag.TryStart(Cell(0, 2));
            _markDrag.MoveTo(Cell(0, 3)); // Outside the house.

            // Act
            _markDrag.Finish();

            // Assert
            Assert.AreEqual(0, _boardChangedCount);
            Assert.IsFalse(_moves.IsInMoveGroup);

            // Only the placement is in the history, the drag added no step.
            _moves.Undo();
            Assert.IsFalse(_moves.CanUndo);
        }

        [Test]
        public void Finish_NoDrag_DoesNothing()
        {
            // Act & Assert
            Assert.DoesNotThrow(() => _markDrag.Finish());
            Assert.AreEqual(0, _boardChangedCount);
        }

        // The next drag takes its mode from its own first cell.
        [Test]
        public void Finish_ThenNewDragFromMarkedCell_Erases()
        {
            // Arrange
            _markDrag.TryStart(Cell(0, 0));
            _markDrag.MoveTo(Cell(1, 0));
            _markDrag.Finish();

            // Act
            _markDrag.TryStart(Cell(1, 0));
            _markDrag.MoveTo(Cell(0, 0));
            _markDrag.Finish();

            // Assert
            Assert.AreEqual(0, _moves.Marks.Count);
            Assert.AreEqual(2, _boardChangedCount);
        }

        // ---------- Mistakes ----------

        [Test]
        public void Constructor_NullLevel_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new MarkDrag(null, _moves, _controller));
            Assert.AreEqual("level", exception.ParamName);
        }

        [Test]
        public void Constructor_NullMoves_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new MarkDrag(_level, null, _controller));
            Assert.AreEqual("moves", exception.ParamName);
        }

        [Test]
        public void Constructor_NullController_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new MarkDrag(_level, _moves, null));
            Assert.AreEqual("placementController", exception.ParamName);
        }

        // ---------- Helpers ----------

        private static GridPosition Cell(int x, int y)
        {
            return new GridPosition(x, y);
        }

        // Every MarksChanged event with its cells, in the order they came.
        private void AssertChanges(params GridPosition[][] expected)
        {
            Assert.AreEqual(expected.Length, _changes.Count, "Wrong number of MarksChanged events.");

            for (int i = 0; i < expected.Length; i++)
                CollectionAssert.AreEqual(expected[i], _changes[i], $"Event {i}.");
        }
    }
}
