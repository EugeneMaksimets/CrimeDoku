using System;
using Crimedoku.Presentation.Grid;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Grid
{
    [TestFixture]
    public class GridCameraFitterTests
    {
        private const float PhoneAspect = 9f / 16f;
        private const float Margin = 0.25f;

        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.0001f;

        // The centers of the cells go from 0 to size - 1:
        // the middle of 3 cells is the cell 1, the middle of 12 cells is between 5 and 6.
        [TestCase(3, 3, 1f, 1f)]
        [TestCase(12, 12, 5.5f, 5.5f)]
        [TestCase(1, 1, 0f, 0f)]
        [TestCase(5, 2, 2f, 0.5f)] // Not a square: finds width and height mixed up.
        public void Calculate_AnyGrid_CenterIsMiddleOfMap(int width, int height, float expectedX, float expectedY)
        {
            // Act
            GridCameraLayout layout = GridCameraFitter.Calculate(width, height, PhoneAspect, Margin);

            // Assert
            Assert.AreEqual(expectedX, layout.Center.x, Tolerance);
            Assert.AreEqual(expectedY, layout.Center.y, Tolerance);
        }

        // The main promise of the class: the camera sees the map and the two margins, not more.
        // We go back from the result to the visible width, like the real Camera does.
        [Test]
        public void Calculate_AnyScreen_MapTakesFullWidth(
            [Values(3, 12)] int size,
            [Values(9f / 21f, 9f / 16f, 3f / 4f)] float aspect) // Long phone, usual phone, tablet.
        {
            // Act
            GridCameraLayout layout = GridCameraFitter.Calculate(size, size, aspect, Margin);

            // Assert
            float visibleHeight = layout.OrthographicSize * 2f;
            float visibleWidth = visibleHeight * aspect;

            Assert.AreEqual(size + Margin * 2f, visibleWidth, Tolerance);

            // Nothing is cut at the top and at the bottom.
            Assert.GreaterOrEqual(visibleHeight, size);
        }

        // A number calculated by hand, not with the formula from the code:
        // the screen is 2 times higher than wide, the map is 4 cells wide,
        // so the visible height is 8 and half of it is 4.
        [Test]
        public void Calculate_NoMargin_ReturnsHalfOfVisibleHeight()
        {
            // Act
            GridCameraLayout layout = GridCameraFitter.Calculate(4, 4, 0.5f, 0f);

            // Assert
            Assert.AreEqual(4f, layout.OrthographicSize, Tolerance);
        }

        [TestCase(0, 3, PhoneAspect, Margin, "gridWidth")]
        [TestCase(-1, 3, PhoneAspect, Margin, "gridWidth")]
        [TestCase(3, 0, PhoneAspect, Margin, "gridHeight")]
        [TestCase(3, 3, 0f, Margin, "aspect")]
        [TestCase(3, 3, -1f, Margin, "aspect")]
        [TestCase(3, 3, PhoneAspect, -0.1f, "horizontalMargin")]
        public void Calculate_WrongArgument_ThrowsWithItsName(
            int width,
            int height,
            float aspect,
            float margin,
            string expectedName)
        {
            // Act
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => GridCameraFitter.Calculate(width, height, aspect, margin));

            // Assert
            Assert.AreEqual(expectedName, exception.ParamName);
        }
    }
}
