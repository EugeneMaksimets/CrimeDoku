using System;
using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelResizer. The South-West corner stays in its place.
    /// </summary>
    [TestFixture]
    public class LevelResizerTests
    {
        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        [Test]
        public void Resize_Bigger_AddsEmptyRowInNorthAndColumnInEast()
        {
            // Act
            LevelResizer.Resize(_level, 4);

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    new[] { 0, 0, 0, 0 },
                    new[] { 1, 1, 1, 0 },
                    new[] { 2, 1, 1, 0 },
                    new[] { 2, 2, 1, 0 }
                },
                _level.Grid);

            // They have the same coordinates, so they stay in the same rooms.
            CollectionAssert.AreEqual(new[] { new[] { 2, 2 }, new[] { 1, 2 } }, _level.Objects[0].Cells);
            Assert.AreEqual(3, _level.Solution.Count);
        }

        // The sofa (y = 2) and character 3 in (2, 2) are in the removed row.
        [Test]
        public void Resize_Smaller_RemovesWhatIsOutside()
        {
            // Act
            LevelResizer.Resize(_level, 2);

            // Assert
            CollectionAssert.AreEqual(new[] { new[] { 2, 1 }, new[] { 2, 2 } }, _level.Grid);
            CollectionAssert.IsEmpty(_level.Objects);
            CollectionAssert.AreEqual(new[] { 1, 2 }, _level.Solution.Select(item => item.CharacterId));
            Assert.AreEqual(3, _level.Characters.Count);
        }

        [Test]
        public void Resize_ObjectIsPartlyOutside_KeepsRestOfIt()
        {
            // Arrange
            _level.Objects[0].Cells = new[] { new[] { 1, 1 }, new[] { 2, 1 } };

            // Act
            LevelResizer.Resize(_level, 2);

            // Assert
            CollectionAssert.AreEqual(new[] { new[] { 1, 1 } }, _level.Objects[0].Cells);
        }

        // After it the grid is a correct square, also if it was not.
        [Test]
        public void Resize_BrokenGrid_MakesSquare()
        {
            // Arrange
            _level.Grid = new[] { new[] { 1 }, null, new[] { 2, 2, 2, 2 } };
            _level.Objects.Add(null);

            // Act
            LevelResizer.Resize(_level, 3);

            // Assert
            CollectionAssert.AreEqual(
                new[] { new[] { 1, 0, 0 }, new[] { 0, 0, 0 }, new[] { 2, 2, 2 } },
                _level.Grid);
        }

        [Test]
        public void Resize_SizeIsNotPositive_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelResizer.Resize(_level, 0));
        }
    }
}
