using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Placement
{
    [TestFixture]
    public class PlacementServiceTests
    {
        // ---------- Constructor ----------
        [Test]
        public void Constructor_NullGrid_ThrowsArgumentNullException()
        {
            // Arrange
            PlacementState placement = TestCharacters.CreateState(1, 2);

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new PlacementService(null, placement));
        }

        [Test]
        public void Constructor_NullState_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = new LevelBuilder(1, 1).Build();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new PlacementService(level, null));
        }

        // ---------- Place ----------
        [Test]
        public void Place_UnknownId_ThrowsArgumentException()
        {
            // Arrange
            PlacementService service = CreateService(out _);

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => service.Place(100, new GridPosition(5, 5)));
        }

        [Test]
        public void Place_FreeCell_ReturnsPlaced()
        {
            // Arrange
            PlacementService service = CreateService(out PlacementState state);
            GridPosition position = new GridPosition(0, 0);

            // Act
            PlaceResult result = service.Place(1, position);

            // Assert
            Assert.AreEqual(PlaceResult.Placed, result);
            Assert.IsTrue(state.TryGetPosition(1, out GridPosition characterPosition));
            Assert.AreEqual(position, characterPosition);
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(3, 0)]
        [TestCase(0, 3)]
        public void Place_OutsideGrid_ReturnsOutsideGrid(int x, int y)
        {
            // Arrange
            PlacementService service = CreateService(out PlacementState state);

            // Act & Assert
            Assert.AreEqual(PlaceResult.OutsideGrid, service.Place(1, new GridPosition(x, y)));
            Assert.IsTrue(state.IsInHand(1));
        }

        [Test]
        public void Place_BlockedCell_ReturnsBlockedCell()
        {
            // Arrange
            PlacementService service = CreateServiceWithBlockedCell(out PlacementState state);
            GridPosition position = new GridPosition(1, 1);

            // Act
            PlaceResult result = service.Place(1, position);

            // Assert
            Assert.AreEqual(PlaceResult.BlockedCell, result);
            Assert.IsTrue(state.IsInHand(1));
            Assert.IsFalse(state.TryGetCharacterAt(position, out _));
        }

        [Test]
        public void Place_PlacedCharacterOutsideGrid_StaysOnOldCell()
        {
            // Arrange
            PlacementService service = CreateService(out PlacementState state);
            GridPosition invalidPosition = new GridPosition(5, 5);
            GridPosition currentPosition = new GridPosition(0, 0);
            service.Place(1, currentPosition);

            // Act
            PlaceResult result = service.Place(1, invalidPosition);

            // Assert
            Assert.AreEqual(PlaceResult.OutsideGrid, result);
            Assert.IsTrue(state.TryGetPosition(1, out GridPosition characterPosition));
            Assert.AreEqual(currentPosition, characterPosition);
        }

        [Test]
        public void Place_PlacedCharacterOnBlockedCell_StaysOnOldCell()
        {
            // Arrange
            PlacementService service = CreateServiceWithBlockedCell(out PlacementState state);
            GridPosition blockedPosition = new GridPosition(1, 1);
            GridPosition currentPosition = new GridPosition(0, 0);
            service.Place(1, currentPosition);

            // Act
            PlaceResult result = service.Place(1, blockedPosition);

            // Assert
            Assert.AreEqual(PlaceResult.BlockedCell, result);
            Assert.IsTrue(state.TryGetPosition(1, out GridPosition characterPosition));
            Assert.AreEqual(currentPosition, characterPosition);
        }

        [Test]
        public void Place_CellOccupiedByOther_OtherGoesToHand()
        {
            // Arrange
            PlacementService service = CreateService(out PlacementState state);
            GridPosition position = new GridPosition(0, 0);
            service.Place(2, position);

            // Act
            PlaceResult result = service.Place(1, position);

            // Assert
            Assert.AreEqual(PlaceResult.Placed, result);
            Assert.IsTrue(state.TryGetCharacterAt(position, out int id));
            Assert.AreEqual(1, id);
            Assert.IsTrue(state.IsInHand(2));
        }

        [Test]
        public void Place_PlacedCharacterOnOccupiedCell_OldCellBecomesFree()
        {
            // Arrange
            PlacementService service = CreateService(out PlacementState state);
            GridPosition firstPosition = new GridPosition(0, 0);
            GridPosition secondPosition = new GridPosition(2, 2);
            service.Place(1, firstPosition);
            service.Place(2, secondPosition);

            // Act
            PlaceResult result = service.Place(1, secondPosition);

            // Assert
            Assert.AreEqual(PlaceResult.Placed, result);
            Assert.IsTrue(state.TryGetCharacterAt(secondPosition, out int id));
            Assert.AreEqual(1, id);
            Assert.IsFalse(state.TryGetCharacterAt(firstPosition, out _));
            Assert.IsTrue(state.IsInHand(2));
        }

        [Test]
        public void Place_CellWithSofa_PlacesCharacter()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithCharacters(TestCharacters.CreateMany(1, 2))
                .WithObject(1, TestObjectTypes.Sofa, (1, 1))
                .WithBackgroundRoom(100)
                .Build();

            PlacementState state = new PlacementState(level);
            PlacementService service = new PlacementService(level, state);
            GridPosition position = new GridPosition(1, 1);

            // Act
            PlaceResult result = service.Place(1, position);

            // Assert
            Assert.AreEqual(PlaceResult.Placed, result);
            Assert.IsTrue(state.TryGetCharacterAt(position, out int id));
            Assert.AreEqual(1, id);
            Assert.IsFalse(state.IsInHand(1));
        }

        // ---------- ReturnToHand ----------
        [Test]
        public void ReturnToHand_PlacedCharacter_CellBecomesFree()
        {
            // Arrange
            PlacementService service = CreateService(out PlacementState state);
            GridPosition position = new GridPosition(0, 0);
            service.Place(1, position);

            // Act
            service.ReturnToHand(1);

            // Assert
            Assert.IsTrue(state.IsInHand(1));
            Assert.IsFalse(state.TryGetCharacterAt(position, out _));
        }

        [Test]
        public void ReturnToHand_UnknownId_ThrowsArgumentException()
        {
            // Arrange
            PlacementService service = CreateService(out _);

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => service.ReturnToHand(100));
        }

        // ---------- Helpers ----------
        // The state is built from the same level that the service gets,
        // like in the real game. Characters are given here (ids 1 and 2),
        // so the tests do not depend on the default characters of LevelBuilder.
        private PlacementService CreateService(out PlacementState state)
        {
            LevelData level = new LevelBuilder(3, 3)
                .WithCharacters(TestCharacters.CreateMany(1, 2))
                .WithBackgroundRoom(1)
                .Build();

            state = new PlacementState(level);
            return new PlacementService(level, state);
        }

        private PlacementService CreateServiceWithBlockedCell(out PlacementState state)
        {
            LevelData level = new LevelBuilder(3, 3)
                .WithCharacters(TestCharacters.CreateMany(1, 2))
                .WithBackgroundRoom(1)
                .WithBlockedCell(1, (1, 1))
                .Build();

            state = new PlacementState(level);
            return new PlacementService(level, state);
        }
    }
}
