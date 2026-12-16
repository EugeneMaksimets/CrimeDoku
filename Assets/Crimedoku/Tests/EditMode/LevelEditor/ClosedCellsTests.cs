using System.Collections.Generic;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for ClosedCells: where the map shows a cross.
    /// X = closed, . = free. The first line is the North, like on the map.
    /// </summary>
    [TestFixture]
    public class ClosedCellsTests
    {
        private static readonly IReadOnlyDictionary<string, MapObjectType> ObjectTypes =
            new Dictionary<string, MapObjectType>
            {
                ["sofa"] = new MapObjectType("sofa", true),
                ["table"] = new MapObjectType("table", false)
            };

        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            // An empty 4 x 4 map: no objects, and nobody has a cell.
            _level = NewLevel.Create(4);
        }

        [Test]
        public void IsClosed_NobodyOnMap_AllCellsAreFree()
        {
            Assert.AreEqual("....\n....\n....\n....", Draw());
        }

        // The cell of the character itself is free.
        [Test]
        public void IsClosed_OneCharacter_ClosesItsRowAndColumn()
        {
            // Arrange
            LevelCharacters.SetCell(_level, 1, 1, 0);

            // Act & Assert
            Assert.AreEqual(".X..\n.X..\n.X..\nX.XX", Draw());
        }

        [Test]
        public void IsClosed_TwoCharacters_CloseBothLines()
        {
            // Arrange
            LevelCharacters.SetCell(_level, 1, 1, 0);
            LevelCharacters.SetCell(_level, 2, 3, 2);

            // Act & Assert
            Assert.AreEqual(".X.X\nXXX.\n.X.X\nX.XX", Draw());
        }

        // Both stand in row 0, so both cells have a cross: the author sees the mistake.
        [Test]
        public void IsClosed_TwoCharactersInOneRow_TheirCellsAreClosed()
        {
            // Arrange
            LevelCharacters.SetCell(_level, 1, 0, 0);
            LevelCharacters.SetCell(_level, 2, 2, 0);

            // Act & Assert
            Assert.AreEqual("X.X.\nX.X.\nX.X.\nXXXX", Draw());
        }

        [Test]
        public void IsClosed_Objects_OnlyTableClosesItsCells()
        {
            // Arrange
            LevelObjects.Add(_level, "sofa", 0, 3);
            LevelObjects.AddCell(LevelObjects.Add(_level, "table", 2, 1), 3, 1);

            // Act & Assert
            Assert.AreEqual("....\n....\n..XX\n....", Draw());
        }

        // The character was placed before the table. The cross shows the mistake.
        [Test]
        public void IsClosed_CharacterOnTable_IsClosed()
        {
            // Arrange
            LevelObjects.Add(_level, "table", 1, 0);
            LevelCharacters.SetCell(_level, 1, 1, 0);

            // Act & Assert
            Assert.IsTrue(ClosedCells.IsClosed(_level, ObjectTypes, 1, 0));
        }

        [Test]
        public void IsClosed_LevelWithMistakes_DoesNotThrow()
        {
            // Arrange
            _level.Objects.Add(null);
            LevelObjects.Add(_level, "unknown", 0, 0);
            _level.Solution.Add(null);
            _level.Solution.Add(new SolutionCellDto { CharacterId = 1, Cell = new[] { 0 } });

            // Act & Assert
            Assert.AreEqual("....\n....\n....\n....", Draw());
        }

        // One text for the whole map, so a test shows all cells and not only some of them.
        private string Draw()
        {
            LevelMap map = new LevelMap(_level);
            List<string> rows = new List<string>();

            for (int y = map.Height - 1; y >= 0; y--)
            {
                string row = string.Empty;

                for (int x = 0; x < map.Width; x++)
                    row += ClosedCells.IsClosed(_level, ObjectTypes, x, y) ? "X" : ".";

                rows.Add(row);
            }

            return string.Join("\n", rows);
        }
    }
}
