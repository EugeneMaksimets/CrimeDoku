using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelMapView: the right text in the right place.
    /// Colours and sizes are not tested, they are easier to check by eye.
    /// </summary>
    [TestFixture]
    public class LevelMapViewTests
    {
        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        // The labels go row by row from the top, so the first three are the North.
        [Test]
        public void Constructor_ValidLevel_ShowsCellsFromNorthToSouth()
        {
            // Act
            string[] texts = GetTexts(new LevelMapView(_level));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "1", "1\nsofa", "1\nsofa",
                    "2", "1", "1",
                    "2", "2", "1"
                },
                texts);
        }

        [Test]
        public void Constructor_ShortRow_ShowsMissingCellAsEmpty()
        {
            // Arrange
            _level.Grid = new[] { new[] { 1, 1 }, new[] { 2 } };
            _level.Objects.Clear();

            // Act
            string[] texts = GetTexts(new LevelMapView(_level));

            // Assert
            CollectionAssert.AreEqual(new[] { "1", "1", "2", "" }, texts);
        }

        [Test]
        public void Constructor_GridWithoutRows_ShowsMessage()
        {
            _level.Grid = new int[0][];
            CollectionAssert.AreEqual(new[] { "The map is empty." }, GetTexts(new LevelMapView(_level)));
        }

        private static string[] GetTexts(VisualElement view)
        {
            return view.Query<Label>().ToList().Select(label => label.text).ToArray();
        }
    }
}
