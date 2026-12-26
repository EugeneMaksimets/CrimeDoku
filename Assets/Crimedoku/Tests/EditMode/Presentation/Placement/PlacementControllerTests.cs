using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Moves;
using Crimedoku.Domain.Placement;
using Crimedoku.Presentation.Hand;
using Crimedoku.Presentation.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using Crimedoku.Tests.Presentation.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Placement
{
    /// <summary>
    /// Tests for PlacementController: what a tap on a cell of the map and the end of a drag do.
    /// A tap without a selection on a free cell puts a mark, so "nothing changes" tests use wrong cells.
    /// The hand is real, with the card prefab of the game. There are no tokens here:
    /// the controller only says that the board has changed (BoardChanged),
    /// and who draws the board is not its business.
    /// The level is 3 x 3: characters 1, 2 and 3, a table in (2, 2).
    /// </summary>
    [TestFixture]
    public class PlacementControllerTests
    {
        private static readonly GridPosition FreeCell = new GridPosition(0, 1);
        private static readonly GridPosition OtherFreeCell = new GridPosition(1, 0);

        private PlayerMoves _moves;
        private TestHand _testHand;
        private HandView _hand;
        private PlacementController _controller;
        private int _boardChangedCount;

        [SetUp]
        public void SetUp()
        {
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithBlockedCell(1, (2, 2))
                .WithCharacters(
                    new CharacterData(1, "name.lady", "bio", CharacterRole.Victim, "lady"),
                    new CharacterData(2, "name.butler", "bio", CharacterRole.Suspect, "butler"),
                    new CharacterData(3, "name.maid", "bio", CharacterRole.Suspect, "maid"))
                .Build();

            _moves = new PlayerMoves(level);
            _testHand = new TestHand(level, _moves.Placement);
            _hand = _testHand.View;

            _controller = new PlacementController(_moves, _hand);
            _boardChangedCount = 0;
            _controller.BoardChanged += () => _boardChangedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            _testHand.Dispose();
        }

        // ---------- Somebody is selected ----------

        [Test]
        public void OnCellTapped_SelectedAndFreeCell_PlacesCharacterAndClearsSelection()
        {
            // Arrange
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsNull(_hand.SelectedCharacterId);
            Assert.IsTrue(_hand.Cards[1].IsShownOnMap, "The hand was not refreshed.");
            Assert.AreEqual(1, _boardChangedCount);
        }

        // The listener draws the board at once, so the move must be done before the event.
        [Test]
        public void OnCellTapped_SelectedAndFreeCell_EventComesAfterMove()
        {
            // Arrange
            bool isPlacedInEvent = false;
            _controller.BoardChanged += () => isPlacedInEvent = !_moves.Placement.IsInHand(2);
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            Assert.IsTrue(isPlacedInEvent);
        }

        [Test]
        public void OnCellTapped_SelectedStandsOnMap_MovesToNewCell()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(OtherFreeCell);

            // Assert
            AssertStandsAt(2, OtherFreeCell);
            Assert.IsFalse(_moves.Placement.TryGetCharacterAt(FreeCell, out _), "The old cell is not free.");
            Assert.AreEqual(1, _boardChangedCount);
        }

        [Test]
        public void OnCellTapped_SelectedAndCellOfOther_OtherGoesToHand()
        {
            // Arrange
            _moves.Place(3, FreeCell);
            _hand.Refresh(_moves.Placement);
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsTrue(_moves.Placement.IsInHand(3));
            Assert.IsTrue(_hand.Cards[1].IsShownOnMap);
            Assert.IsFalse(_hand.Cards[2].IsShownOnMap);
            Assert.IsNull(_hand.SelectedCharacterId);
            Assert.AreEqual(1, _boardChangedCount);
        }

        [Test]
        public void OnCellTapped_SelectedAndOwnCell_OnlyClearsSelection()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsNull(_hand.SelectedCharacterId);

            // One Undo takes back the first move, so the tap did not add an empty one.
            _moves.Undo();
            Assert.IsTrue(_moves.Placement.IsInHand(2));
        }

        // The player missed: the selection stays, so the next tap can be right.
        [TestCase(2, 2)] // The table.
        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(3, 0)]
        [TestCase(0, 3)]
        public void OnCellTapped_SelectedAndWrongCell_NothingChanges(int x, int y)
        {
            // Arrange
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(new GridPosition(x, y));

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(2));
            Assert.AreEqual(2, _hand.SelectedCharacterId);
            Assert.IsFalse(_moves.CanUndo);
            Assert.AreEqual(0, _boardChangedCount);
        }

        // ---------- Nobody is selected ----------

        [Test]
        public void OnCellTapped_NobodySelectedAndCharacterOnCell_SelectsIt()
        {
            // Arrange
            _moves.Place(3, FreeCell);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            Assert.AreEqual(3, _hand.SelectedCharacterId);
            AssertStandsAt(3, FreeCell);
            Assert.AreEqual(0, _boardChangedCount);
        }

        // A free cell and the table are not here: a tap on them puts a mark (see "Marks" below).
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        [TestCase(3, 2)]
        public void OnCellTapped_NobodySelectedAndWrongCell_NothingChanges(int x, int y)
        {
            // Act
            _controller.OnCellTapped(new GridPosition(x, y));

            // Assert
            Assert.IsNull(_hand.SelectedCharacterId);
            Assert.AreEqual(0, _moves.Placement.PlacedCount);
            Assert.AreEqual(0, _moves.Marks.Count);
            Assert.IsFalse(_moves.CanUndo);
            Assert.AreEqual(0, _boardChangedCount);
        }

        // ---------- Marks ----------

        [Test]
        public void OnCellTapped_NobodySelectedAndFreeCell_MarksCell()
        {
            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            Assert.IsTrue(_moves.Marks.IsMarked(FreeCell));
            Assert.AreEqual(1, _moves.Marks.Count);
            Assert.IsNull(_hand.SelectedCharacterId);
            Assert.AreEqual(1, _boardChangedCount);
        }

        // Nobody can stand on the table, but the player can note it.
        [Test]
        public void OnCellTapped_NobodySelectedAndTable_MarksIt()
        {
            // Act
            _controller.OnCellTapped(new GridPosition(2, 2));

            // Assert
            Assert.IsTrue(_moves.Marks.IsMarked(new GridPosition(2, 2)));
            Assert.AreEqual(1, _boardChangedCount);
        }

        // The listener draws the crosses at once, so the mark must be there before the event.
        [Test]
        public void OnCellTapped_NobodySelectedAndFreeCell_EventComesAfterMark()
        {
            // Arrange
            bool isMarkedInEvent = false;
            _controller.BoardChanged += () => isMarkedInEvent = _moves.Marks.IsMarked(FreeCell);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            Assert.IsTrue(isMarkedInEvent);
        }

        [Test]
        public void OnCellTapped_MarkedCell_RemovesMark()
        {
            // Arrange
            _controller.OnCellTapped(FreeCell);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            Assert.IsFalse(_moves.Marks.IsMarked(FreeCell));
            Assert.AreEqual(2, _boardChangedCount, "One event for the mark and one for taking it away.");
        }

        // The tap is for the selected character: the cell gets the character, not a cross.
        [Test]
        public void OnCellTapped_SelectedAndFreeCell_DoesNotMark()
        {
            // Arrange
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.AreEqual(0, _moves.Marks.Count);
        }

        // The tap is for the selected character, so the cross stays under it.
        [Test]
        public void OnCellTapped_SelectedAndMarkedCell_PlacesAndMarkStays()
        {
            // Arrange
            _controller.OnCellTapped(FreeCell);
            _hand.Select(2);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsTrue(_moves.Marks.IsMarked(FreeCell));
        }

        // The cell has a character on it, so the tap takes the character, it does not touch the mark.
        [Test]
        public void OnCellTapped_NobodySelectedAndCharacterOnMarkedCell_SelectsAndMarkStays()
        {
            // Arrange
            _moves.ToggleMark(FreeCell);
            _moves.Place(3, FreeCell);

            // Act
            _controller.OnCellTapped(FreeCell);

            // Assert
            Assert.AreEqual(3, _hand.SelectedCharacterId);
            Assert.IsTrue(_moves.Marks.IsMarked(FreeCell));
            Assert.AreEqual(0, _boardChangedCount);
        }

        // A mark is a move like the others.
        [Test]
        public void Undo_AfterMark_MarkIsGone()
        {
            // Arrange
            _controller.OnCellTapped(FreeCell);

            // Act
            bool isUndone = _controller.Undo();

            // Assert
            Assert.IsTrue(isUndone);
            Assert.IsFalse(_moves.Marks.IsMarked(FreeCell));
            Assert.IsFalse(_moves.CanUndo);
            Assert.AreEqual(2, _boardChangedCount, "One event for the mark and one for the undo.");
        }

        [Test]
        public void Undo_AfterRemovingMark_MarkIsBack()
        {
            // Arrange
            _controller.OnCellTapped(FreeCell);
            _controller.OnCellTapped(FreeCell);

            // Act
            _controller.Undo();

            // Assert
            Assert.IsTrue(_moves.Marks.IsMarked(FreeCell));
        }

        // A tap outside the house is not a move, so the undo goes past it to the mark.
        [Test]
        public void Undo_AfterMarkAndWrongTap_TakesBackMark()
        {
            // Arrange
            _controller.OnCellTapped(FreeCell);
            _controller.OnCellTapped(new GridPosition(-1, 0));

            // Act
            _controller.Undo();

            // Assert
            Assert.AreEqual(0, _moves.Marks.Count);
            Assert.IsFalse(_moves.CanUndo);
        }

        // ---------- A drag of marks ----------

        // The marks are seen at once, but the board is not drawn again at every finger move.
        [Test]
        public void MarkAlongDrag_FreeCells_MarksAtOnceWithoutEvent()
        {
            // Arrange
            _controller.BeginMarkDrag();

            // Act
            IReadOnlyList<GridPosition> changed = _controller.MarkAlongDrag(new[] { FreeCell, OtherFreeCell }, true);

            // Assert
            CollectionAssert.AreEqual(new[] { FreeCell, OtherFreeCell }, changed);
            Assert.IsTrue(_moves.Marks.IsMarked(FreeCell));
            Assert.IsTrue(_moves.Marks.IsMarked(OtherFreeCell));
            Assert.AreEqual(0, _boardChangedCount);
        }

        [Test]
        public void EndMarkDrag_AfterMarks_OneEventAndOneUndoTakesBackAll()
        {
            // Arrange
            _controller.BeginMarkDrag();
            _controller.MarkAlongDrag(new[] { FreeCell }, true);
            _controller.MarkAlongDrag(new[] { OtherFreeCell }, true);

            // Act
            _controller.EndMarkDrag();

            // Assert
            Assert.AreEqual(1, _boardChangedCount);

            _controller.Undo();
            Assert.AreEqual(0, _moves.Marks.Count);
            Assert.IsFalse(_moves.CanUndo);
        }

        // Only outside the house: nothing has changed, so it is not a move.
        [Test]
        public void EndMarkDrag_NothingChanged_NoEvent()
        {
            // Arrange
            _controller.BeginMarkDrag();
            _controller.MarkAlongDrag(new[] { new GridPosition(-1, 0) }, true);

            // Act
            _controller.EndMarkDrag();

            // Assert
            Assert.AreEqual(0, _boardChangedCount);
            Assert.IsFalse(_moves.CanUndo);
            Assert.IsFalse(_moves.IsInMoveGroup);
        }

        // Like after any move: a selected character would be moved by the next tap.
        [Test]
        public void EndMarkDrag_SomebodySelected_ClearsSelection()
        {
            // Arrange
            _hand.Select(2);
            _controller.BeginMarkDrag();
            _controller.MarkAlongDrag(new[] { FreeCell }, true);

            // Act
            _controller.EndMarkDrag();

            // Assert
            Assert.IsNull(_hand.SelectedCharacterId);
        }

        [Test]
        public void MarkAlongDrag_NullCells_ThrowsArgumentNullException()
        {
            // Arrange
            _controller.BeginMarkDrag();

            // Act & Assert
            var exception = Assert.Throws<ArgumentNullException>(() => _controller.MarkAlongDrag(null, true));
            Assert.AreEqual("positions", exception.ParamName);
        }

        // ---------- Several taps ----------

        // The selection is off after a move, so the next tap must not move the same character.
        // Nobody is selected then, so the tap on a free cell puts a mark.
        [Test]
        public void OnCellTapped_SecondTapAfterMove_MarksInsteadOfMovingAgain()
        {
            // Arrange
            _hand.Select(2);
            _controller.OnCellTapped(FreeCell);

            // Act
            _controller.OnCellTapped(OtherFreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsTrue(_moves.Marks.IsMarked(OtherFreeCell));
        }

        // Without the hand: a tap on the token takes the character, the next tap puts it down.
        [Test]
        public void OnCellTapped_TokenAndThenFreeCell_MovesCharacter()
        {
            // Arrange
            _moves.Place(2, FreeCell);

            // Act
            _controller.OnCellTapped(FreeCell);
            _controller.OnCellTapped(OtherFreeCell);

            // Assert
            AssertStandsAt(2, OtherFreeCell);
            Assert.IsNull(_hand.SelectedCharacterId);
        }

        // ---------- The end of a drag ----------

        [Test]
        public void DropOnCell_FreeCell_MovesCharacter()
        {
            // Arrange
            _moves.Place(2, FreeCell);

            // Act
            _controller.DropOnCell(2, OtherFreeCell);

            // Assert
            AssertStandsAt(2, OtherFreeCell);
            Assert.IsFalse(_moves.Placement.TryGetCharacterAt(FreeCell, out _), "The old cell is not free.");
            Assert.AreEqual(1, _boardChangedCount);
        }

        [Test]
        public void DropOnCell_CellOfOther_OtherGoesToHand()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _moves.Place(3, OtherFreeCell);
            _hand.Refresh(_moves.Placement);

            // Act
            _controller.DropOnCell(2, OtherFreeCell);

            // Assert
            AssertStandsAt(2, OtherFreeCell);
            Assert.IsTrue(_moves.Placement.IsInHand(3));
            Assert.IsFalse(_hand.Cards[2].IsShownOnMap, "The hand was not refreshed.");
            Assert.AreEqual(1, _boardChangedCount);
        }

        [TestCase(2, 2)] // The table.
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void DropOnCell_WrongCell_CharacterStaysOnOldCell(int x, int y)
        {
            // Arrange
            _moves.Place(2, FreeCell);

            // Act
            _controller.DropOnCell(2, new GridPosition(x, y));

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.AreEqual(0, _boardChangedCount);
        }

        // One character is selected and another one is dragged: the dragged one must move.
        [Test]
        public void DropOnCell_OtherCharacterIsSelected_MovesDraggedAndClearsSelection()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _hand.Select(3);

            // Act
            _controller.DropOnCell(2, OtherFreeCell);

            // Assert
            AssertStandsAt(2, OtherFreeCell);
            Assert.IsTrue(_moves.Placement.IsInHand(3));
            Assert.IsNull(_hand.SelectedCharacterId);
        }

        [TestCase(1, 0, PlaceResult.Placed)]
        [TestCase(2, 2, PlaceResult.BlockedCell)]
        [TestCase(-1, 0, PlaceResult.OutsideGrid)]
        public void DropOnCell_AnyCell_ReturnsResultOfMove(int x, int y, PlaceResult expected)
        {
            Assert.AreEqual(expected, _controller.DropOnCell(2, new GridPosition(x, y)));
        }

        [Test]
        public void SelectDragged_AnyCharacter_SelectsItInHand()
        {
            // Act
            _controller.SelectDragged(3);

            // Assert
            Assert.AreEqual(3, _hand.SelectedCharacterId);
            Assert.AreEqual(0, _boardChangedCount);
        }

        [Test]
        public void DropOnHand_CharacterOnMap_GoesToHand()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _hand.Refresh(_moves.Placement);

            // Act
            _controller.DropOnHand(2);

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(2));
            Assert.IsFalse(_hand.Cards[1].IsShownOnMap, "The hand was not refreshed.");
            Assert.AreEqual(1, _boardChangedCount);
        }

        // A drag to the hand is a move like the others.
        [Test]
        public void DropOnHand_ThenUndo_CharacterIsBackOnMap()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _controller.DropOnHand(2);

            // Act
            _moves.Undo();

            // Assert
            AssertStandsAt(2, FreeCell);
        }

        // ---------- Undo ----------

        [Test]
        public void Undo_AfterTap_CharacterBackInHandAndHandRefreshed()
        {
            // Arrange
            _hand.Select(2);
            _controller.OnCellTapped(FreeCell);

            // Act
            bool isUndone = _controller.Undo();

            // Assert
            Assert.IsTrue(isUndone);
            Assert.IsTrue(_moves.Placement.IsInHand(2));
            Assert.IsFalse(_hand.Cards[1].IsShownOnMap, "The hand was not refreshed.");
            Assert.AreEqual(2, _boardChangedCount, "One event for the move and one for the undo.");
        }

        // A drag is a move like a tap, so the same button takes it back.
        [Test]
        public void Undo_AfterDropOnCell_CharacterBackOnOldCell()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _controller.DropOnCell(2, OtherFreeCell);

            // Act
            _controller.Undo();

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsFalse(_moves.Placement.TryGetCharacterAt(OtherFreeCell, out _), "The new cell is not free.");
        }

        [Test]
        public void Undo_AfterDropOnHand_CharacterBackOnMapAndHandRefreshed()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _controller.DropOnHand(2);

            // Act
            _controller.Undo();

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsTrue(_hand.Cards[1].IsShownOnMap, "The hand was not refreshed.");
        }

        // The other character took the cell and sent the first one to the hand:
        // one undo brings both back.
        [Test]
        public void Undo_AfterTakingCellOfOther_BothAreBack()
        {
            // Arrange
            _moves.Place(3, FreeCell);
            _hand.Select(2);
            _controller.OnCellTapped(FreeCell);

            // Act
            _controller.Undo();

            // Assert
            AssertStandsAt(3, FreeCell);
            Assert.IsTrue(_moves.Placement.IsInHand(2));
        }

        [Test]
        public void Undo_TwoMoves_TakesBackOnlyLastOne()
        {
            // Arrange
            _controller.DropOnCell(2, FreeCell);
            _controller.DropOnCell(3, OtherFreeCell);

            // Act
            _controller.Undo();

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.IsTrue(_moves.Placement.IsInHand(3));
            Assert.IsTrue(_moves.CanUndo);
        }

        // The selected card would point to a character that has just moved somewhere else.
        [Test]
        public void Undo_SomebodySelected_ClearsSelection()
        {
            // Arrange
            _moves.Place(2, FreeCell);
            _hand.Select(3);

            // Act
            _controller.Undo();

            // Assert
            Assert.IsNull(_hand.SelectedCharacterId);
        }

        [Test]
        public void Undo_NothingToUndo_ReturnsFalseAndChangesNothing()
        {
            // Arrange
            _hand.Select(2);

            // Act
            bool isUndone = _controller.Undo();

            // Assert
            Assert.IsFalse(isUndone);
            Assert.AreEqual(2, _hand.SelectedCharacterId, "The selection was cleared without a move.");
            Assert.AreEqual(0, _boardChangedCount);
        }

        // A wrong tap is not a move, so the undo goes past it to the real move.
        [Test]
        public void Undo_AfterWrongTap_TakesBackMoveBeforeIt()
        {
            // Arrange
            _controller.DropOnCell(2, FreeCell);
            _hand.Select(3);
            _controller.OnCellTapped(new GridPosition(2, 2)); // The table.

            // Act
            _controller.Undo();

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(2));
            Assert.IsFalse(_moves.CanUndo);
        }

        // ---------- Mistakes ----------

        // An event without listeners is null, so it needs "?.".
        [Test]
        public void OnCellTapped_NobodyListensToEvent_DoesNotThrow()
        {
            // Arrange
            PlacementController controller = new PlacementController(_moves, _hand);
            _hand.Select(2);

            // Act & Assert
            Assert.DoesNotThrow(() => controller.OnCellTapped(FreeCell));
            AssertStandsAt(2, FreeCell);
        }

        [Test]
        public void Constructor_NullMoves_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new PlacementController(null, _hand));
            Assert.AreEqual("playerMoves", exception.ParamName);
        }

        [Test]
        public void Constructor_NullHand_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new PlacementController(_moves, null));
            Assert.AreEqual("handView", exception.ParamName);
        }

        // ---------- Helpers ----------

        private void AssertStandsAt(int characterId, GridPosition expected)
        {
            Assert.IsTrue(_moves.Placement.TryGetPosition(characterId, out GridPosition position), $"Character {characterId} is in the hand.");
            Assert.AreEqual(expected, position);
        }
    }
}
