using System;
using System.Collections.Generic;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.Testimony;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Testimony
{
    /// <summary>
    /// Tests for TestimonyText: the clues of one character become one sentence for the card.
    /// The map is 3x3 with two rooms (y = 0 at the bottom):
    ///     y=2   K K L
    ///     y=1   K K L
    ///     y=0   K K L
    ///          x=0 1 2
    /// K = the kitchen (room 1), L = the living room (room 2), a name of two words.
    /// Character 1 is the victim Victor, character 2 is Anna, character 3 is "Person 4".
    /// Where the characters stand does not matter here: the text does not check the clues.
    /// The level has no default clues, so every test knows all clues of the level.
    /// </summary>
    [TestFixture]
    public class TestimonyTextTests
    {
        private const int VictimId = 1;
        private const int AnnaId = 2;
        private const int PersonId = 3;
        private const int KitchenId = 1;
        private const int LivingRoomId = 2;

        // ---------- The victim ----------

        [Test]
        public void ToTemporaryText_Victim_ReturnsFixedText()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act
            string text = TestimonyText.ToTemporaryText(level, VictimId);

            // Assert
            Assert.AreEqual("Was alone with the killer.", text);
        }

        // ---------- The piece of every kind of clue ----------

        [TestCaseSource(nameof(OneClueCases))]
        public string ToTemporaryText_OneClue_ReturnsItsSentence(Clue clue)
        {
            // Arrange
            LevelData level = CreateLevel(clue);

            // Act
            return TestimonyText.ToTemporaryText(level, AnnaId);
        }

        private static IEnumerable<TestCaseData> OneClueCases()
        {
            yield return Case("InRoom", new InRoomClue(AnnaId, KitchenId), "Was in the kitchen.");
            yield return Case("NotInRoom", new NotInRoomClue(AnnaId, LivingRoomId), "Was not in the living room.");
            yield return Case("AloneInRoom", new AloneInRoomClue(AnnaId), "Was alone in the room.");
            yield return Case("NotAloneInRoom", new NotAloneInRoomClue(AnnaId), "Was not alone in the room.");
            yield return Case("RoomCorner", new RoomCornerClue(AnnaId, KitchenId), "Stood in a corner of the kitchen.");
            yield return Case("NotRoomCorner", new NotRoomCornerClue(AnnaId, KitchenId),
                "Did not stand in a corner of the kitchen.");
            yield return Case("OnObject", new OnObjectClue(AnnaId, "sofa"), "Stood on the sofa.");
            yield return Case("NotOnObject", new NotOnObjectClue(AnnaId, "sofa"), "Did not stand on the sofa.");
            yield return Case("NextToObject", new NextToObjectClue(AnnaId, "stove"), "Stood next to the stove.");
            yield return Case("NotNextToObject", new NotNextToObjectClue(AnnaId, "stove"),
                "Did not stand next to the stove.");
            yield return Case("SameRoomAs", new SameRoomAsClue(AnnaId, PersonId), "Was in the same room as Person 4.");
            yield return Case("NotSameRoomAs", new NotSameRoomAsClue(AnnaId, PersonId),
                "Was not in the same room as Person 4.");
            yield return Case("DirectionFromCharacter", new DirectionFromCharacterClue(AnnaId, PersonId, Direction.North),
                "Was north of Person 4.");
            yield return Case("MapSide", new MapSideClue(AnnaId, Direction.West), "Was in the westernmost column.");
            yield return Case("MapCorner", new MapCornerClue(AnnaId), "Stood in a corner of the map.");
            yield return Case("MapEdge", new MapEdgeClue(AnnaId), "Stood at the edge of the map.");
        }

        // Without a room the corner clue is about the room where the character stands.
        [Test]
        public void ToTemporaryText_RoomCornerWithoutRoom_SaysTheRoom()
        {
            // Arrange
            LevelData level = CreateLevel(new RoomCornerClue(AnnaId));

            // Act
            string text = TestimonyText.ToTemporaryText(level, AnnaId);

            // Assert
            Assert.AreEqual("Stood in a corner of the room.", text);
        }

        [TestCase(Direction.North, ExpectedResult = "Was in the northernmost row.")]
        [TestCase(Direction.South, ExpectedResult = "Was in the southernmost row.")]
        [TestCase(Direction.West, ExpectedResult = "Was in the westernmost column.")]
        [TestCase(Direction.East, ExpectedResult = "Was in the easternmost column.")]
        public string ToTemporaryText_MapSide_NamesEverySide(Direction side)
        {
            // Arrange
            LevelData level = CreateLevel(new MapSideClue(AnnaId, side));

            // Act
            return TestimonyText.ToTemporaryText(level, AnnaId);
        }

        [TestCase(Direction.North, ExpectedResult = "Was north of Person 4.")]
        [TestCase(Direction.South, ExpectedResult = "Was south of Person 4.")]
        [TestCase(Direction.West, ExpectedResult = "Was west of Person 4.")]
        [TestCase(Direction.East, ExpectedResult = "Was east of Person 4.")]
        public string ToTemporaryText_DirectionFromCharacter_NamesEveryDirection(Direction direction)
        {
            // Arrange
            LevelData level = CreateLevel(new DirectionFromCharacterClue(AnnaId, PersonId, direction));

            // Act
            return TestimonyText.ToTemporaryText(level, AnnaId);
        }

        // An id of two words is written with "_" ("coffee_table"),
        // and the player must read two words, not the id.
        [Test]
        public void ToTemporaryText_ObjectIdOfTwoWords_WritesTwoWords()
        {
            // Arrange
            LevelData level = CreateLevel(new NextToObjectClue(AnnaId, "coffee_table"));

            // Act
            string text = TestimonyText.ToTemporaryText(level, AnnaId);

            // Assert
            Assert.AreEqual("Stood next to the coffee table.", text);
        }

        // Every kind that a level file can have must have a piece of the sentence.
        // A new kind in ClueRegistry without a piece in TestimonyText fails here,
        // and not on the phone of a player.
        [TestCaseSource(nameof(AllClueTypeNames))]
        public void ToTemporaryText_EveryClueTypeOfRegistry_HasText(string typeName)
        {
            // Arrange
            Clue clue = ClueRegistry.Create(CreateDto(typeName));
            LevelData level = CreateLevel(clue);

            // Act
            string text = TestimonyText.ToTemporaryText(level, AnnaId);

            // Assert
            Assert.IsFalse(string.IsNullOrWhiteSpace(text));
        }

        private static IEnumerable<string> AllClueTypeNames()
        {
            return ClueRegistry.TypeNames;
        }

        // ---------- Joining the pieces ----------

        [Test]
        public void ToTemporaryText_TwoClues_JoinsWithAnd()
        {
            // Arrange
            LevelData level = CreateLevel(
                new InRoomClue(AnnaId, KitchenId),
                new NextToObjectClue(AnnaId, "stove"));

            // Act
            string text = TestimonyText.ToTemporaryText(level, AnnaId);

            // Assert
            Assert.AreEqual("Was in the kitchen and stood next to the stove.", text);
        }

        [Test]
        public void ToTemporaryText_ThreeClues_JoinsWithCommaAndAnd()
        {
            // Arrange
            LevelData level = CreateLevel(
                new InRoomClue(AnnaId, KitchenId),
                new NextToObjectClue(AnnaId, "stove"),
                new NotAloneInRoomClue(AnnaId));

            // Act
            string text = TestimonyText.ToTemporaryText(level, AnnaId);

            // Assert
            Assert.AreEqual("Was in the kitchen, stood next to the stove and was not alone in the room.", text);
        }

        // The author decides the order: the pieces go in the order of the level file.
        [Test]
        public void ToTemporaryText_CluesInOtherOrder_KeepsOrderOfLevel()
        {
            // Arrange
            LevelData level = CreateLevel(
                new NextToObjectClue(AnnaId, "stove"),
                new InRoomClue(AnnaId, KitchenId));

            // Act
            string text = TestimonyText.ToTemporaryText(level, AnnaId);

            // Assert
            Assert.AreEqual("Stood next to the stove and was in the kitchen.", text);
        }

        // The clue of Person 4 stands between the clues of Anna on purpose.
        [Test]
        public void ToTemporaryText_CluesOfOtherCharacters_AreNotOnCard()
        {
            // Arrange
            LevelData level = CreateLevel(
                new InRoomClue(AnnaId, KitchenId),
                new InRoomClue(PersonId, LivingRoomId),
                new MapCornerClue(AnnaId));

            // Act
            string annaText = TestimonyText.ToTemporaryText(level, AnnaId);
            string personText = TestimonyText.ToTemporaryText(level, PersonId);

            // Assert
            Assert.AreEqual("Was in the kitchen and stood in a corner of the map.", annaText);
            Assert.AreEqual("Was in the living room.", personText);
        }

        // ---------- Mistakes ----------

        [Test]
        public void ToTemporaryText_NullLevel_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => TestimonyText.ToTemporaryText(null, AnnaId));
        }

        // The card takes ids only from the level, so an unknown id is a bug in the code.
        [Test]
        public void ToTemporaryText_CharacterNotInLevel_ThrowsInvalidOperationException()
        {
            // Arrange
            LevelData level = CreateLevel(new InRoomClue(AnnaId, KitchenId));

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => TestimonyText.ToTemporaryText(level, 99));
        }

        // LevelValidator does not let a suspect stay without clues (rule 17).
        [Test]
        public void ToTemporaryText_SuspectWithoutClues_ThrowsInvalidOperationException()
        {
            // Arrange
            LevelData level = CreateLevel(new InRoomClue(AnnaId, KitchenId));

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => TestimonyText.ToTemporaryText(level, PersonId));
        }

        // LevelValidator checks that every room has a name (rule 25).
        [Test]
        public void ToTemporaryText_RoomWithoutName_ThrowsInvalidOperationException()
        {
            // Arrange
            LevelData level = CreateLevel(new InRoomClue(AnnaId, 5));

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => TestimonyText.ToTemporaryText(level, AnnaId));
        }

        // ---------- Helpers ----------

        private static TestCaseData Case(string name, Clue clue, string expected)
        {
            return new TestCaseData(clue).Returns(expected).SetName($"ToTemporaryText_{name}_ReturnsItsSentence");
        }

        // The map from the summary with the given clues and no default clues.
        private static LevelData CreateLevel(params Clue[] clues)
        {
            LevelBuilder builder = new LevelBuilder(3, 3)
                .WithRoom(KitchenId, (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2))
                .WithRoom(LivingRoomId, (2, 0), (2, 1), (2, 2))
                .WithRoomInfos(new RoomInfo(KitchenId, "room.kitchen"), new RoomInfo(LivingRoomId, "room.living_room"))
                .WithCharacters(
                    TestCharacters.CreateVictim(VictimId, "name.victor"),
                    TestCharacters.Create(AnnaId, "name.anna"),
                    TestCharacters.Create(PersonId, "name.person_4"))
                .WithoutDefaultClues();

            foreach (Clue clue in clues)
                builder.WithClue(clue);

            return builder.Build();
        }

        // A clue of Anna of this kind, with only the fields that the kind needs.
        private static ClueDto CreateDto(string typeName)
        {
            return new ClueDto
            {
                Type = typeName,
                CharacterId = AnnaId,
                RoomId = ClueRegistry.NeedsField(typeName, ClueRegistry.RoomId) ? KitchenId : (int?)null,
                ObjectType = ClueRegistry.NeedsField(typeName, ClueRegistry.ObjectType) ? "stove" : null,
                OtherCharacterId = ClueRegistry.NeedsField(typeName, ClueRegistry.OtherCharacterId)
                    ? PersonId
                    : (int?)null,
                Direction = ClueRegistry.NeedsField(typeName, ClueRegistry.Direction)
                    ? Direction.North
                    : (Direction?)null
            };
        }
    }
}
