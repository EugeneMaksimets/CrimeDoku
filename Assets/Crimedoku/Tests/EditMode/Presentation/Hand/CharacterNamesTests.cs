using System;
using Crimedoku.Presentation.Hand;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Hand
{
    [TestFixture]
    public class CharacterNamesTests
    {
        [TestCase("name.anna", "Anna")]
        [TestCase("name.person_4", "Person 4")]
        [TestCase("name.person_12", "Person 12")]
        [TestCase("name.anna_maria", "Anna Maria")] // A name starts every word with a big letter.
        [TestCase("anna", "Anna")] // A key without a dot is a name too.
        [TestCase("season.one.boris", "Boris")] // Only the part after the last dot.
        [TestCase("name.Anna", "Anna")]
        public void ToTemporaryText_Key_ReadableName(string key, string expected)
        {
            Assert.AreEqual(expected, CharacterNames.ToTemporaryText(key));
        }

        // Nothing after the dot: the author sees the whole key and can fix the level.
        [Test]
        public void ToTemporaryText_KeyEndsWithDot_ReturnsWholeKey()
        {
            Assert.AreEqual("name.", CharacterNames.ToTemporaryText("name."));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void ToTemporaryText_EmptyKey_Throws(string key)
        {
            var exception = Assert.Throws<ArgumentException>(() => CharacterNames.ToTemporaryText(key));
            Assert.AreEqual("nameKey", exception.ParamName);
        }
    }
}
