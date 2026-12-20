using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Presentation.Grid;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Grid
{
    [TestFixture]
    public class NorthWallLayoutTests
    {
        private const float Tolerance = 0.0001f;

        private static readonly MapObjectType Table = new MapObjectType("table", false);

        // One room: only the top of the map shows its front, one strip along the whole room.
        [Test]
        public void CalculateFaces_OneRoom_OneStripOnTheTop()
        {
            // Act
            IReadOnlyList<GridWallRun> faces = NorthWallLayout.CalculateFaces(CreateGrid(new[,]
            {
                { 1, 1, 1 },
                { 1, 1, 1 }
            }));

            // Assert
            Assert.AreEqual(1, faces.Count);
            AssertRun(new Vector2(-0.5f, 1.5f), new Vector2(2.5f, 1.5f), faces[0]);
        }

        // Two rooms side by side: two strips on the top, they meet at the wall between the rooms.
        [Test]
        public void CalculateFaces_RoomsSideBySide_StripForEveryRoom()
        {
            // Act
            IReadOnlyList<GridWallRun> faces = NorthWallLayout.CalculateFaces(CreateGrid(new[,]
            {
                { 1, 1, 2 }
            }));

            // Assert
            Assert.AreEqual(2, faces.Count);
            AssertRun(new Vector2(-0.5f, 0.5f), new Vector2(1.5f, 0.5f), faces[0]);
            AssertRun(new Vector2(1.5f, 0.5f), new Vector2(2.5f, 0.5f), faces[1]);
        }

        // A room under another room: the wall between them shows its front to the room below.
        // The order is from the North to the South.
        [Test]
        public void CalculateFaces_RoomUnderRoom_StripOnTheWallBetweenThem()
        {
            // Act
            IReadOnlyList<GridWallRun> faces = NorthWallLayout.CalculateFaces(CreateGrid(new[,]
            {
                { 1, 1 },
                { 2, 2 }
            }));

            // Assert
            Assert.AreEqual(2, faces.Count);
            AssertRun(new Vector2(-0.5f, 1.5f), new Vector2(1.5f, 1.5f), faces[0]);
            AssertRun(new Vector2(-0.5f, 0.5f), new Vector2(1.5f, 0.5f), faces[1]);
        }

        // An L-shaped room 2: its North wall is on two heights, so two strips.
        // The cell (1, 0) has room 2 above it, so there is no wall and no strip.
        [Test]
        public void CalculateFaces_LShapedRoom_StripOnEveryStepOfTheNorthWall()
        {
            // Act
            IReadOnlyList<GridWallRun> faces = NorthWallLayout.CalculateFaces(CreateGrid(new[,]
            {
                { 1, 2 },
                { 2, 2 }
            }));

            // Assert
            Assert.AreEqual(3, faces.Count);
            AssertRun(new Vector2(-0.5f, 1.5f), new Vector2(0.5f, 1.5f), faces[0]);
            AssertRun(new Vector2(0.5f, 1.5f), new Vector2(1.5f, 1.5f), faces[1]);
            AssertRun(new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), faces[2]);
        }

        // A cell without a room is not a room, so it gets no strip.
        [Test]
        public void CalculateFaces_CellWithoutRoom_NoStrip()
        {
            // Act
            IReadOnlyList<GridWallRun> faces = NorthWallLayout.CalculateFaces(CreateGrid(new[,]
            {
                { 0, 1 }
            }));

            // Assert
            Assert.AreEqual(1, faces.Count);
            AssertRun(new Vector2(0.5f, 0.5f), new Vector2(1.5f, 0.5f), faces[0]);
        }

        [Test]
        public void CalculateFaces_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => NorthWallLayout.CalculateFaces(null));
        }

        // Every second cell of a strip, from the second one.
        [TestCase(2, new[] { 1 })]
        [TestCase(3, new[] { 1 })]
        [TestCase(4, new[] { 1, 3 })]
        [TestCase(5, new[] { 1, 3 })]
        public void CalculateDecorCells_Strip_EverySecondCell(int width, int[] expectedX)
        {
            // Arrange
            GridData grid = CreateOneRoomRow(width);

            // Act
            IReadOnlyList<GridPosition> cells = NorthWallLayout.CalculateDecorCells(grid, new List<MapObject>());

            // Assert
            CollectionAssert.AreEqual(expectedX, cells.Select(cell => cell.X).ToArray());
        }

        // A narrow room would always stay empty with "every second cell".
        [Test]
        public void CalculateDecorCells_OneCellStrip_GetsDecoration()
        {
            // Act
            IReadOnlyList<GridPosition> cells = NorthWallLayout.CalculateDecorCells(
                CreateGrid(new[,] { { 1, 2, 2 } }),
                new List<MapObject>());

            // Assert
            CollectionAssert.AreEqual(new[] { new GridPosition(0, 0), new GridPosition(2, 0) }, cells);
        }

        [Test]
        public void CalculateDecorCells_ObjectInCell_NoDecoration()
        {
            // Arrange
            List<MapObject> objects = new List<MapObject>
            {
                new MapObject(1, Table, new[] { new GridPosition(1, 0) })
            };

            // Act
            IReadOnlyList<GridPosition> cells = NorthWallLayout.CalculateDecorCells(
                CreateGrid(new[,] { { 1, 1, 1, 1 } }),
                objects);

            // Assert
            CollectionAssert.AreEqual(new[] { new GridPosition(3, 0) }, cells);
        }

        // The same order as the strips: the view takes the decorations one after another.
        [Test]
        public void CalculateDecorCells_TwoRows_FromTheNorth()
        {
            // Act
            IReadOnlyList<GridPosition> cells = NorthWallLayout.CalculateDecorCells(
                CreateGrid(new[,]
                {
                    { 1, 1 },
                    { 2, 2 }
                }),
                new List<MapObject>());

            // Assert
            CollectionAssert.AreEqual(new[] { new GridPosition(1, 1), new GridPosition(1, 0) }, cells);
        }

        [Test]
        public void CalculateDecorCells_NullObjects_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => NorthWallLayout.CalculateDecorCells(CreateGrid(new[,] { { 1 } }), null));
        }

        private static void AssertRun(Vector2 start, Vector2 end, GridWallRun run)
        {
            Assert.AreEqual(start.x, run.Start.x, Tolerance);
            Assert.AreEqual(start.y, run.Start.y, Tolerance);
            Assert.AreEqual(end.x, run.End.x, Tolerance);
            Assert.AreEqual(end.y, run.End.y, Tolerance);
        }

        private static GridData CreateOneRoomRow(int width)
        {
            int[,] rows = new int[1, width];

            for (int x = 0; x < width; x++)
                rows[0, x] = 1;

            return CreateGrid(rows);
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
