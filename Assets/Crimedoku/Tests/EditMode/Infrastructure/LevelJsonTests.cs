using System;
using Crimedoku.Domain.Level;
using Crimedoku.Infrastructure.Levels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crimedoku.Tests.Infrastructure
{
    /// <summary>
    /// Tests for LevelJson.Read: the text of a file becomes a LevelDto, and every mistake in
    /// the text becomes a LevelFormatException. The rest of the code must not know about the
    /// exceptions of Newtonsoft.
    /// How each field is read is checked in LevelDtoTests, and Write in LevelRoundTripTests.
    /// </summary>
    [TestFixture]
    public class LevelJsonTests
    {
        // ---------- A correct file ----------

        [Test]
        public void Read_ValidJson_ReturnsLevel()
        {
            // Act
            LevelDto level = LevelJson.Read(TestLevelJson.Valid);

            // Assert
            Assert.AreEqual(1, level.Version);
            Assert.AreEqual(LevelDifficulty.Medium, level.Difficulty);
            Assert.AreEqual(3, level.Characters.Count);
            Assert.AreEqual(6, level.Clues.Count);
        }

        // Read and Write must agree about the format: names of the fields, enums as words.
        [Test]
        public void Read_TextFromWrite_GivesSameText()
        {
            // Arrange
            string written = LevelJson.Write(LevelJson.Read(TestLevelJson.Valid));

            // Act
            string writtenAgain = LevelJson.Write(LevelJson.Read(written));

            // Assert
            Assert.AreEqual(written, writtenAgain);
        }

        // ---------- Mistakes in the file ----------

        // Newtonsoft does not throw here, it returns null. Without our check the error
        // would appear later, in the mapper, and look like a bug in the code.
        [TestCase("")]
        [TestCase(" \n\t ")]
        [TestCase("null")]
        public void Read_TextWithoutLevel_ThrowsLevelFormatException(string json)
        {
            Assert.Throws<LevelFormatException>(() => LevelJson.Read(json));
        }

        [TestCase("this is not json")]
        [TestCase("[]")]
        [TestCase("{ 'version': 1, ")]
        public void Read_BrokenJson_ThrowsLevelFormatException(string json)
        {
            // Act
            var exception = Assert.Throws<LevelFormatException>(() => LevelJson.Read(json));

            // Assert
            AssertKeepsJsonError(exception);
        }

        // All fields are there, only the last bracket is lost: a file that was not saved fully.
        [Test]
        public void Read_WithoutLastBracket_ThrowsLevelFormatException()
        {
            // Arrange
            string json = TestLevelJson.Valid.Substring(0, TestLevelJson.Valid.LastIndexOf('}'));

            // Act
            var exception = Assert.Throws<LevelFormatException>(() => LevelJson.Read(json));

            // Assert
            AssertKeepsJsonError(exception);
        }

        // For example, two levels pasted into one file: the second one must not be lost quietly.
        [Test]
        public void Read_TextAfterLevel_ThrowsLevelFormatException()
        {
            // Act
            var exception = Assert.Throws<LevelFormatException>(
                () => LevelJson.Read(TestLevelJson.Valid + TestLevelJson.Valid));

            // Assert
            AssertKeepsJsonError(exception);
        }

        [Test]
        public void Read_MissingField_ThrowsWithFieldName()
        {
            // Arrange
            JObject json = JObject.Parse(TestLevelJson.Valid);
            json.Remove("solution");

            // Act
            var exception = Assert.Throws<LevelFormatException>(() => LevelJson.Read(json.ToString()));

            // Assert
            // The message has the C# name (Solution), so the case of the letters is not important.
            StringAssert.Contains("solution", exception.Message.ToLowerInvariant());
            AssertKeepsJsonError(exception);
        }

        // "floor" is the only field of a room that can be missing: levels made before floors
        // have no "floor". Writing "floor": null is the same as no field.
        [TestCase(false)]
        [TestCase(true)]
        public void Read_RoomWithoutFloor_FloorIsNull(bool writeNull)
        {
            // Arrange
            JObject json = JObject.Parse(TestLevelJson.Valid);
            JObject hall = (JObject)json["rooms"][0];
            hall.Remove("floor");

            if (writeNull)
                hall["floor"] = JValue.CreateNull();

            // Act
            LevelDto level = LevelJson.Read(json.ToString());

            // Assert
            Assert.IsNull(level.Rooms[0].Floor);
        }

        // "look" of an object can be missing too: levels made before looks have no "look".
        [Test]
        public void Read_ObjectWithoutLook_LookIsNull()
        {
            Assert.IsNull(LevelJson.Read(TestLevelJson.Valid).Objects[0].Look);
        }

        [Test]
        public void Read_ObjectWithLook_KeepsLook()
        {
            // Arrange
            JObject json = JObject.Parse(TestLevelJson.Valid);
            json["objects"][0]["look"] = "green_sofa";

            // Act
            LevelDto level = LevelJson.Read(json.ToString());

            // Assert
            Assert.AreEqual("green_sofa", level.Objects[0].Look);
        }

        // The syntax is correct, but a value is wrong. The author must see this value.
        [TestCase("difficulty", "Eazy")]
        [TestCase("characters[1].role", "Suspct")]
        [TestCase("rooms[0].id", "one")]
        public void Read_WrongValue_ThrowsWithThisValue(string path, string value)
        {
            // Arrange
            JObject json = JObject.Parse(TestLevelJson.Valid);
            json.SelectToken(path, errorWhenNoMatch: true).Replace(value);

            // Act
            var exception = Assert.Throws<LevelFormatException>(() => LevelJson.Read(json.ToString()));

            // Assert
            StringAssert.Contains(value, exception.Message);
            AssertKeepsJsonError(exception);
        }

        // A number that is too big for int must be a mistake in the file too, not an OverflowException.
        [Test]
        public void Read_TooBigNumber_ThrowsLevelFormatException()
        {
            // Arrange
            JObject json = JObject.Parse(TestLevelJson.Valid);
            json["version"] = 99999999999;

            // Act
            var exception = Assert.Throws<LevelFormatException>(() => LevelJson.Read(json.ToString()));

            // Assert
            AssertKeepsJsonError(exception);
        }

        // ---------- Bugs in the code ----------

        // No text at all is not a mistake in the file: the code forgot to load it.
        [Test]
        public void Read_Null_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => LevelJson.Read(null));
            Assert.AreEqual("json", exception.ParamName);
        }

        // ---------- Helpers ----------

        // The error of Newtonsoft has the line number, so the author must see its text.
        private static void AssertKeepsJsonError(LevelFormatException exception)
        {
            Assert.IsInstanceOf<JsonException>(exception.InnerException);
            StringAssert.Contains(exception.InnerException.Message, exception.Message);
        }
    }
}
