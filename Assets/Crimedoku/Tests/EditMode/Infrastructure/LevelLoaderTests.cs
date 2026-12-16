using System;
using System.Collections.Generic;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Tests.Domain.TestUtils;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Tests for LevelLoader: the text of a file becomes a level that is ready to play,
    /// and each kind of problem gives its own exception.
    /// They check only that the steps are connected. The steps have their own tests:
    /// LevelJsonTests, LevelMapperTests and LevelValidatorTest.
    /// </summary>
    [TestFixture]
    public class LevelLoaderTests
    {
        // Only the sofa, see the unknown type test.
        private static readonly IReadOnlyDictionary<string, MapObjectType> ObjectTypes =
            new Dictionary<string, MapObjectType>
            {
                { TestObjectTypes.Sofa.Id, TestObjectTypes.Sofa }
            };

        private LevelLoader _loader;

        [SetUp]
        public void SetUp()
        {
            _loader = new LevelLoader(ObjectTypes);
        }

        // ---------- A correct level ----------

        [Test]
        public void Load_ValidLevel_ReturnsLevel()
        {
            // Act
            LevelData level = _loader.Load(TestLevelJson.Valid);

            // Assert
            Assert.AreEqual(LevelDifficulty.Medium, level.Difficulty);
            Assert.AreEqual(3, level.Characters.Count);
            Assert.AreEqual(6, level.Clues.Count);

            // The type comes from the catalog that we gave to the loader.
            Assert.AreSame(TestObjectTypes.Sofa, level.Objects[0].Type);
        }

        // The game uses one loader for many levels, so a bad level must not break the next one.
        [Test]
        public void Load_ValidLevelAfterInvalidLevel_ReturnsLevel()
        {
            // Arrange
            Assert.Throws<InvalidLevelException>(() => _loader.Load(CreateJsonWithTwoErrors()));

            // Act
            LevelData level = _loader.Load(TestLevelJson.Valid);

            // Assert
            Assert.IsNotNull(level);
        }

        // ---------- The level breaks the game rules ----------

        [Test]
        public void Load_LevelWithTwoErrors_ThrowsWithBothErrors()
        {
            // Act
            var exception = Assert.Throws<InvalidLevelException>(() => _loader.Load(CreateJsonWithTwoErrors()));

            // Assert
            // The order is not important here, it is the job of LevelValidator.
            CollectionAssert.AreEquivalent(
                new[]
                {
                    LevelValidationError.RoomInfoWithoutRoom(9),
                    LevelValidationError.DuplicateCharacterName(3)
                },
                exception.Errors);
        }

        // In the Unity console we see only the message, so it must have all the errors.
        [Test]
        public void Load_LevelWithTwoErrors_MessageHasTextOfEveryError()
        {
            // Act
            var exception = Assert.Throws<InvalidLevelException>(() => _loader.Load(CreateJsonWithTwoErrors()));

            // Assert
            Assert.AreEqual(2, exception.Errors.Count);

            foreach (LevelValidationError error in exception.Errors)
                StringAssert.Contains(error.ToString(), exception.Message);
        }

        // ---------- The file is written wrong ----------

        // This is another problem, so it must not become InvalidLevelException.
        [TestCase("")]
        [TestCase("{ 'version': 1, ")]
        public void Load_BrokenJson_ThrowsLevelFormatException(string json)
        {
            Assert.Throws<LevelFormatException>(() => _loader.Load(json));
        }

        // The JSON is correct here, so the mistake is found later, in the mapper.
        [Test]
        public void Load_UnknownObjectType_ThrowsLevelFormatException()
        {
            // Arrange
            JObject json = JObject.Parse(TestLevelJson.Valid);
            json["objects"][0]["type"] = TestObjectTypes.Rug.Id;

            // Act & Assert
            Assert.Throws<LevelFormatException>(() => _loader.Load(json.ToString()));
        }

        // ---------- Bugs in the code ----------

        [Test]
        public void Constructor_NullObjectTypes_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new LevelLoader(null));
            Assert.AreEqual("objectTypes", exception.ParamName);
        }

        [Test]
        public void Load_NullJson_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => _loader.Load(null));
            Assert.AreEqual("json", exception.ParamName);
        }

        [Test]
        public void InvalidLevelException_NullErrors_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new InvalidLevelException(null));
            Assert.AreEqual("errors", exception.ParamName);
        }

        // ---------- Helpers ----------

        // Two mistakes that do not depend on each other:
        // room 9 has a name but no cells, and character 3 has the same name as character 2.
        private static string CreateJsonWithTwoErrors()
        {
            JObject json = JObject.Parse(TestLevelJson.Valid);

            ((JArray)json["rooms"]).Add(new JObject { ["id"] = 9, ["nameKey"] = "room.attic" });
            json["characters"][2]["nameKey"] = json["characters"][1]["nameKey"].Value<string>();

            return json.ToString();
        }
    }
}
