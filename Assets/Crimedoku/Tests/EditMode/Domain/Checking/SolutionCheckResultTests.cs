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
                () => new SolutionCheckResult(null, new ClueStatus[0], ClueStatus.Unknown, false));
        }

        [Test]
        public void Constructor_NullClueStatuses_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new SolutionCheckResult(new SolutionViolation[0], null, ClueStatus.Unknown, false));
        }

        [Test]
        public void Constructor_ViolationsContainNull_ThrowsArgumentException()
        {
            // Arrange
            SolutionViolation[] violations = { SolutionViolation.ClueViolated(0, 1), null };

            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => new SolutionCheckResult(violations, new ClueStatus[0], ClueStatus.Unknown, false));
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
                new[] { first, second }, new ClueStatus[0], ClueStatus.Unknown, false);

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
                new SolutionViolation[0], statuses, ClueStatus.Unknown, false);

            // Assert
            CollectionAssert.AreEqual(statuses, result.ClueStatuses);
        }

        [Test]
        public void Constructor_VictimRoomStatus_IsStored()
        {
            // Act
            SolutionCheckResult result = new SolutionCheckResult(
                new SolutionViolation[0], new ClueStatus[0], ClueStatus.Satisfied, false);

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
                violations, new ClueStatus[0], ClueStatus.Unknown, false);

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
                new SolutionViolation[0], statuses, ClueStatus.Unknown, false);

            // Act
            statuses[0] = ClueStatus.Violated;
            statuses.Add(ClueStatus.Unknown);

            // Assert
            CollectionAssert.AreEqual(new[] { ClueStatus.Satisfied }, result.ClueStatuses);
        }

        // ---------- AllCharactersPlaced ----------
        [Test]
        public void Constructor_AllCharactersPlaced_IsStored()
        {
            // Act
            SolutionCheckResult result = CreateResult(allCharactersPlaced: true);

            // Assert
            Assert.IsTrue(result.AllCharactersPlaced);
        }

        // ---------- IsSolved ----------
        // Each test breaks one of the four conditions, the others stay good.

        [Test]
        public void IsSolved_EverythingGood_ReturnsTrue()
        {
            // Act
            SolutionCheckResult result = CreateResult();

            // Assert
            Assert.IsTrue(result.IsSolved);
        }

        [Test]
        public void IsSolved_NotAllPlaced_ReturnsFalse()
        {
            // Act
            SolutionCheckResult result = CreateResult(allCharactersPlaced: false);

            // Assert
            Assert.IsFalse(result.IsSolved);
        }

        [Test]
        public void IsSolved_HasViolation_ReturnsFalse()
        {
            // Act
            SolutionCheckResult result = CreateResult(
                violations: new[] { SolutionViolation.RowConflict(0, new[] { 1, 2 }) });

            // Assert
            Assert.IsFalse(result.IsSolved);
        }

        [Test]
        public void IsSolved_VictimRoomUnknown_ReturnsFalse()
        {
            // Arrange
            // For example, a level without a victim: no violation, but the rule was not checked.

            // Act
            SolutionCheckResult result = CreateResult(victimRoomStatus: ClueStatus.Unknown);

            // Assert
            Assert.IsFalse(result.IsSolved);
        }

        [Test]
        public void IsSolved_OneClueUnknown_ReturnsFalse()
        {
            // Arrange
            // Unknown with everybody placed is a bug in the clue: "not solved" is safe.

            // Act
            SolutionCheckResult result = CreateResult(
                clueStatuses: new[] { ClueStatus.Satisfied, ClueStatus.Unknown });

            // Assert
            Assert.IsFalse(result.IsSolved);
        }

        [Test]
        public void IsSolved_OneClueViolated_ReturnsFalse()
        {
            // Arrange
            // In real life a Violated clue always comes with a violation.
            // Here it does not, so this test checks the clue condition alone.

            // Act
            SolutionCheckResult result = CreateResult(
                clueStatuses: new[] { ClueStatus.Satisfied, ClueStatus.Violated });

            // Assert
            Assert.IsFalse(result.IsSolved);
        }

        [Test]
        public void IsSolved_NoClues_ReturnsTrue()
        {
            // Arrange
            // All() on an empty list is true. That is right here: a level
            // without clues is solved by rows, columns and the victim's rule.

            // Act
            SolutionCheckResult result = CreateResult(clueStatuses: new ClueStatus[0]);

            // Assert
            Assert.IsTrue(result.IsSolved);
        }

        // ---------- Helpers ----------
        // A result where everything is good: a test changes only the part it checks.
        private static SolutionCheckResult CreateResult(
            SolutionViolation[] violations = null,
            ClueStatus[] clueStatuses = null,
            ClueStatus victimRoomStatus = ClueStatus.Satisfied,
            bool allCharactersPlaced = true)
        {
            return new SolutionCheckResult(
                violations ?? new SolutionViolation[0],
                clueStatuses ?? new[] { ClueStatus.Satisfied, ClueStatus.Satisfied },
                victimRoomStatus,
                allCharactersPlaced);
        }
    }
}
