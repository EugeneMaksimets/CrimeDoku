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
                    "1", "1\nsofa", "1\nsofa\n" + LevelMapView.FormatCharacter("3 boris"),
                    "2\n" + LevelMapView.FormatCharacter("2 anna"), "1", "1",
                    "2", "2\n" + LevelMapView.FormatCharacter("1 victor"), "1"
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
                    "2", "1\nsofa", "1\nsofa\n" + LevelMapView.FormatCharacter("3 boris"),
                    "2\n" + LevelMapView.FormatCharacter("2 anna"), "1", "1",
                    "2", "2\n" + LevelMapView.FormatCharacter("1 victor"), "1"
                },
                GetTexts(view));
        }

        // The author must find the characters among the objects at once.
        [Test]
        public void FormatCharacter_Name_IsBoldAndColoredInBrackets()
        {
            // Act
            string text = LevelMapView.FormatCharacter("3 boris");

            // Assert
            StringAssert.Contains("[3 boris]", text);
            StringAssert.Contains("<b>", text);
            StringAssert.Contains("<color=", text);
        }

        [Test]
        public void Show_Cells_UseRichText()
        {
            // Act
            List<Label> cells = CreateView().Query<Label>(className: LevelMapView.CellClass).ToList();

            // Assert
            Assert.IsTrue(cells.All(cell => cell.enableRichText));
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

        [Test]
        public void UpdateCells_Highlight_FramesOnlyTheseCellsInTheirColours()
        {
            // Arrange
            LevelMapView view = CreateView();

            // Act
            view.GetHighlight = (x, y) =>
            {
                if (x == 1 && y == 0)
                    return CellHighlight.OtherSolution;

                return x == 2 && y == 2 ? CellHighlight.PossibleCell : CellHighlight.None;
            };

            view.UpdateCells();

            // Assert
            // The cells go from the North: (2, 2) is the third cell, (1, 0) is the eighth.
            List<Label> cells = view.Query<Label>(className: LevelMapView.CellClass).ToList();

            Assert.AreEqual(2, cells.Count(cell => cell.style.borderTopWidth.value > 0f));
            Assert.AreEqual(LevelMapView.PossibleCellColor, cells[2].style.borderTopColor.value);
            Assert.AreEqual(LevelMapView.OtherSolutionColor, cells[7].style.borderTopColor.value);
        }

        [Test]
        public void FormatObject_CanStandOn_IsBoldGreen()
        {
            Assert.AreEqual("<b><color=#9CFF9C>sofa</color></b>", LevelMapView.FormatObject("sofa", true));
        }

        [Test]
        public void FormatObject_Blocked_IsBoldRed()
        {
            Assert.AreEqual("<b><color=#FF8A8A>table</color></b>", LevelMapView.FormatObject("table", false));
        }

        // An unknown type is a mistake in the file: no colour, so it does not look correct.
        [Test]
        public void FormatObject_UnknownType_IsPlain()
        {
            Assert.AreEqual("lamp", LevelMapView.FormatObject("lamp", null));
        }

        [Test]
        public void UpdateCells_CanStandOn_ColoursObjects()
        {
            // Arrange
            LevelMapView view = CreateView();

            // Act
            view.CanStandOn = typeId => typeId == "sofa" ? false : (bool?)null;
            view.UpdateCells();

            // Assert
            // The second cell of the North row has only the room and the sofa.
            Assert.AreEqual("1\n" + LevelMapView.FormatObject("sofa", false), GetTexts(view)[1]);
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
