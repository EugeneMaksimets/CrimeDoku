using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Tests.Domain.TestUtils;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Tests for saving a level: LevelMapper.ToDto and LevelJson.Write.
    /// The main idea is "there and back": read a file, write it again,
    /// and the new file must have the same data. If any field is forgotten, we see it.
    /// </summary>
    [TestFixture]
    public class LevelRoundTripTests
    {
        private static readonly IReadOnlyDictionary<string, MapObjectType> ObjectTypes =
            new Dictionary<string, MapObjectType>
            {
                { TestObjectTypes.Sofa.Id, TestObjectTypes.Sofa }
            };

        // ---------- There and back ----------

        // Compares the whole file, so a new field of the format is checked here too
        // (add it to TestLevelJson.Valid).
        [Test]
        public void ReadAndWrite_ValidLevel_GivesSameJson()
        {
            // Arrange
            JObject expected = JObject.Parse(TestLevelJson.Valid);

            // The cells of an object are sorted when we write them. In the file they are not.
            expected["objects"][0]["cells"] = JArray.Parse("[[1, 2], [2, 2]]");

            // Act
            string written = Write(Read(TestLevelJson.Valid));

            // Assert
            Assert.IsTrue(JToken.DeepEquals(expected, JObject.Parse(written)), written);
        }

        // The same level must always give the same text, or git shows changes that are not real.
        [Test]
        public void ReadAndWrite_SecondTime_GivesSameText()
        {
            // Arrange
            string first = Write(Read(TestLevelJson.Valid));

            // Act
            string second = Write(Read(first));

            // Assert
            Assert.AreEqual(first, second);
        }

        // Not square, and every cell has its own room id: a wrong turn of the rows is seen.
        [Test]
        public void ToDto_Grid_FirstRowIsNorth()
        {
            // Arrange
            LevelDto source = LevelJson.Read(TestLevelJson.Valid);
            source.Grid = new[]
            {
                new[] { 1, 2 },
                new[] { 3, 4 },
                new[] { 5, 0 }
            };
            LevelData level = new LevelMapper().ToLevelData(source, ObjectTypes);

            // Act
            int[][] grid = new LevelMapper().ToDto(level).Grid;

            // Assert
            Assert.AreEqual(5, level.Grid.GetCell(new GridPosition(0, 0)).RoomId);
            Assert.AreEqual(3, grid.Length);
            CollectionAssert.AreEqual(new[] { 1, 2 }, grid[0]);
            CollectionAssert.AreEqual(new[] { 3, 4 }, grid[1]);
            CollectionAssert.AreEqual(new[] { 5, 0 }, grid[2]);
        }

        // The author can save a level that is not finished: without objects, clues and a solution.
        [Test]
        public void ReadAndWrite_UnfinishedLevel_KeepsEmptyLists()
        {
            // Arrange
            JObject expected = JObject.Parse(TestLevelJson.Valid);
            expected["objects"] = new JArray();
            expected["clues"] = new JArray();
            expected["solution"] = new JArray();

            // Act
            string written = Write(Read(expected.ToString()));

            // Assert
            Assert.IsTrue(JToken.DeepEquals(expected, JObject.Parse(written)), written);
        }

        // ---------- How the text looks ----------

        [Test]
        public void Write_GridRow_IsOneLine()
        {
            // Act
            string[] lines = Write(Read(TestLevelJson.Valid)).Split('\n');

            // Assert
            // The second row of the grid.
            Assert.That(lines, Has.Some.Matches<string>(line => line.Trim() == "[2, 1, 1],"));
        }

        [Test]
        public void Write_ClueFieldsThatAreNotUsed_AreNotInFile()
        {
            // Act
            JObject written = JObject.Parse(Write(Read(TestLevelJson.Valid)));

            // Assert
            // The clue "aloneInRoom" has only the two common fields, without "roomId": null.
            Assert.AreEqual(2, ((JObject)written["clues"][3]).Count);
        }

        // A room without a floor gets no "floor": null in the file:
        // old files stay the same after the editor saves them.
        [Test]
        public void Write_RoomWithoutFloor_HasNoFloorField()
        {
            // Act
            JObject written = JObject.Parse(Write(Read(TestLevelJson.Valid)));

            // Assert
            Assert.AreEqual("dark_brown_oak", (string)written["rooms"][0]["floor"]);
            Assert.IsFalse(((JObject)written["rooms"][1]).ContainsKey("floor"));
        }

        // Like the floor: an object without a look gets no "look": null in the file.
        [Test]
        public void Write_ObjectWithoutLook_HasNoLookField()
        {
            // Act
            JObject written = JObject.Parse(Write(Read(TestLevelJson.Valid)));

            // Assert
            Assert.IsFalse(((JObject)written["objects"][0]).ContainsKey("look"));
        }

        [Test]
        public void Write_ObjectWithLook_LookIsInFile()
        {
            // Arrange
            JObject json = JObject.Parse(TestLevelJson.Valid);
            json["objects"][0]["look"] = "green_sofa";

            // Act
            JObject written = JObject.Parse(Write(Read(json.ToString())));

            // Assert
            Assert.AreEqual("green_sofa", (string)written["objects"][0]["look"]);
        }

        // ---------- Bugs in the code ----------

        [Test]
        public void ToDto_NullLevel_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new LevelMapper().ToDto(null));
            Assert.AreEqual("level", exception.ParamName);
        }

        [Test]
        public void Write_NullDto_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => LevelJson.Write(null));
            Assert.AreEqual("dto", exception.ParamName);
        }

        // ---------- Helpers ----------

        private static LevelData Read(string json)
        {
            LevelDto dto = LevelJson.Read(json);
            return new LevelMapper().ToLevelData(dto, ObjectTypes);
        }

        private static string Write(LevelData level)
        {
            return LevelJson.Write(new LevelMapper().ToDto(level));
        }
    }
}
