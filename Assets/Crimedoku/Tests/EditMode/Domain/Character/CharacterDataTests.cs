using NUnit.Framework;
using Crimedoku.Domain.Character;
using System;

namespace Crimedoku.Tests.Domain.Character
{
    [TestFixture]
    public class CharacterDataTests
    {
        // ---------- Valid Character ----------
        [TestCase(1)]
        [TestCase(10)]
        public void Constructor_ValidId_StoresId(int id)
        {
            // Arrange & Act
            CharacterData character = new CharacterData(id, "nameKey", "bio", CharacterRole.Suspect, "butler");

            // Assert
            Assert.AreEqual(id, character.Id);
        }

        [Test]
        public void Constructor_ValidBiographyKey_StoresBiographyKey()
        {
            // Arrange
            string bioKey = "bio";

            // Act
            CharacterData character = new CharacterData(1, "nameKey", bioKey, CharacterRole.Suspect, "butler");

            // Assert
            Assert.AreEqual(bioKey, character.BiographyKey);
        }

        [Test]
        public void Constructor_ValidNameKey_StoresBiographyKey()
        {
            // Arrange
            string nameKey = "nameKey";

            // Act
            CharacterData character = new CharacterData(1, nameKey, "bio", CharacterRole.Suspect, "butler");

            // Assert
            Assert.AreEqual(nameKey, character.NameKey);
        }

        [TestCase(CharacterRole.Suspect)]
        [TestCase(CharacterRole.Victim)]
        public void Constructor_ValidRole_StoresRole(CharacterRole role)
        {
            // Arrange & Act
            CharacterData character = new CharacterData(1, "nameKey", "bio", role, "butler");

            // Assert
            Assert.AreEqual(role, character.Role);
        }

        [Test]
        public void Constructor_ValidPortraitId_StoresPortraitId()
        {
            // Act
            CharacterData character = new CharacterData(1, "nameKey", "bio", CharacterRole.Suspect, "butler");

            // Assert
            Assert.AreEqual("butler", character.PortraitId);
        }

        // ---------- Invalid Character ----------
        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_ZeroOrNegativeId_ThrowsArgumentOutOfRangeException(int id)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new CharacterData(id, "nameKey", "bio", CharacterRole.Suspect, "butler"));

            // Assert
            Assert.AreEqual("id", exception.ParamName);
        }

        [TestCase(" ")]
        [TestCase("")]
        [TestCase(null)]
        public void Constructor_EmptyBiographyKey_ThrowsArgumentException(string bioKey)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => new CharacterData(1, "nameKey", bioKey, CharacterRole.Suspect, "butler"));

            // Assert
            // Checks that message and param name are not swapped in the constructor.
            Assert.AreEqual("biographyKey", exception.ParamName);
        }

        // 99 is not in the enum, but C# still lets us cast it to CharacterRole.
        [TestCase(CharacterRole.None)]
        [TestCase((CharacterRole)99)]
        public void Constructor_InvalidRole_ThrowsArgumentOutOfRangeException(CharacterRole role)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new CharacterData(1, "nameKey", "bio", role, "butler"));

            // Assert
            Assert.AreEqual("role", exception.ParamName);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Constructor_InvalidNameKey_ThrowsArgumentException(string nameKey)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => new CharacterData(1, nameKey, "bio", CharacterRole.Suspect, "butler"));

            // Assert
            Assert.AreEqual("nameKey", exception.ParamName);
        }

        // The portrait is required: on the map the player knows a character only by its face.
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Constructor_EmptyPortraitId_ThrowsArgumentException(string portraitId)
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => new CharacterData(1, "nameKey", "bio", CharacterRole.Suspect, portraitId));

            // Assert
            Assert.AreEqual("portraitId", exception.ParamName);
        }
    }
}
