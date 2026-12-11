using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Placement
{
    [TestFixture]
    public class PlacementStateTests
    {
        // ---------- Constructor ----------
        [Test]
        public void Constructor_NewState_AllCharactersInHand()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);

            // Act & Assert
            Assert.IsTrue(placement.IsInHand(1));
            Assert.IsTrue(placement.IsInHand(2));
            Assert.IsTrue(placement.IsInHand(3));
        }

        [Test]
        public void Constructor_NewState_AllCellsAreFree()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition positionOne = new GridPosition(0, 0);
            GridPosition positionTwo = new GridPosition(0, 1);
            GridPosition positionThree = new GridPosition(0, 2);
            GridPosition positionFour = new GridPosition(0, 3);

            // Act & Assert
            Assert.IsFalse(placement.TryGetCharacterAt(positionOne, out _));
            Assert.IsFalse(placement.TryGetCharacterAt(positionTwo, out _));
            Assert.IsFalse(placement.TryGetCharacterAt(positionThree, out _));
            Assert.IsFalse(placement.TryGetCharacterAt(positionFour, out _));
        }

        [Test]
        public void Constructor_CharactersFromLevel_KnowsOnlyThem()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithCharacters(TestCharacters.CreateMany(5, 7))
                .Build();

            // Act
            PlacementState placement = new PlacementState(level);

            // Assert
            Assert.IsTrue(placement.HasCharacter(5));
            Assert.IsTrue(placement.HasCharacter(7));
            Assert.IsFalse(placement.HasCharacter(1));
        }

        [Test]
        public void Constructor_NullLevel_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new PlacementState(null));
        }

        [Test]
        public void Constructor_LevelWithoutCharacters_ThrowsArgumentException()
        {
            // Arrange
            LevelData level = new LevelBuilder(1, 1)
                .WithCharacters()
                .Build();

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new PlacementState(level));
        }

        [Test]
        public void Constructor_DuplicateIds_ThrowsArgumentException()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithCharacters(TestCharacters.CreateMany(1, 2, 1))
                .Build();

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new PlacementState(level));
        }

        // ---------- IsInHand ----------
        [Test]
        public void IsInHand_UnknownId_ThrowsArgumentException()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => placement.IsInHand(100));
        }

        // ---------- Place ----------
        [Test]
        public void Place_UnknownId_ThrowsArgumentException()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition position = new GridPosition(0, 0);

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => placement.Place(100, position));
        }

        [Test]
        public void Place_FreeCell_CharacterIsOnCell()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition position = new GridPosition(0, 0);

            // Act
            placement.Place(1, position);

            // Assert
            Assert.IsTrue(placement.TryGetCharacterAt(position, out int id));
            Assert.AreEqual(1, id);
            Assert.IsTrue(placement.TryGetPosition(1, out GridPosition characterPosition));
            Assert.AreEqual(position, characterPosition);
        }

        [Test]
        public void Place_CellOccupiedByOtherCharacter_ThrowsInvalidOperationException()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2);
            GridPosition position = new GridPosition(0, 0);
            placement.Place(1, position);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(
                () => placement.Place(2, position));

            // The failed move must not change anything.
            Assert.IsTrue(placement.TryGetCharacterAt(position, out int id));
            Assert.AreEqual(1, id);
            Assert.IsTrue(placement.IsInHand(2));
        }

        [Test]
        public void Place_FreeCell_CharacterLeavesHand()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2);
            GridPosition position = new GridPosition(0, 0);

            // Act
            placement.Place(1, position);

            // Assert
            Assert.IsFalse(placement.IsInHand(1));
            Assert.IsTrue(placement.IsInHand(2));
        }

        [Test]
        public void Place_CharacterAlreadyOnCell_MovesToNewCell()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2);
            GridPosition oldPosition = new GridPosition(0, 0);
            GridPosition newPosition = new GridPosition(1, 1);
            placement.Place(1, oldPosition);

            // Act
            placement.Place(1, newPosition);

            // Assert
            Assert.IsTrue(placement.TryGetPosition(1, out GridPosition characterPosition));
            Assert.AreEqual(newPosition, characterPosition);
            Assert.IsTrue(placement.TryGetCharacterAt(newPosition, out int id));
            Assert.AreEqual(1, id);
            Assert.IsFalse(placement.TryGetCharacterAt(oldPosition, out _));
        }

        [Test]
        public void Place_SameCellTwice_CharacterStaysOnCell()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2);
            GridPosition position = new GridPosition(0, 0);
            placement.Place(1, position);

            // Act
            placement.Place(1, position);

            // Assert
            Assert.IsTrue(placement.TryGetPosition(1, out GridPosition characterPosition));
            Assert.AreEqual(position, characterPosition);
            Assert.IsTrue(placement.TryGetCharacterAt(position, out int id));
            Assert.AreEqual(1, id);
        }

        // ---------- ReturnToHand ----------
        [Test]
        public void ReturnToHand_UnknownId_ThrowsArgumentException()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => placement.ReturnToHand(100));
        }

        [Test]
        public void ReturnToHand_PlacedCharacter_CellBecomesFree()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition position = new GridPosition(0, 0);
            placement.Place(1, position);

            // Act
            placement.ReturnToHand(1);

            // Assert
            Assert.IsFalse(placement.TryGetPosition(1, out _));
            Assert.IsFalse(placement.TryGetCharacterAt(position, out _));
            Assert.IsTrue(placement.IsInHand(1));
        }

        [Test]
        public void ReturnToHand_CharacterInHand_StaysInHand()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);

            // Act
            placement.ReturnToHand(1);

            // Assert
            Assert.IsTrue(placement.IsInHand(1));
        }

        [Test]
        public void ReturnToHand_Twice_DoesNotThrow()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition position = new GridPosition(0, 0);
            placement.Place(1, position);
            placement.ReturnToHand(1);

            // Act & Assert
            Assert.DoesNotThrow(() => placement.ReturnToHand(1));
            Assert.IsFalse(placement.TryGetPosition(1, out _));
            Assert.IsFalse(placement.TryGetCharacterAt(position, out _));
            Assert.IsTrue(placement.IsInHand(1));
        }

        [Test]
        public void ReturnToHand_OneCharacter_OtherCharactersStay()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition positionOne = new GridPosition(0, 0);
            GridPosition positionTwo = new GridPosition(0, 4);
            placement.Place(1, positionOne);
            placement.Place(2, positionTwo);

            // Act
            placement.ReturnToHand(1);

            // Assert
            Assert.IsTrue(placement.TryGetPosition(2, out GridPosition position));
            Assert.AreEqual(positionTwo, position);
            Assert.IsTrue(placement.TryGetCharacterAt(positionTwo, out int id));
            Assert.AreEqual(2, id);
            Assert.IsFalse(placement.IsInHand(2));
        }

        [Test]
        public void ReturnToHand_FreedCell_OtherCharacterCanBePlaced()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition position = new GridPosition(0, 0);
            placement.Place(1, position);
            placement.ReturnToHand(1);

            // Act
            placement.Place(2, position);

            // Assert
            Assert.IsTrue(placement.TryGetPosition(2, out GridPosition outPosition));
            Assert.AreEqual(position, outPosition);
            Assert.IsTrue(placement.TryGetCharacterAt(position, out int id));
            Assert.AreEqual(2, id);
            Assert.IsFalse(placement.IsInHand(2));
        }

        // ---------- ReturnAllToHand ----------

        [Test]
        public void ReturnAllToHand_PlacedCharacters_AllInHand()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            placement.Place(1, new GridPosition(0, 0));
            placement.Place(2, new GridPosition(1, 1));

            // Act
            placement.ReturnAllToHand();

            // Assert
            Assert.AreEqual(0, placement.PlacedCount);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, placement.GetCharactersInHand());
        }

        [Test]
        public void ReturnAllToHand_PlacedCharacters_CellsBecomeFree()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            placement.Place(1, new GridPosition(0, 0));
            placement.Place(2, new GridPosition(1, 1));

            // Act
            placement.ReturnAllToHand();

            // Assert
            // Both dictionaries must be cleared: the cell side is checked here.
            Assert.IsFalse(placement.TryGetCharacterAt(new GridPosition(0, 0), out _));
            Assert.IsFalse(placement.TryGetCharacterAt(new GridPosition(1, 1), out _));
        }

        [Test]
        public void ReturnAllToHand_NewState_DoesNotThrow()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);

            // Act & Assert
            Assert.DoesNotThrow(() => placement.ReturnAllToHand());
            Assert.AreEqual(0, placement.PlacedCount);
        }

        [Test]
        public void ReturnAllToHand_ThenPlace_FreedCellCanBeUsed()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            placement.Place(1, new GridPosition(0, 0));
            placement.ReturnAllToHand();

            // Act
            // Another character on the old cell of character 1: it must not throw "occupied".
            placement.Place(2, new GridPosition(0, 0));

            // Assert
            Assert.IsTrue(placement.TryGetCharacterAt(new GridPosition(0, 0), out int id));
            Assert.AreEqual(2, id);
            Assert.IsTrue(placement.IsInHand(1));
        }

        // ---------- PlacedCount ----------
        [Test]
        public void PlacedCount_NewState_ReturnsZero()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);

            // Act & Assert
            Assert.AreEqual(0, placement.PlacedCount);
        }

        [Test]
        public void PlacedCount_TwoCharactersPlaced_ReturnsTwo()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition positionOne = new GridPosition(0, 0);
            GridPosition positionTwo = new GridPosition(0, 4);

            // Act
            placement.Place(1, positionOne);
            placement.Place(2, positionTwo);

            // Assert
            Assert.AreEqual(2, placement.PlacedCount);
        }

        [Test]
        public void PlacedCount_CharacterReturnedToHand_Decreases()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition positionOne = new GridPosition(0, 0);
            GridPosition positionTwo = new GridPosition(0, 4);
            placement.Place(1, positionOne);
            placement.Place(2, positionTwo);

            // Act
            placement.ReturnToHand(2);

            // Assert
            Assert.AreEqual(1, placement.PlacedCount);
        }

        [Test]
        public void PlacedCount_CharacterMoved_DoesNotChange()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition positionOne = new GridPosition(0, 0);
            GridPosition positionTwo = new GridPosition(0, 4);
            GridPosition positionThree = new GridPosition(1, 1);
            placement.Place(1, positionOne);
            placement.Place(2, positionTwo);

            // Act
            placement.Place(1, positionThree);

            // Assert
            Assert.AreEqual(2, placement.PlacedCount);
        }

        // ---------- GetCharactersInHand ----------
        [Test]
        public void GetCharactersInHand_NewState_ReturnsAllIds()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);

            // Act & Assert
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, placement.GetCharactersInHand());
        }

        [Test]
        public void GetCharactersInHand_OneCharacterPlaced_ReturnsOtherIds()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition position = new GridPosition(0, 1);

            // Act
            placement.Place(1, position);

            // Assert
            CollectionAssert.AreEquivalent(new[] { 2, 3 }, placement.GetCharactersInHand());
        }

        [Test]
        public void GetCharactersInHand_CharacterReturnedToHand_ReturnsAllIds()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            GridPosition position = new GridPosition(0, 1);
            placement.Place(1, position);

            // Act
            placement.ReturnToHand(1);

            // Assert
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, placement.GetCharactersInHand());
        }

        [Test]
        public void GetCharactersInHand_IdsNotInOrder_ReturnsSortedIds()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(3, 1, 2);

            // Act & Assert
            // AreEqual (not AreEquivalent) also checks the order.
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, placement.GetCharactersInHand());
        }

        // ---------- As ICharacterPositions ----------

        // Clues will see the player's placement only through ICharacterPositions.
        // "In the hand" must give false, the same as "not in the solution" for Solution.

        [Test]
        public void TryGetPosition_ViaInterface_PlacedCharacter_ReturnsTrueAndPosition()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            placement.Place(2, new GridPosition(1, 2));
            ICharacterPositions positions = placement;

            // Act
            bool found = positions.TryGetPosition(2, out GridPosition position);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(new GridPosition(1, 2), position);
        }

        [Test]
        public void TryGetPosition_ViaInterface_CharacterInHand_ReturnsFalse()
        {
            // Arrange
            ICharacterPositions positions = TestCharacters.CreateState(1, 2, 3);

            // Act
            bool found = positions.TryGetPosition(1, out _);

            // Assert
            Assert.IsFalse(found);
        }

        // ---------- HasCharacter ----------

        [Test]
        public void HasCharacter_KnownId_ReturnsTrue()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);

            // Act & Assert
            Assert.IsTrue(placement.HasCharacter(1));
        }

        [Test]
        public void HasCharacter_UnknownId_ReturnsFalse()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);

            // Act & Assert
            Assert.IsFalse(placement.HasCharacter(100));
        }
    }
}
