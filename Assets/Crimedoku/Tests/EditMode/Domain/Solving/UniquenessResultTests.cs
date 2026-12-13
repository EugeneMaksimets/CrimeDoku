using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Solving
{
    /// <summary>
    /// Tests for UniquenessResult: 0, 1 or 2 solutions and IsUnique.
    /// </summary>
    [TestFixture]
    public class UniquenessResultTests
    {
        [Test]
        public void Constructor_NullSolutions_ThrowsArgumentNullException()
        {
            // Act
            var exception = Assert.Throws<ArgumentNullException>(() => new UniquenessResult(null));

            // Assert
            Assert.AreEqual("solutions", exception.ParamName);
        }

        [Test]
        public void Constructor_ThreeSolutions_ThrowsArgumentException()
        {
            // Arrange
            Solution[] solutions = { CreateSolution(0), CreateSolution(1), CreateSolution(2) };

            // Act
            var exception = Assert.Throws<ArgumentException>(() => new UniquenessResult(solutions));

            // Assert
            Assert.AreEqual("solutions", exception.ParamName);
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(2, false)]
        public void IsUnique_DependsOnCount(int count, bool expected)
        {
            // Arrange
            List<Solution> solutions = new List<Solution>();
            for (int i = 0; i < count; i++)
                solutions.Add(CreateSolution(i));

            // Act
            UniquenessResult result = new UniquenessResult(solutions);

            // Assert
            Assert.AreEqual(count, result.Solutions.Count);
            Assert.AreEqual(expected, result.IsUnique);
        }

        [Test]
        public void Constructor_SourceListChangedLater_ResultDoesNotChange()
        {
            // Arrange
            Solution first = CreateSolution(0);
            List<Solution> solutions = new List<Solution> { first };
            UniquenessResult result = new UniquenessResult(solutions);

            // Act
            solutions.Add(CreateSolution(1));

            // Assert
            Assert.AreEqual(1, result.Solutions.Count);
            Assert.AreSame(first, result.Solutions[0]);
        }

        // A solution with one character on cell (x, 0): x makes the solutions different.
        private static Solution CreateSolution(int x)
        {
            return new Solution(new Dictionary<int, GridPosition> { { 1, new GridPosition(x, 0) } });
        }
    }
}
