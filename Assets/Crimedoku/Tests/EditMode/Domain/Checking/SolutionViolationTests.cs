using System;
using System.Collections.Generic;
using Crimedoku.Domain.Checking;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Checking
{
    [TestFixture]
    public class SolutionViolationTests
    {
        // ---------- Factories ----------
        [Test]
        public void RowConflict_ValidArgs_SetsCodeRowAndIds()
        {
            // Act
            SolutionViolation violation = SolutionViolation.RowConflict(2, new[] { 1, 4 });

            // Assert
            Assert.AreEqual(SolutionViolationCode.RowConflict, violation.Code);
            Assert.AreEqual(2, violation.Row);
            CollectionAssert.AreEqual(new[] { 1, 4 }, violation.CharacterIds);
            Assert.IsNull(violation.Column);
            Assert.IsNull(violation.ClueIndex);
            Assert.IsNull(violation.RoomId);
        }

        [Test]
        public void ColumnConflict_ValidArgs_SetsCodeColumnAndIds()
        {
            // Act
            SolutionViolation violation = SolutionViolation.ColumnConflict(3, new[] { 2, 5 });

            // Assert
            Assert.AreEqual(SolutionViolationCode.ColumnConflict, violation.Code);
            Assert.AreEqual(3, violation.Column);
            CollectionAssert.AreEqual(new[] { 2, 5 }, violation.CharacterIds);
            Assert.IsNull(violation.Row);
            Assert.IsNull(violation.ClueIndex);
            Assert.IsNull(violation.RoomId);
        }

        [Test]
        public void ClueViolated_ValidArgs_SetsCodeClueIndexAndOneId()
        {
            // Act
            SolutionViolation violation = SolutionViolation.ClueViolated(0, 7);

            // Assert
            Assert.AreEqual(SolutionViolationCode.ClueViolated, violation.Code);
            Assert.AreEqual(0, violation.ClueIndex);
            CollectionAssert.AreEqual(new[] { 7 }, violation.CharacterIds);
            Assert.IsNull(violation.Row);
            Assert.IsNull(violation.Column);
            Assert.IsNull(violation.RoomId);
        }

        [Test]
        public void TooManyInVictimRoom_ValidArgs_SetsCodeRoomAndIds()
        {
            // Act
            SolutionViolation violation = SolutionViolation.TooManyInVictimRoom(4, new[] { 1, 2, 3 });

            // Assert
            Assert.AreEqual(SolutionViolationCode.TooManyInVictimRoom, violation.Code);
            Assert.AreEqual(4, violation.RoomId);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, violation.CharacterIds);
            Assert.IsNull(violation.Row);
            Assert.IsNull(violation.Column);
            Assert.IsNull(violation.ClueIndex);
        }

        [Test]
        public void VictimAlone_ValidArgs_SetsCodeRoomAndOneId()
        {
            // Act
            // One character is allowed here, unlike the conflicts.
            SolutionViolation violation = SolutionViolation.VictimAlone(2, 1);

            // Assert
            Assert.AreEqual(SolutionViolationCode.VictimAlone, violation.Code);
            Assert.AreEqual(2, violation.RoomId);
            CollectionAssert.AreEqual(new[] { 1 }, violation.CharacterIds);
            Assert.IsNull(violation.Row);
            Assert.IsNull(violation.Column);
            Assert.IsNull(violation.ClueIndex);
        }

        // ---------- CharacterIds ----------
        [Test]
        public void RowConflict_UnsortedIds_ReturnsSortedIds()
        {
            // Act
            SolutionViolation violation = SolutionViolation.RowConflict(0, new[] { 3, 1, 2 });

            // Assert
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, violation.CharacterIds);
        }

        [Test]
        public void RowConflict_SourceListChanged_IdsDoNotChange()
        {
            // Arrange
            List<int> ids = new List<int> { 1, 2 };
            SolutionViolation violation = SolutionViolation.RowConflict(0, ids);

            // Act
            ids[0] = 9;
            ids.Add(5);

            // Assert
            CollectionAssert.AreEqual(new[] { 1, 2 }, violation.CharacterIds);
        }

        [Test]
        public void RowConflict_IdsAreReadOnly_CannotBeChangedByCast()
        {
            // Arrange
            SolutionViolation violation = SolutionViolation.RowConflict(0, new[] { 1, 2 });

            // Act & Assert
            // If CharacterIds were the array itself, this cast would work.
            Assert.IsNotInstanceOf<int[]>(violation.CharacterIds);
        }

        // ---------- Wrong arguments ----------
        [Test]
        public void RowConflict_NullIds_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => SolutionViolation.RowConflict(0, null));
        }

        // The count check is in the constructor, but each factory has its own test:
        // if someone moves the check into the factories later, the tests still guard it.
        [Test]
        public void RowConflict_OneCharacter_ThrowsArgumentException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => SolutionViolation.RowConflict(0, new[] { 1 }));
        }

        [Test]
        public void ColumnConflict_OneCharacter_ThrowsArgumentException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => SolutionViolation.ColumnConflict(0, new[] { 1 }));
        }

        [Test]
        public void TooManyInVictimRoom_OneCharacter_ThrowsArgumentException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => SolutionViolation.TooManyInVictimRoom(1, new[] { 1 }));
        }

        [Test]
        public void RowConflict_NoCharacters_ThrowsArgumentException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => SolutionViolation.RowConflict(0, new int[0]));
        }

        [Test]
        public void RowConflict_RepeatedId_ThrowsArgumentException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(
                () => SolutionViolation.RowConflict(0, new[] { 1, 2, 1 }));
        }

        [Test]
        public void ClueViolated_NegativeIndex_ThrowsArgumentOutOfRangeException()
        {
            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(
                () => SolutionViolation.ClueViolated(-1, 1));
        }
    }
}
