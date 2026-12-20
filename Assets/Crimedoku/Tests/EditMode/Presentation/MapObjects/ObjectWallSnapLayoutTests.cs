using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.MapObjects;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.MapObjects
{
    [TestFixture]
    public class ObjectWallSnapLayoutTests
    {
        private const float Thickness = 0.1f;

        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.0001f;

        // The drawn part of an armchair: 0.6 x 0.6 around the center of its cell.
        private static readonly Rect Armchair = new Rect(-0.3f, -0.3f, 0.6f, 0.6f);

        // The inner edge of a wall is 0.5 - 0.1 / 2 = 0.45 from the center of the cell.
        // The armchair edge is 0.3 from the center, so it moves by 0.15.
        private const float Move = 0.15f;

        // A 3 x 3 map with one room: walls only on the edges of the map.
        //
        //   y=2 | 1 1 1 |
        //   y=1 | 1 1 1 |
        //   y=0 | 1 1 1 |
        //         x=0 1 2
        [TestCase(1, 1, 0f, 0f)]         // the middle of the room: no wall
        [TestCase(1, 2, 0f, Move)]       // North
        [TestCase(1, 0, 0f, -Move)]      // South
        [TestCase(2, 1, Move, 0f)]       // East
        [TestCase(0, 1, -Move, 0f)]      // West
        [TestCase(0, 0, -Move, -Move)]   // South-West corner
        [TestCase(2, 2, Move, Move)]     // North-East corner
        public void Calculate_OneRoom_MovesToWalls(int x, int y, float expectedX, float expectedY)
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1, 1 },
                { 1, 1, 1 },
                { 1, 1, 1 }
            });

            // Act
            Vector2 offset = ObjectWallSnapLayout.Calculate(grid, new GridPosition(x, y), Armchair, Thickness, 0f);

            // Assert
            Assert.AreEqual(expectedX, offset.x, Tolerance);
            Assert.AreEqual(expectedY, offset.y, Tolerance);
        }

        // A corridor one cell wide (room 2): walls in the West and in the East.
        // The object stays in the middle across the corridor.
        [Test]
        public void Calculate_WallsOnOppositeSides_StaysInMiddleOnThatAxis()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 2, 1 },
                { 1, 2, 1 },
                { 1, 2, 1 }
            });

            // Act: the middle cell of the corridor, no wall in the North or the South.
            Vector2 offset = ObjectWallSnapLayout.Calculate(grid, new GridPosition(1, 1), Armchair, Thickness, 0f);

            // Assert
            Assert.AreEqual(0f, offset.x, Tolerance);
            Assert.AreEqual(0f, offset.y, Tolerance);
        }

        // A wall between two rooms is a wall too, not only the edge of the map.
        [Test]
        public void Calculate_WallToOtherRoom_MovesToIt()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1, 2 },
                { 1, 1, 2 },
                { 1, 1, 2 }
            });

            // Act: (1, 1) has room 2 in the East.
            Vector2 offset = ObjectWallSnapLayout.Calculate(grid, new GridPosition(1, 1), Armchair, Thickness, 0f);

            // Assert
            Assert.AreEqual(Move, offset.x, Tolerance);
            Assert.AreEqual(0f, offset.y, Tolerance);
        }

        [Test]
        public void Calculate_Gap_LeavesSpaceToWall()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } , { 1 } });

            // Act: the North cell, a gap of 0.02.
            Vector2 offset = ObjectWallSnapLayout.Calculate(grid, new GridPosition(0, 1), Armchair, Thickness, 0.02f);

            // Assert
            Assert.AreEqual(Move - 0.02f, offset.y, Tolerance);
        }

        // The drawn part does not have to be in the center of the picture:
        // a wardrobe picture has its roof high and its front low.
        [Test]
        public void Calculate_ContentNotInCenter_UsesItsEdge()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 }, { 1 } });
            Rect content = Rect.MinMaxRect(-0.3f, -0.4f, 0.3f, 0.2f);

            // Act: the North cell, the edge of the content is 0.2 from the center.
            Vector2 offset = ObjectWallSnapLayout.Calculate(grid, new GridPosition(0, 1), content, Thickness, 0f);

            // Assert
            Assert.AreEqual(0.45f - 0.2f, offset.y, Tolerance);
        }

        // An object that already goes under the wall is not moved away from the wall.
        [Test]
        public void Calculate_ObjectAlreadyUnderWall_NotMoved()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 }, { 1 } });
            Rect fullCell = new Rect(-0.5f, -0.5f, 1f, 1f);

            // Act
            Vector2 offset = ObjectWallSnapLayout.Calculate(grid, new GridPosition(0, 1), fullCell, Thickness, 0f);

            // Assert
            Assert.AreEqual(0f, offset.y, Tolerance);
        }

        [TestCase(0f)]
        [TestCase(-0.1f)]
        [TestCase(1f)]
        public void Calculate_WrongThickness_Throws(float thickness)
        {
            GridData grid = CreateGrid(new[,] { { 1 } });

            Assert.Throws<ArgumentOutOfRangeException>(
                () => ObjectWallSnapLayout.Calculate(grid, new GridPosition(0, 0), Armchair, thickness, 0f));
        }

        [Test]
        public void Calculate_NegativeGap_Throws()
        {
            GridData grid = CreateGrid(new[,] { { 1 } });

            Assert.Throws<ArgumentOutOfRangeException>(
                () => ObjectWallSnapLayout.Calculate(grid, new GridPosition(0, 0), Armchair, Thickness, -0.01f));
        }

        [Test]
        public void Calculate_NullGrid_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => ObjectWallSnapLayout.Calculate(null, new GridPosition(0, 0), Armchair, Thickness, 0f));
        }

        // The rows of the array go from the North, like in a level file,
        // so the test map looks the same as the picture in the code.
        private static GridData CreateGrid(int[,] rows)
        {
            int height = rows.GetLength(0);
            int width = rows.GetLength(1);
            GridCell[,] cells = new GridCell[width, height];

            for (int row = 0; row < height; row++)
            {
                for (int x = 0; x < width; x++)
                    cells[x, height - 1 - row] = new GridCell(rows[row, x]);
            }

            return new GridData(cells);
        }
    }
}
