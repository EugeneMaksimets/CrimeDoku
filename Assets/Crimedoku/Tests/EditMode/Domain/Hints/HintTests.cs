using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Hints;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Hints
{
    /// <summary>
    /// Tests for Hint: every factory method fills only its own fields.
    /// </summary>
    [TestFixture]
    public class HintTests
    {
        [Test]
        public void None_HasNoCharacterAndNoCurrentPosition()
        {
            // Act
            Hint hint = Hint.None();

            // Assert
            Assert.AreEqual(HintKind.None, hint.Kind);
            Assert.AreEqual(0, hint.CharacterId);
            Assert.IsNull(hint.CurrentPosition);
        }

        [Test]
        public void WrongPlace_StoresAllValues()
        {
            // Act
            Hint hint = Hint.WrongPlace(2, new GridPosition(0, 0), new GridPosition(1, 2));

            // Assert
            Assert.AreEqual(HintKind.WrongPlace, hint.Kind);
            Assert.AreEqual(2, hint.CharacterId);
            Assert.AreEqual(new GridPosition(0, 0), hint.CurrentPosition);
            Assert.AreEqual(new GridPosition(1, 2), hint.CorrectPosition);
        }

        [Test]
        public void WrongPlace_SamePositions_ThrowsArgumentException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => Hint.WrongPlace(2, new GridPosition(1, 1), new GridPosition(1, 1)));

            // Assert
            Assert.AreEqual("currentPosition", exception.ParamName);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void WrongPlace_IdNotPositive_ThrowsArgumentOutOfRangeException(int characterId)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => Hint.WrongPlace(characterId, new GridPosition(0, 0), new GridPosition(1, 1)));

            // Assert
            Assert.AreEqual("characterId", exception.ParamName);
        }

        [Test]
        public void PlaceFromHand_StoresValuesWithoutCurrentPosition()
        {
            // Act
            Hint hint = Hint.PlaceFromHand(3, new GridPosition(2, 2));

            // Assert
            Assert.AreEqual(HintKind.PlaceFromHand, hint.Kind);
            Assert.AreEqual(3, hint.CharacterId);
            Assert.AreEqual(new GridPosition(2, 2), hint.CorrectPosition);
            Assert.IsNull(hint.CurrentPosition);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void PlaceFromHand_IdNotPositive_ThrowsArgumentOutOfRangeException(int characterId)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => Hint.PlaceFromHand(characterId, new GridPosition(0, 0)));

            // Assert
            Assert.AreEqual("characterId", exception.ParamName);
        }
    }
}
