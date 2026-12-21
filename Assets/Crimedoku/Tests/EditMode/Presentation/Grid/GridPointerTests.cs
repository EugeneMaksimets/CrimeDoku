using Crimedoku.Domain.Grid;
using Crimedoku.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Grid
{
    /// <summary>
    /// Tests for GridPointer: which cell is under a point of the world.
    /// The center of the cell (2, 3) is the point (2, 3), so the cell goes from 1.5 to 2.5
    /// and from 2.5 to 3.5.
    /// </summary>
    [TestFixture]
    public class GridPointerTests
    {
        [TestCase(0f, 0f, 0, 0)]
        [TestCase(2f, 3f, 2, 3)] // Not the same numbers: finds x and y mixed up.
        [TestCase(11f, 11f, 11, 11)]
        public void ToGridPosition_CenterOfCell_ReturnsThisCell(float worldX, float worldY, int expectedX, int expectedY)
        {
            AssertCell(worldX, worldY, expectedX, expectedY);
        }

        // Each side is checked alone, so a mistake in one of them is not hidden by the other.
        [TestCase(1.49f, 3f, 1, 3)]
        [TestCase(1.51f, 3f, 2, 3)]
        [TestCase(2.49f, 3f, 2, 3)]
        [TestCase(2.51f, 3f, 3, 3)]
        [TestCase(2f, 2.49f, 2, 2)]
        [TestCase(2f, 2.51f, 2, 3)]
        [TestCase(2f, 3.49f, 2, 3)]
        [TestCase(2f, 3.51f, 2, 4)]
        public void ToGridPosition_NearEdgeOfCell_ReturnsCellOnThisSide(float worldX, float worldY, int expectedX, int expectedY)
        {
            AssertCell(worldX, worldY, expectedX, expectedY);
        }

        // A point exactly on the line always goes to the next cell. Mathf.RoundToInt would
        // give 0, 2, 2 here: it rounds a half to the even number.
        [TestCase(0.5f, 1)]
        [TestCase(1.5f, 2)]
        [TestCase(2.5f, 3)]
        public void ToGridPosition_ExactlyOnLine_ReturnsNextCell(float world, int expected)
        {
            AssertCell(world, world, expected, expected);
        }

        // A tap a little to the left of the house or under it must not get into the first cell.
        // (int)-0.7f is 0, not -1, so a simple cast would do exactly this.
        [TestCase(-0.49f, 0)]
        [TestCase(-0.51f, -1)]
        [TestCase(-0.7f, -1)]
        [TestCase(-1f, -1)]
        [TestCase(-3.2f, -3)]
        public void ToGridPosition_NegativePoint_ReturnsCellOutsideHouse(float world, int expected)
        {
            AssertCell(world, 0f, expected, 0);
            AssertCell(0f, world, 0, expected);
        }

        private static void AssertCell(float worldX, float worldY, int expectedX, int expectedY)
        {
            GridPosition position = GridPointer.ToGridPosition(new Vector2(worldX, worldY));
            Assert.AreEqual(new GridPosition(expectedX, expectedY), position);
        }
    }
}
