using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Infrastructure.Levels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Tests that the JSON of a level is read into the DTO classes correctly.
    /// They check only the reading. The game rules are the job of LevelValidator.
    /// </summary>
    [TestFixture]
    public class LevelDtoTests
    {
        // A small correct level. Newtonsoft also accepts single quotes,
        // and they are easier to read inside a C# string.
        //     y=2   1    1   [3]      3 is on the sofa
        //     y=1  [2]   1    1
        //     y=0   2   [1]   1
        //          x=0  x=1  x=2
        // Room 2 (the kitchen): the victim 1 and the killer 2.
        private const string ValidJson = @"{
            'version': 1,
            'difficulty': 'Medium',
            'grid': [
                [1, 1, 1],
                [2, 1, 1],
                [2, 2, 1]
            ],
            'rooms': [
                { 'id': 1, 'nameKey': 'room.hall' },
                { 'id': 2, 'nameKey': 'room.kitchen' }
            ],
            'objects': [
                { 'id': 5, 'type': 'sofa', 'cells': [[2, 2], [1, 2]] }
            ],
            'characters': [
                { 'id': 1, 'role': 'Victim', 'nameKey': 'name.victor', 'biographyKey': 'bio.victor' },
                { 'id': 2, 'role': 'Suspect', 'nameKey': 'name.anna', 'biographyKey': 'bio.anna' },
                { 'id': 3, 'role': 'Suspect', 'nameKey': 'name.boris', 'biographyKey': 'bio.boris' }
            ],
            'solution': [
                { 'characterId': 1, 'cell': [1, 0] },
                { 'characterId': 2, 'cell': [0, 1] },
                { 'characterId': 3, 'cell': [2, 2] }
            ]
        }";

        // ---------- A correct file ----------

        [Test]
        public void Deserialize_ValidJson_ReadsVersionAndDifficulty()
        {
            // Act
            LevelDto level = Read(ValidJson);

            // Assert
            // Medium, not Easy: Easy is the first real value, so it is easier to get by mistake.
            Assert.AreEqual(1, level.Version);
            Assert.AreEqual(LevelDifficulty.Medium, level.Difficulty);
        }

        [Test]
        public void Deserialize_ValidJson_KeepsGridRowsInFileOrder()
        {
            // Act
            LevelDto level = Read(ValidJson);

            // Assert
            // The DTO does not turn the rows over: the first row is the top row of the file.
            Assert.AreEqual(3, level.Grid.Length);
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, level.Grid[0]);
            CollectionAssert.AreEqual(new[] { 2, 1, 1 }, level.Grid[1]);
            CollectionAssert.AreEqual(new[] { 2, 2, 1 }, level.Grid[2]);
        }

        [Test]
        public void Deserialize_ValidJson_ReadsRooms()
        {
            // Act
            LevelDto level = Read(ValidJson);

            // Assert
            Assert.AreEqual(2, level.Rooms.Count);
            Assert.AreEqual(2, level.Rooms[1].Id);
            Assert.AreEqual("room.kitchen", level.Rooms[1].NameKey);
        }

        [Test]
        public void Deserialize_ValidJson_ReadsObjectWithSeveralCells()
        {
            // Act
            LevelDto level = Read(ValidJson);

            // Assert
            Assert.AreEqual(1, level.Objects.Count);
            Assert.AreEqual(5, level.Objects[0].Id);
            Assert.AreEqual("sofa", level.Objects[0].Type);
            Assert.AreEqual(2, level.Objects[0].Cells.Length);
            CollectionAssert.AreEqual(new[] { 2, 2 }, level.Objects[0].Cells[0]);
            CollectionAssert.AreEqual(new[] { 1, 2 }, level.Objects[0].Cells[1]);
        }

        [Test]
        public void Deserialize_ValidJson_ReadsCharacters()
        {
            // Act
            LevelDto level = Read(ValidJson);

            // Assert
            Assert.AreEqual(3, level.Characters.Count);
            Assert.AreEqual(CharacterRole.Victim, level.Characters[0].Role);

            CharacterDto anna = level.Characters[1];
            Assert.AreEqual(2, anna.Id);
            Assert.AreEqual(CharacterRole.Suspect, anna.Role);
            Assert.AreEqual("name.anna", anna.NameKey);
            Assert.AreEqual("bio.anna", anna.BiographyKey);
        }

        [Test]
        public void Deserialize_ValidJson_ReadsSolution()
        {
            // Act
            LevelDto level = Read(ValidJson);

            // Assert
            // [1, 0], not a cell like [2, 2]: here we can see if x and y were swapped.
            Assert.AreEqual(3, level.Solution.Count);
            Assert.AreEqual(1, level.Solution[0].CharacterId);
            CollectionAssert.AreEqual(new[] { 1, 0 }, level.Solution[0].Cell);
        }

        [Test]
        public void Deserialize_EmptyObjects_ReturnsEmptyList()
        {
            // Arrange
            // A level without furniture is fine. An empty list is not a missing list.
            JObject json = JObject.Parse(ValidJson);
            json["objects"] = new JArray();

            // Act
            LevelDto level = Read(json.ToString());

            // Assert
            Assert.AreEqual(0, level.Objects.Count);
        }

        // ---------- Mistakes in the file ----------

        // Every field of every DTO: each class has its own [JsonObject] attribute,
        // and each one can be forgotten.
        [TestCase("version")]
        [TestCase("difficulty")]
        [TestCase("grid")]
        [TestCase("rooms")]
        [TestCase("rooms[0].id")]
        [TestCase("rooms[0].nameKey")]
        [TestCase("objects")]
        [TestCase("objects[0].id")]
        [TestCase("objects[0].type")]
        [TestCase("objects[0].cells")]
        [TestCase("characters")]
        [TestCase("characters[0].id")]
        [TestCase("characters[0].role")]
        [TestCase("characters[0].nameKey")]
        [TestCase("characters[0].biographyKey")]
        [TestCase("solution")]
        [TestCase("solution[0].characterId")]
        [TestCase("solution[0].cell")]
        public void Deserialize_MissingField_ThrowsWithFieldName(string path)
        {
            // Arrange
            JObject json = JObject.Parse(ValidJson);
            JProperty field = (JProperty)json.SelectToken(path, errorWhenNoMatch: true).Parent;
            field.Remove();

            // Act
            var exception = Assert.Throws<JsonSerializationException>(() => Read(json.ToString()));

            // Assert
            // The author of the level must see what to fix. The case of the letters
            // is not important: the message has the C# name (NameKey, not nameKey).
            StringAssert.Contains(field.Name.ToLowerInvariant(), exception.Message.ToLowerInvariant());
        }

        [TestCase("grid")]
        [TestCase("rooms[0].nameKey")]
        [TestCase("solution[0].cell")]
        public void Deserialize_NullField_ThrowsJsonSerializationException(string path)
        {
            // Arrange
            JObject json = JObject.Parse(ValidJson);
            json.SelectToken(path, errorWhenNoMatch: true).Replace(JValue.CreateNull());

            // Act & Assert
            Assert.Throws<JsonSerializationException>(() => Read(json.ToString()));
        }

        [TestCase("difficulty", "Eazy")]
        [TestCase("characters[1].role", "Suspct")]
        public void Deserialize_UnknownEnumWord_ThrowsWithThisWord(string path, string word)
        {
            // Arrange
            JObject json = JObject.Parse(ValidJson);
            json.SelectToken(path, errorWhenNoMatch: true).Replace(word);

            // Act
            var exception = Assert.Throws<JsonSerializationException>(() => Read(json.ToString()));

            // Assert
            StringAssert.Contains(word, exception.Message);
        }

        // ---------- Helpers ----------

        private static LevelDto Read(string json)
        {
            return JsonConvert.DeserializeObject<LevelDto>(json);
        }
    }
}
