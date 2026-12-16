using System.Collections.Generic;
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

        // [3 boris] is the character that stands there in the solution.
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
                    "1", "1\nsofa", "1\nsofa\n[3 boris]",
                    "2\n[2 anna]", "1", "1",
                    "2", "2\n[1 victor]", "1"
                },
                texts);
        }

        [Test]
        public void Show_ShortRow_ShowsMissingCellAsEmpty()
        {
            // Arrange
            _level.Grid = new[] { new[] { 1, 1 }, new[] { 2 } };
            _level.Objects.Clear();
            _level.Solution.Clear();

            // Act
            string[] texts = GetTexts(CreateView());

            // Assert
            CollectionAssert.AreEqual(new[] { "1", "1", "2", "" }, texts);
        }

        [Test]
        public void Show_GridWithoutRows_ShowsMessage()
        {
            _level.Grid = new int[0][];
            Assert.AreEqual("The map is empty.", CreateView().Q<Label>().text);
        }

        [Test]
        public void Show_SecondLevel_RemovesCellsOfFirst()
        {
            // Arrange
            LevelMapView view = CreateView();
            _level.Grid = new[] { new[] { 2 } };
            _level.Objects.Clear();
            _level.Solution.Clear();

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

        // The cell (0, 2) is the first one in the top row.
        [Test]
        public void UpdateCells_RoomWasChanged_ShowsNewRoom()
        {
            // Arrange
            LevelMap map = new LevelMap(_level);
            LevelMapView view = new LevelMapView();
            view.Show(map);
            map.SetRoomId(0, 2, 2);

            // Act
            view.UpdateCells();

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "2", "1\nsofa", "1\nsofa\n[3 boris]",
                    "2\n[2 anna]", "1", "1",
                    "2", "2\n[1 victor]", "1"
                },
                GetTexts(view));
        }

        [Test]
        public void UpdateCells_HasCross_ShowsItOnlyInTheseCells()
        {
            // Arrange
            LevelMapView view = CreateView();

            // Act
            view.HasCross = (x, y) => x == 1 && y == 0;
            view.UpdateCells();

            // Assert
            // The cells go from the North, so (1, 0) is the second cell of the last row.
            List<bool> crosses = view.Query<CrossView>().ToList()
                .Select(cross => cross.style.display == DisplayStyle.Flex)
                .ToList();

            Assert.AreEqual(9, crosses.Count);
            Assert.AreEqual(1, crosses.Count(isVisible => isVisible));
            Assert.IsTrue(crosses[7]);
        }

        private LevelMapView CreateView()
        {
            LevelMapView view = new LevelMapView();
            view.Show(new LevelMap(_level));

            return view;
        }

        private static string[] GetTexts(VisualElement view)
        {
            // Without the numbers of rows and columns.
            return view.Query<Label>(className: LevelMapView.CellClass).ToList().Select(label => label.text).ToArray();
        }
    }
}
