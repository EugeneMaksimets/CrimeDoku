using System;
using System.Threading;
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
    /// Tests for UniquenessSolver. Most tests use this map (row y = 0 is at the bottom):
    ///
    ///     y=2   K L L
    ///     y=1   K L L
    ///     y=0   K K L
    ///         x=0 1 2
    ///
    /// K = kitchen (room 2), L = living room (room 1).
    /// Characters: 1 is the victim, 2 and 3 are suspects (the default cast).
    /// FakeAtCellClue ("stood exactly here") pins a suspect to one cell.
    /// The tests turn off the default clues of LevelBuilder to know every clue.
    /// </summary>
    [TestFixture]
    public class UniquenessSolverTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;
        private const int Victim = 1;
        private const int Anna = 2;
        private const int Boris = 3;

        // ---------- Arguments ----------

        [Test]
        public void Solve_NullLevel_ThrowsArgumentNullException()
        {
            // Act
            var exception = Assert.Throws<ArgumentNullException>(() => UniquenessSolver.Solve(null));

            // Assert
            Assert.AreEqual("level", exception.ParamName);
        }

        // The level editor stops the solver this way when the author changes the level.
        [Test]
        public void Solve_TokenIsCancelled_ThrowsOperationCanceledException()
        {
            // Arrange
            LevelData level = CreateMap().Build();

            // Act & Assert
            Assert.Throws<OperationCanceledException>(
                () => UniquenessSolver.Solve(level, new CancellationToken(true)));
        }

        // ---------- One solution ----------

        [Test]
        public void Solve_BothSuspectsPinned_FindsOneSolutionEqualToLevelSolution()
        {
            // Arrange
            // Anna (0,1) and Boris (2,2) leave row 0 and column 1: the victim gets (1,0),
            // a kitchen cell with Anna. Exactly 2 people in the victim's room.
            LevelData level = CreateMap()
                .WithClue(new FakeAtCellClue(Anna, new GridPosition(0, 1)))
                .WithClue(new FakeAtCellClue(Boris, new GridPosition(2, 2)))
                .WithSolution((Victim, 1, 0), (Anna, 0, 1), (Boris, 2, 2))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.IsTrue(result.IsUnique);
            AssertSameCells(level.Solution, result.Solutions[0]);
        }

        // ---------- Two solutions ----------

        [Test]
        public void Solve_CluesSayNothing_StopsAtTwoSolutions()
        {
            // Arrange
            // FakeClue is always Satisfied: many placements are correct, the solver
            // must stop at the second one.
            LevelData level = CreateMap()
                .WithClue(new FakeClue(Anna, "clue"))
                .WithClue(new FakeClue(Boris, "clue"))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(2, result.Solutions.Count);
            Assert.IsFalse(result.IsUnique);
        }

        [Test]
        public void Solve_TwoSolutions_AreDifferentAndBothCorrect()
        {
            // Arrange
            LevelData level = CreateMap()
                .WithClue(new FakeClue(Anna, "clue"))
                .WithClue(new FakeClue(Boris, "clue"))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            // Two snapshots of one SearchPositions: if CreateSolution did not copy,
            // both would be the same placement.
            Assert.IsFalse(HaveSameCells(result.Solutions[0], result.Solutions[1]));
            Assert.IsTrue(SolutionChecker.Check(level, result.Solutions[0]).IsSolved);
            Assert.IsTrue(SolutionChecker.Check(level, result.Solutions[1]).IsSolved);
        }

        // ---------- No solution ----------

        [Test]
        public void Solve_ContradictoryClues_ReturnsNoSolutions()
        {
            // Arrange
            LevelData level = CreateMap()
                .WithClue(new InRoomClue(Anna, Kitchen))
                .WithClue(new NotInRoomClue(Anna, Kitchen))
                .WithClue(new FakeClue(Boris, "clue"))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(0, result.Solutions.Count);
            Assert.IsFalse(result.IsUnique);
        }

        [Test]
        public void Solve_OnlyPlacementLeavesVictimAlone_ReturnsNoSolutions()
        {
            // Arrange
            // Anna is pinned to (2,2). Boris is not in the kitchen, so in rows 0-1
            // and columns 0-1 he can only take (1,1). The victim gets (0,0): alone
            // in the kitchen. The clues and the lines allow this placement,
            // only the victim's room rule (through SolutionChecker) throws it away.
            LevelData level = CreateMap()
                .WithClue(new FakeAtCellClue(Anna, new GridPosition(2, 2)))
                .WithClue(new NotInRoomClue(Boris, Kitchen))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(0, result.Solutions.Count);
        }

        // ---------- Broken levels: no exception ----------

        [Test]
        public void Solve_NotSquareGrid_ReturnsNoSolutions()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 4)
                .WithBackgroundRoom(LivingRoom)
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(0, result.Solutions.Count);
        }

        [Test]
        public void Solve_DuplicateCharacterId_ReturnsNoSolutions()
        {
            // Arrange
            LevelData level = CreateMap()
                .WithCharacters(TestCharacters.CreateVictim(Victim), TestCharacters.Create(Anna), TestCharacters.Create(Anna))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(0, result.Solutions.Count);
        }

        [Test]
        public void Solve_MoreCharactersThanRows_ReturnsNoSolutions()
        {
            // Arrange
            // 4 characters on a 3x3 map: the last one never finds a free row.
            LevelData level = CreateMap()
                .WithCharacters(TestCharacters.CreateCast(4))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(0, result.Solutions.Count);
        }

        [Test]
        public void Solve_FewerCharactersThanRows_DoesNotThrow()
        {
            // Arrange
            // 2 characters on a 3x3 map: an empty row is not a rule of SolutionChecker,
            // so solutions can be found. LevelValidator reports WrongCharacterCount.
            LevelData level = CreateMap()
                .WithCharacters(TestCharacters.CreateCast(2))
                .Build();

            // Act + Assert
            Assert.DoesNotThrow(() => UniquenessSolver.Solve(level));
        }

        [Test]
        public void Solve_LevelWithoutVictim_ReturnsNoSolutions()
        {
            // Arrange
            // Without a victim the victim's room is never Satisfied, so nothing is solved.
            LevelData level = CreateMap()
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3))
                .Build();

            // Act
            UniquenessResult result = UniquenessSolver.Solve(level);

            // Assert
            Assert.AreEqual(0, result.Solutions.Count);
        }

        [Test]
        public void Solve_VictimCanStandOnCellWithoutRoom_DoesNotThrow()
        {
            // Arrange
            // The left column has no room (a broken map, LevelValidator reports it).
            // The victim has no clues and goes first, so (0, 0) is its first try.
            // SolutionChecker adds no violation for a victim there, so the early
            // victim's room check must handle it itself: RoomHeadcount throws for NoRoom.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (1, 0), (2, 0), (1, 1))
                .WithRoom(LivingRoom, (2, 1), (2, 2), (1, 2))
                .WithClue(new FakeClue(Anna, "clue"))
                .WithClue(new FakeClue(Boris, "clue"))
                .WithoutDefaultClues()
                .Build();

            // Act
            UniquenessResult result = null;
            Assert.DoesNotThrow(() => result = UniquenessSolver.Solve(level));

            // Assert
            // A victim without a room is never "Satisfied", so no solution
            // has the victim in the left column.
            foreach (Solution solution in result.Solutions)
            {
                solution.TryGetPosition(Victim, out GridPosition victimCell);
                Assert.AreNotEqual(0, victimCell.X);
            }
        }

        // ---------- Helpers ----------

        // The map from the summary at the top, without default clues.
        private static LevelBuilder CreateMap()
        {
            return new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0), (1, 0), (0, 1))
                .WithBackgroundRoom(LivingRoom)
                .WithoutDefaultClues();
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

        private static bool HaveSameCells(Solution first, Solution second)
        {
            foreach (int id in first.CharacterIds)
            {
                first.TryGetPosition(id, out GridPosition firstCell);
                if (!second.TryGetPosition(id, out GridPosition secondCell) || firstCell != secondCell)
                    return false;
            }

            return first.CharacterIds.Count == second.CharacterIds.Count;
        }
    }
}
