using System;
using System.Collections.Generic;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Solving
{
    /// <summary>
    /// Tests for CandidateCells: cells where a character can stand by its own clues.
    /// The map (row y = 0 is at the bottom):
    ///
    ///     y=2   K L L
    ///     y=1   K L L
    ///     y=0   K L L
    ///         x=0 1 2
    ///
    /// K = kitchen (room 2), L = living room (room 1).
    /// Rule 18 of LevelValidator uses the same helper, so its tests check it too.
    /// </summary>
    [TestFixture]
    public class CandidateCellsTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;
        private const int Anna = 2;
        private const int Boris = 3;

        // ---------- Arguments ----------

        [Test]
        public void Find_NullLevel_ThrowsArgumentNullException()
        {
            // Act
            var exception = Assert.Throws<ArgumentNullException>(
                () => CandidateCells.Find(null, Anna, new List<Clue>()));

            // Assert
            Assert.AreEqual("level", exception.ParamName);
        }

        [Test]
        public void Find_NullClues_ThrowsArgumentNullException()
        {
            // Act
            var exception = Assert.Throws<ArgumentNullException>(
                () => CandidateCells.Find(CreateLevel(), Anna, null));

            // Assert
            Assert.AreEqual("clues", exception.ParamName);
        }

        // ---------- Cells ----------

        [Test]
        public void Find_NoClues_ReturnsAllCellsInOrder()
        {
            // Act
            IReadOnlyList<GridPosition> cells = CandidateCells.Find(CreateLevel(), Anna, new List<Clue>());

            // Assert
            // x in the outer loop, y in the inner one.
            CollectionAssert.AreEqual(
                new[]
                {
                    new GridPosition(0, 0), new GridPosition(0, 1), new GridPosition(0, 2),
                    new GridPosition(1, 0), new GridPosition(1, 1), new GridPosition(1, 2),
                    new GridPosition(2, 0), new GridPosition(2, 1), new GridPosition(2, 2),
                },
                cells);
        }

        [Test]
        public void Find_InRoomClue_ReturnsOnlyCellsOfRoom()
        {
            // Arrange
            Clue[] clues = { new InRoomClue(Anna, "clue", Kitchen) };

            // Act
            IReadOnlyList<GridPosition> cells = CandidateCells.Find(CreateLevel(), Anna, clues);

            // Assert
            CollectionAssert.AreEqual(
                new[] { new GridPosition(0, 0), new GridPosition(0, 1), new GridPosition(0, 2) },
                cells);
        }

        [Test]
        public void Find_BlockedCell_IsSkippedEvenWithoutClues()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBlockedCell(LivingRoom, (1, 1))
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(LivingRoom)
                .Build();

            // Act
            IReadOnlyList<GridPosition> cells = CandidateCells.Find(level, Anna, new List<Clue>());

            // Assert
            Assert.AreEqual(8, cells.Count);
            CollectionAssert.DoesNotContain(cells, new GridPosition(1, 1));
        }

        [Test]
        public void Find_ClueIsUnknown_DoesNotRemoveCells()
        {
            // Arrange
            // Boris is in the hand, so "in one room with Boris" says Unknown everywhere.
            Clue[] clues = { new SameRoomAsClue(Anna, "clue", Boris) };

            // Act
            IReadOnlyList<GridPosition> cells = CandidateCells.Find(CreateLevel(), Anna, clues);

            // Assert
            Assert.AreEqual(9, cells.Count);
        }

        [Test]
        public void Find_TwoClues_ReturnsCellsWhereBothArePossible()
        {
            // Arrange
            // "In the kitchen" + "in a corner of the map": the two kitchen corners.
            Clue[] clues =
            {
                new InRoomClue(Anna, "clue", Kitchen),
                new MapCornerClue(Anna, "clue"),
            };

            // Act
            IReadOnlyList<GridPosition> cells = CandidateCells.Find(CreateLevel(), Anna, clues);

            // Assert
            CollectionAssert.AreEqual(new[] { new GridPosition(0, 0), new GridPosition(0, 2) }, cells);
        }

        [Test]
        public void Find_ContradictoryClues_ReturnsEmptyList()
        {
            // Arrange
            Clue[] clues =
            {
                new InRoomClue(Anna, "clue", Kitchen),
                new NotInRoomClue(Anna, "clue", Kitchen),
            };

            // Act
            IReadOnlyList<GridPosition> cells = CandidateCells.Find(CreateLevel(), Anna, clues);

            // Assert
            Assert.AreEqual(0, cells.Count);
        }

        [Test]
        public void Find_ClueOfOtherCharacter_IsReadForOtherCharacter()
        {
            // Arrange
            // Boris's clue, but we ask about Anna: Boris is in the hand, so the clue
            // says Unknown and removes nothing. That is why the caller must pass
            // only the clues of this character.
            Clue[] clues = { new InRoomClue(Boris, "clue", Kitchen) };

            // Act
            IReadOnlyList<GridPosition> cells = CandidateCells.Find(CreateLevel(), Anna, clues);

            // Assert
            Assert.AreEqual(9, cells.Count);
        }

        // The map from the summary at the top.
        private static LevelData CreateLevel()
        {
            return new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(LivingRoom)
                .Build();
        }
    }
}
