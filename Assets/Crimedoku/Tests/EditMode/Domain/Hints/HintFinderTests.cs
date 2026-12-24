using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Checking;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Hints;
using Crimedoku.Domain.Level;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Hints
{
    /// <summary>
    /// Tests for HintFinder. The map (row y = 0 is at the bottom, [character] = solution):
    ///
    ///     y=2   1   1  [3]
    ///     y=1  [2]  1   1
    ///     y=0   2  [1]  1
    ///         x=0 x=1 x=2
    ///
    /// Room 2 is the L (0,0), (1,0), (0,1), room 1 is the rest.
    /// Character 1 is the victim. Suspect 2 has an always-true FakeClue (not starting),
    /// suspect 3 has FakeAtCellClue "exactly on (2,2)": the only starting character.
    /// So the starting one is not the first suspect, and the tests can tell them apart.
    /// The victim is first in level.Characters, but its hint must always come last,
    /// so the tests also check that the order of the level does not bring it forward.
    /// The player's placement is made as a Solution: it is just "id -> cell"
    /// (ICharacterPositions), the same as PlacementState for HintFinder.
    /// </summary>
    [TestFixture]
    public class HintFinderTests
    {
        private const int Victim = 1;
        private const int Anna = 2;
        private const int Boris = 3;

        private static readonly GridPosition VictimCell = new GridPosition(1, 0);
        private static readonly GridPosition AnnaCell = new GridPosition(0, 1);
        private static readonly GridPosition BorisCell = new GridPosition(2, 2);

        // ---------- Arguments ----------

        [Test]
        public void Find_NullLevel_ThrowsArgumentNullException()
        {
            // Act
            var exception = Assert.Throws<ArgumentNullException>(() => HintFinder.Find(null, Placement()));

            // Assert
            Assert.AreEqual("level", exception.ParamName);
        }

        [Test]
        public void Find_NullPositions_ThrowsArgumentNullException()
        {
            // Act
            var exception = Assert.Throws<ArgumentNullException>(() => HintFinder.Find(CreateLevel(), null));

            // Assert
            Assert.AreEqual("positions", exception.ParamName);
        }

        // ---------- Priority 1: a character on a wrong cell ----------

        [Test]
        public void Find_OneCharacterWrong_ReturnsWrongPlaceWithBothCells()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(level, Placement((Anna, 2, 0)));

            // Assert
            Assert.AreEqual(HintKind.WrongPlace, hint.Kind);
            Assert.AreEqual(Anna, hint.CharacterId);
            Assert.AreEqual(new GridPosition(2, 0), hint.CurrentPosition);
            Assert.AreEqual(AnnaCell, hint.CorrectPosition);
        }

        [Test]
        public void Find_TwoCharactersWrong_ReturnsFirstInLevelOrder()
        {
            // Arrange
            // Boris is checked after Anna in level.Characters, even if he is first here.
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(level, Placement((Boris, 0, 0), (Anna, 2, 1)));

            // Assert
            Assert.AreEqual(HintKind.WrongPlace, hint.Kind);
            Assert.AreEqual(Anna, hint.CharacterId);
        }

        [Test]
        public void Find_WrongCharacterAndOthersInHand_WrongPlaceGoesFirst()
        {
            // Arrange
            // Boris (the starting one) is in the hand, but Anna stands wrong:
            // the mistake is more important than a new character.
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(level, Placement((Anna, 1, 1)));

            // Assert
            Assert.AreEqual(HintKind.WrongPlace, hint.Kind);
            Assert.AreEqual(Anna, hint.CharacterId);
        }

        // The victim stands wrong and is first in the order, but Anna's mistake comes first.
        [Test]
        public void Find_VictimAndSuspectWrong_ReturnsWrongPlaceForSuspect()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(level, Placement((Victim, 0, 0), (Anna, 2, 0)));

            // Assert
            Assert.AreEqual(HintKind.WrongPlace, hint.Kind);
            Assert.AreEqual(Anna, hint.CharacterId);
        }

        // A wrong victim is not told while a suspect is still in the hand:
        // the hint would show the cell of the victim too early.
        [Test]
        public void Find_VictimWrongAndSuspectsInHand_ReturnsStartingSuspect()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(level, Placement((Victim, 0, 0)));

            // Assert
            Assert.AreEqual(HintKind.PlaceFromHand, hint.Kind);
            Assert.AreEqual(Boris, hint.CharacterId);
        }

        // ---------- Priority 2: the starting character ----------

        [Test]
        public void Find_NobodyPlaced_ReturnsStartingCharacterNotFirstInOrder()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(level, Placement());

            // Assert
            Assert.AreEqual(HintKind.PlaceFromHand, hint.Kind);
            Assert.AreEqual(Boris, hint.CharacterId);
            Assert.AreEqual(BorisCell, hint.CorrectPosition);
            Assert.IsNull(hint.CurrentPosition);
        }

        [Test]
        public void Find_OthersPlacedCorrectly_StartingCharacterStillFirst()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(level, Placement((Anna, AnnaCell.X, AnnaCell.Y)));

            // Assert
            Assert.AreEqual(HintKind.PlaceFromHand, hint.Kind);
            Assert.AreEqual(Boris, hint.CharacterId);
        }

        [Test]
        public void Find_VictimHasOneCell_IsNotStartingCharacter()
        {
            // Arrange
            // A broken level: the victim has a clue (rule 17 forbids it) that leaves
            // one cell. The victim is first in level.Characters, but only suspects
            // can be starting ones, so the hint is still about Boris.
            LevelData level = TestLevels.CreateLShapeLevel(3)
                .WithClue(new FakeAtCellClue(Victim, VictimCell))
                .WithClue(new FakeClue(Anna, "clue.anna"))
                .WithClue(new FakeAtCellClue(Boris, BorisCell))
                .WithoutDefaultClues()
                .Build();

            // Act
            Hint hint = HintFinder.Find(level, Placement());

            // Assert
            Assert.AreEqual(Boris, hint.CharacterId);
        }

        // ---------- Priority 3: the first character in the hand ----------

        [Test]
        public void Find_StartingCharacterPlaced_ReturnsFirstSuspectInHand()
        {
            // Arrange
            // Boris is placed correctly. The victim is first in level.Characters
            // and is in the hand too, but a suspect is still left, so it is Anna.
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(level, Placement((Boris, BorisCell.X, BorisCell.Y)));

            // Assert
            Assert.AreEqual(HintKind.PlaceFromHand, hint.Kind);
            Assert.AreEqual(Anna, hint.CharacterId);
            Assert.AreEqual(AnnaCell, hint.CorrectPosition);
        }

        [Test]
        public void Find_OnlyLastCharacterInHand_ReturnsIt()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(
                level,
                Placement((Victim, VictimCell.X, VictimCell.Y), (Boris, BorisCell.X, BorisCell.Y)));

            // Assert
            Assert.AreEqual(HintKind.PlaceFromHand, hint.Kind);
            Assert.AreEqual(Anna, hint.CharacterId);
            Assert.AreEqual(AnnaCell, hint.CorrectPosition);
        }

        [Test]
        public void Find_NoStartingCharacter_ReturnsFirstSuspectInHand()
        {
            // Arrange
            // Both suspects have always-true clues: nobody has exactly one cell.
            LevelData level = TestLevels.CreateLShapeLevel(3)
                .WithClue(new FakeClue(Anna, "clue.anna"))
                .WithClue(new FakeClue(Boris, "clue.boris"))
                .WithoutDefaultClues()
                .Build();

            // Act
            Hint hint = HintFinder.Find(level, Placement());

            // Assert
            Assert.AreEqual(HintKind.PlaceFromHand, hint.Kind);
            Assert.AreEqual(Anna, hint.CharacterId);
        }

        // ---------- Priority 4: the victim, the last hint ----------

        [Test]
        public void Find_OnlyVictimInHand_ReturnsVictim()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(
                level,
                Placement((Anna, AnnaCell.X, AnnaCell.Y), (Boris, BorisCell.X, BorisCell.Y)));

            // Assert
            Assert.AreEqual(HintKind.PlaceFromHand, hint.Kind);
            Assert.AreEqual(Victim, hint.CharacterId);
            Assert.AreEqual(VictimCell, hint.CorrectPosition);
        }

        [Test]
        public void Find_SuspectsRightAndVictimWrong_ReturnsWrongPlaceForVictim()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(
                level,
                Placement((Victim, 0, 0), (Anna, AnnaCell.X, AnnaCell.Y), (Boris, BorisCell.X, BorisCell.Y)));

            // Assert
            Assert.AreEqual(HintKind.WrongPlace, hint.Kind);
            Assert.AreEqual(Victim, hint.CharacterId);
            Assert.AreEqual(new GridPosition(0, 0), hint.CurrentPosition);
            Assert.AreEqual(VictimCell, hint.CorrectPosition);
        }

        // ---------- Nothing to tell ----------

        [Test]
        public void Find_EverybodyCorrect_ReturnsNone()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            Hint hint = HintFinder.Find(level, level.Solution);

            // Assert
            Assert.AreEqual(HintKind.None, hint.Kind);
        }

        // ---------- Broken levels: no exception ----------

        [Test]
        public void Find_EmptySolution_ReturnsNone()
        {
            // Arrange
            // No WithSolution: nobody has a correct cell, nothing to compare with.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(2, (0, 0), (1, 0), (0, 1))
                .WithBackgroundRoom(1)
                .Build();

            // Act
            Hint hint = HintFinder.Find(level, Placement((Anna, 2, 2)));

            // Assert
            Assert.AreEqual(HintKind.None, hint.Kind);
        }

        [Test]
        public void Find_CharacterWithoutSolutionCell_IsSkipped()
        {
            // Arrange
            // Anna has no cell in the solution: she is skipped, the hint is about Boris.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(2, (0, 0), (1, 0), (0, 1))
                .WithBackgroundRoom(1)
                .WithSolution((Victim, 1, 0), (Boris, 2, 2))
                .Build();

            // Act
            Hint hint = HintFinder.Find(level, Placement((Anna, 2, 0), (Boris, 0, 2)));

            // Assert
            Assert.AreEqual(HintKind.WrongPlace, hint.Kind);
            Assert.AreEqual(Boris, hint.CharacterId);
        }

        // ---------- Cross test ----------

        // A player who only follows hints: from an empty board, one hint = one move.
        // After N hints everybody stands right, SolutionChecker says "solved",
        // and the next hint is None. The victim is the very last move.
        [Test]
        public void Find_FollowHintsFromEmptyBoard_SolvesLevel(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            // Arrange
            LevelData level = TestLevels.CreateLShapeLevel(size).Build();
            Dictionary<int, GridPosition> board = new Dictionary<int, GridPosition>();

            // Act
            for (int move = 0; move < size; move++)
            {
                Hint hint = HintFinder.Find(level, new Solution(board));
                Assert.AreEqual(HintKind.PlaceFromHand, hint.Kind, $"move {move}");

                bool isVictim = level.Characters.Single(c => c.Id == hint.CharacterId).Role == CharacterRole.Victim;
                Assert.AreEqual(move == size - 1, isVictim, $"move {move}");

                board.Add(hint.CharacterId, hint.CorrectPosition);
            }

            // Assert
            Solution finalBoard = new Solution(board);
            Assert.IsTrue(SolutionChecker.Check(level, finalBoard).IsSolved);
            Assert.AreEqual(HintKind.None, HintFinder.Find(level, finalBoard).Kind);
        }

        // ---------- Helpers ----------

        // The map from the summary at the top.
        private static LevelData CreateLevel()
        {
            return TestLevels.CreateLShapeLevel(3)
                .WithClue(new FakeClue(Anna, "clue.anna"))
                .WithClue(new FakeAtCellClue(Boris, BorisCell))
                .WithoutDefaultClues()
                .Build();
        }

        // The player's placement: "id -> cell" for the characters on the map,
        // everybody else is in the hand.
        private static ICharacterPositions Placement(params (int id, int x, int y)[] entries)
        {
            Dictionary<int, GridPosition> cells = new Dictionary<int, GridPosition>();
            foreach ((int id, int x, int y) in entries)
                cells.Add(id, new GridPosition(x, y));

            return new Solution(cells);
        }
    }
}
