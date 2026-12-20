using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for ClueSentences: a clue in simple words, as the player will read it.
    /// </summary>
    [TestFixture]
    public class ClueSentencesTests
    {
        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        // The clues of the test level, in the same order as in the file.
        [TestCase(0, "Was in the kitchen.")]
        [TestCase(1, "Was south of boris.")]
        [TestCase(2, "Stood on the sofa.")]
        [TestCase(3, "Was alone in the room.")]
        [TestCase(4, "Stood in a corner of the map.")]
        [TestCase(5, "Was in the leftmost column.")]
        public void Describe_ClueOfLevel_IsSimpleSentence(int index, string expected)
        {
            Assert.AreEqual(expected, ClueSentences.Describe(_level, _level.Clues[index]));
        }

        [TestCase("notInRoom", "Was not in the hall.")]
        [TestCase("roomCorner", "Stood in a corner of the hall.")]
        [TestCase("notRoomCorner", "Did not stand in a corner of the hall.")]
        public void Describe_ClueWithRoom_NamesRoom(string type, string expected)
        {
            ClueDto clue = new ClueDto { Type = type, CharacterId = 2, RoomId = 1 };

            Assert.AreEqual(expected, ClueSentences.Describe(_level, clue));
        }

        // Without a room the clue is about the room of the character.
        [Test]
        public void Describe_RoomCornerWithoutRoom_SaysTheRoom()
        {
            ClueDto clue = new ClueDto { Type = "roomCorner", CharacterId = 2 };

            Assert.AreEqual("Stood in a corner of the room.", ClueSentences.Describe(_level, clue));
        }

        [TestCase("notOnObject", "Did not stand on the coffee table.")]
        [TestCase("nextToObject", "Stood next to the coffee table.")]
        [TestCase("notNextToObject", "Did not stand next to the coffee table.")]
        public void Describe_ClueWithObject_NamesObjectWithoutUnderscore(string type, string expected)
        {
            ClueDto clue = new ClueDto { Type = type, CharacterId = 2, ObjectType = "coffee_table" };

            Assert.AreEqual(expected, ClueSentences.Describe(_level, clue));
        }

        [TestCase("sameRoomAs", "Was in the same room as anna.")]
        [TestCase("notSameRoomAs", "Was not in the same room as anna.")]
        public void Describe_ClueWithOtherCharacter_NamesItWithoutId(string type, string expected)
        {
            ClueDto clue = new ClueDto { Type = type, CharacterId = 3, OtherCharacterId = 2 };

            Assert.AreEqual(expected, ClueSentences.Describe(_level, clue));
        }

        [TestCase(Direction.North, "Was in the top row.")]
        [TestCase(Direction.South, "Was in the bottom row.")]
        [TestCase(Direction.East, "Was in the rightmost column.")]
        public void Describe_MapSide_SaysRowOrColumn(Direction side, string expected)
        {
            ClueDto clue = new ClueDto { Type = "mapSide", CharacterId = 2, Direction = side };

            Assert.AreEqual(expected, ClueSentences.Describe(_level, clue));
        }

        [TestCase("notAloneInRoom", "Was not alone in the room.")]
        [TestCase("mapEdge", "Stood at the edge of the map.")]
        public void Describe_ClueWithoutFields_IsFixedSentence(string type, string expected)
        {
            ClueDto clue = new ClueDto { Type = type, CharacterId = 2 };

            Assert.AreEqual(expected, ClueSentences.Describe(_level, clue));
        }

        // The author sees at once which field is still empty.
        [Test]
        public void Describe_FieldNotChosen_ShowsQuestionMark()
        {
            ClueDto clue = new ClueDto { Type = "inRoom", CharacterId = 2 };

            Assert.AreEqual("Was in ?.", ClueSentences.Describe(_level, clue));
        }

        [Test]
        public void Describe_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ClueSentences.Describe(null, _level.Clues[0]));
            Assert.Throws<ArgumentNullException>(() => ClueSentences.Describe(_level, null));
        }
    }
}
