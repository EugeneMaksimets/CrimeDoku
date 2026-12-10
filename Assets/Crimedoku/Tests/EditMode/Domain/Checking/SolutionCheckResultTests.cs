using System;
using System.Collections.Generic;
using Crimedoku.Domain.Checking;
using Crimedoku.Domain.Clues;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Checking
{
    [TestFixture]
    public class SolutionCheckResultTests
    {
        // ---------- Wrong arguments ----------
        [Test]
        public void Constructor_NullViolations_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new SolutionCheckResult(null, new ClueStatus[0], ClueStatus.Unknown));
        }

        [Test]
        public void Constructor_NullClueStatuses_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new SolutionCheckResult(new SolutionViolation[0], null, ClueStatus.Unknown));
        }

        [Test]
        public void Constructor_ViolationsContainNull_ThrowsArgumentException()
        {
            // Arrange
            SolutionViolation[] violations = { SolutionViolation.ClueViolated(0, 1), null };

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new SolutionCheckResult(violations, new ClueStatus[0], ClueStatus.Unknown));
        }

        // ---------- Stored values ----------
        [Test]
        public void Constructor_Violations_KeepsThemInOrder()
        {
            // Arrange
            SolutionViolation first = SolutionViolation.RowConflict(0, new[] { 1, 2 });
            SolutionViolation second = SolutionViolation.ClueViolated(0, 3);

            // Act
            SolutionCheckResult result = new SolutionCheckResult(
                new[] { first, second }, new ClueStatus[0], ClueStatus.Unknown);

            // Assert
            Assert.AreEqual(2, result.Violations.Count);
            Assert.AreSame(first, result.Violations[0]);
            Assert.AreSame(second, result.Violations[1]);
        }

        [Test]
        public void Constructor_ClueStatuses_KeepsOrder()
        {
            // Arrange
            ClueStatus[] statuses = { ClueStatus.Satisfied, ClueStatus.Unknown, ClueStatus.Violated };

            // Act
            SolutionCheckResult result = new SolutionCheckResult(
                new SolutionViolation[0], statuses, ClueStatus.Unknown);

            // Assert
            CollectionAssert.AreEqual(statuses, result.ClueStatuses);
        }

        [Test]
        public void Constructor_VictimRoomStatus_IsStored()
        {
            // Act
            SolutionCheckResult result = new SolutionCheckResult(
                new SolutionViolation[0], new ClueStatus[0], ClueStatus.Satisfied);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, result.VictimRoomStatus);
        }

        // ---------- Copies ----------
        [Test]
        public void Constructor_SourceViolationsChanged_ResultDoesNotChange()
        {
            // Arrange
            List<SolutionViolation> violations = new List<SolutionViolation>
            {
                SolutionViolation.ClueViolated(0, 1)
            };
            SolutionCheckResult result = new SolutionCheckResult(
                violations, new ClueStatus[0], ClueStatus.Unknown);

            // Act
            violations.Add(SolutionViolation.ClueViolated(1, 2));

            // Assert
            Assert.AreEqual(1, result.Violations.Count);
        }

        [Test]
        public void Constructor_SourceClueStatusesChanged_ResultDoesNotChange()
        {
            // Arrange
            List<ClueStatus> statuses = new List<ClueStatus> { ClueStatus.Satisfied };
            SolutionCheckResult result = new SolutionCheckResult(
                new SolutionViolation[0], statuses, ClueStatus.Unknown);

            // Act
            statuses[0] = ClueStatus.Violated;
            statuses.Add(ClueStatus.Unknown);

            // Assert
            CollectionAssert.AreEqual(new[] { ClueStatus.Satisfied }, result.ClueStatuses);
        }
    }
}
