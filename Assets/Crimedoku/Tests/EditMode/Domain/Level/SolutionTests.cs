using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class SolutionTests
    {
        // ---------- Construction ----------

        [Test]
        public void Create_NullPositions_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new Solution(null));
        }

        [Test]
        public void Create_Empty_HasNoCharacters()
        {
            // An empty solution is allowed: it is the default in LevelBuilder.
            // A missing character is reported by LevelValidator, not here.

            // Act
            Solution solution = CreateSolution();

            // Assert
            Assert.AreEqual(0, solution.CharacterIds.Count);
        }

        [Test]
        public void Create_BadIdAndCellOutsideAnyGrid_DoesNotThrow()
        {
            // A bad id or a cell outside the grid is a mistake of the level designer,
            // so LevelValidator reports it. Solution does not know the grid or the characters.

            // Act & Assert
            Assert.DoesNotThrow(() => CreateSolution((0, -1, 5), (-3, 100, 100)));
        }

        // ---------- TryGetPosition ----------

        [Test]
        public void TryGetPosition_KnownCharacter_ReturnsTrueAndPosition()
        {
            // Arrange
            Solution solution = CreateSolution((1, 0, 0), (2, 2, 1));

            // Act
            bool found = solution.TryGetPosition(2, out GridPosition position);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(new GridPosition(2, 1), position);
        }

        [Test]
        public void TryGetPosition_UnknownCharacter_ReturnsFalse()
        {
            // Arrange
            Solution solution = CreateSolution((1, 0, 0));

            // Act
            bool found = solution.TryGetPosition(7, out _);

            // Assert
            Assert.IsFalse(found);
        }

        // ---------- As ICharacterPositions ----------

        // Clues will see the solution only through ICharacterPositions.
        // These tests check the same answers through the interface.

        [Test]
        public void TryGetPosition_ViaInterface_CharacterInSolution_ReturnsTrueAndPosition()
        {
            // Arrange
            ICharacterPositions positions = CreateSolution((1, 0, 0), (2, 2, 1));

            // Act
            bool found = positions.TryGetPosition(2, out GridPosition position);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(new GridPosition(2, 1), position);
        }

        [Test]
        public void TryGetPosition_ViaInterface_CharacterNotInSolution_ReturnsFalse()
        {
            // Arrange
            ICharacterPositions positions = CreateSolution((1, 0, 0));

            // Act
            bool found = positions.TryGetPosition(7, out _);

            // Assert
            Assert.IsFalse(found);
        }

        // ---------- CharacterIds ----------

        [Test]
        public void CharacterIds_GivenInAnyOrder_AreSortedById()
        {
            // Arrange
            Solution solution = CreateSolution((3, 0, 0), (1, 1, 1), (2, 2, 2));

            // Act & Assert
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, solution.CharacterIds);
        }

        [Test]
        public void CharacterIds_AddViaIList_ThrowsNotSupportedException()
        {
            // Arrange
            Solution solution = CreateSolution((1, 0, 0));
            IList<int> ids = (IList<int>)solution.CharacterIds;

            // Act & Assert
            Assert.Throws<NotSupportedException>(() => ids.Add(99));
            Assert.AreEqual(1, solution.CharacterIds.Count);
        }

        // ---------- Copy of the input ----------

        [Test]
        public void Create_SourceDictionaryModified_SolutionRemainsUnchanged()
        {
            // Arrange
            Dictionary<int, GridPosition> source = new Dictionary<int, GridPosition>
            {
                { 1, new GridPosition(0, 0) }
            };
            Solution solution = new Solution(source);

            // Act
            source.Add(2, new GridPosition(1, 1));
            source[1] = new GridPosition(5, 5);

            // Assert
            Assert.IsFalse(solution.TryGetPosition(2, out _));
            Assert.IsTrue(solution.TryGetPosition(1, out GridPosition position));
            Assert.AreEqual(new GridPosition(0, 0), position);
            CollectionAssert.AreEqual(new[] { 1 }, solution.CharacterIds);
        }

        // ---------- Helpers ----------

        // Makes a solution in one line: CreateSolution((1, 0, 0), (2, 1, 2)).
        // Each entry is "character id, x, y".
        private static Solution CreateSolution(params (int characterId, int x, int y)[] entries)
        {
            Dictionary<int, GridPosition> positions = new Dictionary<int, GridPosition>();

            foreach ((int characterId, int x, int y) in entries)
                positions.Add(characterId, new GridPosition(x, y));

            return new Solution(positions);
        }
    }
}
