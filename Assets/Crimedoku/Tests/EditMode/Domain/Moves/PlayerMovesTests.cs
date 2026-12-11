using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Marks;
using Crimedoku.Domain.Placement;
using Crimedoku.Domain.Moves;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Moves
{
    /// <summary>
    /// All tests use this 3x3 map (one room, y = 0 at the bottom):
    ///     y=2   .  .  .
    ///     y=1   .  T  .
    ///     y=0   .  .  .
    ///          x=0 1  2
    /// T = a table (Blocked). Characters 1, 2, 3 (the default of LevelBuilder).
    /// </summary>
    [TestFixture]
    public class PlayerMovesTests
    {
        private static readonly GridPosition CellA = new GridPosition(0, 0);
        private static readonly GridPosition CellB = new GridPosition(2, 0);
        private static readonly GridPosition CellC = new GridPosition(0, 2);
        private static readonly GridPosition CellD = new GridPosition(2, 2);
        private static readonly GridPosition TableCell = new GridPosition(1, 1);
        private static readonly GridPosition OutsideCell = new GridPosition(5, 5);

        private PlayerMoves _moves;

        // NUnit calls it before every test, so each test starts a new game.
        [SetUp]
        public void SetUp()
        {
            LevelData level = new LevelBuilder(3, 3)
                .WithBlockedCell(1, (TableCell.X, TableCell.Y))
                .WithBackgroundRoom(1)
                .Build();
            _moves = new PlayerMoves(level);
        }

        // ---------- Constructor ----------

        [Test]
        public void Constructor_NullLevel_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new PlayerMoves(null));
        }

        [Test]
        public void Constructor_NewGame_EmptyBoardAndNothingToUndo()
        {
            // Assert
            Assert.AreEqual(0, _moves.Placement.PlacedCount);
            Assert.AreEqual(0, _moves.Marks.Count);
            Assert.IsFalse(_moves.CanUndo);
        }

        // ---------- Undo ----------

        [Test]
        public void Undo_NothingToUndo_ReturnsFalse()
        {
            // Act
            bool undone = _moves.Undo();

            // Assert
            Assert.IsFalse(undone);
        }

        [Test]
        public void Undo_AfterMove_ReturnsTrue()
        {
            // Arrange
            _moves.Place(1, CellA);

            // Act
            bool undone = _moves.Undo();

            // Assert
            Assert.IsTrue(undone);
        }

        [Test]
        public void Undo_ThreeMoves_UndoesInReverseOrder()
        {
            // Arrange
            _moves.Place(1, CellA);
            _moves.ToggleMark(CellC);
            _moves.Place(1, CellB);

            // Act & Assert
            // 1st Undo: character 1 goes back from CellB to CellA, the mark stays.
            _moves.Undo();
            AssertCharacterAt(1, CellA);
            Assert.IsTrue(_moves.Marks.IsMarked(CellC));

            // 2nd Undo: the mark goes away, character 1 stays.
            _moves.Undo();
            AssertCharacterAt(1, CellA);
            Assert.IsFalse(_moves.Marks.IsMarked(CellC));

            // 3rd Undo: the board is empty again.
            _moves.Undo();
            Assert.IsTrue(_moves.Placement.IsInHand(1));

            Assert.IsFalse(_moves.CanUndo);
            Assert.IsFalse(_moves.Undo());
        }

        // ---------- Place ----------

        [Test]
        public void Place_FreeCell_ReturnsResultOfService()
        {
            // Act
            PlaceResult result = _moves.Place(1, CellA);

            // Assert
            Assert.AreEqual(PlaceResult.Placed, result);
            AssertCharacterAt(1, CellA);
        }

        [Test]
        public void Place_FreeCell_CanUndo()
        {
            // Act
            _moves.Place(1, CellA);

            // Assert
            Assert.IsTrue(_moves.CanUndo);
        }

        [Test]
        public void Place_ThenUndo_CharacterBackInHand()
        {
            // Arrange
            _moves.Place(1, CellA);

            // Act
            _moves.Undo();

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(1));
            Assert.IsFalse(_moves.Placement.TryGetCharacterAt(CellA, out _));
        }

        [Test]
        public void Place_BlockedCell_ReturnsBlockedAndNoHistory()
        {
            // Act
            PlaceResult result = _moves.Place(1, TableCell);

            // Assert
            Assert.AreEqual(PlaceResult.BlockedCell, result);
            Assert.IsFalse(_moves.CanUndo);
        }

        [Test]
        public void Place_OutsideGrid_ReturnsOutsideAndNoHistory()
        {
            // Act
            PlaceResult result = _moves.Place(1, OutsideCell);

            // Assert
            Assert.AreEqual(PlaceResult.OutsideGrid, result);
            Assert.IsFalse(_moves.CanUndo);
        }

        [Test]
        public void Place_SameCellAgain_NoNewHistoryStep()
        {
            // Arrange
            _moves.Place(1, CellA);

            // Act
            _moves.Place(1, CellA);

            // Assert
            // Only the first Place is in the history: one Undo empties it.
            _moves.Undo();
            Assert.IsTrue(_moves.Placement.IsInHand(1));
            Assert.IsFalse(_moves.CanUndo);
        }

        [Test]
        public void Place_OccupiedCell_OneUndoBringsBothBack()
        {
            // Arrange
            _moves.Place(1, CellA);
            _moves.Place(2, CellB);

            // Act
            // Character 2 moves onto character 1, so character 1 goes to the hand.
            _moves.Place(2, CellA);
            _moves.Undo();

            // Assert
            AssertCharacterAt(1, CellA);
            AssertCharacterAt(2, CellB);
        }

        [Test]
        public void Place_UnknownId_ThrowsAndNoHistory()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _moves.Place(100, CellA));
            Assert.IsFalse(_moves.CanUndo);
        }

        // ---------- ReturnToHand ----------

        [Test]
        public void ReturnToHand_ThenUndo_CharacterBackOnCell()
        {
            // Arrange
            _moves.Place(1, CellA);
            _moves.ReturnToHand(1);

            // Act
            _moves.Undo();

            // Assert
            AssertCharacterAt(1, CellA);
        }

        [Test]
        public void ReturnToHand_CharacterAlreadyInHand_NoHistory()
        {
            // Act
            _moves.ReturnToHand(1);

            // Assert
            Assert.IsFalse(_moves.CanUndo);
        }

        // ---------- ToggleMark ----------

        [Test]
        public void ToggleMark_FreeCell_ReturnsResultOfService()
        {
            // Act
            MarkResult result = _moves.ToggleMark(CellC);

            // Assert
            Assert.AreEqual(MarkResult.Marked, result);
            Assert.IsTrue(_moves.Marks.IsMarked(CellC));
        }

        [Test]
        public void ToggleMark_ThenUndo_MarkRemoved()
        {
            // Arrange
            _moves.ToggleMark(CellC);

            // Act
            _moves.Undo();

            // Assert
            Assert.IsFalse(_moves.Marks.IsMarked(CellC));
            Assert.IsFalse(_moves.CanUndo);
        }

        [Test]
        public void ToggleMark_Twice_TwoUndoSteps()
        {
            // Arrange
            // Mark, then erase: two real changes, so two steps.
            _moves.ToggleMark(CellC);
            _moves.ToggleMark(CellC);

            // Act
            _moves.Undo();

            // Assert
            // The erase is undone: the mark is back.
            Assert.IsTrue(_moves.Marks.IsMarked(CellC));
            Assert.IsTrue(_moves.CanUndo);
        }

        [Test]
        public void ToggleMark_BlockedCell_NoHistory()
        {
            // Act
            MarkResult result = _moves.ToggleMark(TableCell);

            // Assert
            Assert.AreEqual(MarkResult.BlockedCell, result);
            Assert.IsFalse(_moves.CanUndo);
        }

        // ---------- SetMarked ----------

        [Test]
        public void SetMarked_ThreeCells_OneUndoRemovesAll()
        {
            // Arrange
            _moves.SetMarked(new[] { CellA, CellB, CellC }, true);

            // Act
            _moves.Undo();

            // Assert
            Assert.AreEqual(0, _moves.Marks.Count);
            Assert.IsFalse(_moves.CanUndo);
        }

        [Test]
        public void SetMarked_ReturnsChangedCells()
        {
            // Arrange
            _moves.ToggleMark(CellA);

            // Act
            IReadOnlyList<GridPosition> changed = _moves.SetMarked(new[] { CellA, CellB }, true);

            // Assert
            // CellA was marked already, so only CellB changed.
            CollectionAssert.AreEqual(new[] { CellB }, changed);
        }

        [Test]
        public void SetMarked_NothingChanged_NoNewHistoryStep()
        {
            // Arrange
            _moves.SetMarked(new[] { CellA }, true);

            // Act
            // Unmark cells without marks and mark the table: nothing changes.
            _moves.SetMarked(new[] { CellB, CellC }, false);
            _moves.SetMarked(new[] { TableCell }, true);

            // Assert
            _moves.Undo();
            Assert.IsFalse(_moves.CanUndo);
        }

        [Test]
        public void SetMarked_Erase_UndoBringsMarksBack()
        {
            // Arrange
            _moves.SetMarked(new[] { CellA, CellB }, true);
            _moves.SetMarked(new[] { CellA, CellB }, false);

            // Act
            _moves.Undo();

            // Assert
            Assert.IsTrue(_moves.Marks.IsMarked(CellA));
            Assert.IsTrue(_moves.Marks.IsMarked(CellB));
        }

        [Test]
        public void SetMarked_Null_ThrowsAndNoHistory()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _moves.SetMarked(null, true));
            Assert.IsFalse(_moves.CanUndo);
        }

        // ---------- Restart ----------

        [Test]
        public void Restart_AfterMoves_BoardIsEmpty()
        {
            // Arrange
            _moves.Place(1, CellA);
            _moves.Place(2, CellB);
            _moves.ToggleMark(CellC);

            // Act
            _moves.Restart();

            // Assert
            Assert.AreEqual(0, _moves.Placement.PlacedCount);
            Assert.AreEqual(0, _moves.Marks.Count);
        }

        [Test]
        public void Restart_AfterMoves_CannotUndo()
        {
            // Arrange
            _moves.Place(1, CellA);
            _moves.ToggleMark(CellC);

            // Act
            _moves.Restart();

            // Assert
            Assert.IsFalse(_moves.CanUndo);
            Assert.IsFalse(_moves.Undo());
        }

        [Test]
        public void Restart_ThenMove_UndoGoesToEmptyBoard()
        {
            // Arrange
            _moves.Place(1, CellA);
            _moves.ToggleMark(CellC);
            _moves.Restart();
            _moves.Place(2, CellD);

            // Act
            _moves.Undo();

            // Assert
            // The old board (character 1 and the mark) must not come back.
            Assert.AreEqual(0, _moves.Placement.PlacedCount);
            Assert.AreEqual(0, _moves.Marks.Count);
            Assert.IsFalse(_moves.CanUndo);
        }

        private void AssertCharacterAt(int characterId, GridPosition expected)
        {
            Assert.IsTrue(_moves.Placement.TryGetPosition(characterId, out GridPosition position),
                $"Character {characterId} is in the hand");
            Assert.AreEqual(expected, position);
        }
    }
}
