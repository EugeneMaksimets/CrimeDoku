using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Hints;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Presentation.BottomBar;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.BottomBar
{
    /// <summary>
    /// Tests for HintMessage: a Hint from HintFinder becomes a text for the player.
    /// Which hint comes for which board is tested in HintFinderTests,
    /// here we test only what HintMessage adds: the name and the text of every kind.
    /// The map is 3x3, one room, the solution is the diagonal (y = 0 at the bottom):
    ///     y=2   . . 3
    ///     y=1   . 2 .
    ///     y=0   1 . .
    ///          x=0 1 2
    /// Character 1 is the victim, character 2 is Boris, character 3 is "Person 4".
    /// </summary>
    [TestFixture]
    public class HintMessageTests
    {
        private const int VictimId = 1;
        private const int BorisId = 2;
        private const int PersonId = 3;

        // ---------- The text of every kind ----------

        [Test]
        public void ToTemporaryText_WrongPlace_ReturnsWrongPlaceText()
        {
            // Arrange
            LevelData level = CreateLevel();
            Hint hint = Hint.WrongPlace(BorisId, new GridPosition(0, 1), new GridPosition(1, 1));

            // Act
            string text = HintMessage.ToTemporaryText(level, hint);

            // Assert
            Assert.AreEqual("Boris is in the wrong place. Move them to the highlighted cell.", text);
        }

        [Test]
        public void ToTemporaryText_PlaceFromHand_ReturnsPlaceText()
        {
            // Arrange
            LevelData level = CreateLevel();
            Hint hint = Hint.PlaceFromHand(BorisId, new GridPosition(1, 1));

            // Act
            string text = HintMessage.ToTemporaryText(level, hint);

            // Assert
            Assert.AreEqual("Place Boris on the highlighted cell.", text);
        }

        // None has no character (id 0), so it must not look for a name.
        [Test]
        public void ToTemporaryText_None_ReturnsAllCorrectText()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            string text = HintMessage.ToTemporaryText(level, Hint.None());

            // Assert
            Assert.AreEqual("All correct", text);
        }

        // The victim also has its own cell in the solution, so a hint can be about it.
        [Test]
        public void ToTemporaryText_AboutVictim_UsesVictimName()
        {
            // Arrange
            LevelData level = CreateLevel();
            Hint hint = Hint.PlaceFromHand(VictimId, new GridPosition(0, 0));

            // Act
            string text = HintMessage.ToTemporaryText(level, hint);

            // Assert
            Assert.AreEqual("Place Victim on the highlighted cell.", text);
        }

        // The same name as on the hand card: "name.person_4" -> "Person 4", not the key.
        [Test]
        public void ToTemporaryText_NameWithNumber_UsesNameOfHandCard()
        {
            // Arrange
            LevelData level = CreateLevel();
            Hint hint = Hint.PlaceFromHand(PersonId, new GridPosition(2, 2));

            // Act
            string text = HintMessage.ToTemporaryText(level, hint);

            // Assert
            Assert.AreEqual("Place Person 4 on the highlighted cell.", text);
        }

        // ---------- Together with HintFinder, like the button does ----------

        // Nobody is placed: HintFinder offers the first starting suspect,
        // and the player reads his name.
        [Test]
        public void ToTemporaryText_HintForEmptyBoard_NamesStartingSuspect()
        {
            // Arrange
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);
            Hint hint = HintFinder.Find(level, state);

            // Act
            string text = HintMessage.ToTemporaryText(level, hint);

            // Assert
            Assert.AreEqual("Place Boris on the highlighted cell.", text);
        }

        [Test]
        public void ToTemporaryText_HintForWrongBoard_NamesMisplacedCharacter()
        {
            // Arrange
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);
            state.Place(PersonId, new GridPosition(0, 2));
            Hint hint = HintFinder.Find(level, state);

            // Act
            string text = HintMessage.ToTemporaryText(level, hint);

            // Assert
            Assert.AreEqual("Person 4 is in the wrong place. Move them to the highlighted cell.", text);
        }

        [Test]
        public void ToTemporaryText_HintForSolvedBoard_ReturnsAllCorrectText()
        {
            // Arrange
            LevelData level = CreateLevel();
            Hint hint = HintFinder.Find(level, level.Solution);

            // Act
            string text = HintMessage.ToTemporaryText(level, hint);

            // Assert
            Assert.AreEqual("All correct", text);
        }

        // ---------- Mistakes ----------

        // HintFinder takes ids only from the level, so an unknown id is a bug in the code.
        [Test]
        public void ToTemporaryText_CharacterNotInLevel_ThrowsInvalidOperationException()
        {
            // Arrange
            LevelData level = CreateLevel();
            Hint hint = Hint.PlaceFromHand(99, new GridPosition(1, 1));

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => HintMessage.ToTemporaryText(level, hint));
        }

        [Test]
        public void ToTemporaryText_NullLevel_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => HintMessage.ToTemporaryText(null, Hint.None()));
        }

        [Test]
        public void ToTemporaryText_NullHint_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => HintMessage.ToTemporaryText(level, null));
        }

        // ---------- Helpers ----------

        // The 3x3 map from the summary. LevelBuilder gives both suspects a default clue
        // "stood exactly on the cell of the solution", so both are starting suspects
        // (rule 18), and HintFinder takes Boris: he is first in the order of the level.
        private static LevelData CreateLevel()
        {
            return new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithCharacters(
                    TestCharacters.CreateVictim(VictimId, "name.victim"),
                    TestCharacters.Create(BorisId, "name.boris"),
                    TestCharacters.Create(PersonId, "name.person_4"))
                .WithSolution((VictimId, 0, 0), (BorisId, 1, 1), (PersonId, 2, 2))
                .Build();
        }
    }
}
