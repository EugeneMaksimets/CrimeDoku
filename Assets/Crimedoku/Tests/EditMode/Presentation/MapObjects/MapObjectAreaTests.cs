using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.MapObjects;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.MapObjects
{
    /// <summary>
    /// Tests for MapObjectArea: the size and the center of an object on the map.
    /// A cell (x, y) has its center at the point (x, y).
    /// </summary>
    [TestFixture]
    public class MapObjectAreaTests
    {
        [Test]
        public void Of_OneCell_IsOneByOneOnThisCell()
        {
            // Act
            MapObjectArea area = MapObjectArea.Of(new[] { new GridPosition(3, 4) });

            // Assert
            Assert.AreEqual(1, area.Width);
            Assert.AreEqual(1, area.Height);
            Assert.AreEqual(3f, area.CenterX);
            Assert.AreEqual(4f, area.CenterY);
        }

        // The order of the cells does not matter: MapObject does not promise one.
        [Test]
        public void Of_HorizontalSofa_IsTwoByOneBetweenItsCells()
        {
            // Act
            MapObjectArea area = MapObjectArea.Of(new[] { new GridPosition(2, 2), new GridPosition(1, 2) });

            // Assert
            Assert.AreEqual(2, area.Width);
            Assert.AreEqual(1, area.Height);
            Assert.AreEqual(1.5f, area.CenterX);
            Assert.AreEqual(2f, area.CenterY);
        }

        // Not a square: finds width and height mixed up.
        [Test]
        public void Of_VerticalObject_IsOneByTwo()
        {
            // Act
            MapObjectArea area = MapObjectArea.Of(new[] { new GridPosition(0, 0), new GridPosition(0, 1) });

            // Assert
            Assert.AreEqual(1, area.Width);
            Assert.AreEqual(2, area.Height);
            Assert.AreEqual(0f, area.CenterX);
            Assert.AreEqual(0.5f, area.CenterY);
        }

        [Test]
        public void Of_TwoByTwo_CenterIsBetweenFourCells()
        {
            // Act
            MapObjectArea area = MapObjectArea.Of(new[]
            {
                new GridPosition(4, 6), new GridPosition(5, 6), new GridPosition(4, 7), new GridPosition(5, 7)
            });

            // Assert
            Assert.AreEqual(2, area.Width);
            Assert.AreEqual(2, area.Height);
            Assert.AreEqual(4.5f, area.CenterX);
            Assert.AreEqual(6.5f, area.CenterY);
        }

        [Test]
        public void Of_NullOrEmpty_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => MapObjectArea.Of(null));
            Assert.Throws<ArgumentException>(() => MapObjectArea.Of(Array.Empty<GridPosition>()));
        }
    }
}
