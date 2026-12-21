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
    /// Tests for DragController: who is dragged and when the drag is over. What a move does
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

        // The end of the first drag was lost: its character must not come into the second one.
        [Test]
        public void DropOnCell_NewDragFromEmptyCell_OldCharacterIsForgotten()
        {
            // Arrange
            _controller.TryStartFromCell(StartCell, out _);
            _controller.TryStartFromCell(FreeCell, out _);

            // Act
            _controller.DropOnCell(new GridPosition(1, 1));

            // Assert
            AssertStandsAt(2, StartCell);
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
