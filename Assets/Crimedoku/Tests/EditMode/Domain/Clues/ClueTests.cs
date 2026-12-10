using System;
using System.Collections.Generic;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Clues
{
    /// <summary>
    /// Tests for the base class Clue: the constructor checks and Evaluate.
    /// The rules of real clues are tested in their own test classes.
    /// </summary>
    [TestFixture]
    public class ClueTests
    {
        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidValues_StoresCharacterIdAndTextKey()
        {
            // Act
            FakeClue clue = new FakeClue(2, "clue.kitchen");

            // Assert
            Assert.AreEqual(2, clue.CharacterId);
            Assert.AreEqual("clue.kitchen", clue.TextKey);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_ZeroOrNegativeCharacterId_ThrowsArgumentOutOfRangeException(int characterId)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new FakeClue(characterId, "clue.kitchen"));

            // Assert
            Assert.AreEqual("characterId", exception.ParamName);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Constructor_EmptyTextKey_ThrowsArgumentException(string textKey)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => new FakeClue(1, textKey));

            // Assert
            // Checks that message and param name are not swapped in the constructor.
            Assert.AreEqual("textKey", exception.ParamName);
        }

        // ---------- Evaluate ----------

        [Test]
        public void Evaluate_NullLevel_ThrowsAndDoesNotCallChild()
        {
            // Arrange
            FakeClue clue = new FakeClue(1, "clue.kitchen");

            // Act
            var exception = Assert.Throws<ArgumentNullException>(
                () => clue.Evaluate(null, CreateEmptySolution()));

            // Assert
            Assert.AreEqual("level", exception.ParamName);
            Assert.IsFalse(clue.WasEvaluated);
        }

        [Test]
        public void Evaluate_NullPositions_ThrowsAndDoesNotCallChild()
        {
            // Arrange
            FakeClue clue = new FakeClue(1, "clue.kitchen");

            // Act
            var exception = Assert.Throws<ArgumentNullException>(
                () => clue.Evaluate(CreateLevel(), null));

            // Assert
            Assert.AreEqual("positions", exception.ParamName);
            Assert.IsFalse(clue.WasEvaluated);
        }

        // All three values: the base class must return the child's answer as it is.
        [TestCase(ClueStatus.Unknown)]
        [TestCase(ClueStatus.Violated)]
        [TestCase(ClueStatus.Satisfied)]
        public void Evaluate_ValidArguments_ReturnsChildStatus(ClueStatus status)
        {
            // Arrange
            FakeClue clue = new FakeClue(1, "clue.kitchen", status);

            // Act
            ClueStatus result = clue.Evaluate(CreateLevel(), CreateEmptySolution());

            // Assert
            Assert.AreEqual(status, result);
            Assert.IsTrue(clue.WasEvaluated);
        }

        // ---------- ClueStatus ----------

        [Test]
        public void ClueStatus_DefaultValue_IsUnknown()
        {
            // A forgotten status must mean "we do not know yet", never "satisfied".
            Assert.AreEqual(ClueStatus.Unknown, default(ClueStatus));
        }

        // ---------- Helpers ----------

        // Evaluate only needs any level: FakeClue does not read it.
        private static LevelData CreateLevel()
        {
            return new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();
        }

        private static Solution CreateEmptySolution()
        {
            return new Solution(new Dictionary<int, GridPosition>());
        }
    }
}
