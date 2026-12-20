using NUnit.Framework;
using Crimedoku.Domain.Grid;
using System;
using System.Collections.Generic;

namespace Crimedoku.Tests.Domain.Grid
{
    [TestFixture]
    public class GridDataTests
    {
        [Test]
        public void CreateGrid_ValidCells_ReturnsCorrectDimensions()
        {
            // Arrange
            GridCell[,] cells = new GridCell[3, 4];

            // Act
            GridData data = new GridData(cells);

            // Assert
            Assert.AreEqual(3, data.Width);
            Assert.AreEqual(4, data.Height);
        }

        [Test]
        public void CreateGrid_NullCells_ThrowsArgumentNullException()
        {
            // Arrange
            GridCell[,] cells;

            // Act
            cells = null;

            // Assert
            Assert.Throws<ArgumentNullException>(() =>
            {
                new GridData(cells);
            });
        }

        [Test]
        public void CreateGrid_EmptyWidth_ThrowsArgumentException()
        {
            // Arrange
            GridCell[,] cells = new GridCell[0, 4];

            // Assert && Act
            Assert.Throws<ArgumentException>(() =>
            {
                new GridData(cells);
            });
        }

        [Test]
        public void CreateGrid_EmptyHeight_ThrowsArgumentException()
        {
            // Arrange
            GridCell[,] cells = new GridCell[3, 0];

            // Assert && Act
            Assert.Throws<ArgumentException>(() =>
            {
                new GridData(cells);
            });
        }

        [Test]
        public void IsInside_ValidPosition_ReturnsTrue()
        {
            // Arrange
            GridCell[,] cells = new GridCell[5, 5];
            GridData data = new GridData(cells);

            GridPosition position = new GridPosition(2, 3);

            // Act
            bool result = data.IsInside(position);

            // Assert
            Assert.IsTrue(result);
        }


        [Test]
        public void IsInside_NegativePosition_ReturnsFalse()
        {
            // Arrange
            GridCell[,] cells = new GridCell[5, 5];
            GridData data = new GridData(cells);

            GridPosition positionOne = new GridPosition(-1, 0);
            GridPosition positionTwo = new GridPosition(0, -1);

            // Act
            bool resultOne = data.IsInside(positionOne);
            bool resultTwo = data.IsInside(positionTwo);

            // Assert
            Assert.IsFalse(resultOne);
            Assert.IsFalse(resultTwo);
        }

        [Test]
        public void IsInside_PositionOutsideBounds_ReturnsFalse()
        {
            // Arrange
            GridCell[,] cells = new GridCell[5, 5];
            GridData data = new GridData(cells);

            GridPosition positionOne = new GridPosition(5, 0);
            GridPosition positionTwo = new GridPosition(0, 5);
            GridPosition positionThree = new GridPosition(5, 5);

            // Act
            bool resultOne = data.IsInside(positionOne);
            bool resultTwo = data.IsInside(positionTwo);
            bool resultThree = data.IsInside(positionThree);

            // Assert
            Assert.IsFalse(resultOne);
            Assert.IsFalse(resultTwo);
            Assert.IsFalse(resultThree);
        }

        [Test]
        public void GetCell_ValidPosition_ReturnsCorrectCell()
        {
            // Arrange
            GridCell[,] cells = new GridCell[3, 3];
            GridCell cell = new GridCell(2);
            cells[1, 2] = cell;
            GridData data = new GridData(cells);
            GridPosition position = new GridPosition(1, 2);

            // Act
            GridCell result = data.GetCell(position);

            // Assert
            Assert.AreEqual(cell.RoomId, result.RoomId);
        }

        [Test]
        public void CreateGrid_SourceArrayModified_InternalDataRemainsUnchanged()
        {
            // Arrange
            GridCell[,] cells = new GridCell[2, 2];

            GridCell originalCell = new GridCell(1);
            cells[0, 0] = originalCell;

            GridData data = new GridData(cells);

            // Act
            GridCell newCell = new GridCell(2);
            cells[0, 0] = newCell;

            GridPosition position = new GridPosition(0, 0);
            GridCell result = data.GetCell(position);

            // Assert
            Assert.AreEqual(1, result.RoomId);
        }

        [Test]
        public void GetCell_InvalidPosition_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            GridCell[,] cells = new GridCell[5, 5];
            GridData data = new GridData(cells);
            GridPosition position = new GridPosition(5, 0);

            // Act && Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                data.GetCell(position);
            });
        }

        // Map for the GetNeighboursInSameRoom tests (y = 0 is the bottom row, North is up):
        //
        //   y=2 | 1 1 2 |
        //   y=1 | 1 1 2 |
        //   y=0 | 1 1 2 |
        //         x=0 1 2
        //
        // Room 1 is the two left columns, room 2 is the right column.
        private static GridData CreateTwoRoomGrid()
        {
            GridCell[,] cells = new GridCell[3, 3];
            for (int x = 0; x < 3; x++)
            {
                for (int y = 0; y < 3; y++)
                    cells[x, y] = new GridCell(x < 2 ? 1 : 2);
            }

            return new GridData(cells);
        }

        [Test]
        public void GetNeighboursInSameRoom_AllNeighboursInSameRoom_ReturnsFourInDirectionOrder()
        {
            // Arrange
            // One room on the whole 3x3 map, the cell is in the center.
            GridCell[,] cells = new GridCell[3, 3];
            for (int x = 0; x < 3; x++)
            {
                for (int y = 0; y < 3; y++)
                    cells[x, y] = new GridCell(1);
            }

            GridData data = new GridData(cells);

            // Act
            IReadOnlyList<GridPosition> result = data.GetNeighboursInSameRoom(new GridPosition(1, 1));

            // Assert
            // Same order as Directions.All: North, South, East, West.
            CollectionAssert.AreEqual(
                new[]
                {
                    new GridPosition(1, 2),
                    new GridPosition(1, 0),
                    new GridPosition(2, 1),
                    new GridPosition(0, 1)
                },
                result);
        }

        [Test]
        public void GetNeighboursInSameRoom_CornerCell_SkipsCellsOutsideGrid()
        {
            // Arrange
            GridData data = CreateTwoRoomGrid();

            // Act
            // (0, 0) is the South-West corner: no cell to the South and to the West.
            IReadOnlyList<GridPosition> result = data.GetNeighboursInSameRoom(new GridPosition(0, 0));

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { new GridPosition(0, 1), new GridPosition(1, 0) },
                result);
        }

        [Test]
        public void GetNeighboursInSameRoom_NeighbourBehindWall_IsNotReturned()
        {
            // Arrange
            GridData data = CreateTwoRoomGrid();

            // Act
            // (1, 1) is in room 1, its East neighbour (2, 1) is in room 2.
            IReadOnlyList<GridPosition> result = data.GetNeighboursInSameRoom(new GridPosition(1, 1));

            // Assert
            CollectionAssert.DoesNotContain(result, new GridPosition(2, 1));
            Assert.AreEqual(3, result.Count);
        }

        [Test]
        public void GetNeighboursInSameRoom_DiagonalCellInSameRoom_IsNotReturned()
        {
            // Arrange
            GridData data = CreateTwoRoomGrid();

            // Act
            // (0, 1) is in room 1, and its diagonal cells (1, 0) and (1, 2) are in room 1 too.
            IReadOnlyList<GridPosition> result = data.GetNeighboursInSameRoom(new GridPosition(0, 1));

            // Assert
            CollectionAssert.DoesNotContain(result, new GridPosition(1, 0));
            CollectionAssert.DoesNotContain(result, new GridPosition(1, 2));
        }

        [Test]
        public void GetNeighboursInSameRoom_AllNeighboursInOtherRooms_ReturnsEmpty()
        {
            // Arrange
            //   y=1 | 1 2 |
            //   y=0 | 3 1 |
            // (0, 0) is room 3, all its neighbours are in other rooms.
            GridCell[,] cells = new GridCell[2, 2];
            cells[0, 0] = new GridCell(3);
            cells[1, 0] = new GridCell(1);
            cells[0, 1] = new GridCell(1);
            cells[1, 1] = new GridCell(2);
            GridData data = new GridData(cells);

            // Act
            IReadOnlyList<GridPosition> result = data.GetNeighboursInSameRoom(new GridPosition(0, 0));

            // Assert
            Assert.IsEmpty(result);
        }

        [Test]
        public void GetNeighboursInSameRoom_PositionOutsideGrid_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            GridData data = CreateTwoRoomGrid();

            // Act && Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                data.GetNeighboursInSameRoom(new GridPosition(3, 0));
            });
        }

        [Test]
        public void GetNeighboursInSameRoom_CellWithoutRoom_ThrowsArgumentException()
        {
            // Arrange
            // new GridCell[,] is filled with NoRoom cells.
            GridData data = new GridData(new GridCell[3, 3]);

            // Act && Assert
            Assert.Throws<ArgumentException>(() =>
            {
                data.GetNeighboursInSameRoom(new GridPosition(1, 1));
            });
        }

        // ---------- IsOnSide ----------
        // A 3 x 3 grid: X = 0..2, Y = 0..2. Y = 0 is the South row, X = 0 is the West column.

        [TestCase(1, 2, Direction.North)]
        [TestCase(1, 0, Direction.South)]
        [TestCase(2, 1, Direction.East)]
        [TestCase(0, 1, Direction.West)]
        public void IsOnSide_CellOnThatSide_ReturnsTrue(int x, int y, Direction side)
        {
            // Arrange
            GridData data = new GridData(new GridCell[3, 3]);

            // Act
            bool result = data.IsOnSide(new GridPosition(x, y), side);

            // Assert
            Assert.IsTrue(result);
        }

        [TestCase(Direction.North)]
        [TestCase(Direction.South)]
        [TestCase(Direction.East)]
        public void IsOnSide_WestCellAndOtherSide_ReturnsFalse(Direction side)
        {
            // Arrange
            // (0, 1) is on the West side only: the middle of the West column.
            GridData data = new GridData(new GridCell[3, 3]);

            // Act
            bool result = data.IsOnSide(new GridPosition(0, 1), side);

            // Assert
            Assert.IsFalse(result);
        }

        [TestCase(Direction.South, true)]
        [TestCase(Direction.West, true)]
        [TestCase(Direction.North, false)]
        [TestCase(Direction.East, false)]
        public void IsOnSide_SouthWestCorner_OnlySouthAndWest(Direction side, bool expected)
        {
            // Arrange
            GridData data = new GridData(new GridCell[3, 3]);

            // Act
            bool result = data.IsOnSide(new GridPosition(0, 0), side);

            // Assert
            Assert.AreEqual(expected, result);
        }

        [TestCase(Direction.North)]
        [TestCase(Direction.South)]
        [TestCase(Direction.East)]
        [TestCase(Direction.West)]
        public void IsOnSide_CenterCell_ReturnsFalse(Direction side)
        {
            // Arrange
            GridData data = new GridData(new GridCell[3, 3]);

            // Act
            bool result = data.IsOnSide(new GridPosition(1, 1), side);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public void IsOnSide_GridNotSquare_UsesHeightForNorthAndWidthForEast()
        {
            // Arrange
            // 3 wide, 5 high. Catches a mix-up of Width and Height.
            GridData data = new GridData(new GridCell[3, 5]);

            // Act & Assert
            Assert.IsTrue(data.IsOnSide(new GridPosition(1, 4), Direction.North));
            Assert.IsFalse(data.IsOnSide(new GridPosition(1, 2), Direction.North));
            Assert.IsTrue(data.IsOnSide(new GridPosition(2, 1), Direction.East));
            Assert.IsFalse(data.IsOnSide(new GridPosition(1, 3), Direction.North));
        }

        [Test]
        public void IsOnSide_PositionOutsideGrid_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            GridData data = new GridData(new GridCell[3, 3]);

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => data.IsOnSide(new GridPosition(3, 0), Direction.East));

            // Assert
            Assert.AreEqual("position", exception.ParamName);
        }

        [Test]
        public void IsOnSide_UnknownDirection_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            GridData data = new GridData(new GridCell[3, 3]);

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => data.IsOnSide(new GridPosition(0, 0), (Direction)99));

            // Assert
            Assert.AreEqual("side", exception.ParamName);
        }

        // ---------- IsRoomCorner ----------
        // Map for the IsRoomCorner tests (y = 0 is the bottom row, North is up):
        //
        //   y=2 | 1 1 2 2 |
        //   y=1 | 1 1 1 2 |
        //   y=0 | 1 1 1 1 |
        //         x=0 1 2 3
        //
        // Room 1 is an L shape, room 2 is the top-right part.
        private static GridData CreateCornerGrid()
        {
            GridCell[,] cells = new GridCell[4, 3];
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 3; y++)
                    cells[x, y] = new GridCell(1);
            }

            cells[3, 1] = new GridCell(2);
            cells[2, 2] = new GridCell(2);
            cells[3, 2] = new GridCell(2);
            return new GridData(cells);
        }

        // (0, 0), (3, 0), (0, 2): corners of the map, two map edges.
        // (1, 2): the map edge in the North, room 2 in the East.
        // (2, 1): room 2 in the North and in the East, no map edge at all.
        // (3, 1), (2, 2), (3, 2): every cell of room 2 is a corner.
        [TestCase(0, 0)]
        [TestCase(3, 0)]
        [TestCase(0, 2)]
        [TestCase(1, 2)]
        [TestCase(2, 1)]
        [TestCase(3, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 2)]
        public void IsRoomCorner_WallsOnTwoTouchingSides_ReturnsTrue(int x, int y)
        {
            // Arrange
            GridData data = CreateCornerGrid();

            // Act && Assert
            Assert.IsTrue(data.IsRoomCorner(new GridPosition(x, y)));
        }

        // (1, 1): no walls at all.
        // (1, 0), (2, 0): only the South wall (the map edge).
        // (0, 1): only the West wall.
        [TestCase(1, 1)]
        [TestCase(1, 0)]
        [TestCase(2, 0)]
        [TestCase(0, 1)]
        public void IsRoomCorner_NoTwoTouchingWalls_ReturnsFalse(int x, int y)
        {
            // Arrange
            GridData data = CreateCornerGrid();

            // Act && Assert
            Assert.IsFalse(data.IsRoomCorner(new GridPosition(x, y)));
        }

        [Test]
        public void IsRoomCorner_DiagonalCellOfOtherRoom_IsNotWall()
        {
            // Arrange
            // (1, 1) has room 2 on the diagonal (2, 2), but its four sides are room 1.
            GridData data = CreateCornerGrid();

            // Act && Assert
            Assert.IsFalse(data.IsRoomCorner(new GridPosition(1, 1)));
        }

        [Test]
        public void IsRoomCorner_WallsOnOppositeSidesOnly_ReturnsFalse()
        {
            // Arrange
            //   y=2 | 1 2 1 |
            //   y=1 | 1 2 1 |
            //   y=0 | 1 2 1 |
            // Room 2 is a corridor. (1, 1) has walls in the East and the West,
            // but not in the North or the South: that is not a corner.
            GridData data = CreateCorridorGrid();

            // Act && Assert
            Assert.IsFalse(data.IsRoomCorner(new GridPosition(1, 1)));
        }

        [Test]
        public void IsRoomCorner_EndOfCorridorWithThreeWalls_ReturnsTrue()
        {
            // Arrange
            // The same corridor: (1, 0) has walls in the East, the West and the South.
            GridData data = CreateCorridorGrid();

            // Act && Assert
            Assert.IsTrue(data.IsRoomCorner(new GridPosition(1, 0)));
        }

        [Test]
        public void IsRoomCorner_NeighbourWithoutRoom_IsWall()
        {
            // Arrange
            //   y=2 | 1 1 1 1 |
            //   y=1 | 1 1 1 1 |
            //   y=0 | 1 1 0 1 |
            //         x=0 1 2 3
            // A broken map: (2, 0) has no room.
            // (1, 0) has the map edge in the South and the NoRoom cell in the East.
            // It is a corner only if the NoRoom cell counts as a wall.
            GridCell[,] cells = new GridCell[4, 3];
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 3; y++)
                    cells[x, y] = new GridCell(1);
            }

            cells[2, 0] = new GridCell(GridCell.NoRoom);
            GridData data = new GridData(cells);

            // Act && Assert
            Assert.IsTrue(data.IsRoomCorner(new GridPosition(1, 0)));
        }

        [Test]
        public void IsRoomCorner_PositionOutsideGrid_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            GridData data = CreateCornerGrid();

            // Act && Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                data.IsRoomCorner(new GridPosition(4, 0));
            });
        }

        [Test]
        public void IsRoomCorner_CellWithoutRoom_ThrowsArgumentException()
        {
            // Arrange
            // new GridCell[,] is filled with NoRoom cells.
            GridData data = new GridData(new GridCell[3, 3]);

            // Act && Assert
            Assert.Throws<ArgumentException>(() =>
            {
                data.IsRoomCorner(new GridPosition(0, 0));
            });
        }

        // Room 2 is the middle column, room 1 is the two other columns.
        private static GridData CreateCorridorGrid()
        {
            GridCell[,] cells = new GridCell[3, 3];
            for (int x = 0; x < 3; x++)
            {
                for (int y = 0; y < 3; y++)
                    cells[x, y] = new GridCell(x == 1 ? 2 : 1);
            }

            return new GridData(cells);
        }

        // ---------- GetWalls ----------

        [Test]
        public void GetWalls_OneRoomNotSquareGrid_ReturnsOnlyMapEdges()
        {
            // Arrange
            //   y=2 | 1 1 |
            //   y=1 | 1 1 |
            //   y=0 | 1 1 |
            //         x=0 1
            // 2 wide, 3 high. Catches a mix-up of Width and Height.
            GridData data = CreateOneRoomGrid(2, 3);

            // Act
            IReadOnlyList<GridWall> walls = data.GetWalls();

            // Assert
            // AreEquivalent: the order of walls is not important, but every wall must be
            // there once, and no other walls (so no walls inside the room).
            CollectionAssert.AreEquivalent(
                new[]
                {
                    CreateWall(0, 2, Direction.North),
                    CreateWall(1, 2, Direction.North),
                    CreateWall(0, 0, Direction.South),
                    CreateWall(1, 0, Direction.South),
                    CreateWall(1, 0, Direction.East),
                    CreateWall(1, 1, Direction.East),
                    CreateWall(1, 2, Direction.East),
                    CreateWall(0, 0, Direction.West),
                    CreateWall(0, 1, Direction.West),
                    CreateWall(0, 2, Direction.West)
                },
                walls);
        }

        [Test]
        public void GetWalls_TwoRooms_ReturnsMapEdgesAndWallsBetweenRooms()
        {
            // Arrange
            GridData data = CreateStairsGrid();

            // Act
            IReadOnlyList<GridWall> walls = data.GetWalls();

            // Assert
            // 12 map edges (3 on each side) + 4 walls between the rooms.
            Assert.AreEqual(16, walls.Count);

            // A wall between two rooms always belongs to the South or the West cell.
            CollectionAssert.IsSubsetOf(
                new[]
                {
                    CreateWall(0, 1, Direction.North),
                    CreateWall(0, 1, Direction.East),
                    CreateWall(1, 0, Direction.North),
                    CreateWall(1, 0, Direction.East)
                },
                walls);
        }

        [Test]
        public void GetWalls_WallBetweenTwoCells_IsReturnedOnlyOnce()
        {
            // Arrange
            GridData data = CreateStairsGrid();

            // Act
            IReadOnlyList<GridWall> walls = data.GetWalls();

            // Assert
            CollectionAssert.AllItemsAreUnique(walls);

            // The same wall has two names: "East of (0, 1)" and "West of (1, 1)".
            // AllItemsAreUnique does not see it, because these are two different values.
            foreach (GridWall wall in walls)
            {
                GridWall sameWallFromOtherCell =
                    new GridWall(wall.Position.Neighbour(wall.Side), GetOpposite(wall.Side));

                CollectionAssert.DoesNotContain(walls, sameWallFromOtherCell);
            }
        }

        [Test]
        public void GetWalls_CellWithoutRoomInsideRoom_HasWallsOnAllSides()
        {
            // Arrange
            //   y=2 | 1 1 1 |
            //   y=1 | 1 0 1 |
            //   y=0 | 1 1 1 |
            //         x=0 1 2
            // A broken map: (1, 1) has no room. It must have a wall on every side,
            // not only on the sides that its South and West neighbours check.
            GridCell[,] cells = CreateOneRoomCells(3, 3);
            cells[1, 1] = new GridCell(GridCell.NoRoom);
            GridData data = new GridData(cells);

            // Act
            IReadOnlyList<GridWall> walls = data.GetWalls();

            // Assert
            // 12 map edges + 4 walls around the cell.
            Assert.AreEqual(16, walls.Count);
            CollectionAssert.IsSubsetOf(
                new[]
                {
                    CreateWall(1, 1, Direction.North),
                    CreateWall(1, 1, Direction.East),
                    CreateWall(1, 0, Direction.North),
                    CreateWall(0, 1, Direction.East)
                },
                walls);
        }

        [Test]
        public void GetWalls_NoRoomsAtAll_ReturnsOnlyMapEdges()
        {
            // Arrange
            // new GridCell[,] is filled with NoRoom cells. There is nothing to separate
            // between them, but the edge of the map is always a wall.
            GridData data = new GridData(new GridCell[3, 3]);

            // Act
            IReadOnlyList<GridWall> walls = data.GetWalls();

            // Assert
            Assert.AreEqual(12, walls.Count);

            foreach (GridWall wall in walls)
                Assert.IsTrue(data.IsOnSide(wall.Position, wall.Side));
        }

        // ---------- HasWall ----------
        // CreateCornerGrid: room 1 is an L shape, room 2 is the top-right part.
        //
        //   y=2 | 1 1 2 2 |
        //   y=1 | 1 1 1 2 |
        //   y=0 | 1 1 1 1 |
        //         x=0 1 2 3

        // (0, 0): the map edge in the South and in the West.
        // (2, 1): room 2 in the North and in the East.
        // (1, 1): only cells of room 1 around it.
        [TestCase(0, 0, Direction.South, true)]
        [TestCase(0, 0, Direction.West, true)]
        [TestCase(0, 0, Direction.North, false)]
        [TestCase(0, 0, Direction.East, false)]
        [TestCase(2, 1, Direction.North, true)]
        [TestCase(2, 1, Direction.East, true)]
        [TestCase(2, 1, Direction.South, false)]
        [TestCase(2, 1, Direction.West, false)]
        [TestCase(1, 1, Direction.North, false)]
        [TestCase(1, 1, Direction.South, false)]
        [TestCase(1, 1, Direction.East, false)]
        [TestCase(1, 1, Direction.West, false)]
        public void HasWall_MapEdgeOrOtherRoom_IsWall(int x, int y, Direction side, bool expected)
        {
            // Arrange
            GridData data = CreateCornerGrid();

            // Act
            bool hasWall = data.HasWall(new GridPosition(x, y), side);

            // Assert
            Assert.AreEqual(expected, hasWall);
        }

        // HasWall must say the same as GetWalls for every side of every cell:
        // the objects are pushed to the walls that are drawn.
        [Test]
        public void HasWall_SameAsGetWalls()
        {
            // Arrange
            GridData data = CreateStairsGrid();
            HashSet<(int, int, int, int)> drawn = new HashSet<(int, int, int, int)>();

            foreach (GridWall wall in data.GetWalls())
            {
                // A wall between two cells is in GetWalls only once,
                // so we remember it from both sides.
                GridPosition other = wall.Position.Neighbour(wall.Side);
                drawn.Add(Key(wall.Position, other));
                drawn.Add(Key(other, wall.Position));
            }

            // Act && Assert
            for (int x = 0; x < data.Width; x++)
            {
                for (int y = 0; y < data.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);

                    foreach (Direction side in Directions.All)
                    {
                        bool expected = drawn.Contains(Key(position, position.Neighbour(side)));
                        Assert.AreEqual(expected, data.HasWall(position, side), $"Cell {position}, side {side}.");
                    }
                }
            }
        }

        // Between two cells without a room there is no wall.
        [Test]
        public void HasWall_TwoCellsWithoutRoom_NoWall()
        {
            // Arrange: new GridCell[,] is filled with NoRoom cells.
            GridData data = new GridData(new GridCell[2, 1]);

            // Act && Assert
            Assert.IsFalse(data.HasWall(new GridPosition(0, 0), Direction.East));
            Assert.IsTrue(data.HasWall(new GridPosition(0, 0), Direction.West));
        }

        [Test]
        public void HasWall_PositionOutsideGrid_Throws()
        {
            GridData data = CreateOneRoomGrid(2, 2);

            Assert.Throws<ArgumentOutOfRangeException>(() => data.HasWall(new GridPosition(5, 0), Direction.North));
        }

        [Test]
        public void HasWall_UnknownDirection_Throws()
        {
            GridData data = CreateOneRoomGrid(2, 2);

            Assert.Throws<ArgumentOutOfRangeException>(() => data.HasWall(new GridPosition(0, 0), (Direction)99));
        }

        private static (int, int, int, int) Key(GridPosition from, GridPosition to)
        {
            return (from.X, from.Y, to.X, to.Y);
        }

        // The same map as in level_001 (y = 0 is the bottom row, North is up):
        //
        //   y=2 | 1 1 1 |
        //   y=1 | 2 1 1 |
        //   y=0 | 2 2 1 |
        //         x=0 1 2
        private static GridData CreateStairsGrid()
        {
            GridCell[,] cells = CreateOneRoomCells(3, 3);
            cells[0, 0] = new GridCell(2);
            cells[1, 0] = new GridCell(2);
            cells[0, 1] = new GridCell(2);

            return new GridData(cells);
        }

        private static GridData CreateOneRoomGrid(int width, int height)
        {
            return new GridData(CreateOneRoomCells(width, height));
        }

        // Every cell is in room 1.
        private static GridCell[,] CreateOneRoomCells(int width, int height)
        {
            GridCell[,] cells = new GridCell[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                    cells[x, y] = new GridCell(1);
            }

            return cells;
        }

        private static GridWall CreateWall(int x, int y, Direction side)
        {
            return new GridWall(new GridPosition(x, y), side);
        }

        private static Direction GetOpposite(Direction side)
        {
            return side switch
            {
                Direction.North => Direction.South,
                Direction.South => Direction.North,
                Direction.East => Direction.West,
                Direction.West => Direction.East,
                _ => throw new ArgumentOutOfRangeException(nameof(side), "Invalid direction")
            };
        }
    }
}
