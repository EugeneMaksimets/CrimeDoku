using System;
using Crimedoku.Presentation.Input;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Input
{
    [TestFixture]
    public class DragTokenLayoutTests
    {
        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.001f;

        // The camera sees 10 units in 2000 pixels, so one cell is 200 pixels.
        [TestCase(5f, 2000f, 200f)]
        [TestCase(10f, 2000f, 100f)]
        [TestCase(5f, 1000f, 100f)]
        public void CalculateCellPixels_AnyCamera_ReturnsPixelsOfOneUnit(float orthographicSize, float screenHeight, float expected)
        {
            Assert.AreEqual(expected, DragTokenLayout.CalculateCellPixels(orthographicSize, screenHeight), Tolerance);
        }

        [Test]
        public void CalculateSize_BigCell_TokenIsBiggerThanCell()
        {
            Assert.AreEqual(300f * DragTokenLayout.SizeInCells, DragTokenLayout.CalculateSize(300f, 1f), Tolerance);
        }

        // The same phone picture with twice as many pixels: the size in the Canvas is the same.
        [Test]
        public void CalculateSize_ScaledCanvas_CountsInCanvasUnits()
        {
            Assert.AreEqual(
                DragTokenLayout.CalculateSize(300f, 1f),
                DragTokenLayout.CalculateSize(600f, 2f),
                Tolerance);
        }

        // A big map: the finger must not cover the whole portrait.
        [TestCase(20f, 1f)]
        [TestCase(90f, 1f)]
        [TestCase(180f, 2f)]
        public void CalculateSize_SmallCell_ReturnsMinSize(float cellPixels, float canvasScale)
        {
            Assert.AreEqual(DragTokenLayout.MinSize, DragTokenLayout.CalculateSize(cellPixels, canvasScale), Tolerance);
        }

        [TestCase(0f, 100f, "orthographicSize")]
        [TestCase(-1f, 100f, "orthographicSize")]
        [TestCase(5f, 0f, "screenHeight")]
        public void CalculateCellPixels_NotPositive_Throws(float orthographicSize, float screenHeight, string expectedParam)
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => DragTokenLayout.CalculateCellPixels(orthographicSize, screenHeight));

            Assert.AreEqual(expectedParam, exception.ParamName);
        }

        [TestCase(0f, 1f, "cellPixels")]
        [TestCase(100f, 0f, "canvasScale")]
        [TestCase(100f, -1f, "canvasScale")]
        public void CalculateSize_NotPositive_Throws(float cellPixels, float canvasScale, string expectedParam)
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => DragTokenLayout.CalculateSize(cellPixels, canvasScale));

            Assert.AreEqual(expectedParam, exception.ParamName);
        }
    }
}
