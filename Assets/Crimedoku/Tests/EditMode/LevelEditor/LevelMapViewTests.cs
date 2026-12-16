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
    /// Colours, sizes and the mouse are not tested, they are easier to check in the window.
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
        public void Show_ValidLevel_ShowsCellsFromNorthToSouth()
        {
            // Act
            string[] texts = GetTexts(CreateView());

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
        public void Show_ShortRow_ShowsMissingCellAsEmpty()
        {
            // Arrange
            _level.Grid = new[] { new[] { 1, 1 }, new[] { 2 } };
            _level.Objects.Clear();

            // Act
            string[] texts = GetTexts(CreateView());

            // Assert
            CollectionAssert.AreEqual(new[] { "1", "1", "2", "" }, texts);
        }

        [Test]
        public void Show_GridWithoutRows_ShowsMessage()
        {
            _level.Grid = new int[0][];
            CollectionAssert.AreEqual(new[] { "The map is empty." }, GetTexts(CreateView()));
        }

        [Test]
        public void Show_SecondLevel_RemovesCellsOfFirst()
        {
            // Arrange
            LevelMapView view = CreateView();
            _level.Grid = new[] { new[] { 2 } };
            _level.Objects.Clear();

            // Act
            view.Show(new LevelMap(_level));

            // Assert
            CollectionAssert.AreEqual(new[] { "2" }, GetTexts(view));
        }

        [Test]
        public void Show_Null_ShowsNothing()
        {
            // Arrange
            LevelMapView view = CreateView();

            // Act
            view.Show(null);

            // Assert
            CollectionAssert.IsEmpty(GetTexts(view));
        }

        // The view must change only the cell (0, 2), the first one in the top row.
        [Test]
        public void UpdateCell_RoomWasChanged_ShowsNewRoom()
        {
            // Arrange
            LevelMap map = new LevelMap(_level);
            LevelMapView view = new LevelMapView();
            view.Show(map);
            map.SetRoomId(0, 2, 2);

            // Act
            view.UpdateCell(0, 2);

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "2", "1\nsofa", "1\nsofa",
                    "2", "1", "1",
                    "2", "2", "1"
                },
                GetTexts(view));
        }

        private LevelMapView CreateView()
        {
            LevelMapView view = new LevelMapView();
            view.Show(new LevelMap(_level));

            return view;
        }

        private static string[] GetTexts(VisualElement view)
        {
            return view.Query<Label>().ToList().Select(label => label.text).ToArray();
        }
    }
}
