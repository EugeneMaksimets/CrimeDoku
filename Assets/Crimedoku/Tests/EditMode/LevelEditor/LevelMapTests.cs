using System;
using System.Collections.Generic;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelMap: which room and which object are in a cell of the map,
    /// and how the room of a cell is changed.
    /// Half of them are about levels with mistakes, because the editor must open them too.
    /// </summary>
    [TestFixture]
    public class LevelMapTests
    {
        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        [Test]
        public void Constructor_NullLevel_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new LevelMap(null));
            Assert.AreEqual("level", exception.ParamName);
        }

        // ---------- Size ----------

        [Test]
        public void Size_GridIsNotSquare_WidthIsCellsAndHeightIsRows()
        {
            // Arrange
            _level.Grid = new[] { new[] { 1, 2, 3 }, new[] { 4, 5, 6 } };

            // Act
            LevelMap map = new LevelMap(_level);

            // Assert
            Assert.AreEqual(3, map.Width);
            Assert.AreEqual(2, map.Height);
        }

        // The longest row is not the first one: no cell of the file may be lost.
        [Test]
        public void Size_RowsOfDifferentLength_WidthIsLongestRow()
        {
            // Arrange
            _level.Grid = new[] { new[] { 1 }, new[] { 1, 1, 1 }, null };

            // Act
            LevelMap map = new LevelMap(_level);

            // Assert
            Assert.AreEqual(3, map.Width);
            Assert.AreEqual(3, map.Height);
        }

        private static IEnumerable<TestCaseData> GridsWithoutCells()
        {
            yield return new TestCaseData(null, 0).SetName("{m}(no grid)");
            yield return new TestCaseData(new int[0][], 0).SetName("{m}(no rows)");
            yield return new TestCaseData(new int[][] { null }, 1).SetName("{m}(null row)");
            yield return new TestCaseData(new[] { new int[0] }, 1).SetName("{m}(empty row)");
        }

        [TestCaseSource(nameof(GridsWithoutCells))]
        public void Size_GridWithoutCells_WidthIsZero(int[][] grid, int expectedHeight)
        {
            // Arrange
            _level.Grid = grid;

            // Act
            LevelMap map = new LevelMap(_level);

            // Assert
            Assert.AreEqual(0, map.Width);
            Assert.AreEqual(expectedHeight, map.Height);
            Assert.AreEqual(LevelMap.NoRoom, map.GetRoomId(0, 0));
            Assert.IsNull(map.GetObjectTypeId(0, 0));
        }

        // ---------- Rooms ----------

        // Every cell has its own id, so swapped x and y or a map upside down are seen.
        [TestCase(0, 1, 1)]
        [TestCase(1, 1, 2)]
        [TestCase(2, 1, 3)]
        [TestCase(0, 0, 4)]
        [TestCase(1, 0, 5)]
        [TestCase(2, 0, 6)]
        public void GetRoomId_FirstRowOfFileIsNorth(int x, int y, int expectedRoomId)
        {
            // Arrange
            _level.Grid = new[] { new[] { 1, 2, 3 }, new[] { 4, 5, 6 } };

            // Act
            int roomId = new LevelMap(_level).GetRoomId(x, y);

            // Assert
            Assert.AreEqual(expectedRoomId, roomId);
        }

        [TestCase(-1, 0)]
        [TestCase(3, 0)]
        [TestCase(0, -1)]
        [TestCase(0, 3)]
        public void GetRoomId_OutsideGrid_ReturnsNoRoom(int x, int y)
        {
            Assert.AreEqual(LevelMap.NoRoom, new LevelMap(_level).GetRoomId(x, y));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void GetRoomId_IdIsNotPositive_ReturnsNoRoom(int roomIdInFile)
        {
            _level.Grid[0][0] = roomIdInFile;
            Assert.AreEqual(LevelMap.NoRoom, new LevelMap(_level).GetRoomId(0, 2));
        }

        [Test]
        public void GetRoomId_ShortOrNullRow_OnlyMissingCellsHaveNoRoom()
        {
            // Arrange
            _level.Grid = new[] { new[] { 1, 2, 3 }, new[] { 4 }, null };

            // Act
            LevelMap map = new LevelMap(_level);

            // Assert
            Assert.AreEqual(3, map.GetRoomId(2, 2));
            Assert.AreEqual(4, map.GetRoomId(0, 1));
            Assert.AreEqual(LevelMap.NoRoom, map.GetRoomId(1, 1));
            Assert.AreEqual(LevelMap.NoRoom, map.GetRoomId(0, 0));
        }

        // ---------- Change a room ----------

        // It checks the grid itself and not GetRoomId: if both turned the rows over
        // in the same wrong way, they would still agree with each other.
        [TestCase(0, 1, 0, 0)]
        [TestCase(2, 1, 0, 2)]
        [TestCase(0, 0, 1, 0)]
        [TestCase(2, 0, 1, 2)]
        public void SetRoomId_OtherRoom_ChangesOnlyThisCell(int x, int y, int row, int column)
        {
            // Arrange
            _level.Grid = new[] { new[] { 1, 2, 3 }, new[] { 4, 5, 6 } };
            int[][] expected = { new[] { 1, 2, 3 }, new[] { 4, 5, 6 } };
            expected[row][column] = 9;

            // Act
            bool isChanged = new LevelMap(_level).SetRoomId(x, y, 9);

            // Assert
            Assert.IsTrue(isChanged);
            CollectionAssert.AreEqual(expected, _level.Grid);
        }

        [Test]
        public void SetRoomId_OtherRoom_GetRoomIdReturnsIt()
        {
            // Arrange
            LevelMap map = new LevelMap(_level);

            // Act
            map.SetRoomId(0, 2, 2);

            // Assert
            Assert.AreEqual(2, map.GetRoomId(0, 2));
        }

        [Test]
        public void SetRoomId_SameRoom_ReturnsFalse()
        {
            LevelMap map = new LevelMap(_level);
            Assert.IsFalse(map.SetRoomId(0, 0, map.GetRoomId(0, 0)));
        }

        // The author must be able to repair such a cell.
        [TestCase(0)]
        [TestCase(-1)]
        public void SetRoomId_CellWithoutRoom_ChangesIt(int roomIdInFile)
        {
            // Arrange
            _level.Grid[0][0] = roomIdInFile;

            // Act
            bool isChanged = new LevelMap(_level).SetRoomId(0, 2, 1);

            // Assert
            Assert.IsTrue(isChanged);
            Assert.AreEqual(1, _level.Grid[0][0]);
        }

        // The grid is: [1, 2, 3], [4], null. So the row y = 1 has one cell, and y = 0 has no cells.
        [TestCase(-1, 2)]
        [TestCase(3, 2)]
        [TestCase(0, -1)]
        [TestCase(0, 3)]
        [TestCase(1, 1)]
        [TestCase(0, 0)]
        public void SetRoomId_NoSuchCell_ChangesNothing(int x, int y)
        {
            // Arrange
            _level.Grid = new[] { new[] { 1, 2, 3 }, new[] { 4 }, null };

            // Act
            bool isChanged = new LevelMap(_level).SetRoomId(x, y, 9);

            // Assert
            Assert.IsFalse(isChanged);
            CollectionAssert.AreEqual(new[] { new[] { 1, 2, 3 }, new[] { 4 }, null }, _level.Grid);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void SetRoomId_IdIsNotPositive_ThrowsAndChangesNothing(int roomId)
        {
            // Arrange
            LevelMap map = new LevelMap(_level);

            // Act & Assert
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => map.SetRoomId(0, 0, roomId));
            Assert.AreEqual("roomId", exception.ParamName);
            Assert.AreEqual(2, map.GetRoomId(0, 0));
        }

        // ---------- Characters ----------

        [Test]
        public void GetCharacterName_ValidLevel_IsInCellOfSolution()
        {
            // Arrange
            LevelMap map = new LevelMap(_level);

            // Act & Assert
            Assert.AreEqual("3 boris", map.GetCharacterName(2, 2));
            Assert.IsNull(map.GetCharacterName(0, 0));
        }

        // The solution has a character that is not in the level. The author must see it on the map.
        [Test]
        public void GetCharacterName_UnknownCharacter_ReturnsItsId()
        {
            _level.Characters.RemoveAll(character => character.Id == 3);
            Assert.AreEqual("3 ?", new LevelMap(_level).GetCharacterName(2, 2));
        }

        // ---------- Objects ----------

        // The sofa is in (1, 2) and (2, 2): the top row. Cells of objects are not turned over.
        [Test]
        public void GetObjectTypeId_ValidLevel_SofaIsOnlyInItsCells()
        {
            // Arrange
            LevelMap map = new LevelMap(_level);
            List<string> cellsWithSofa = new List<string>();

            // Act
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map.GetObjectTypeId(x, y) == "sofa")
                        cellsWithSofa.Add($"{x},{y}");
                }
            }

            // Assert
            CollectionAssert.AreEqual(new[] { "1,2", "2,2" }, cellsWithSofa);
        }

        [Test]
        public void GetObjectTypeId_TwoObjects_EachIsInItsCell()
        {
            // Arrange
            _level.Objects.Add(CreateObject("table", new[] { 0, 0 }));

            // Act
            LevelMap map = new LevelMap(_level);

            // Assert
            Assert.AreEqual("table", map.GetObjectTypeId(0, 0));
            Assert.AreEqual("sofa", map.GetObjectTypeId(1, 2));
        }

        [Test]
        public void GetObjectTypeId_TwoObjectsInOneCell_ReturnsFirst()
        {
            _level.Objects.Add(CreateObject("table", new[] { 1, 2 }));
            Assert.AreEqual("sofa", new LevelMap(_level).GetObjectTypeId(1, 2));
        }

        [Test]
        public void GetObjectTypeId_ObjectOutsideGrid_ReturnsNull()
        {
            _level.Objects.Add(CreateObject("table", new[] { 7, 7 }));
            Assert.IsNull(new LevelMap(_level).GetObjectTypeId(7, 7));
        }

        private static IEnumerable<TestCaseData> BrokenObjects()
        {
            yield return new TestCaseData(null).SetName("{m}(null object)");
            yield return new TestCaseData(CreateObject(null, new[] { 0, 0 })).SetName("{m}(no type)");
            yield return new TestCaseData(CreateObject(" ", new[] { 0, 0 })).SetName("{m}(empty type)");
            yield return new TestCaseData(CreateObject("table", null)).SetName("{m}(no cells)");
            yield return new TestCaseData(CreateObject("table", new int[][] { null })).SetName("{m}(null cell)");
            yield return new TestCaseData(CreateObject("table", new int[0])).SetName("{m}(empty cell)");
            yield return new TestCaseData(CreateObject("table", new[] { 0 })).SetName("{m}(only x)");
            yield return new TestCaseData(CreateObject("table", new[] { 0, 0, 0 })).SetName("{m}(three numbers)");
        }

        // The broken object is before the good one: it must be skipped, not stop the search.
        [TestCaseSource(nameof(BrokenObjects))]
        public void GetObjectTypeId_BrokenObject_IsSkipped(ObjectDto brokenObject)
        {
            // Arrange
            _level.Objects.Insert(0, brokenObject);

            // Act
            LevelMap map = new LevelMap(_level);

            // Assert
            Assert.IsNull(map.GetObjectTypeId(0, 0));
            Assert.AreEqual("sofa", map.GetObjectTypeId(1, 2));
        }

        private static ObjectDto CreateObject(string type, params int[][] cells)
        {
            return new ObjectDto { Id = 9, Type = type, Cells = cells };
        }
    }
}
