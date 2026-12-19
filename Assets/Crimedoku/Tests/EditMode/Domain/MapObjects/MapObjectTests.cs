using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.MapObjects
{
    [TestFixture]
    public class MapObjectTests
    {
        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_IdNotPositive_ThrowsArgumentOutOfRangeException(int invalidId)
        {
            // Arrange
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 1)
            };

            MapObjectType type = new MapObjectType("sofa", true);

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new MapObject(invalidId, type, positions));
        }

        [Test]
        public void Constructor_PositionsIsNull_ThrowsArgumentNullException()
        {
            // Arrange
            MapObjectType type = new MapObjectType("sofa", true);

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new MapObject(1, type, null));
        }

        [Test]
        public void Constructor_PositionsIsEmpty_ThrowsArgumentException()
        {
            // Arrange
            MapObjectType type = new MapObjectType("sofa", true);
            HashSet<GridPosition> positions = new HashSet<GridPosition>();

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new MapObject(1, type, positions));
        }

        [Test]
        public void Constructor_TypeIsNull_ThrowsArgumentNullException()
        {
            // Arrange
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 1)
            };

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new MapObject(1, null, positions));
        }

        [Test]
        public void Constructor_ValidData_StoresIdTypeAndPositions()
        {
            // Arrange
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 1)
            };

            int id = 1;
            MapObjectType type = new MapObjectType("sofa", true);

            // Act
            MapObject mapObject = new MapObject(id, type, positions);

            // Assert
            Assert.AreEqual(id, mapObject.Id);
            Assert.AreSame(type, mapObject.Type);
            CollectionAssert.AreEquivalent(positions, mapObject.Positions);
        }

        [Test]
        public void Contains_PositionBelongsToObject_ReturnsTrue()
        {
            // Arrange
            GridPosition positionOne = new GridPosition(0, 1);
            GridPosition positionTwo = new GridPosition(0, 2);
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                positionOne,
                positionTwo
            };

            int id = 1;
            MapObjectType type = new MapObjectType("sofa", true);

            // Act
            MapObject mapObject = new MapObject(id, type, positions);

            // Assert
            Assert.IsTrue(mapObject.Contains(positionOne));
            Assert.IsTrue(mapObject.Contains(positionTwo));
        }

        [Test]
        public void Contains_PositionDoesNotBelongToObject_ReturnsFalse()
        {
            // Arrange
            GridPosition positionOne = new GridPosition(0, 1);
            GridPosition positionTwo = new GridPosition(0, 2);
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                positionOne,
                positionTwo
            };

            int id = 1;
            MapObjectType type = new MapObjectType("sofa", true);

            // Act
            MapObject mapObject = new MapObject(id, type, positions);

            // Assert
            Assert.IsFalse(mapObject.Contains(new GridPosition(0, 0)));
        }

        [Test]
        public void Constructor_DuplicatePositions_KeepsOnePosition()
        {
            // Arrange
            GridPosition positionOne = new GridPosition(1, 1);
            GridPosition positionTwo = new GridPosition(1, 1);
            List<GridPosition> positions = new List<GridPosition>
            {
                positionOne,
                positionTwo
            };

            int id = 1;
            MapObjectType type = new MapObjectType("sofa", true);

            // Act
            MapObject mapObject = new MapObject(id, type, positions);

            // Assert
            Assert.AreEqual(1, mapObject.Positions.Count);
        }

        [Test]
        public void Constructor_SourceCollectionChanged_ObjectDoesNotChange()
        {
            // Arrange
            GridPosition positionOne = new GridPosition(1, 0);
            GridPosition positionTwo = new GridPosition(1, 1);
            GridPosition positionThree = new GridPosition(5, 5);
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                positionOne,
                positionTwo
            };

            int id = 1;
            MapObjectType type = new MapObjectType("sofa", true);
            MapObject mapObject = new MapObject(id, type, positions);

            // Act
            positions.Add(positionThree);

            // Assert
            Assert.IsFalse(mapObject.Contains(positionThree));
        }

        [Test]
        public void Constructor_NoLook_LookIdIsNull()
        {
            // Act
            MapObject mapObject = new MapObject(1, new MapObjectType("bench", true), new[] { new GridPosition(0, 0) });

            // Assert
            Assert.IsNull(mapObject.LookId);
        }

        [Test]
        public void Constructor_Look_KeepsLookId()
        {
            // Act
            MapObject mapObject = new MapObject(
                1, new MapObjectType("bench", true), new[] { new GridPosition(0, 0) }, "garden_bench");

            // Assert
            Assert.AreEqual("garden_bench", mapObject.LookId);
        }

        // An empty look is a mistake in the file: it must not become "no look" silently.
        [TestCase("")]
        [TestCase("  ")]
        public void Constructor_EmptyLook_ThrowsArgumentException(string lookId)
        {
            // Arrange
            MapObjectType type = new MapObjectType("bench", true);

            // Act
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new MapObject(1, type, new[] { new GridPosition(0, 0) }, lookId));

            // Assert
            Assert.AreEqual("lookId", exception.ParamName);
        }
    }
}
