using System;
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
    /// Tests for DragController: who is dragged, from where, and when the drag is over. What a move does
    /// with other characters and with the hand is tested in PlacementControllerTests.
    /// The level is 3 x 3 with a table in (2, 2). At the start 2 stands in (0, 1),
    /// 1 and 3 are in the hand.
    /// </summary>
    [TestFixture]
    public class DragControllerTests
    {
        private static readonly GridPosition StartCell = new GridPosition(0, 1);
        private static readonly GridPosition FreeCell = new GridPosition(1, 0);
        private static readonly GridPosition Table = new GridPosition(2, 2);

        private PlayerMoves _moves;
        private TestHand _testHand;
        private PlacementController _placementController;
        private DragController _controller;
        private int _boardChangedCount;

        [SetUp]
        public void SetUp()
        {
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithBlockedCell(1, (Table.X, Table.Y))
                .WithCharacters(
                    new CharacterData(1, "name.lady", "bio", CharacterRole.Victim, "lady"),
                    new CharacterData(2, "name.butler", "bio", CharacterRole.Suspect, "butler"),
                    new CharacterData(3, "name.maid", "bio", CharacterRole.Suspect, "maid"))
                .Build();

            _moves = new PlayerMoves(level);
            _moves.Place(2, StartCell);
            _testHand = new TestHand(level, _moves.Placement);

            _placementController = new PlacementController(_moves, _testHand.View);
            _controller = new DragController(_moves, _placementController);

            _boardChangedCount = 0;
            _placementController.BoardChanged += () => _boardChangedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            _testHand.Dispose();
        }

        // ---------- Start ----------

        // The character is only lifted: until the drop nothing changes on the board.
        [Test]
        public void TryStartFromCell_CharacterOnCell_ReturnsItAndDoesNotMoveIt()
        {
            // Act
            bool isStarted = _controller.TryStartFromCell(StartCell, out int characterId);

            // Assert
            Assert.IsTrue(isStarted);
            Assert.AreEqual(2, characterId);
            AssertStandsAt(2, StartCell);
            Assert.AreEqual(0, _boardChangedCount);
        }

        [TestCase(1, 0)]
        [TestCase(2, 2)] // The table.
        [TestCase(-1, 0)]
        public void TryStartFromCell_NobodyOnCell_ReturnsFalse(int x, int y)
        {
            Assert.IsFalse(_controller.TryStartFromCell(new GridPosition(x, y), out _));
        }

        // ---------- Drop ----------

        [Test]
        public void DropOnCell_FreeCell_MovesDraggedCharacter()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);

            // Act
            _controller.DropOnCell(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.AreEqual(1, _boardChangedCount);
        }

        [Test]
        public void DropOnCell_BlockedCell_CharacterStaysOnOldCell()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);

            // Act
            _controller.DropOnCell(Table);

            // Assert
            AssertStandsAt(2, StartCell);
        }

        // The finger came back: it is not a move, so there is nothing new to undo.
        [Test]
        public void DropOnCell_SameCell_DoesNotAddMoveToHistory()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);

            // Act
            _controller.DropOnCell(StartCell);

            // Assert
            AssertStandsAt(2, StartCell);

            // One Undo takes back the move from SetUp.
            _moves.Undo();
            Assert.IsTrue(_moves.Placement.IsInHand(2));
        }

        [Test]
        public void DropOnHand_DraggedCharacter_GoesToHand()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);

            // Act
            _controller.DropOnHand();

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(2));
            Assert.AreEqual(1, _boardChangedCount);
        }

        // ---------- From the hand ----------

        [Test]
        public void TryStartFromHand_DropOnFreeCell_PlacesCharacter()
        {
            // Arrange
            _controller.TryStartFromHand(3);

            // Act
            _controller.DropOnCell(FreeCell);

            // Assert
            AssertStandsAt(3, FreeCell);
            Assert.AreEqual(1, _boardChangedCount);
        }

        [Test]
        public void TryStartFromHand_DropOnCellOfOther_OtherGoesToHand()
        {
            // Arrange
            _controller.TryStartFromHand(3);

            // Act
            _controller.DropOnCell(StartCell);

            // Assert
            AssertStandsAt(3, StartCell);
            Assert.IsTrue(_moves.Placement.IsInHand(2));
        }

        [Test]
        public void TryStartFromHand_DropOnBlockedCell_CharacterStaysInHandAndSelected()
        {
            // Arrange
            _controller.TryStartFromHand(3);

            // Act
            _controller.DropOnCell(Table);

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(3));
            Assert.AreEqual(3, _testHand.View.SelectedCharacterId, "Like after a wrong tap.");
            Assert.AreEqual(0, _boardChangedCount);
        }

        [Test]
        public void TryStartFromHand_DropBackOnHand_NothingChanges()
        {
            // Arrange
            _controller.TryStartFromHand(3);

            // Act
            _controller.DropOnHand();

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(3));
            Assert.AreEqual(0, _boardChangedCount);
        }

        // The card of a character on the map is in the hand too, only darker.
        [Test]
        public void TryStartFromHand_CharacterOnMapDroppedOnFreeCell_Moves()
        {
            // Arrange
            _controller.TryStartFromHand(2);

            // Act
            _controller.DropOnCell(FreeCell);

            // Assert
            AssertStandsAt(2, FreeCell);
        }

        // The player pulled the dark card and gave up: the character must not leave its cell.
        [Test]
        public void TryStartFromHand_CharacterOnMapDroppedBackOnHand_StaysOnMap()
        {
            // Arrange
            _controller.TryStartFromHand(2);

            // Act
            _controller.DropOnHand();

            // Assert
            AssertStandsAt(2, StartCell);
            Assert.AreEqual(0, _boardChangedCount);
        }

        // The place of the start is not remembered from the drag before.
        [Test]
        public void DropOnHand_TokenDraggedAfterCard_GoesToHand()
        {
            // Arrange
            _controller.TryStartFromHand(3);
            _controller.DropOnHand();
            _controller.TryStartFromCell(StartCell, out _);

            // Act
            _controller.DropOnHand();

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(2));
        }

        // ---------- Nobody is dragged ----------

        [Test]
        public void Drop_StartedFromEmptyCell_NothingChanges()
        {
            // Arrange
            _controller.TryStartFromCell(FreeCell, out _);

            // Act
            _controller.DropOnCell(StartCell);
            _controller.DropOnHand();

            // Assert
            AssertStandsAt(2, StartCell);
            Assert.AreEqual(1, _moves.Placement.PlacedCount);
            Assert.AreEqual(0, _boardChangedCount);
        }

        // After the drop the character is not in the finger any more.
        [Test]
        public void Drop_SecondTime_NothingChanges()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);
            _controller.DropOnCell(FreeCell);

            // Act
            _controller.DropOnCell(StartCell);
            _controller.DropOnHand();

            // Assert
            AssertStandsAt(2, FreeCell);
            Assert.AreEqual(1, _boardChangedCount);
        }

        // A wrong cell ends the drag too.
        [Test]
        public void Drop_AfterDropOnWrongCell_NothingChanges()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);
            _controller.DropOnCell(Table);

            // Act
            _controller.DropOnCell(FreeCell);

            // Assert
            AssertStandsAt(2, StartCell);
        }

        // ---------- Outside the house ----------

        // The player has thrown the token away from the house.
        [TestCase(-1, 1)]
        [TestCase(1, 3)]
        [TestCase(1, -2)]
        public void DropOnCell_TokenOutsideHouse_GoesToHand(int x, int y)
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);

            // Act
            _controller.DropOnCell(new GridPosition(x, y));

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(2));
            Assert.IsNull(_testHand.View.SelectedCharacterId);
            Assert.AreEqual(1, _boardChangedCount);
        }

        // It is one move: one Undo puts the token back on its cell.
        [Test]
        public void DropOnCell_TokenOutsideHouseThenUndo_IsBackOnItsCell()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);
            _controller.DropOnCell(new GridPosition(-1, 1));

            // Act
            _moves.Undo();

            // Assert
            AssertStandsAt(2, StartCell);
        }

        [Test]
        public void DropOnCell_CardOutsideHouse_StaysInHand()
        {
            // Arrange
            _controller.TryStartFromHand(3);

            // Act
            _controller.DropOnCell(new GridPosition(1, -2));

            // Assert
            Assert.IsTrue(_moves.Placement.IsInHand(3));
            Assert.AreEqual(0, _boardChangedCount);
        }

        // A card did not get to the house: also the dark card does not take its character away.
        [Test]
        public void DropOnCell_DarkCardOutsideHouse_CharacterStaysOnMap()
        {
            // Arrange
            _controller.TryStartFromHand(2);

            // Act
            _controller.DropOnCell(new GridPosition(1, -2));

            // Assert
            AssertStandsAt(2, StartCell);
        }

        // ---------- Selection ----------

        // The card of the character in the finger glows, like after a tap.
        [Test]
        public void TryStartFromCell_CharacterOnCell_SelectsIt()
        {
            // Act
            _controller.TryStartFromCell(StartCell, out _);

            // Assert
            Assert.AreEqual(2, _testHand.View.SelectedCharacterId);
        }

        [Test]
        public void TryStartFromHand_AnyCard_SelectsIt()
        {
            // Act
            _controller.TryStartFromHand(3);

            // Assert
            Assert.AreEqual(3, _testHand.View.SelectedCharacterId);
        }

        [Test]
        public void TryStartFromCell_EmptyCell_SelectionStays()
        {
            // Arrange
            _testHand.View.Select(3);

            // Act
            _controller.TryStartFromCell(FreeCell, out _);

            // Assert
            Assert.AreEqual(3, _testHand.View.SelectedCharacterId);
        }

        [Test]
        public void DropOnCell_FreeCell_ClearsSelection()
        {
            // Arrange
            _controller.TryStartFromHand(3);

            // Act
            _controller.DropOnCell(FreeCell);

            // Assert
            Assert.IsNull(_testHand.View.SelectedCharacterId);
        }

        // ---------- Only one character in the finger ----------

        [Test]
        public void TryStartFromHand_TokenIsDragged_ReturnsFalseAndKeepsToken()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);

            // Act
            bool isStarted = _controller.TryStartFromHand(3);

            // Assert
            Assert.IsFalse(isStarted);
            Assert.IsTrue(_controller.IsDraggingFrom(DragSource.Map));
            Assert.AreEqual(2, _testHand.View.SelectedCharacterId);
        }

        [Test]
        public void TryStartFromCell_CardIsDragged_ReturnsFalseAndKeepsCard()
        {
            // Arrange
            _controller.TryStartFromHand(3);

            // Act
            bool isStarted = _controller.TryStartFromCell(StartCell, out _);

            // Assert
            Assert.IsFalse(isStarted);
            Assert.IsTrue(_controller.IsDraggingFrom(DragSource.Hand));

            _controller.DropOnCell(FreeCell);
            AssertStandsAt(3, FreeCell);
            AssertStandsAt(2, StartCell);
        }

        [Test]
        public void IsDraggingFrom_AnyTime_TrueOnlyForPlaceOfStart()
        {
            Assert.IsFalse(_controller.IsDraggingFrom(DragSource.Map));
            Assert.IsFalse(_controller.IsDraggingFrom(DragSource.Hand));

            _controller.TryStartFromCell(StartCell, out _);
            Assert.IsTrue(_controller.IsDraggingFrom(DragSource.Map));
            Assert.IsFalse(_controller.IsDraggingFrom(DragSource.Hand));

            _controller.DropOnCell(FreeCell);
            Assert.IsFalse(_controller.IsDragging);
        }

        // After the end of one drag the next one can start.
        [Test]
        public void TryStartFromHand_AfterEndOfTokenDrag_Starts()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);
            _controller.DropOnCell(Table);

            // Act & Assert
            Assert.IsTrue(_controller.TryStartFromHand(3));
        }

        // ---------- Mistakes ----------

        [Test]
        public void Constructor_NullMoves_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new DragController(null, _placementController));
            Assert.AreEqual("playerMoves", exception.ParamName);
        }

        [Test]
        public void Constructor_NullPlacementController_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new DragController(_moves, null));
            Assert.AreEqual("placementController", exception.ParamName);
        }

        // ---------- Helpers ----------

        private void AssertStandsAt(int characterId, GridPosition expected)
        {
            Assert.IsTrue(_moves.Placement.TryGetPosition(characterId, out GridPosition position), $"Character {characterId} is in the hand.");
            Assert.AreEqual(expected, position);
        }
    }
}
