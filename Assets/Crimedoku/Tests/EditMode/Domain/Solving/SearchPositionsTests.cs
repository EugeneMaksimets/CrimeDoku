using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Solving
{
    /// <summary>
    /// Tests for SearchPositions: the light placement of the uniqueness solver.
    /// Most tests use a 4x4 grid (x and y are 0 .. 3).
    /// </summary>
    [TestFixture]
    public class SearchPositionsTests
    {
        private const int Size = 4;

        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidSize_EverythingFree()
        {
            // Act
            SearchPositions positions = new SearchPositions(Size);

            // Assert
            Assert.AreEqual(Size, positions.GridSize);
            Assert.AreEqual(0, positions.PlacedCount);
            for (int i = 0; i < Size; i++)
            {
                Assert.IsTrue(positions.IsRowFree(i), $"row {i}");
                Assert.IsTrue(positions.IsColumnFree(i), $"column {i}");
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_SizeNotPositive_ThrowsArgumentOutOfRangeException(int size)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new SearchPositions(size));

            // Assert
            Assert.AreEqual("gridSize", exception.ParamName);
        }

        // ---------- Place ----------

        [Test]
        public void Place_FreeCell_TryGetPositionReturnsCell()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act
            positions.Place(2, new GridPosition(1, 3));

            // Assert
            Assert.IsTrue(positions.TryGetPosition(2, out GridPosition position));
            Assert.AreEqual(new GridPosition(1, 3), position);
            Assert.AreEqual(1, positions.PlacedCount);
        }

        [Test]
        public void Place_FreeCell_OnlyItsRowAndColumnBecomeBusy()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act
            positions.Place(2, new GridPosition(1, 3));

            // Assert
            for (int i = 0; i < Size; i++)
            {
                Assert.AreEqual(i != 3, positions.IsRowFree(i), $"row {i}");
                Assert.AreEqual(i != 1, positions.IsColumnFree(i), $"column {i}");
            }
        }

        [Test]
        public void Place_TwoCharactersDifferentRowsAndColumns_BothPlaced()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act
            positions.Place(1, new GridPosition(0, 0));
            positions.Place(2, new GridPosition(3, 2));

            // Assert
            Assert.IsTrue(positions.TryGetPosition(1, out GridPosition first));
            Assert.AreEqual(new GridPosition(0, 0), first);
            Assert.IsTrue(positions.TryGetPosition(2, out GridPosition second));
            Assert.AreEqual(new GridPosition(3, 2), second);
            Assert.AreEqual(2, positions.PlacedCount);
        }

        [Test]
        public void Place_SameCharacterTwice_ThrowsInvalidOperationException()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(2, new GridPosition(0, 0));

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => positions.Place(2, new GridPosition(1, 1)));
        }

        [Test]
        public void Place_SameCharacterTwice_FirstCellIsKept()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(2, new GridPosition(0, 0));

            // Act
            Assert.Throws<InvalidOperationException>(() => positions.Place(2, new GridPosition(1, 1)));

            // Assert
            // A failed Place must not change anything.
            positions.TryGetPosition(2, out GridPosition position);
            Assert.AreEqual(new GridPosition(0, 0), position);
            Assert.IsTrue(positions.IsRowFree(1));
            Assert.IsTrue(positions.IsColumnFree(1));
        }

        [Test]
        public void Place_RowIsBusy_ThrowsAndChangesNothing()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(1, new GridPosition(0, 2));

            // Act
            Assert.Throws<InvalidOperationException>(() => positions.Place(2, new GridPosition(3, 2)));

            // Assert
            Assert.IsFalse(positions.TryGetPosition(2, out _));
            Assert.IsTrue(positions.IsColumnFree(3));
        }

        [Test]
        public void Place_ColumnIsBusy_ThrowsAndChangesNothing()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(1, new GridPosition(2, 0));

            // Act
            Assert.Throws<InvalidOperationException>(() => positions.Place(2, new GridPosition(2, 3)));

            // Assert
            Assert.IsFalse(positions.TryGetPosition(2, out _));
            Assert.IsTrue(positions.IsRowFree(3));
        }

        [Test]
        public void Place_SameCellAsOther_Throws()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(1, new GridPosition(1, 1));

            // Act + Assert
            // A busy cell means a busy row too, so no extra rule is needed.
            Assert.Throws<InvalidOperationException>(() => positions.Place(2, new GridPosition(1, 1)));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(Size, 0)]
        [TestCase(0, Size)]
        public void Place_OutsideGrid_ThrowsArgumentOutOfRangeException(int x, int y)
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => positions.Place(2, new GridPosition(x, y)));

            // Assert
            Assert.AreEqual("position", exception.ParamName);
            Assert.AreEqual(0, positions.PlacedCount);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Place_IdNotPositive_ThrowsArgumentOutOfRangeException(int characterId)
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => positions.Place(characterId, new GridPosition(0, 0)));

            // Assert
            Assert.AreEqual("characterId", exception.ParamName);
        }

        // ---------- Remove ----------

        [Test]
        public void Remove_PlacedCharacter_RowAndColumnFreeAgain()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(2, new GridPosition(1, 3));

            // Act
            positions.Remove(2);

            // Assert
            Assert.IsFalse(positions.TryGetPosition(2, out _));
            Assert.IsTrue(positions.IsRowFree(3));
            Assert.IsTrue(positions.IsColumnFree(1));
            Assert.AreEqual(0, positions.PlacedCount);
        }

        [Test]
        public void Remove_OneOfTwo_OtherStaysWithItsRowAndColumn()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(1, new GridPosition(0, 0));
            positions.Place(2, new GridPosition(3, 2));

            // Act
            positions.Remove(2);

            // Assert
            Assert.IsTrue(positions.TryGetPosition(1, out GridPosition position));
            Assert.AreEqual(new GridPosition(0, 0), position);
            Assert.IsFalse(positions.IsRowFree(0));
            Assert.IsFalse(positions.IsColumnFree(0));
            Assert.AreEqual(1, positions.PlacedCount);
        }

        [Test]
        public void Remove_ThenPlaceInSameRow_Works()
        {
            // Arrange
            // This is what the solver does all the time: try a cell, go back, try the next one.
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(2, new GridPosition(0, 1));
            positions.Remove(2);

            // Act
            positions.Place(2, new GridPosition(3, 1));

            // Assert
            positions.TryGetPosition(2, out GridPosition position);
            Assert.AreEqual(new GridPosition(3, 1), position);
        }

        [Test]
        public void Remove_NotPlaced_ThrowsInvalidOperationException()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => positions.Remove(2));
        }

        [Test]
        public void Remove_Twice_ThrowsInvalidOperationException()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(2, new GridPosition(0, 0));
            positions.Remove(2);

            // Act + Assert
            Assert.Throws<InvalidOperationException>(() => positions.Remove(2));
        }

        // ---------- TryGetPosition ----------

        [TestCase(2)]
        [TestCase(0)]
        [TestCase(-1)]
        public void TryGetPosition_NotPlaced_ReturnsFalse(int characterId)
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act
            bool found = positions.TryGetPosition(characterId, out _);

            // Assert
            Assert.IsFalse(found);
        }

        // ---------- IsRowFree / IsColumnFree ----------

        [TestCase(-1)]
        [TestCase(Size)]
        public void IsRowFree_OutsideGrid_ThrowsArgumentOutOfRangeException(int y)
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => positions.IsRowFree(y));

            // Assert
            Assert.AreEqual("y", exception.ParamName);
        }

        [TestCase(-1)]
        [TestCase(Size)]
        public void IsColumnFree_OutsideGrid_ThrowsArgumentOutOfRangeException(int x)
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => positions.IsColumnFree(x));

            // Assert
            Assert.AreEqual("x", exception.ParamName);
        }

        // ---------- CreateSolution ----------

        [Test]
        public void CreateSolution_HasAllPlacedCharacters()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(3, new GridPosition(2, 0));
            positions.Place(1, new GridPosition(0, 1));

            // Act
            Solution solution = positions.CreateSolution();

            // Assert
            CollectionAssert.AreEqual(new[] { 1, 3 }, solution.CharacterIds);
            solution.TryGetPosition(1, out GridPosition first);
            solution.TryGetPosition(3, out GridPosition third);
            Assert.AreEqual(new GridPosition(0, 1), first);
            Assert.AreEqual(new GridPosition(2, 0), third);
        }

        [Test]
        public void CreateSolution_NobodyPlaced_ReturnsEmptySolution()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);

            // Act
            Solution solution = positions.CreateSolution();

            // Assert
            Assert.AreEqual(0, solution.CharacterIds.Count);
        }

        [Test]
        public void CreateSolution_ChangesAfterSnapshot_DoNotChangeSolution()
        {
            // Arrange
            SearchPositions positions = new SearchPositions(Size);
            positions.Place(1, new GridPosition(0, 0));
            Solution solution = positions.CreateSolution();

            // Act
            positions.Remove(1);
            positions.Place(1, new GridPosition(3, 3));
            positions.Place(2, new GridPosition(1, 1));

            // Assert
            Assert.IsTrue(solution.TryGetPosition(1, out GridPosition position));
            Assert.AreEqual(new GridPosition(0, 0), position);
            Assert.IsFalse(solution.TryGetPosition(2, out _));
        }
    }
}
