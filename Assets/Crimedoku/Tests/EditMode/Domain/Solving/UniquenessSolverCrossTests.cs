using Crimedoku.Domain.Checking;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Solving
{
    /// <summary>
    /// Cross tests: UniquenessSolver together with LevelValidator, PuzzleResolver
    /// and the level's own Solution, on maps of every allowed size.
    /// The map is TestLevels.CreateLShapeLevel: room 2 is the L (0,0), (1,0), (0,1),
    /// room 1 is the rest; the victim (1) and suspect 2 are alone in the L.
    /// </summary>
    [TestFixture]
    public class UniquenessSolverCrossTests
    {
        private const int LShapeRoom = 2;
        private const int Suspect = 2;

        [Test]
        public void Solve_CorrectLevel_FindsOnlyLevelSolution(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            // Arrange
            // The default clues pin every suspect (FakeAtCellClue), the victim gets
            // the last free row and column.
            LevelData level = TestLevels.CreateLShapeLevel(size).Build();

            // First: the level is really correct, else the test proves nothing.
            LevelValidationResult validation = new LevelValidator().Validate(level);
            Assert.IsTrue(validation.IsValid, "Expected no errors, got:\n" + string.Join("\n", validation.Errors));

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.IsTrue(result.IsUnique);
            AssertSameCells(level.Solution, result.Solutions[0]);
        }

        [Test]
        public void Solve_CorrectLevel_ResolverFindsSameKillerAsOnLevelSolution(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            // Arrange
            LevelData level = TestLevels.CreateLShapeLevel(size).Build();
            PuzzleResolver.TryGetKiller(level, level.Solution, out int expectedKiller);

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.IsTrue(PuzzleResolver.TryGetKiller(level, result.Solutions[0], out int killerId));
            Assert.AreEqual(expectedKiller, killerId);
        }

        [Test]
        public void Solve_ContradictoryClues_FindsNoSolution(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            // Arrange
            // Suspect 2 gets two test clues, so it gets no default clue:
            // "in the L" and "not in the L" together.
            LevelData level = TestLevels.CreateLShapeLevel(size)
                .WithClue(new InRoomClue(Suspect, "clue.in", LShapeRoom))
                .WithClue(new NotInRoomClue(Suspect, "clue.not", LShapeRoom))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(0, result.Solutions.Count);
        }

        [Test]
        public void Solve_CluesSayNothing_FindsTwoCorrectSolutions(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            // Arrange
            // No WithSolution: LevelBuilder gives every suspect an always-true FakeClue.
            LevelData level = CreateLShapeMapWithoutSolution(size);

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(2, result.Solutions.Count);
            Assert.IsTrue(SolutionChecker.Check(level, result.Solutions[0]).IsSolved);
            Assert.IsTrue(SolutionChecker.Check(level, result.Solutions[1]).IsSolved);
        }

        [Test]
        public void Solve_CalledTwice_GivesSameSolutionsInSameOrder(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            // Arrange
            LevelData level = CreateLShapeMapWithoutSolution(size);

            // Act
            UniquenessResult first = UniquenessSolver.Solve(level);
            UniquenessResult second = UniquenessSolver.Solve(level);

            // Assert
            // The order of the search is fixed (stable sort, x then y), so the answer is too.
            Assert.AreEqual(first.Solutions.Count, second.Solutions.Count);
            for (int i = 0; i < first.Solutions.Count; i++)
                AssertSameCells(first.Solutions[i], second.Solutions[i]);
        }

        // ---------- Pruning ----------

        // Pruning does not change the answer, only the amount of work,
        // so this test counts how many times a clue was evaluated.
        // Suspect 2 is pinned in the L, suspect 3 is "not in the L", and suspect 2 says
        // "in one room with 3". Alone (3 in the hand) this clue is Unknown, so
        // CandidateCells keeps the cell. It becomes Violated as soon as 3 is placed:
        // with pruning every branch stops right there, without it the search
        // goes down to the last character in every branch.
        [Test]
        public void Solve_ClueViolatedEarly_BranchesAreCutAtOnce()
        {
            // Arrange
            const int size = 6;
            CountingClue sameRoom = new CountingClue(new SameRoomAsClue(Suspect, "clue.same", 3));
            LevelData level = new LevelBuilder(size, size)
                .WithRoom(LShapeRoom, (0, 0), (1, 0), (0, 1))
                .WithBackgroundRoom(1)
                .WithClue(new FakeAtCellClue(Suspect, "clue.at", new GridPosition(0, 1)))
                .WithClue(sameRoom)
                .WithClue(new NotInRoomClue(3, "clue.not", LShapeRoom))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(0, result.Solutions.Count);
            // With pruning: 36 cells in CandidateCells + 1 check after suspect 2
            // + one check per cell of suspect 3 (about 25) = about 60.
            // Without pruning it is thousands.
            Assert.Less(sameRoom.EvaluateCount, 100);
        }

        // The early check of the victim's room (CanVictimStillHaveCompany).
        // The clues say nothing, so the victim goes first, to (0, 0) in the corner
        // of the L: the other two L cells are in its row and column, so nobody can
        // ever join it. With the early check this branch dies at once; without it
        // VictimAlone is seen only when everybody is placed, after the whole subtree.
        // The counting clue of suspect 2 shows how many placements were checked.
        [Test]
        public void Solve_VictimCanNotGetCompany_BranchIsCutAtOnce()
        {
            // Arrange
            const int size = 6;
            CountingClue counted = new CountingClue(new FakeClue(Suspect, "clue.counted"));
            LevelData level = new LevelBuilder(size, size)
                .WithRoom(LShapeRoom, (0, 0), (1, 0), (0, 1))
                .WithBackgroundRoom(1)
                .WithClue(counted)
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(2, result.Solutions.Count);
            // With the check: 36 cells in CandidateCells + a few checks = about 50.
            // Without it: more than 30 000.
            Assert.Less(counted.EvaluateCount, 200);
        }

        // ---------- Helpers ----------

        private static LevelData CreateLShapeMapWithoutSolution(int size)
        {
            return new LevelBuilder(size, size)
                .WithRoom(LShapeRoom, (0, 0), (1, 0), (0, 1))
                .WithBackgroundRoom(1)
                .Build();
        }

        private static void AssertSameCells(Solution expected, Solution actual)
        {
            CollectionAssert.AreEqual(expected.CharacterIds, actual.CharacterIds);
            foreach (int id in expected.CharacterIds)
            {
                expected.TryGetPosition(id, out GridPosition expectedCell);
                actual.TryGetPosition(id, out GridPosition actualCell);
                Assert.AreEqual(expectedCell, actualCell, $"character {id}");
            }
        }
    }
}
