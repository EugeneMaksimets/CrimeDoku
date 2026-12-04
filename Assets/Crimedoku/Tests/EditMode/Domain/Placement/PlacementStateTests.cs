using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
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
        public void Constructor_NullCharacters_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new PlacementState(null));
        }

        [Test]
        public void Constructor_CharactersContainNull_ThrowsArgumentException()
        {
            // Arrange
            CharacterData[] characters = new CharacterData[3];
            characters[0] = TestCharacters.Create(1);
            characters[1] = null;
            characters[2] = TestCharacters.Create(3);

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new PlacementState(characters));
        }

        [Test]
        public void Constructor_EmptyCharacters_ThrowsArgumentException()
        {
            // Arrange
            CharacterData[] characters = new CharacterData[0];

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new PlacementState(characters));
        }

        [Test]
        public void Constructor_DuplicateIds_ThrowsArgumentException()
        {
            // Arrange
            CharacterData[] characters = TestCharacters.CreateMany(1, 2, 1);

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new PlacementState(characters));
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
    }
}
