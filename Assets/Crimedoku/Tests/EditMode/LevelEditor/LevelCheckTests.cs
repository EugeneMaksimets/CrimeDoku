using System.Collections.Generic;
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

        // ---------- Solver ----------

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
            UniquenessResult result = UniquenessSolver.Solve(LevelCheck.Run(_level, ObjectTypes).Level);

            return SolverReport.CreateText(_level, result);
        }
    }
}
