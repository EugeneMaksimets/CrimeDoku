using System;
using Crimedoku.Presentation.Texts;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.Texts
{
    /// <summary>
    /// Tests for TemporaryWords: a key of a room or an id of an object
    /// ("room.living_room", "coffee_table") becomes readable words for a sentence.
    /// </summary>
    [TestFixture]
    public class TemporaryWordsTests
    {
        [TestCase("room.kitchen", ExpectedResult = "kitchen")]
        [TestCase("room.living_room", ExpectedResult = "living room")]
        [TestCase("room.bathroom_2", ExpectedResult = "bathroom 2")]
        [TestCase("level.room.hall", ExpectedResult = "hall")] // Only the part after the last dot.
        [TestCase("sofa", ExpectedResult = "sofa")] // An id of an object has no dot.
        [TestCase("coffee_table", ExpectedResult = "coffee table")]
        public string FromKey_Key_ReturnsWords(string key)
        {
            return TemporaryWords.FromKey(key);
        }

        // Nothing after the dot: the author must see the whole key to fix it.
        [Test]
        public void FromKey_KeyEndsWithDot_ReturnsWholeKey()
        {
            Assert.AreEqual("room.", TemporaryWords.FromKey("room."));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void FromKey_EmptyKey_ThrowsArgumentException(string key)
        {
            Assert.Throws<ArgumentException>(() => TemporaryWords.FromKey(key));
        }
    }
}
