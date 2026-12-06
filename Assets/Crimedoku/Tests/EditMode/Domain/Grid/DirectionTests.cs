using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Grid
{
    [TestFixture]
    public class DirectionTests
    {
        [TestCase(Direction.North, 2, 3)]
        [TestCase(Direction.South, 2, 1)]
        [TestCase(Direction.East, 3, 2)]
        [TestCase(Direction.West, 1, 2)]
        public void Neighbour_EachDirection_ReturnsNextCell(Direction direction, int expectedX, int expectedY)
        {
            // Arrange
            GridPosition startPosition = new GridPosition(2, 2);
            GridPosition expectedPosition = new GridPosition(expectedX, expectedY);
            
            // Act
            GridPosition result = startPosition.Neighbour(direction);

            // Assert
            Assert.AreEqual(expectedPosition, result);
        }

        // The grid checks the bounds, not the position.
        [Test]
        public void Neighbour_OutsideGrid_ReturnsPositionWithoutCheck()
        {
            // Arrange
            GridPosition startPosition = new GridPosition(0, 0);
            GridPosition expectedPosition = new GridPosition(-1, 0);

            // Act
            GridPosition result = startPosition.Neighbour(Direction.West);

            // Assert
            Assert.AreEqual(expectedPosition, result);
        }

        [Test]
        public void Neighbour_UnknownDirection_Throws()
        {
            // Arrange
            GridPosition startPosition = new GridPosition(2, 2);

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(
                () => startPosition.Neighbour((Direction)42));
        }

        [Test]
        public void All_ContainsEachDirectionOnce()
        {
            // Arrange
            // The order here is different on purpose: AreEquivalent ignores the order.
            List<Direction> expected = new List<Direction>
            {
                Direction.East,
                Direction.North,
                Direction.South,
                Direction.West
            };
            
            // Act & Assert
            CollectionAssert.AllItemsAreUnique(Directions.All);
            CollectionAssert.AreEquivalent(expected, Directions.All);
        }

    }
}
