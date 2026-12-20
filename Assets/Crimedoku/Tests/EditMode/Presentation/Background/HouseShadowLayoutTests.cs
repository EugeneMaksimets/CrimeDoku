using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Background;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Background
{
    [TestFixture]
    public class HouseShadowLayoutTests
    {
        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.0001f;

        // A 3 x 2 map goes from (-0.5, -0.5) to (2.5, 1.5): the cell (0, 0) has its center at (0, 0).
        [Test]
        public void Calculate_NoOffsetNoSpread_IsTheHouse()
        {
            // Act
            Rect shadow = HouseShadowLayout.Calculate(CreateGrid(3, 2), Vector2.zero, 0f);

            // Assert
            AssertRect(Rect.MinMaxRect(-0.5f, -0.5f, 2.5f, 1.5f), shadow);
        }

        // Bigger on every side by the spread, then moved by the offset.
        [Test]
        public void Calculate_OffsetAndSpread_BiggerAndMoved()
        {
            // Act
            Rect shadow = HouseShadowLayout.Calculate(CreateGrid(3, 2), new Vector2(0.1f, -0.2f), 0.3f);

            // Assert
            AssertRect(Rect.MinMaxRect(-0.7f, -1f, 2.9f, 1.6f), shadow);
        }

        [Test]
        public void Calculate_NullGrid_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => HouseShadowLayout.Calculate(null, Vector2.zero, 0f));
        }

        [Test]
        public void Calculate_NegativeSpread_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => HouseShadowLayout.Calculate(CreateGrid(2, 2), Vector2.zero, -0.1f));
        }

        private static GridData CreateGrid(int width, int height)
        {
            GridCell[,] cells = new GridCell[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                    cells[x, y] = new GridCell(1);
            }

            return new GridData(cells);
        }

        private static void AssertRect(Rect expected, Rect actual)
        {
            Assert.AreEqual(expected.xMin, actual.xMin, Tolerance);
            Assert.AreEqual(expected.yMin, actual.yMin, Tolerance);
            Assert.AreEqual(expected.xMax, actual.xMax, Tolerance);
            Assert.AreEqual(expected.yMax, actual.yMax, Tolerance);
        }
    }
}
