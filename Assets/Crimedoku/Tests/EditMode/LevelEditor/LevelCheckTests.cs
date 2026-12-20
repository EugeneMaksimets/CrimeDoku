using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Solving;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelCheck (the problems of a level as texts)
    /// and SolverReport (the answer of the solver as a text).
    /// </summary>
    [TestFixture]
    public class LevelCheckTests
    {
        private static readonly IReadOnlyDictionary<string, MapObjectType> ObjectTypes =
            new Dictionary<string, MapObjectType> { ["sofa"] = new MapObjectType("sofa", true) };

        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        [Test]
        public void Run_ValidLevel_HasNoProblems()
        {
            // Act
            LevelCheck check = LevelCheck.Run(_level, ObjectTypes);

            // Assert
            Assert.IsTrue(check.IsValid);
            CollectionAssert.IsEmpty(check.Problems);
        }

        // Clue 0 is "character 2 is in room 2". In room 1 it is false.
        [Test]
        public void Run_FalseClue_ProblemNamesCharacterAndType()
        {
            // Arrange
            _level.Clues[0].RoomId = 1;

            // Act
            LevelCheck check = LevelCheck.Run(_level, ObjectTypes);

            // Assert
            Assert.IsFalse(check.IsValid);
            Assert.IsNotNull(check.Level);
            CollectionAssert.AreEqual(
                new[] { "Clue 0 is false for the level solution. (2 anna: inRoom)" },
                check.Problems);
        }

        // The mapper stops at the first mistake, so there is one problem and no level.
        [Test]
        public void Run_EmptyName_HasOneProblemAndNoLevel()
        {
            // Arrange
            _level.Characters[0].NameKey = "";

            // Act
            LevelCheck check = LevelCheck.Run(_level, ObjectTypes);

            // Assert
            Assert.IsFalse(check.IsValid);
            Assert.IsNull(check.Level);
            Assert.AreEqual(1, check.Problems.Count);
            StringAssert.Contains("characters[0]", check.Problems[0]);
            Assert.IsNull(check.CountPossibleCells(2));
        }

        // Character 3: on the sofa, alone, in a corner of the map = only (2, 2).
        [Test]
        public void CountPossibleCells_StartingCharacter_IsOne()
        {
            Assert.AreEqual(1, LevelCheck.Run(_level, ObjectTypes).CountPossibleCells(3));
        }

        [Test]
        public void FindPossibleCells_StartingCharacter_IsItsCell()
        {
            IReadOnlyList<GridPosition> cells = LevelCheck.Run(_level, ObjectTypes).FindPossibleCells(3);

            CollectionAssert.AreEqual(new[] { new GridPosition(2, 2) }, cells);
        }

        // The game can not read a character without a name, so nobody knows the cells.
        [Test]
        public void FindPossibleCells_LevelCanNotBeRead_IsEmpty()
        {
            // Arrange
            _level.Characters[0].NameKey = "";

            // Act
            IReadOnlyList<GridPosition> cells = LevelCheck.Run(_level, ObjectTypes).FindPossibleCells(3);

            // Assert
            CollectionAssert.IsEmpty(cells);
        }

        // ---------- Solver ----------

        [Test]
        public void FindDifferentCells_OneSolution_IsEmpty()
        {
            CollectionAssert.IsEmpty(SolverReport.FindDifferentCells(SolveResult()));
        }

        // Anna and Victor change places: (0, 1) and (1, 0). Boris stays, so his cell has no frame.
        [Test]
        public void FindDifferentCells_TwoSolutions_AreCellsOfCharactersThatMove()
        {
            // Arrange
            _level.Clues.RemoveAll(clue => clue.CharacterId == 2 && clue.Type == "mapSide");

            // Act
            IReadOnlyList<GridPosition> cells = SolverReport.FindDifferentCells(SolveResult());

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { new GridPosition(0, 1), new GridPosition(1, 0) },
                cells.Distinct());
        }

        [Test]
        public void CreateStatusText_OneSolution_HasCheckMark()
        {
            Assert.AreEqual("1 solution \u2713", LevelCheckView.CreateStatusText(SolveResult()));
        }

        [Test]
        public void CreateStatusText_TwoSolutions_HasCross()
        {
            // Arrange
            _level.Clues.RemoveAll(clue => clue.CharacterId == 2 && clue.Type == "mapSide");

            // Act & Assert
            Assert.AreEqual("2+ solutions \u2717", LevelCheckView.CreateStatusText(SolveResult()));
        }

        [Test]
        public void CreateStatusText_NoSolution_HasCross()
        {
            // Arrange
            _level.Clues[0].RoomId = 1;
            _level.Clues.Add(new ClueDto { Type = "inRoom", CharacterId = 2, RoomId = 2 });

            // Act & Assert
            Assert.AreEqual("No solution \u2717", LevelCheckView.CreateStatusText(SolveResult()));
        }

        [Test]
        public void SolverReport_OneSolution_LevelIsReady()
        {
            StringAssert.Contains("exactly one solution", Solve());
        }

        // Without "mapSide West" character 2 can be in other cells of room 2.
        [Test]
        public void SolverReport_TwoSolutions_NamesOnlyCharactersThatMove()
        {
            // Arrange
            _level.Clues.RemoveAll(clue => clue.CharacterId == 2 && clue.Type == "mapSide");

            // Act
            string text = Solve();

            // Assert
            StringAssert.Contains("more than one solution", text);
            StringAssert.Contains("2 anna: (0, 1) or (1, 0)", text);
            StringAssert.DoesNotContain("boris", text);
        }

        [Test]
        public void SolverReport_ContradictoryClues_SaysNoSolution()
        {
            // Arrange
            _level.Clues[0].RoomId = 1;
            _level.Clues.Add(new ClueDto { Type = "inRoom", CharacterId = 2, RoomId = 2 });

            // Act & Assert
            StringAssert.Contains("no solution", Solve());
        }

        private string Solve()
        {
            return SolverReport.CreateText(_level, SolveResult());
        }

        private UniquenessResult SolveResult()
        {
            return UniquenessSolver.Solve(LevelCheck.Run(_level, ObjectTypes).Level);
        }
    }
}
