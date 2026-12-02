using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Grid
{
    [TestFixture]
    public class GridPositionTests
    {
        [Test]
        public void Equals_SameCoordinates_ReturnsTrue()
        {
            // Arrange
            GridPosition a = new GridPosition(1, 2);
            GridPosition b = new GridPosition(1, 2);

            // Act & Assert
            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(a.Equals((object)b));
            Assert.IsTrue(a == b);
            Assert.IsFalse(a != b);
        }

        [Test]
        public void Equals_DifferentCoordinates_ReturnsFalse()
        {
            // Arrange
            GridPosition a = new GridPosition(1, 2);
            GridPosition swapped = new GridPosition(2, 1);

            // Act & Assert
            Assert.IsFalse(a.Equals(swapped));
            Assert.IsFalse(a == swapped);
            Assert.IsTrue(a != swapped);
        }

        [Test]
        public void Equals_OtherType_ReturnsFalse()
        {
            // Arrange
            GridPosition position = new GridPosition(1, 2);

            // Act & Assert
            Assert.IsFalse(position.Equals("(1, 2)"));
            Assert.IsFalse(position.Equals(null));
        }

        [Test]
        public void GetHashCode_SameCoordinates_ReturnsSameHash()
        {
            // Arrange
            GridPosition a = new GridPosition(3, 4);
            GridPosition b = new GridPosition(3, 4);

            // Act & Assert
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        }

        [Test]
        public void HashSet_EqualPositions_StoredOnce()
        {
            // Arrange
            HashSet<GridPosition> set = new HashSet<GridPosition>();

            // Act
            set.Add(new GridPosition(0, 0));
            set.Add(new GridPosition(0, 0));

            // Assert
            Assert.AreEqual(1, set.Count);
            Assert.IsTrue(set.Contains(new GridPosition(0, 0)));
        }

        [Test]
        public void ToString_ReturnsCoordinates()
        {
            // Arrange
            GridPosition position = new GridPosition(3, -1);

            // Act & Assert
            Assert.AreEqual("(3, -1)", position.ToString());
        }
    }
}
