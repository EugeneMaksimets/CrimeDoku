using System;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelSummary: the short text about a level in the level editor.
    /// </summary>
    [TestFixture]
    public class LevelSummaryTests
    {
        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        [Test]
        public void CreateText_ValidLevel_HasAllNumbers()
        {
            // Arrange
            // Two rows of three cells: not square, so swapped width and height are seen.
            _level.Grid = new[] { new[] { 1, 1, 1 }, new[] { 2, 2, 2 } };

            // Act
            string text = LevelSummary.CreateText(_level);

            // Assert
            Assert.AreEqual(
                "Size: 3 x 2\nDifficulty: Medium\nRooms: 2\nObjects: 1\nCharacters: 3\nClues: 6",
                text);
        }

        // The file can have "grid": [] or "grid": [null]. The window must still open it.
        [Test]
        public void CreateText_GridWithoutRows_DoesNotThrow()
        {
            _level.Grid = new int[0][];
            StringAssert.Contains("Size: 0 x 0", LevelSummary.CreateText(_level));
        }

        [Test]
        public void CreateText_NullRow_DoesNotThrow()
        {
            _level.Grid = new int[][] { null };
            StringAssert.Contains("Size: 0 x 1", LevelSummary.CreateText(_level));
        }

        [Test]
        public void CreateText_NullLevel_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => LevelSummary.CreateText(null));
            Assert.AreEqual("level", exception.ParamName);
        }
    }
}
