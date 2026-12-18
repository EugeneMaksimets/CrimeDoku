using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Grid;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Grid
{
    [TestFixture]
    public class GridWallLayoutTests
    {
        private const float Thickness = 0.1f;

        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.0001f;

        // The cell (2, 3) has its center at the point (2, 3), and each side is 0.5 from it.
        // The length is 1 + thickness = 1.1, see GridWallLayout.
        [TestCase(Direction.North, 2f, 3.5f, 1.1f, 0.1f)]
        [TestCase(Direction.South, 2f, 2.5f, 1.1f, 0.1f)]
        [TestCase(Direction.East, 2.5f, 3f, 0.1f, 1.1f)]
        [TestCase(Direction.West, 1.5f, 3f, 0.1f, 1.1f)]
        public void Calculate_EachSide_ReturnsCenterAndSize(
            Direction side,
            float expectedX,
            float expectedY,
            float expectedWidth,
            float expectedHeight)
        {
            // Arrange
            GridWall wall = new GridWall(new GridPosition(2, 3), side);

            // Act
            GridWallLayoutResult layout = GridWallLayout.Calculate(wall, Thickness);

            // Assert
            Assert.AreEqual(expectedX, layout.CenterX, Tolerance);
            Assert.AreEqual(expectedY, layout.CenterY, Tolerance);
            Assert.AreEqual(expectedWidth, layout.Width, Tolerance);
            Assert.AreEqual(expectedHeight, layout.Height, Tolerance);
        }

        // The same idea as the test above, but without exact numbers:
        // an East or West wall stands up, a North or South wall lies down.
        [TestCase(Direction.East)]
        [TestCase(Direction.West)]
        public void Calculate_EastOrWest_IsHigherThanWide(Direction side)
        {
            // Act
            GridWallLayoutResult layout = GridWallLayout.Calculate(new GridWall(new GridPosition(0, 0), side), Thickness);

            // Assert
            Assert.Less(layout.Width, layout.Height);
        }

        [TestCase(Direction.North)]
        [TestCase(Direction.South)]
        public void Calculate_NorthOrSouth_IsWiderThanHigh(Direction side)
        {
            // Act
            GridWallLayoutResult layout = GridWallLayout.Calculate(new GridWall(new GridPosition(0, 0), side), Thickness);

            // Assert
            Assert.Greater(layout.Width, layout.Height);
        }

        // The reason for the length 1 + thickness: at the corner of the cell (0, 0)
        // the North wall must reach the outer edge of the East wall, or there is a hole.
        [Test]
        public void Calculate_TwoWallsInCorner_HaveNoHole()
        {
            // Arrange
            GridPosition cell = new GridPosition(0, 0);

            // Act
            GridWallLayoutResult north = GridWallLayout.Calculate(new GridWall(cell, Direction.North), Thickness);
            GridWallLayoutResult east = GridWallLayout.Calculate(new GridWall(cell, Direction.East), Thickness);

            // Assert
            float northRightEnd = north.CenterX + north.Width / 2f;
            float eastOuterEdge = east.CenterX + east.Width / 2f;
            float eastTopEnd = east.CenterY + east.Height / 2f;
            float northOuterEdge = north.CenterY + north.Height / 2f;

            Assert.AreEqual(eastOuterEdge, northRightEnd, Tolerance);
            Assert.AreEqual(northOuterEdge, eastTopEnd, Tolerance);
        }

        [TestCase(0f)]
        [TestCase(-0.1f)]
        public void Calculate_WrongThickness_Throws(float thickness)
        {
            // Arrange
            GridWall wall = new GridWall(new GridPosition(0, 0), Direction.North);

            // Act
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => GridWallLayout.Calculate(wall, thickness));

            // Assert
            Assert.AreEqual("thickness", exception.ParamName);
        }

        // An enum can hold any number, for example after a bad cast.
        [Test]
        public void Calculate_UnknownSide_Throws()
        {
            // Arrange
            GridWall wall = new GridWall(new GridPosition(0, 0), (Direction)99);

            // Act and Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => GridWallLayout.Calculate(wall, Thickness));
        }
    }
}
